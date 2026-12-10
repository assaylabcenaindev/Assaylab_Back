using AssayLab.Application.Abstractions.Documentos;

namespace AssayLab.IntegrationTests.Documentos;

public sealed class ObservacionesInformeTests
{
    [Theory]
    [InlineData("Carga operativa histórica 4722-00-FQ1M1. Mediciones originales del XLS y cálculo que reproduce el PDF.")]
    [InlineData("  Carga operativa histórica 4471-00-FQ1. Captura documental cotejada con el PDF.")]
    [InlineData("Carga operativa historica 4485-00-FQ1. Procedencia administrativa.")]
    public void ProcedenciaAdministrativa_NoSeImprimeComoObservacionAnalitica(string texto) =>
        Assert.Null(ObservacionesInforme.ParaDocumento(texto));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Resultado inferior al límite de cuantificación.")]
    [InlineData("Dato declarado por el cliente; no forma parte de la medición.")]
    public void ObservacionesReales_SeConservanSinModificar(string? texto) =>
        Assert.Equal(texto, ObservacionesInforme.ParaDocumento(texto));
}
