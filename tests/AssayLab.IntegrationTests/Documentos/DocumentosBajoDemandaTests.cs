using System.Text.Json;
using AssayLab.Api.Documentos;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Documentos;

namespace AssayLab.IntegrationTests.Documentos;

public sealed class DocumentosBajoDemandaTests
{
    [Fact]
    public void SnapshotReconstruyeCotizacionSinNavegacionesYConservaPrecioYMetodoOriginales()
    {
        var c = new Cotizacion(Guid.NewGuid(), "2099-00001", 1,
            new("0999999999001", "Empresa sintética", null, null, null, "prueba@example.test"),
            [new(Guid.NewGuid(), "CEN", "% Cenizas", "Método original", "%", 1, 9)]);
        c.Emitir("prueba", Guid.NewGuid(), new DateTime(2026, 12, 9, 18, 0, 0, DateTimeKind.Utc));
        var plantilla = new PlantillaDocumento(TipoPlantillaDocumento.Cotizacion, 1, "Prueba sintética",
            JsonSerializer.Serialize(new ConfiguracionPlantillaCotizacion("Laboratorio", "Oferta", "", "#246f24", "Pie")));
        var source = OrigenDocumentoGenerado.Capturar(CotizacionPdfDatos.Capturar(c), plantilla);
        var bytes = OrigenDocumentoGenerado.Generar(source, plantilla, new GeneradorPdfCotizacionQuest(),
            new GeneradorPdfOrdenTrabajoQuest(), new GeneradorPdfInformeResultadosQuest());
        var repetido = OrigenDocumentoGenerado.Generar(source, plantilla, new GeneradorPdfCotizacionQuest(),
            new GeneradorPdfOrdenTrabajoQuest(), new GeneradorPdfInformeResultadosQuest());
        Assert.Equal(bytes, repetido);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        using var captured = JsonDocument.Parse(JsonSerializer.Deserialize<OrigenDocumentoGenerado>(source, new JsonSerializerOptions(JsonSerializerDefaults.Web))!.DatosJson);
        Assert.Equal("Método original", captured.RootElement.GetProperty("lineas")[0].GetProperty("metodoNorma").GetString());
        Assert.DoesNotContain("configuracionJson", source);
        var archivo = new ArchivoDocumento(CategoriaDocumento.Cotizacion, "Cotizacion", c.Id, Guid.NewGuid(),
            plantilla.Id, "oferta.pdf", "application/pdf", "virtual/oferta.pdf", new string('a', 64), bytes.Length, source);
        Assert.NotNull(archivo.HuellaOrigen);
        Assert.Equal(64, archivo.HuellaOrigen.Length);
    }

    [Fact]
    public void NoRegeneraConOtraVersionDePlantillaAunqueTengaElMismoTipo()
    {
        var a = new PlantillaDocumento(TipoPlantillaDocumento.OrdenTrabajo, 1, "Original", "{}");
        var b = new PlantillaDocumento(TipoPlantillaDocumento.OrdenTrabajo, 2, "Nueva", "{}");
        var source = OrigenDocumentoGenerado.Capturar(new { numeroOrden = "2099-1" }, a);
        Assert.Throws<InvalidDataException>(() => OrigenDocumentoGenerado.Generar(source, b,
            new GeneradorPdfCotizacionQuest(), new GeneradorPdfOrdenTrabajoQuest(), new GeneradorPdfInformeResultadosQuest()));
    }
}
