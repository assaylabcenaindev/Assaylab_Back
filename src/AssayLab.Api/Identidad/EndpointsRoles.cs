using System.Security.Claims;
using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AssayLab.Api.Identidad;

public sealed record CrearRolEntrada(string Nombre, IReadOnlyCollection<string> Permisos, string? Proposito = null);
public sealed record PermisoSeleccionable(string Codigo, string Nombre, string Descripcion, bool Sensible,
    IReadOnlyCollection<string> Requiere, bool Asignable);
public sealed record ModuloPermisosRespuesta(string Codigo, string Nombre, IReadOnlyCollection<PermisoSeleccionable> Permisos);

public static class EndpointsRoles
{
    public static void MapearGestionRoles(RouteGroupBuilder gestion)
    {
        gestion.MapGet("/roles", Listar).WithName("ObtenerGuiaRoles")
            .Produces<IReadOnlyCollection<RolPermisosRespuesta>>()
            .WithSummary("Consulta los perfiles institucionales y personalizados con sus permisos efectivos.");
        gestion.MapGet("/permisos", Catalogo).RequireAuthorization(Permisos.GestionarUsuarios)
            .Produces<IReadOnlyCollection<ModuloPermisosRespuesta>>()
            .WithName("ObtenerCatalogoPermisosRoles");
        gestion.MapPost("/roles", Crear).RequireAuthorization(Permisos.GestionarUsuarios)
            .WithName("CrearRolPersonalizado")
            .Produces<RolPermisosRespuesta>(StatusCodes.Status201Created)
            .ProducesValidationProblem().ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> Listar(AssayLabDbContext db, CancellationToken ct)
    {
        var lista = Permisos.Roles.Select(par =>
        {
            var informacion = Permisos.InformacionRoles[par.Key];
            return new RolPermisosRespuesta(par.Key, informacion.Nombre, informacion.Proposito,
                informacion.Puede, informacion.NoPuede, par.Value);
        }).ToList();
        var nombres = await db.Roles.AsNoTracking().Where(x => x.Name != null).Select(x => x.Name!).ToArrayAsync(ct);
        var propios = nombres.Where(x => !Permisos.Roles.ContainsKey(x)).ToArray();
        var datos = await (from rol in db.Roles.AsNoTracking()
                           join claim in db.RoleClaims.AsNoTracking() on rol.Id equals claim.RoleId
                           where rol.Name != null && propios.Contains(rol.Name)
                           select new { Codigo = rol.Name, claim.ClaimType, claim.ClaimValue }).ToArrayAsync(ct);
        foreach (var codigo in propios.Order(StringComparer.Ordinal))
        {
            var claims = datos.Where(x => x.Codigo == codigo).ToArray();
            var permisos = claims.Where(x => x.ClaimType == "permiso" && x.ClaimValue != null)
                .Select(x => x.ClaimValue!).Where(x => Permisos.Todos.Contains(x)).Distinct().Order().ToArray();
            lista.Add(Respuesta(codigo,
                claims.FirstOrDefault(x => x.ClaimType == "nombre_visible")?.ClaimValue ?? codigo,
                claims.FirstOrDefault(x => x.ClaimType == "proposito")?.ClaimValue ?? "Perfil personalizado.",
                permisos));
        }
        return Results.Ok(lista);
    }

    private static async Task<IResult> Catalogo(ClaimsPrincipal principal, AssayLabDbContext db, CancellationToken ct)
    {
        if (!UsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var efectivos = await PermisosRoles.DelUsuarioAsync(db, usuarioId, ct);
        return Results.Ok(CatalogoPermisos.Secciones.Select(modulo => new ModuloPermisosRespuesta(modulo.Codigo, modulo.Nombre,
            modulo.Permisos.Select(p => new PermisoSeleccionable(p.Codigo, p.Nombre, p.Descripcion, p.Sensible,
                p.Requiere ?? [], efectivos.Contains(p.Codigo) && (p.Requiere ?? []).All(efectivos.Contains))).ToArray())));
    }

    private static async Task<IResult> Crear(CrearRolEntrada entrada, ClaimsPrincipal principal,
        RoleManager<RolAssayLab> roles, AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct)
    {
        if (!UsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        try
        {
            var definicion = CatalogoPermisos.Validar(entrada);
            var propios = await PermisosRoles.DelUsuarioAsync(db, usuarioId, ct);
            if (definicion.Permisos.Any(x => !propios.Contains(x))) return Results.Forbid();
            if (await roles.RoleExistsAsync(definicion.Codigo))
                return Results.Conflict(new { title = "Ya existe un rol con ese nombre.", detail = "Elige otro nombre; no se modificó el rol existente." });
            await using var transaccion = await db.Database.BeginTransactionAsync(ct);
            var rol = new RolAssayLab(definicion.Codigo) { Id = Guid.CreateVersion7() };
            var resultado = await roles.CreateAsync(rol);
            if (!resultado.Succeeded) return ErrorIdentity(resultado);
            var claims = new[] { new Claim("nombre_visible", definicion.Nombre), new Claim("proposito", definicion.Proposito) }
                .Concat(definicion.Permisos.Select(x => new Claim("permiso", x)));
            foreach (var claim in claims)
            {
                var agregado = await roles.AddClaimAsync(rol, claim);
                if (!agregado.Succeeded) return ErrorIdentity(agregado);
            }
            auditoria.Registrar(new EventoAuditoriaNegocio("Rol", rol.Id.ToString(), "ROL_CREADO", "OK",
                DespuesJson: JsonSerializer.Serialize(new
                {
                    codigo = definicion.Codigo,
                    nombre = definicion.Nombre,
                    proposito = definicion.Proposito,
                    permisos = definicion.Permisos
                })));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return Results.Created("/api/v1/usuarios/roles", Respuesta(definicion.Codigo, definicion.Nombre,
                definicion.Proposito, definicion.Permisos));
        }
        catch (ArgumentException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["rol"] = [ex.Message] });
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Conflict(new { title = "Otra operación creó primero un rol con ese nombre." });
        }
    }

    private static RolPermisosRespuesta Respuesta(string codigo, string nombre, string proposito, string[] permisos) =>
        new(codigo, nombre, proposito, CatalogoPermisos.Todos.Where(x => permisos.Contains(x.Codigo)).Select(x => x.Nombre).ToArray(),
            ["Las funciones no seleccionadas permanecen bloqueadas por el servidor. La asignación no acredita por sí sola competencia técnica."],
            permisos, Personalizado: true);

    private static bool UsuarioId(ClaimsPrincipal principal, out Guid id) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out id);

    private static IResult ErrorIdentity(IdentityResult resultado) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["rol"] = resultado.Errors.Select(x => x.Description).ToArray() });
}
