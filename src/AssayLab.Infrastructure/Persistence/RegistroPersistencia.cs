using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Auditoria;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace AssayLab.Infrastructure.Persistence;

public static class RegistroPersistencia
{
    public static IServiceCollection AgregarPersistencia(this IServiceCollection servicios)
    {
        servicios.TryAddSingleton(TimeProvider.System);
        servicios.TryAddScoped<IContextoAuditoria, ContextoAuditoriaVacio>();
        servicios.AddSingleton<FechasUtcInterceptor>();
        servicios.AddScoped<AuditoriaInterceptor>();
        servicios.AddDbContext<AssayLabDbContext>((proveedor, opciones) =>
        {
            var configuracion = proveedor.GetRequiredService<IConfiguration>();
            var conexion = configuracion.GetConnectionString("AssayLab");
            var maximo = configuracion.GetValue<int?>("Persistencia:MaxPoolSize");
            if (!string.IsNullOrWhiteSpace(conexion) && maximo is > 0)
            {
                var ajustes = new NpgsqlConnectionStringBuilder(conexion);
                ajustes.MaxPoolSize = maximo.Value;
                ajustes.ConnectionIdleLifetime = 30;
                ajustes.ConnectionPruningInterval = 10;
                conexion = ajustes.ConnectionString;
            }

            opciones.UsarPostgreSqlAssayLab(conexion)
                .AddInterceptors(
                    proveedor.GetRequiredService<FechasUtcInterceptor>(),
                    proveedor.GetRequiredService<AuditoriaInterceptor>())
                .AddInterceptors(proveedor.GetServices<IInterceptor>());
        });
        servicios.AddScoped<IAuditoria, AuditoriaEf>();
        servicios.AddScoped<EstadoPersistencia>();
        servicios.AddHostedService<VerificarPersistenciaAlIniciar>();
        return servicios;
    }
}
