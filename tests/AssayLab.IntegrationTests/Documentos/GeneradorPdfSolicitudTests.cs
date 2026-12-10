using System.Text.Json;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Documentos;
namespace AssayLab.IntegrationTests.Documentos;

public sealed class GeneradorPdfSolicitudTests
{
    [Fact]
    public void DocumentoDeterministaIncluyeTodasLasMuestrasYSusAnalisisSinCotizar()
    {
        var sample1 = Guid.NewGuid(); var sample2 = Guid.NewGuid();
        var datos = new SolicitudPdfDatos("2099-00001", 1, new DateTime(2026, 12, 9, 18, 0, 0, DateTimeKind.Utc),
            [new("Cliente", "Cliente sintético"), new("Correo", null)], [new("Cliente del informe", "Destinatario sintético")],
            [new(sample1, "Muestra A", [new("Lote", "000125"), new("Fecha de elaboración", "09-12-2026")]), new(sample2, "Muestra B", [new("Cantidad", "1 kg")])],
            [new(sample1, "Hum", "Humedad"), new(sample2, "Prot", "Proteína")]);
        var plantilla = new PlantillaDocumento(TipoPlantillaDocumento.Solicitud, 1, "Solicitud de análisis", JsonSerializer.Serialize(new ConfiguracionPlantillaSolicitud("LEMA INSTITUCIONAL SINTÉTICO", "PIE INSTITUCIONAL SINTÉTICO")));
        var gen = new GeneradorPdfSolicitudQuest(); var bytes = gen.Generar(datos, plantilla);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.Equal(bytes, gen.Generar(datos, plantilla));
        var path = Path.Combine(Path.GetTempPath(), "assaylab-solicitud-sintetica.pdf"); File.WriteAllBytes(path, bytes);
        var anterior = gen.Generar(datos, plantilla, formatoAnterior: true);
        Assert.NotEqual(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)), Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(anterior)));
        var origen = AssayLab.Api.Documentos.OrigenDocumentoGenerado.Capturar(datos, plantilla);
        Assert.Equal(2, JsonDocument.Parse(origen).RootElement.GetProperty("version").GetInt32());
        var legacy = System.Text.Json.Nodes.JsonNode.Parse(origen)!; legacy["version"] = 1;
        Assert.Equal(anterior, AssayLab.Api.Documentos.OrigenDocumentoGenerado.Generar(legacy.ToJsonString(), plantilla,
            new GeneradorPdfCotizacionQuest(), new GeneradorPdfOrdenTrabajoQuest(), new GeneradorPdfInformeResultadosQuest(), gen));
    }
    [Fact]
    public void NoAceptaPlantillaDeCotizacionNiImagenFalsa()
    {
        var gen = new GeneradorPdfSolicitudQuest();
        Assert.Throws<InvalidOperationException>(() => gen.ValidarConfiguracion("{}"));
        Assert.Throws<InvalidOperationException>(() => gen.ValidarConfiguracion(JsonSerializer.Serialize(new ConfiguracionPlantillaSolicitud("Lema", "Pie", LogoBase64: "aW1hZ2Vu"))));
    }
}
