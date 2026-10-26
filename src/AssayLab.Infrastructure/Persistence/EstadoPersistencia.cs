using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AssayLab.Infrastructure.Persistence;

public sealed class EstadoPersistencia(AssayLabDbContext contexto, ILogger<EstadoPersistencia>? logger = null)
{
    public async Task<bool> EstaListaAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (!await contexto.Database.CanConnectAsync(cancellationToken))
            {
                logger?.LogWarning("PostgreSQL no está disponible para la conexión de la aplicación.");
                return false;
            }
            var pendientes = await contexto.Database.GetPendingMigrationsAsync(cancellationToken);
            if (pendientes.Any())
            {
                logger?.LogWarning("La base de datos aún tiene migraciones pendientes: {Migraciones}.",
                    string.Join(",", pendientes));
                return false;
            }
            return true;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger?.LogWarning("La comprobación de PostgreSQL falló ({Tipo}).",
                ex.GetType().Name);
            return false;
        }
    }
}
