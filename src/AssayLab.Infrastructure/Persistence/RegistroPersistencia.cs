using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Auditoria;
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
        servicios.TryAddScoped<IContextoAuditoria, ContextoAuditoriaVacio>();
        servicios.AddSingleton<FechasUtcInterceptor>();
        servicios.AddScoped<AuditoriaInterceptor>();
        servicios.AddDbContext<AssayLabDbContext>((proveedor, opciones) =>
            opciones.UsarPostgreSqlAssayLab(
                    proveedor.GetRequiredService<IConfiguration>().GetConnectionString("AssayLab"))
                .AddInterceptors(
                    proveedor.GetRequiredService<FechasUtcInterceptor>(),
                    proveedor.GetRequiredService<AuditoriaInterceptor>()));
        servicios.AddScoped<IAuditoria, AuditoriaEf>();
        servicios.AddScoped<EstadoPersistencia>();
        servicios.AddHostedService<VerificarPersistenciaAlIniciar>();
        return servicios;
    }
}
