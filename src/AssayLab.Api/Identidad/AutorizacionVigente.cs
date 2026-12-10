using System.Diagnostics;
using System.Security.Claims;
using AssayLab.Api.Persistencia;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AssayLab.Api.Identidad;

public sealed class UsuarioVigenteRequirement(string? permiso = null, IReadOnlyCollection<string>? permisosAlternativos = null) : IAuthorizationRequirement
{
    public string? Permiso { get; } = permiso;
    public IReadOnlyCollection<string> PermisosAlternativos { get; } = permisosAlternativos ?? [];
}

public sealed class UsuarioVigenteHandler(IServiceScopeFactory scopes, IHttpContextAccessor http, TimeProvider reloj) : AuthorizationHandler<UsuarioVigenteRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        UsuarioVigenteRequirement requirement)
    {
        var id = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.User.FindFirstValue("sub");
        if (!Guid.TryParse(id, out var usuarioId))
        {
            return;
        }

        var inicio = Stopwatch.GetTimestamp();
        var cancelacion = http.HttpContext?.RequestAborted ?? CancellationToken.None;
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancelacion);
        limite.CancelAfter(TimeSpan.FromSeconds(6));
        bool autorizado;
        try
        {
            autorizado = await ReintentoPostgreSql.EjecutarAsync(async () =>
            {
                // Cada intento usa contexto nuevo y todas las consultas reciben la cancelación.
                // Se conservan los roles actuales de la base; no se confía en permisos de un JWT antiguo.
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AssayLabDbContext>();
                var accesos = await (from usuario in db.Users.AsNoTracking()
                                     where usuario.Id == usuarioId
                                     join ur in db.UserRoles on usuario.Id equals ur.UserId into asignaciones
                                     from ur in asignaciones.DefaultIfEmpty()
                                     join rol in db.Roles on ur.RoleId equals rol.Id into roles
                                     from rol in roles.DefaultIfEmpty()
                                     select new { usuario.LockoutEnabled, usuario.LockoutEnd, Rol = rol.Name })
                    .ToArrayAsync(limite.Token);
                if (accesos.Length == 0 || accesos[0].LockoutEnabled && accesos[0].LockoutEnd > reloj.GetUtcNow())
                    return false;
                var rolesVigentes = accesos.Where(x => x.Rol != null).Select(x => x.Rol!).Distinct().ToArray();
                if (http.HttpContext is { } solicitud)
                    solicitud.Items["AuditoriaRolesVigentes"] = rolesVigentes;
                var permisos = await PermisosRoles.ObtenerAsync(db, rolesVigentes, limite.Token);
                return PermitePermisos(permisos, requirement);
            }, limite.Token);
        }
        catch (OperationCanceledException) when (!cancelacion.IsCancellationRequested && limite.IsCancellationRequested)
        {
            // El manejador HTTP clasifica este fallo como 503, nunca como cierre de sesión/401.
            throw new NpgsqlException("La validación de acceso agotó su tiempo de conexión.", new TimeoutException());
        }

        finally
        {
            http.HttpContext?.RequestServices?.GetService<MedicionLecturas>()?.RegistrarAutorizacion(Stopwatch.GetElapsedTime(inicio));
        }

        if (autorizado) context.Succeed(requirement);
    }

    internal static bool Permite(IEnumerable<string?> roles, UsuarioVigenteRequirement requirement)
    {
        var permisos = roles.SelectMany(rol => rol is not null && Permisos.Roles.TryGetValue(rol, out var asignados) ? asignados : [])
            .ToHashSet(StringComparer.Ordinal);
        return PermitePermisos(permisos, requirement);
    }

    internal static bool PermitePermisos(IEnumerable<string> asignados, UsuarioVigenteRequirement requirement)
    {
        var permisos = asignados.ToHashSet(StringComparer.Ordinal);
        return (requirement.Permiso is null || permisos.Contains(requirement.Permiso))
            && (requirement.PermisosAlternativos.Count == 0 || requirement.PermisosAlternativos.Any(permisos.Contains));
    }
}
