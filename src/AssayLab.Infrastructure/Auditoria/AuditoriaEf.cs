using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Persistence;

namespace AssayLab.Infrastructure.Auditoria;

/// <summary>Implementación EF que agrega eventos al mismo contexto y transacción del caso de uso.</summary>
public sealed class AuditoriaEf(
    AssayLabDbContext contexto,
    IContextoAuditoria contextoActual,
    TimeProvider reloj) : IAuditoria
{
    private static readonly string[] CamposSensiblesExcluidos =
    [
        "contrasena", "password", "token", "secret", "apikey", "clave", "firma",
    ];

    public void Registrar(EventoAuditoriaNegocio evento)
    {
        ArgumentNullException.ThrowIfNull(evento);
        ValidarJsonSeguro(evento.AntesJson, nameof(evento.AntesJson));
        ValidarJsonSeguro(evento.DespuesJson, nameof(evento.DespuesJson));
        contexto.AuditoriaEventos.Add(AuditoriaEvento.Crear(
            evento.TipoEntidad,
            evento.EntidadId,
            evento.Accion,
            evento.Resultado,
            evento.AntesJson,
            evento.DespuesJson,
            contextoActual.UsuarioId,
            contextoActual.Rol,
            contextoActual.DireccionIp,
            contextoActual.IdCorrelacion,
            reloj.GetUtcNow().UtcDateTime));
    }

    private static void ValidarJsonSeguro(string? json, string nombreParametro)
    {
        if (json is null)
        {
            return;
        }

        using var documento = JsonDocument.Parse(json);
        ValidarElemento(documento.RootElement, nombreParametro);
    }

    private static void ValidarElemento(JsonElement elemento, string nombreParametro)
    {
        if (elemento.ValueKind == JsonValueKind.Object)
        {
            foreach (var propiedad in elemento.EnumerateObject())
            {
                var nombre = new string(propiedad.Name.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
                if (CamposSensiblesExcluidos.Any(campo => nombre.Contains(campo, StringComparison.Ordinal)))
                {
                    throw new ArgumentException(
                        "Los eventos de auditoría no pueden contener campos sensibles.",
                        nombreParametro);
                }

                ValidarElemento(propiedad.Value, nombreParametro);
            }
        }
        else if (elemento.ValueKind == JsonValueKind.Array)
        {
            foreach (var elementoHijo in elemento.EnumerateArray())
            {
                ValidarElemento(elementoHijo, nombreParametro);
            }
        }
    }
}
