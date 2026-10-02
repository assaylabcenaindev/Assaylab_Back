using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.Infrastructure.Identidad;

public static class RegistroIdentidad
{
    public static IServiceCollection AgregarIdentidad(this IServiceCollection servicios)
    {
        servicios.AddDataProtection();
        servicios.AddIdentityCore<UsuarioAssayLab>(opciones =>
        {
            opciones.User.RequireUniqueEmail = true;
            opciones.Lockout.AllowedForNewUsers = true;
            opciones.Lockout.MaxFailedAccessAttempts = 5;
            opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            opciones.Password.RequiredLength = 12;
            opciones.Password.RequireDigit = true;
            opciones.Password.RequireLowercase = true;
            opciones.Password.RequireUppercase = true;
            opciones.Password.RequireNonAlphanumeric = true;
        })
        .AddRoles<RolAssayLab>()
        .AddTokenProvider<DataProtectorTokenProvider<UsuarioAssayLab>>(TokenOptions.DefaultProvider)
        .AddEntityFrameworkStores<Persistence.AssayLabDbContext>();
        return servicios;
    }
}
