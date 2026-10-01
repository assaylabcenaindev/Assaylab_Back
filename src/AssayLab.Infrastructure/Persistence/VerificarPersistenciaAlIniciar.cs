using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AssayLab.Infrastructure.Persistence;

public sealed class VerificarPersistenciaAlIniciar(IServiceScopeFactory scopes, IHostEnvironment entorno) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (entorno.IsDevelopment() || entorno.IsEnvironment("Testing"))
        {
            return;
        }

        using var scope = scopes.CreateScope();
        if (!await scope.ServiceProvider.GetRequiredService<EstadoPersistencia>().EstaListaAsync(cancellationToken))
        {
            throw new InvalidOperationException(
                "Persistencia no disponible o migraciones pendientes. Aplique las migraciones antes de iniciar la API.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
