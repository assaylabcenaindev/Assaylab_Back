using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Infrastructure.Identidad;

/// <summary>Los perfiles institucionales conservan su matriz; los personalizados usan claims persistidos y conocidos.</summary>
public static class PermisosRoles
{
    public static async Task<string[]> ObtenerAsync(
        AssayLabDbContext db, IEnumerable<string> roles, CancellationToken ct = default)
    {
        var nombres = roles.Distinct(StringComparer.Ordinal).ToArray();
        var propios = nombres.Where(x => !Permisos.Roles.ContainsKey(x)).ToArray();
        var adicionales = propios.Length == 0 ? [] : await (
            from rol in db.Roles.AsNoTracking()
            join claim in db.RoleClaims.AsNoTracking() on rol.Id equals claim.RoleId
            where rol.Name != null && propios.Contains(rol.Name) && claim.ClaimType == "permiso"
                && claim.ClaimValue != null && Permisos.Todos.Contains(claim.ClaimValue)
            select claim.ClaimValue).ToArrayAsync(ct);
        return Combinar(nombres, adicionales);
    }

    public static string[] Combinar(IEnumerable<string> roles, IEnumerable<string> adicionales) =>
        roles.SelectMany(rol => Permisos.Roles.TryGetValue(rol, out var permisos) ? permisos : [])
            .Concat(adicionales.Where(x => Permisos.Todos.Contains(x, StringComparer.Ordinal)))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

    public static async Task<string[]> DelUsuarioAsync(AssayLabDbContext db, Guid usuarioId, CancellationToken ct = default)
    {
        var nombres = await (from asignacion in db.UserRoles.AsNoTracking()
                             join rol in db.Roles.AsNoTracking() on asignacion.RoleId equals rol.Id
                             where asignacion.UserId == usuarioId && rol.Name != null
                             select rol.Name).ToArrayAsync(ct);
        return await ObtenerAsync(db, nombres, ct);
    }
}
