using System.Net.Sockets;
using Npgsql;

namespace AssayLab.Api.Persistencia;

internal static class ReintentoPostgreSql
{
    private const int MaximoIntentos = 3;

    public static async Task<T> EjecutarAsync<T>(Func<Task<T>> operacion, CancellationToken ct = default)
    {
        for (var intento = 1; ; intento++)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                return await operacion();
            }
            catch (Exception excepcion) when (intento < MaximoIntentos && EsTransitoria(excepcion))
            {
                ct.ThrowIfCancellationRequested();
                await Task.Delay(TimeSpan.FromMilliseconds(150 * intento), ct);
            }
        }
    }

    public static Task EjecutarAsync(Func<Task> operacion)
        => EjecutarAsync(async () =>
        {
            await operacion();
            return true;
        });

    internal static bool EsTransitoria(Exception excepcion)
    {
        for (Exception? actual = excepcion; actual is not null; actual = actual.InnerException)
        {
            if (actual is NpgsqlException { IsTransient: true }
                or IOException
                or SocketException
                or TimeoutException)
            {
                return true;
            }
        }

        return false;
    }
}
