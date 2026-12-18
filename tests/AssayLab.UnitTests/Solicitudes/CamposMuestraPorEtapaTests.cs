using AssayLab.Domain.Solicitudes;

namespace AssayLab.UnitTests.Solicitudes;

public sealed class CamposMuestraPorEtapaTests
{
    [Theory]
    [InlineData("identificacion")]
    [InlineData("preanalitica")]
    public void IdentificacionAdmiteFechasMensualesSinMezclarRecepcion(string seccion)
    {
        var entrada = new MuestraTrazabilidadEntrada(Guid.NewGuid(), Descripcion: "Etiqueta corregida",
            Matriz: "Alimento", DatosDocumentales: new(FechaElaboracion: "2026-09", ResponsableToma: "Cliente"));
        CamposMuestraPorEtapa.Validar(entrada, seccion);
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.Validar(
            entrada with { TemperaturaRecepcion = "20 °C" }, seccion));
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.Validar(
            entrada with { DatosDocumentales = entrada.DatosDocumentales! with { FechaRecepcion = "2026-12-08" } }, seccion));
    }

    [Fact]
    public void RecepcionSoloAdmiteLosCuatroCamposDeLaMatriz()
    {
        var entrada = new MuestraTrazabilidadEntrada(Guid.NewGuid(), TemperaturaRecepcion: "20 °C",
            ContenidoDeclarado: "100 g", ContenidoEncontrado: "95 g", TipoEnvase: "Frasco");
        CamposMuestraPorEtapa.Validar(entrada, "recepcion");
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.Validar(
            entrada with { Lote = "002" }, "recepcion"));
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.Validar(
            entrada with { FechaRecepcion = new(2026, 12, 8) }, "recepcion"));
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.Validar(
            entrada with { ConfirmarRecepcion = true }, "recepcion"));
    }

    [Fact]
    public void OrganolepticosSonTecnicosYNoAdmitenSobrescrituraComercial()
    {
        var muestra = new Muestra(Guid.NewGuid(), new("", Organolepticos: new(Color: "Ámbar",
            Otros: [new("Consistencia", "Espesa")])));
        var conservados = new OrganolepticosEntrada(Color: "Ámbar",
            Otros: [new("Consistencia", "Espesa"), new("Apariencia", "")]);
        CamposMuestraPorEtapa.ValidarSoloParametros(conservados, muestra);
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.ValidarSoloParametros(
            conservados with { Color = "Blanco" }, muestra));
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.ValidarSoloParametros(new(), muestra));
        CamposMuestraPorEtapa.Validar(new(muestra.Id, Organolepticos: new(Color: "Blanco")), "organolepticos");
    }

    [Fact]
    public void TrabajoSoloPermiteResultadosDeParametrosSolicitados()
    {
        var muestra = new Muestra(Guid.NewGuid(), new("", Organolepticos: new(
            Otros: [new("Color", ""), new("Consistencia", "")])));
        var resultados = new OrganolepticosEntrada(Color: "Característico", Otros: [new("Consistencia", "Espesa")]);
        CamposMuestraPorEtapa.ValidarSoloResultados(resultados, muestra);
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.ValidarSoloResultados(
            resultados with { Otros = [new("Aspecto", "Blanda")] }, muestra));
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.ValidarSoloResultados(
            resultados with { Otros = [] }, muestra));
    }

    [Fact]
    public void CapturaInicialPermiteParametrosPeroNoResultadosNiRecepcion()
    {
        CamposMuestraPorEtapa.ValidarCapturaInicial(new("", Organolepticos: new(Otros: [new("Color", "")])));
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.ValidarCapturaInicial(
            new("", Organolepticos: new(Color: "Ámbar"))));
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.ValidarCapturaInicial(
            new("", TipoEnvase: "Frasco")));
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.ValidarCapturaInicial(
            new("", DatosDocumentales: new(PeriodoEnsayo: "Desde 2026-12-08"))));
    }

    [Theory]
    [InlineData("inexistente")]
    [InlineData("RECEPCION")]
    public void RechazaSeccionesDesconocidas(string seccion) =>
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.Validar(new(Guid.NewGuid()), seccion));

    [Fact]
    public void LimitaLongitudesAntesDePersistir() =>
        Assert.Throws<ArgumentException>(() => CamposMuestraPorEtapa.Validar(
            new(Guid.NewGuid(), TipoEnvase: new string('x', 251)), "recepcion"));
}
