using AssayLab.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AssayLab.Infrastructure.Persistence;

public sealed class FechasUtcInterceptor(TimeProvider reloj) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Preparar(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Preparar(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void Preparar(DbContext? contexto)
    {
        if (contexto is null)
        {
            return;
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        foreach (var entrada in contexto.ChangeTracker.Entries()
                     .Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            if (entrada.Entity is Entidad)
            {
                if (entrada.State == EntityState.Added)
                {
                    entrada.Property(nameof(Entidad.CreadoEn)).CurrentValue = ahora;
                }
                else
                {
                    entrada.Property(nameof(Entidad.CreadoEn)).IsModified = false;
                }

                entrada.Property(nameof(Entidad.ActualizadoEn)).CurrentValue = ahora;
            }

            foreach (var propiedad in entrada.Properties)
            {
                if (propiedad.CurrentValue is DateTime fecha && fecha.Kind != DateTimeKind.Utc)
                {
                    throw new InvalidOperationException($"La propiedad {propiedad.Metadata.Name} debe usar UTC.");
                }
            }
        }
    }
}
