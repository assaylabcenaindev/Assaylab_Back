using System.Security.Claims;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AssayLab.Api.Identidad;

public static class EndpointsPerfil
{
    public static void MapearPerfil(RouteGroupBuilder auth)
    {
        auth.MapPut("/perfil", Actualizar).RequireAuthorization().WithName("ActualizarPerfilPropio")
            .WithSummary("Actualiza la misma cuenta sin alterar el historial; correo o contraseña requieren reingreso.")
            .Produces<PerfilActualizadoRespuesta>().ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> Actualizar(ActualizarPerfilEntrada entrada, ClaimsPrincipal principal,
        UserManager<UsuarioAssayLab> usuarios, ServicioPerfil perfiles, ServicioSesion sesiones,
        AssayLabDbContext db, IAuditoria auditoria, HttpResponse respuesta, CancellationToken ct)
    {
        var id = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
        if (!Guid.TryParse(id, out var usuarioId)) return Results.Unauthorized();
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var usuario = await sesiones.BloquearUsuarioAsync(usuarioId, ct);
            if (usuario is null) return Results.Unauthorized();
            if (!ServicioSesion.HuellaVigente(principal.FindFirstValue("sv"), usuario.SecurityStamp))
                return Results.Unauthorized();
            if (string.IsNullOrEmpty(entrada.ClaveActual) || !await usuarios.CheckPasswordAsync(usuario, entrada.ClaveActual))
            {
                await usuarios.AccessFailedAsync(usuario);
                auditoria.Registrar(new EventoAuditoriaNegocio("Usuario", usuario.Id.ToString(), "PERFIL_ACTUALIZADO", "RECHAZADO",
                    DespuesJson: "{\"motivo\":\"reautenticacion_no_valida\"}"));
                await db.SaveChangesAsync(ct);
                await transaccion.CommitAsync(ct);
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["claveActual"] = ["La contraseña actual no es correcta."] });
            }
            await usuarios.ResetAccessFailedCountAsync(usuario);
            var reingreso = await perfiles.ActualizarAsync(usuario, entrada.Nombre, entrada.Email, entrada.NuevaClave, true, ct);
            var roles = await usuarios.GetRolesAsync(usuario);
            var resultado = new UsuarioRespuesta(usuario.Id, usuario.Nombre, usuario.Email!, roles.ToArray(),
                await sesiones.ObtenerPermisosAsync(roles), usuario.RequiereCambioClave, usuario.LockoutEnd is null);
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            if (reingreso) respuesta.Cookies.Delete("assaylab_refresh", new CookieOptions { Path = "/api/v1/auth" });
            return Results.Ok(new PerfilActualizadoRespuesta(resultado, reingreso));
        }
        catch (PerfilInvalidoException ex) { return Error(ex); }
        catch (DbUpdateException ex) when (EsDuplicado(ex))
        { return Results.Conflict(new { title = "Ese correo ya está registrado. No se cambió tu cuenta." }); }
    }

    internal static IResult Error(PerfilInvalidoException ex) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [ex.Campo] = ex.Errores });
    internal static bool EsDuplicado(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
