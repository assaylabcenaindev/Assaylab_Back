using AssayLab.Api.Persistencia;

namespace AssayLab.Api.Correo;

public sealed class WorkerCorreo(
    IServiceScopeFactory alcances,
    IConfiguration configuracion,
    ILogger<WorkerCorreo> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalo = TimeSpan.FromSeconds(Math.Clamp(configuracion.GetValue("Correo:Worker:SegundosIntervalo", 5), 1, 300));
        using var temporizador = new PeriodicTimer(intervalo);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ReintentoPostgreSql.EjecutarAsync(async () =>
                {
                    using var alcance = alcances.CreateScope();
                    await alcance.ServiceProvider.GetRequiredService<ProcesadorCorreo>().ProcesarLoteAsync(stoppingToken);
                });
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "El worker de correo no pudo procesar el lote.");
            }
            if (!await temporizador.WaitForNextTickAsync(stoppingToken)) break;
        }
    }
}
