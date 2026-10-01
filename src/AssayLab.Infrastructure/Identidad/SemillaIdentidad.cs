using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using AssayLab.Infrastructure.Persistence;

namespace AssayLab.Infrastructure.Identidad;

public static class SemillaIdentidad
{
    public static async Task AplicarAsync(IServiceProvider servicios, IConfiguration configuracion)
    {
        using var alcance = servicios.CreateScope();
        var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        if ((await db.Database.GetPendingMigrationsAsync()).Any()) return;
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
            foreach (var permiso in par.Value)
                if (!existentes.Any(x => x.Type == "permiso" && x.Value == permiso))
                    await roles.AddClaimAsync(rol, new System.Security.Claims.Claim("permiso", permiso));
        }

        var email = configuracion["Identidad:AdminInicial:Email"];
        var clave = configuracion["Identidad:AdminInicial:Clave"];
        var nombre = configuracion["Identidad:AdminInicial:Nombre"] ?? "Administrador local";
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(clave)) return;

        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var usuario = await usuarios.FindByEmailAsync(email);
        if (usuario is null)
        {
            usuario = new UsuarioAssayLab { Id = Guid.CreateVersion7(), UserName = email, Email = email, EmailConfirmed = true, Nombre = nombre, LockoutEnabled = true };
            var resultado = await usuarios.CreateAsync(usuario, clave);
            if (!resultado.Succeeded) throw new InvalidOperationException("No fue posible crear el administrador inicial.");
        }
        if (!await usuarios.IsInRoleAsync(usuario, "ADMIN")) await usuarios.AddToRoleAsync(usuario, "ADMIN");
    }
}
