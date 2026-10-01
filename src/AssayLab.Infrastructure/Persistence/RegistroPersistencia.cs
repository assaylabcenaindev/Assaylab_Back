using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AssayLab.Infrastructure.Persistence;

public static class RegistroPersistencia
{
    public static IServiceCollection AgregarPersistencia(this IServiceCollection servicios)
    {
        servicios.TryAddSingleton(TimeProvider.System);
        servicios.AddSingleton<FechasUtcInterceptor>();
        servicios.AddDbContext<AssayLabDbContext>((proveedor, opciones) =>
            opciones.UseNpgsql(proveedor.GetRequiredService<IConfiguration>().GetConnectionString("AssayLab"),
                    postgres => postgres.SetPostgresVersion(17, 0).CommandTimeout(5))
                .AddInterceptors(proveedor.GetRequiredService<FechasUtcInterceptor>()));
        servicios.AddScoped<EstadoPersistencia>();
        servicios.AddHostedService<VerificarPersistenciaAlIniciar>();
        return servicios;
    }
}
