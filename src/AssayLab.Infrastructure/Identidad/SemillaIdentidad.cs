using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.Infrastructure.Identidad;

public static class SemillaIdentidad
{
    public static async Task AplicarRolesAsync(IServiceProvider servicios, CancellationToken cancellationToken = default)
    {
        using var alcance = servicios.CreateScope();
        var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        if ((await db.Database.GetPendingMigrationsAsync(cancellationToken)).Any())
            throw new InvalidOperationException("No se pueden inicializar roles mientras existan migraciones pendientes.");

        var roles = alcance.ServiceProvider.GetRequiredService<RoleManager<RolAssayLab>>();
        foreach (var par in Permisos.Roles)
        {
            if (!await roles.RoleExistsAsync(par.Key))
            {
                var resultado = await roles.CreateAsync(new RolAssayLab(par.Key));
                if (!resultado.Succeeded) throw new InvalidOperationException("No fue posible crear los roles iniciales.");
            }
            var rol = await roles.FindByNameAsync(par.Key) ?? throw new InvalidOperationException("Rol no disponible.");
            var existentes = await roles.GetClaimsAsync(rol);
            foreach (var obsoleto in existentes.Where(x => x.Type == "permiso" && !par.Value.Contains(x.Value, StringComparer.Ordinal)))
                await roles.RemoveClaimAsync(rol, obsoleto);
            foreach (var permiso in par.Value)
                if (!existentes.Any(x => x.Type == "permiso" && x.Value == permiso))
                    await roles.AddClaimAsync(rol, new System.Security.Claims.Claim("permiso", permiso));
        }
    }
}
