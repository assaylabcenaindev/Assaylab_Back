using System.Security.Claims;
using System.Text.Json;
using AssayLab.Api.Persistencia;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Identidad;

public static class EndpointsIdentidad
{
    public static IEndpointRouteBuilder MapearIdentidad(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/v1/auth").WithTags("Identidad");
        EndpointsPerfil.MapearPerfil(auth);
        auth.MapPost("/login", async (CredencialesLogin entrada, UserManager<UsuarioAssayLab> usuarios, ServicioSesion sesiones, IAuditoria auditoria, AssayLabDbContext db, HttpResponse respuesta, CancellationToken ct) =>
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(ct);
            var usuario = await usuarios.FindByEmailAsync(entrada.Email.Trim());
            if (usuario is not null) usuario = await sesiones.BloquearUsuarioAsync(usuario.Id, ct);
            if (usuario is null || !string.Equals(usuario.Email, entrada.Email.Trim(), StringComparison.OrdinalIgnoreCase)
                || await usuarios.IsLockedOutAsync(usuario) || !await usuarios.CheckPasswordAsync(usuario, entrada.Clave))
            {
                if (usuario is not null) await usuarios.AccessFailedAsync(usuario);
                auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", usuario?.Id.ToString() ?? "desconocido", "LOGIN_FALLIDO", "RECHAZADO", DespuesJson: JsonSerializer.Serialize(new { motivo = usuario is null ? "usuario_no_encontrado" : "credenciales_o_bloqueo" })));
                await db.SaveChangesAsync(ct);
                await transaccion.CommitAsync(ct);
                return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Credenciales no válidas.");
            }
            await usuarios.ResetAccessFailedCountAsync(usuario);
            var sesion = await sesiones.CrearAsync(usuario, respuesta, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", usuario.Id.ToString(), "LOGIN_EXITOSO", "OK"));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return Results.Ok(sesion);
        }).AllowAnonymous()
            .WithName("IniciarSesion").WithSummary("Autentica un usuario autorizado y emite sesión rotatoria.")
            .Produces<SesionRespuesta>().ProducesProblem(StatusCodes.Status401Unauthorized);
        auth.MapPost("/refresh", async (HttpRequest solicitud, HttpResponse respuesta, ServicioSesion sesiones, CancellationToken ct) =>
        {
            var sesion = await sesiones.RotarAsync(solicitud.Cookies["assaylab_refresh"], respuesta, ct);
            return sesion is null ? Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Sesión no válida.") : Results.Ok(sesion);
        }).AllowAnonymous()
            .WithName("RenovarSesion").Produces<SesionRespuesta>().ProducesProblem(StatusCodes.Status401Unauthorized);
        auth.MapPost("/logout", async (HttpRequest solicitud, HttpResponse respuesta, ServicioSesion sesiones, CancellationToken ct) =>
        {
            await sesiones.RevocarAsync(solicitud.Cookies["assaylab_refresh"], ct);
            respuesta.Cookies.Delete("assaylab_refresh", new CookieOptions { Path = "/api/v1/auth" });
            return Results.NoContent();
        }).AllowAnonymous().WithName("CerrarSesion").Produces(StatusCodes.Status204NoContent);
        auth.MapGet("/me", async (ClaimsPrincipal principal, UserManager<UsuarioAssayLab> usuarios, ServicioSesion sesiones) =>
        {
            var id = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
            if (id is null) return Results.Unauthorized();
            return await ReintentoPostgreSql.EjecutarAsync<IResult>(async () =>
            {
                var usuario = await usuarios.FindByIdAsync(id);
                if (usuario is null) return Results.Unauthorized();
                var roles = await usuarios.GetRolesAsync(usuario);
                return Results.Ok(new UsuarioRespuesta(usuario.Id, usuario.Nombre, usuario.Email!, roles.ToArray(), await sesiones.ObtenerPermisosAsync(roles), usuario.RequiereCambioClave, usuario.LockoutEnd is null));
            });
        }).RequireAuthorization().WithName("ObtenerUsuarioActual").Produces<UsuarioRespuesta>().Produces(StatusCodes.Status401Unauthorized);
        auth.MapPost("/cambiar-clave", async (CambioClave entrada, ClaimsPrincipal principal, UserManager<UsuarioAssayLab> usuarios, ServicioSesion sesiones, IAuditoria auditoria, AssayLabDbContext db, HttpResponse respuesta, CancellationToken ct) =>
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(ct);
            var id = principal.FindFirstValue("sub") ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
            var usuario = Guid.TryParse(id, out var cuentaId) ? await sesiones.BloquearUsuarioAsync(cuentaId, ct) : null;
            if (usuario is null)
            {
                auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", id ?? "desconocido", "CAMBIO_CLAVE", "RECHAZADO", DespuesJson: "{\"motivo\":\"usuario_no_encontrado\"}"));
                await db.SaveChangesAsync(ct);
                await transaccion.CommitAsync(ct);
                return Results.Unauthorized();
            }
            var resultado = await usuarios.ChangePasswordAsync(usuario, entrada.ClaveActual, entrada.NuevaClave);
            if (!resultado.Succeeded)
            {
                auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", usuario.Id.ToString(), "CAMBIO_CLAVE", "RECHAZADO", DespuesJson: JsonSerializer.Serialize(new { motivo = "clave_actual_o_nueva_no_valida" })));
                await db.SaveChangesAsync(ct);
                await transaccion.CommitAsync(ct);
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["clave"] = resultado.Errors.Select(x => x.Description).ToArray() });
            }
            usuario.RequiereCambioClave = false; await usuarios.UpdateAsync(usuario);
            await sesiones.InvalidarCredencialesAsync(usuario, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", usuario.Id.ToString(), "CAMBIO_CLAVE", "OK"));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            respuesta.Cookies.Delete("assaylab_refresh", new CookieOptions { Path = "/api/v1/auth" });
            return Results.NoContent();
        }).RequireAuthorization().WithName("CambiarClave").Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status401Unauthorized);
        auth.MapPost("/recuperar", async (RecuperarClave entrada, ServicioRecuperacionClave recuperacion, CancellationToken ct) =>
        {
            await recuperacion.SolicitarAsync(entrada.Email, ct);
            return Results.Accepted(value: new RecuperacionAceptada("Si la cuenta existe, se enviaron las instrucciones."));
        }).AllowAnonymous().WithName("SolicitarRecuperacionClave")
            .Produces<RecuperacionAceptada>(StatusCodes.Status202Accepted);
        auth.MapPost("/restablecer", async (RestablecerClave entrada, ServicioRecuperacionClave recuperacion, CancellationToken ct) =>
            await recuperacion.RestablecerAsync(entrada.Token, entrada.NuevaClave, ct)
                ? Results.NoContent()
                : Results.ValidationProblem(new Dictionary<string, string[]> { ["token"] = ["El token no es válido, expiró o ya fue utilizado."] })).AllowAnonymous()
            .WithName("RestablecerClave").Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        var gestion = app.MapGroup("/api/v1/usuarios").WithTags("Usuarios").RequireAuthorization(Permisos.AccederUsuarios);
        EndpointsRoles.MapearGestionRoles(gestion);
        gestion.MapGet("/", async (UserManager<UsuarioAssayLab> usuarios, ServicioSesion sesiones) =>
        {
            var lista = usuarios.Users.OrderBy(x => x.Email).ToArray();
            var resultado = new List<UsuarioRespuesta>();
            foreach (var usuario in lista) { var roles = await usuarios.GetRolesAsync(usuario); resultado.Add(new(usuario.Id, usuario.Nombre, usuario.Email!, roles.ToArray(), await sesiones.ObtenerPermisosAsync(roles), usuario.RequiereCambioClave, usuario.LockoutEnd is null)); }
            return Results.Ok(resultado);
        }).Produces<IReadOnlyCollection<UsuarioRespuesta>>(StatusCodes.Status200OK);
        gestion.MapGet("/pagina", ListarPaginaUsuarios).WithName("ListarPaginaUsuarios");
        gestion.MapPost("/", async (CrearUsuario entrada, UserManager<UsuarioAssayLab> usuarios, ServicioRecuperacionClave recuperacion,
            IAuditoria auditoria, AssayLabDbContext db, HttpContext contexto, IAuthorizationService autorizacion, CancellationToken ct) =>
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(ct);
            if (!await RolesValidos(entrada.Roles, db, ct)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["roles"] = ["Se debe indicar al menos un rol válido."] });
            if (!await PuedeAdministrarRoles(entrada.Roles, contexto, autorizacion, db, ct)) return Results.Forbid();
            var usuario = new UsuarioAssayLab { Id = Guid.CreateVersion7(), Nombre = entrada.Nombre.Trim(), Email = entrada.Email.Trim(), UserName = entrada.Email.Trim(), EmailConfirmed = true, RequiereCambioClave = true, LockoutEnabled = true };
            var resultado = await usuarios.CreateAsync(usuario, entrada.ClaveInicial);
            if (!resultado.Succeeded)
            {
                auditoria.Registrar(new EventoAuditoriaNegocio("Usuario", usuario.Id.ToString(), "USUARIO_CREADO", "RECHAZADO", DespuesJson: "{\"motivo\":\"validacion_identity\"}"));
                await db.SaveChangesAsync(ct); await transaccion.CommitAsync(ct);
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["usuario"] = resultado.Errors.Select(x => x.Description).ToArray() });
            }
            var asignacion = await usuarios.AddToRolesAsync(usuario, entrada.Roles.Distinct());
            if (!asignacion.Succeeded) return Results.ValidationProblem(new Dictionary<string, string[]> { ["roles"] = asignacion.Errors.Select(x => x.Description).ToArray() });
            auditoria.Registrar(new EventoAuditoriaNegocio("Usuario", usuario.Id.ToString(), "USUARIO_CREADO", "OK", DespuesJson: JsonSerializer.Serialize(new { usuario.Nombre, roles = entrada.Roles })));
            await db.SaveChangesAsync(ct); await transaccion.CommitAsync(ct);
            await recuperacion.SolicitarConfiguracionUsuarioAsync(usuario.Email!, ct);
            return Results.Created($"/api/v1/usuarios/{usuario.Id}", new UsuarioCreadoRespuesta(usuario.Id));
        }).Produces<UsuarioCreadoRespuesta>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);
        gestion.MapPut("/{id:guid}", async (Guid id, EditarUsuario entrada, UserManager<UsuarioAssayLab> usuarios, ServicioSesion sesiones,
            IAuditoria auditoria, AssayLabDbContext db, HttpContext contexto, IAuthorizationService autorizacion, ServicioPerfil perfiles, CancellationToken ct) =>
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(ct);
            try
            {
                var usuario = await sesiones.BloquearUsuarioAsync(id, ct); if (usuario is null) return Results.NotFound();
                if (!await RolesValidos(entrada.Roles, db, ct)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["roles"] = ["Se debe indicar al menos un rol válido."] });
                var actuales = await usuarios.GetRolesAsync(usuario);
                if (!await PuedeAdministrarRoles(actuales.Concat(entrada.Roles), contexto, autorizacion, db, ct)) return Results.Forbid();
                var antes = JsonSerializer.Serialize(new { nombre = usuario.Nombre, activo = usuario.LockoutEnd is null, roles = actuales });
                await perfiles.ActualizarAsync(usuario, entrada.Nombre, entrada.Email ?? usuario.Email!, null, false, ct);
                usuario.LockoutEnd = entrada.Activo ? null : DateTimeOffset.MaxValue;
                var actualizado = await usuarios.UpdateAsync(usuario);
                if (!actualizado.Succeeded) return Results.ValidationProblem(new Dictionary<string, string[]> { ["usuario"] = actualizado.Errors.Select(x => x.Description).ToArray() });
                var retirados = await usuarios.RemoveFromRolesAsync(usuario, actuales);
                if (!retirados.Succeeded) return Results.ValidationProblem(new Dictionary<string, string[]> { ["roles"] = retirados.Errors.Select(x => x.Description).ToArray() });
                var agregados = await usuarios.AddToRolesAsync(usuario, entrada.Roles.Distinct());
                if (!agregados.Succeeded) return Results.ValidationProblem(new Dictionary<string, string[]> { ["roles"] = agregados.Errors.Select(x => x.Description).ToArray() });
                await sesiones.RevocarUsuarioAsync(usuario.Id, ct);
                auditoria.Registrar(new EventoAuditoriaNegocio("Usuario", usuario.Id.ToString(), "USUARIO_ACTUALIZADO", "OK",
                    antes, JsonSerializer.Serialize(new { nombre = usuario.Nombre, activo = entrada.Activo, roles = entrada.Roles })));
                await db.SaveChangesAsync(ct); await transaccion.CommitAsync(ct); return Results.NoContent();
            }
            catch (PerfilInvalidoException ex) { return EndpointsPerfil.Error(ex); }
            catch (DbUpdateException ex) when (EndpointsPerfil.EsDuplicado(ex))
            { return Results.Conflict(new { title = "Ese correo ya está registrado. No se modificó la cuenta." }); }
        }).Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status404NotFound);
        gestion.MapPost("/{id:guid}/deshabilitar", async (Guid id, UserManager<UsuarioAssayLab> usuarios, ServicioSesion sesiones,
            IAuditoria auditoria, AssayLabDbContext db, HttpContext contexto, IAuthorizationService autorizacion, CancellationToken ct) =>
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(ct);
            var usuario = await usuarios.FindByIdAsync(id.ToString()); if (usuario is null) return Results.NotFound();
            var actuales = await usuarios.GetRolesAsync(usuario);
            if (!await PuedeAdministrarRoles(actuales, contexto, autorizacion, db, ct)) return Results.Forbid();
            var antes = JsonSerializer.Serialize(new { nombre = usuario.Nombre, activo = usuario.LockoutEnd is null, roles = actuales });
            usuario.LockoutEnd = DateTimeOffset.MaxValue; await usuarios.UpdateAsync(usuario); await sesiones.RevocarUsuarioAsync(usuario.Id, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio("Usuario", usuario.Id.ToString(), "USUARIO_DESHABILITADO", "OK",
                antes, JsonSerializer.Serialize(new { nombre = usuario.Nombre, activo = false, roles = actuales })));
            await db.SaveChangesAsync(ct); await transaccion.CommitAsync(ct); return Results.NoContent();
        }).Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
        gestion.MapDelete("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal principal,
            UserManager<UsuarioAssayLab> usuarios,
            ServicioSesion sesiones,
            IAuditoria auditoria,
            AssayLabDbContext db,
            HttpContext contexto,
            IAuthorizationService autorizacion,
            CancellationToken ct) =>
        {
            var actorTexto = principal.FindFirstValue("sub") ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(actorTexto, out var actorId)) return Results.Unauthorized();
            if (actorId == id)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "No puedes eliminar tu propia cuenta.",
                    detail: "Inicia sesión con otro administrador para realizar esta operación.");
            }

            var usuario = await usuarios.FindByIdAsync(id.ToString());
            if (usuario is null) return Results.NotFound();
            var roles = await usuarios.GetRolesAsync(usuario);
            if (!await PuedeAdministrarRoles(roles, contexto, autorizacion, db, ct)) return Results.Forbid();
            if (roles.Contains("ADMIN", StringComparer.Ordinal))
            {
                var administradores = await usuarios.GetUsersInRoleAsync("ADMIN");
                if (administradores.Count <= 1)
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        title: "No se puede eliminar el último administrador.",
                        detail: "Asigna primero el rol ADMIN a otra cuenta.");
                }
            }

            await using var transaccion = await db.Database.BeginTransactionAsync(ct);
            try
            {
                await sesiones.RevocarUsuarioAsync(usuario.Id, ct);
                auditoria.Registrar(new EventoAuditoriaNegocio(
                    "Usuario",
                    usuario.Id.ToString(),
                    "USUARIO_ELIMINADO",
                    "OK",
                    AntesJson: JsonSerializer.Serialize(new
                    {
                        activo = usuario.LockoutEnd is null,
                        roles,
                    })));
                await db.SaveChangesAsync(ct);

                var resultado = await usuarios.DeleteAsync(usuario);
                if (!resultado.Succeeded)
                {
                    await transaccion.RollbackAsync(ct);
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["usuario"] = resultado.Errors.Select(error => error.Description).ToArray(),
                    });
                }

                await transaccion.CommitAsync(ct);
                return Results.NoContent();
            }
            catch (DbUpdateException)
            {
                await transaccion.RollbackAsync(ct);
                return Results.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "El usuario tiene historial relacionado.",
                    detail: "La cuenta no puede borrarse físicamente porque participa en registros del laboratorio. Utiliza Eliminar acceso para conservar el historial.");
            }
        }).Produces(StatusCodes.Status204NoContent)
            .RequireAuthorization(Permisos.GestionarUsuarios)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<bool> PuedeAdministrarRoles(IEnumerable<string> roles, HttpContext contexto,
        IAuthorizationService autorizacion, AssayLabDbContext db, CancellationToken ct)
    {
        var asignados = roles.ToArray();
        if ((await autorizacion.AuthorizeAsync(contexto.User, contexto, Permisos.GestionarUsuarios)).Succeeded)
        {
            var textoId = contexto.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? contexto.User.FindFirstValue("sub");
            if (!Guid.TryParse(textoId, out var id)) return false;
            var propios = await PermisosRoles.DelUsuarioAsync(db, id, ct);
            var delegados = await PermisosRoles.ObtenerAsync(db, asignados, ct);
            return delegados.All(propios.Contains);
        }
        return asignados.Length > 0 && asignados.All(rol => rol is "CLIENTE" or "ANALISTA")
            && (await autorizacion.AuthorizeAsync(contexto.User, contexto, Permisos.GestionarUsuariosOperativos)).Succeeded;
    }

    private static async Task<bool> RolesValidos(IReadOnlyCollection<string>? roles, AssayLabDbContext db, CancellationToken ct)
    {
        if (roles is not { Count: > 0 } || roles.Count > 50 || roles.Any(string.IsNullOrWhiteSpace)) return false;
        var distintos = roles.Distinct(StringComparer.Ordinal).ToArray();
        var existentes = await db.Roles.AsNoTracking().Where(x => x.Name != null && distintos.Contains(x.Name))
            .Select(x => x.Name!).ToArrayAsync(ct);
        return distintos.All(x => existentes.Contains(x, StringComparer.Ordinal));
    }

    private static async Task<IResult> ListarPaginaUsuarios(int pagina, string? filtro, string? rol,
        AssayLabDbContext db, ServicioSesion sesiones, CancellationToken ct)
    {
        if (pagina is < 1 or > 1_000_000) return Results.BadRequest();
        var roles = from usuarioRol in db.UserRoles
                    join identidadRol in db.Roles on usuarioRol.RoleId equals identidadRol.Id
                    select new { usuarioRol.UserId, identidadRol.Name };
        var consulta = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filtro))
        {
            var patron = $"%{filtro.Trim()}%";
            consulta = consulta.Where(x => EF.Functions.ILike(x.Nombre, patron) ||
                (x.Email != null && EF.Functions.ILike(x.Email, patron)));
        }
        if (!string.IsNullOrWhiteSpace(rol))
            consulta = consulta.Where(x => roles.Any(r => r.UserId == x.Id && r.Name == rol));

        var total = await consulta.CountAsync(ct);
        var visibles = await consulta.OrderBy(x => x.Email).ThenBy(x => x.Id)
            .Skip((pagina - 1) * 20).Take(20)
            .Select(x => new { x.Id, x.Nombre, x.Email, x.RequiereCambioClave, x.LockoutEnd })
            .ToListAsync(ct);
        var ids = visibles.Select(x => x.Id).ToArray();
        var rolesPagina = (await roles.Where(x => ids.Contains(x.UserId) && x.Name != null).ToListAsync(ct))
            .ToLookup(x => x.UserId, x => x.Name!);
        var items = new List<UsuarioRespuesta>(visibles.Count);
        foreach (var usuario in visibles)
        {
            var asignados = rolesPagina[usuario.Id].Order().ToArray();
            items.Add(new UsuarioRespuesta(usuario.Id, usuario.Nombre, usuario.Email!, asignados,
                await sesiones.ObtenerPermisosAsync(asignados), usuario.RequiereCambioClave, usuario.LockoutEnd is null));
        }
        return Results.Ok(new { items, total, pagina });
    }
}
