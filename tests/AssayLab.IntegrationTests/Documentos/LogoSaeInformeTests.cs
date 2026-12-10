using System.Text;
using System.Text.Json;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Documentos;

namespace AssayLab.IntegrationTests.Documentos;

public sealed class LogoSaeInformeTests
{
    private static ConfiguracionPlantillaInformeResultados Config(string? logo = null) =>
        new("Laboratorio sintético", "INFORME DE RESULTADOS", "Ensayos",
            "#246f24", "Pie sintético", "Responsable sintético", "Responsable",
            DescripcionLaboratorio: "Descripción sintética del servicio", LogoSaeBase64: logo);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void LogoOpcionalAusente_ConservaCompatibilidadDePlantillasAnteriores(string? logo)
    {
        var generador = new GeneradorPdfInformeResultadosQuest();
        generador.ValidarConfiguracion(JsonSerializer.Serialize(Config(logo), new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }

    [Theory]
    [InlineData("no-es-base64")]
    [InlineData("ZmFsc28=")]
    public void LogoInvalido_SeRechazaAntesDeGuardar(string logo)
    {
        Assert.Throws<InvalidOperationException>(() => new GeneradorPdfInformeResultadosQuest()
            .ValidarConfiguracion(JsonSerializer.Serialize(Config(logo), new JsonSerializerOptions(JsonSerializerDefaults.Web))));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void GeneraInformeYAnexoExtenso_ConLogoSinLogoOConLogosOcultos(bool conSae, bool mostrarLogos)
    {
        var logo = conSae ? Convert.ToBase64String(RecursosPlantilla.LogoPredeterminado()) : null;
        var plantilla = new PlantillaDocumento(TipoPlantillaDocumento.InformeResultados, 1, "Informe sintético",
            JsonSerializer.Serialize(Config(logo), new JsonSerializerOptions(JsonSerializerDefaults.Web)), activa: true);
        var datos = new InformeResultadosDatos("SINTETICO-SAE", new(2026, 12, 7),
            "Cliente sintético", null, "Muestra sintética", null, null, null, null, null, null, null, null, null,
            [new("Muestra sintética", "Parámetro sintético", "g", "1", "Método sintético", "")],
            null, null, "Responsable sintético", "Responsable",
            Anexos: [new("Anexo sintético", null, Enumerable.Range(1, 80)
                .Select(i => new InformeAnexoDato($"Dato {i}", "Valor sintético")).ToArray())]);
        var pdf = new GeneradorPdfInformeResultadosQuest().Generar(datos, plantilla,
            new(VistaPrevia: true, MostrarLogo: mostrarLogos));
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
        Assert.True(pdf.Length > 10_000);
    }
}
