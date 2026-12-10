using AssayLab.Application.Abstractions.Documentos;

namespace AssayLab.IntegrationTests.Documentos;

public sealed class RevisionDatosInformeTests
{
    private static InformeResultadosDatos Datos() => new(
        "SINTETICO", new(2026, 11, 26), "Cliente sintético", "Dirección sintética",
        "Alimento", "Producto sintético", null, null, null, "2026-11-20",
        null, null, "1 unidad de 100 g", "Funda", [], null, null, "Responsable", "Cargo",
        MuestraTomadaPor: "Cliente", PeriodoEnsayo: "2026-11-20 — 2026-11-25",
        TemperaturaRecepcion: "Ambiente");

    [Fact]
    public void Final_NoExigeFechasInventadasDeclaracionNiOrganolepticosUniformes()
    {
        Assert.Empty(RevisionDatosInforme.Faltantes(Datos()));
        Assert.Empty(RevisionDatosInforme.Faltantes(Datos() with
        {
            FechaElaboracion = "No consta",
            FechaVencimiento = "No consta",
            FechaHoraTomaMuestra = "No consta",
            ContenidoDeclarado = "No consta",
        }));
    }

    [Fact]
    public void Final_IdentificaDatosDeRecepcionYEjecucionFaltantes()
    {
        var faltantes = RevisionDatosInforme.Faltantes(Datos() with
        {
            FechaRecepcion = null,
            PeriodoEnsayo = " ",
            ContenidoEncontrado = null,
            TipoEnvase = "",
        });
        Assert.Equal(4, faltantes.Count);
        Assert.Contains("fecha de recepción", faltantes);
        Assert.Contains("período de ensayo", faltantes);
        Assert.Contains("contenido encontrado", faltantes);
        Assert.Contains("envase", faltantes);
    }
}
