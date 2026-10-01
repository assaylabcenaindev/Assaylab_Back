using Microsoft.EntityFrameworkCore;

namespace AssayLab.Infrastructure.Persistence;

public sealed class EstadoPersistencia(AssayLabDbContext contexto)
{
    public async Task<bool> EstaListaAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await contexto.Database.CanConnectAsync(cancellationToken)
                && !(await contexto.Database.GetPendingMigrationsAsync(cancellationToken)).Any();
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // La respuesta de salud no expone credenciales ni detalles del proveedor.
            return false;
        }
    }
}
