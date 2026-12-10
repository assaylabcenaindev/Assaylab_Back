using System.Text.Json;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;

namespace AssayLab.Api.Documentos;

public sealed record OrigenDocumentoGenerado(int Version, TipoPlantillaDocumento Tipo,
    string DatosJson, Guid PlantillaId, string HuellaPlantilla, string? OpcionesJson = null)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public static string Capturar<T>(T datos, PlantillaDocumento plantilla, OpcionesPdfInformeResultados? opciones = null)
        => JsonSerializer.Serialize(new OrigenDocumentoGenerado(plantilla.Tipo == TipoPlantillaDocumento.Solicitud ? 2 : 1, plantilla.Tipo,
            JsonSerializer.Serialize(datos, Json), plantilla.Id, Huella(plantilla.ConfiguracionJson),
            opciones is null ? null : JsonSerializer.Serialize(opciones, Json)), Json);

    public static byte[] Generar(string origenJson, PlantillaDocumento plantilla, IGeneradorPdfCotizacion cotizacion,
        IGeneradorPdfOrdenTrabajo orden, IGeneradorPdfInformeResultados informe, IGeneradorPdfSolicitud? solicitud = null)
    {
        var o = JsonSerializer.Deserialize<OrigenDocumentoGenerado>(origenJson, Json)
            ?? throw new InvalidDataException("Falta el origen del documento.");
        if (o.Version != 1 && !(o.Version == 2 && o.Tipo == TipoPlantillaDocumento.Solicitud)) throw new InvalidDataException("Versión de origen no soportada.");
        if (o.PlantillaId != plantilla.Id || o.Tipo != plantilla.Tipo || o.HuellaPlantilla != Huella(plantilla.ConfiguracionJson))
            throw new InvalidDataException("La plantilla no coincide con la versión registrada.");
        return o.Tipo switch
        {
            TipoPlantillaDocumento.Solicitud => (solicitud ?? throw new InvalidDataException("No está disponible el generador de solicitudes.")).Generar(Leer<SolicitudPdfDatos>(o.DatosJson), plantilla, formatoAnterior: o.Version == 1),
            TipoPlantillaDocumento.Cotizacion => cotizacion.Generar(Leer<CotizacionPdfDatos>(o.DatosJson), plantilla),
            TipoPlantillaDocumento.OrdenTrabajo => orden.Generar(Leer<OrdenTrabajoPdfDatos>(o.DatosJson), plantilla),
            TipoPlantillaDocumento.InformeResultados => informe.Generar(Leer<InformeResultadosDatos>(o.DatosJson),
                plantilla, Leer<OpcionesPdfInformeResultados>(o.OpcionesJson!)),
            _ => throw new InvalidDataException("Tipo de documento no soportado.")
        };
    }
    private static string Huella(string texto) => Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(texto)));
    private static T Leer<T>(string json) => JsonSerializer.Deserialize<T>(json, Json)
        ?? throw new InvalidDataException("Datos de generación incompletos.");
}
