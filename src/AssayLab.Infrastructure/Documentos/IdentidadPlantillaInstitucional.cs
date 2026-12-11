using System.Text.Json;
using System.Text.Json.Nodes;
using AssayLab.Domain.Documentos;

namespace AssayLab.Infrastructure.Documentos;

/// <summary>Identidad fija para nuevas configuraciones; no reescribe versiones conservadas.</summary>
public static class IdentidadPlantillaInstitucional
{
    public static void ValidarReemplazoImagenes(TipoPlantillaDocumento tipo, string nueva, string? vigente)
    {
        if (vigente is null || tipo == TipoPlantillaDocumento.OrdenTrabajo) return;
        using var anterior = JsonDocument.Parse(vigente);
        using var destino = JsonDocument.Parse(nueva);
        string[] campos = tipo == TipoPlantillaDocumento.InformeResultados
            ? ["logoBase64"] : ["logoBase64", "firmaBase64", "selloBase64"];
        foreach (var campo in campos)
        {
            if (anterior.RootElement.TryGetProperty(campo, out var valor) && valor.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(valor.GetString())
                && (!destino.RootElement.TryGetProperty(campo, out var reemplazo) || reemplazo.ValueKind != JsonValueKind.String
                    || string.IsNullOrWhiteSpace(reemplazo.GetString())))
                throw new InvalidOperationException("El logo, la firma y el sello institucionales no se pueden quitar. Carga un reemplazo válido; se conserva la plantilla vigente.");
        }
    }

    public static (string Nombre, string ConfiguracionJson) Normalizar(
        TipoPlantillaDocumento tipo, string nombre, string configuracionJson)
    {
        var identidad = tipo switch
        {
            TipoPlantillaDocumento.Solicitud => ("Solicitud de análisis", "SOLICITUD"),
            TipoPlantillaDocumento.Cotizacion => ("Oferta de servicios", "OFERTA DE SERVICIOS"),
            TipoPlantillaDocumento.InformeResultados => ("Informe de resultados", "INFORME DE RESULTADOS"),
            _ => ((string, string)?)null,
        };
        if (identidad is null) return (nombre, configuracionJson);
        if (configuracionJson.Length > 8_200_000)
            throw new InvalidOperationException("La plantilla excede el tamaño permitido.");
        try
        {
            var datos = JsonNode.Parse(configuracionJson) as JsonObject
                ?? throw new InvalidOperationException("La configuración de la plantilla debe ser un objeto.");
            datos["titulo"] = identidad.Value.Item2;
            return (identidad.Value.Item1, datos.ToJsonString());
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("La configuración JSON no es válida.", ex);
        }
    }
}
