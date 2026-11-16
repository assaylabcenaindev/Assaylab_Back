using System.Globalization;
using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Common;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AssayLab.Infrastructure.Auditoria;

/// <summary>Captura cambios de entidades marcadas y los inserta en la misma operación de EF.</summary>
public sealed class AuditoriaInterceptor(
    IContextoAuditoria contextoActual,
    TimeProvider reloj) : SaveChangesInterceptor
{
    private static readonly string[] CamposSensiblesExcluidos =
    [
        "contrasena", "password", "token", "secret", "apikey", "clave", "firma", "securitystamp", "concurrencystamp",
        "pdforiginal", "valoresjson", "datostranscritosjson", "datosantesjson", "datosdespuesjson",
    ];

    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web)
    {
        DictionaryKeyPolicy = JsonNamingPolicy.CamelCase,
    };

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        RegistrarEventos(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        RegistrarEventos(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void RegistrarEventos(DbContext? contexto)
    {
        if (contexto is not AssayLabDbContext assayLab)
        {
            return;
        }

        var entradas = contexto.ChangeTracker.Entries()
            .Where(EsEntradaAuditable)
            .ToArray();
        foreach (var entrada in entradas)
        {
            var (antesJson, despuesJson) = ConstruirInstantaneas(entrada);
            assayLab.AuditoriaEventos.Add(AuditoriaEvento.Crear(
                entrada.Metadata.ClrType.Name,
                ObtenerIdentificador(entrada),
                ObtenerAccion(entrada.State),
                "OK",
                antesJson,
                despuesJson,
                contextoActual.UsuarioId,
                contextoActual.Rol,
                contextoActual.DireccionIp,
                contextoActual.IdCorrelacion,
                reloj.GetUtcNow().UtcDateTime));
        }
    }

    private static bool EsEntradaAuditable(EntityEntry entrada) =>
        entrada.Entity is not AuditoriaEvento
        && entrada.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
        && Attribute.IsDefined(entrada.Metadata.ClrType, typeof(AuditableAttribute), inherit: true);

    private static (string? AntesJson, string? DespuesJson) ConstruirInstantaneas(EntityEntry entrada) => entrada.State switch
    {
        EntityState.Added => (null, Serializar(entrada, usarValoresOriginales: false, soloModificadas: false)),
        EntityState.Deleted => (Serializar(entrada, usarValoresOriginales: true, soloModificadas: false), null),
        EntityState.Modified =>
        (
            Serializar(entrada, usarValoresOriginales: true, soloModificadas: true),
            Serializar(entrada, usarValoresOriginales: false, soloModificadas: true)
        ),
        _ => throw new InvalidOperationException("Estado de auditoría no compatible."),
    };

    private static string Serializar(EntityEntry entrada, bool usarValoresOriginales, bool soloModificadas)
    {
        var valores = new Dictionary<string, object?>();
        foreach (var propiedad in entrada.Properties)
        {
            if ((soloModificadas && !propiedad.IsModified) || EsCampoSensible(propiedad.Metadata.Name))
            {
                continue;
            }

            valores[propiedad.Metadata.Name] = usarValoresOriginales
                ? propiedad.OriginalValue
                : propiedad.CurrentValue;
        }

        return JsonSerializer.Serialize(valores, OpcionesJson);
    }

    private static bool EsCampoSensible(string nombrePropiedad)
    {
        var normalizado = new string(nombrePropiedad.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
        return CamposSensiblesExcluidos.Any(campo => normalizado.Contains(campo, StringComparison.Ordinal));
    }

    private static string ObtenerIdentificador(EntityEntry entrada)
    {
        var valores = entrada.Properties
            .Where(propiedad => propiedad.Metadata.IsPrimaryKey())
            .Select(propiedad => Convert.ToString(
                propiedad.CurrentValue ?? propiedad.OriginalValue,
                CultureInfo.InvariantCulture))
            .ToArray();
        return string.Join("|", valores);
    }

    private static string ObtenerAccion(EntityState estado) => estado switch
    {
        EntityState.Added => "CREACION",
        EntityState.Modified => "MODIFICACION",
        EntityState.Deleted => "ELIMINACION",
        _ => throw new ArgumentOutOfRangeException(nameof(estado), estado, "Estado no auditable."),
    };
}
