using AssayLab.Domain.Catalogo;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Resultados;

namespace AssayLab.UnitTests.Resultados;

public sealed class ResultadoAnalisisTests
{
    [Fact]
    public void ReiniciarBorrador_ExigeConsentimientoYNoPermiteCambiarUnCalculoGuardado()
    {
        var resultado = new ResultadoAnalisis(Guid.NewGuid());
        resultado.ConfigurarFormula(Guid.NewGuid(), "%", [new("anterior", "Anterior", "g", TipoCampoResultado.Decimal, 0)]);
        resultado.Guardar(new Dictionary<string, string?> { ["anterior"] = "10" }, null, Guid.NewGuid(), DateTime.UtcNow);
        var nuevos = new[] { new DefinicionCampoResultado("replica1", "Peso — réplica 1", "g", TipoCampoResultado.Decimal, 0) };
        Assert.Throws<InvalidOperationException>(() => resultado.ActualizarFormulaPendiente(Guid.NewGuid(), "%", nuevos));
        resultado.ActualizarFormulaPendiente(Guid.NewGuid(), "%", nuevos, true);
        Assert.Null(Assert.Single(resultado.Campos).Valor);
        resultado.Guardar(new Dictionary<string, string?> { ["replica1"] = "1" }, "1", Guid.NewGuid(), DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => resultado.ActualizarFormulaPendiente(Guid.NewGuid(), "%", nuevos, true));
    }

    [Fact]
    public void ActualizarFormulaPendiente_ConservaCamposComunesYProtegeMedicionesDescartadas()
    {
        var resultado = new ResultadoAnalisis(Guid.NewGuid());
        var anterior = Guid.NewGuid();
        var actual = Guid.NewGuid();
        resultado.ConfigurarFormula(anterior, "%", [
            new("peso", "Peso", "g", TipoCampoResultado.Decimal, 0),
            new("grasa", "Grasa manual", "%", TipoCampoResultado.Decimal, 1),
        ]);
        resultado.Guardar(new Dictionary<string, string?> { ["peso"] = "1.5090" }, null,
            Guid.NewGuid(), DateTime.UtcNow);

        resultado.ActualizarFormulaPendiente(actual, "%", [
            new("peso", "Peso de muestra", "g", TipoCampoResultado.Decimal, 0),
            new("humedad", "Dependencia: Humedad", "%", TipoCampoResultado.Decimal, 1),
        ]);

        Assert.Equal(actual, resultado.FormulaVersionId);
        Assert.Equal(["peso", "humedad"], resultado.Campos.OrderBy(x => x.Orden).Select(x => x.Clave));
        Assert.Equal("Peso de muestra", Assert.Single(resultado.Campos, x => x.Clave == "peso").Etiqueta);
        Assert.Equal("1.5090", Assert.Single(resultado.Campos, x => x.Clave == "peso").Valor);
        Assert.Throws<InvalidOperationException>(() => resultado.ActualizarFormulaPendiente(anterior, "%", [
            new("grasa", "Grasa", "%", TipoCampoResultado.Decimal, 0),
        ]));
    }

    [Fact]
    public void GuardarFormula_CongelaDefinicionYConservaDecimalesComoTexto()
    {
        var formulaId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();
        var resultado = new ResultadoAnalisis(Guid.NewGuid());
        var campos = new[]
        {
            new DefinicionCampoResultado("masa", "Masa", "g", TipoCampoResultado.Decimal, 0),
            new DefinicionCampoResultado("volumen", "Volumen", "mL", TipoCampoResultado.Decimal, 1),
        };

        resultado.ConfigurarFormula(formulaId, "g/mL", campos);
        resultado.Guardar(new Dictionary<string, string?>
        {
            ["masa"] = "1.2300",
            ["volumen"] = null,
        }, null, usuarioId, DateTime.UtcNow);

        Assert.Equal(EstadoResultadoAnalisis.EnProceso, resultado.Estado);
        Assert.Equal("1.2300", Assert.Single(resultado.Campos, x => x.Clave == "masa").Valor);
        Assert.Throws<InvalidOperationException>(() =>
            resultado.ConfigurarFormula(Guid.NewGuid(), "g/mL", campos));
        Assert.Throws<InvalidOperationException>(() => resultado.Completar(usuarioId, DateTime.UtcNow));
    }

    [Fact]
    public void CompletarFormula_ExigeTodosLosCamposYCalculo()
    {
        var resultado = new ResultadoAnalisis(Guid.NewGuid());
        resultado.ConfigurarFormula(Guid.NewGuid(), "%", [
            new DefinicionCampoResultado("lectura", "Lectura", "mg", TipoCampoResultado.Decimal, 0),
        ]);
        var usuarioId = Guid.NewGuid();
        resultado.Guardar(new Dictionary<string, string?> { ["lectura"] = "2.5" }, "25.00", usuarioId, DateTime.UtcNow);

        resultado.Completar(usuarioId, DateTime.UtcNow);

        Assert.Equal(EstadoResultadoAnalisis.Completado, resultado.Estado);
        Assert.Equal("25.00", resultado.ValorCalculado);
    }

    [Fact]
    public void CompletarFibraCero_ConservaDependenciaPendienteSinInventarValor()
    {
        var resultado = new ResultadoAnalisis(Guid.NewGuid());
        var usuarioId = Guid.NewGuid();
        resultado.ConfigurarFormula(Guid.NewGuid(), "%", [
            new("pesoMuestraSeca", "Peso de muestra seca", "g", TipoCampoResultado.Decimal, 0),
            new("pesoPapelResiduo", "Papel con residuo", "g", TipoCampoResultado.Decimal, 1),
            new("pesoPapelCeniza", "Papel con ceniza", "g", TipoCampoResultado.Decimal, 2),
            new("grasa1", "Grasa replica 1", "%", TipoCampoResultado.Decimal, 3),
        ]);
        resultado.Guardar(new Dictionary<string, string?>
        {
            ["pesoMuestraSeca"] = "1.5090",
            ["pesoPapelResiduo"] = "1.2958",
            ["pesoPapelCeniza"] = "1.2958",
        }, "0.00", usuarioId, DateTime.UtcNow);

        Assert.Throws<InvalidOperationException>(() => resultado.Completar(usuarioId, DateTime.UtcNow));
        resultado.Completar(usuarioId, DateTime.UtcNow, new HashSet<string>(["grasa1"]));

        Assert.Equal(EstadoResultadoAnalisis.Completado, resultado.Estado);
        Assert.Null(Assert.Single(resultado.Campos, x => x.Clave == "grasa1").Valor);
    }

    [Fact]
    public void CompletarFormula_NoPermiteOmitirDependenciaConResultadoNoNulo()
    {
        var resultado = new ResultadoAnalisis(Guid.NewGuid());
        var usuarioId = Guid.NewGuid();
        resultado.ConfigurarFormula(Guid.NewGuid(), "%", [
            new("peso", "Peso", "g", TipoCampoResultado.Decimal, 0),
            new("grasa1", "Grasa replica 1", "%", TipoCampoResultado.Decimal, 1),
        ]);
        resultado.Guardar(new Dictionary<string, string?> { ["peso"] = "1.5" }, "2.00", usuarioId, DateTime.UtcNow);

        Assert.Throws<InvalidOperationException>(() => resultado.Completar(
            usuarioId, DateTime.UtcNow, new HashSet<string>(["grasa1"])));
    }

    [Fact]
    public void CompletarValorConstante_NoExigeCamposDelAnalista()
    {
        var resultado = new ResultadoAnalisis(Guid.NewGuid());
        var usuarioId = Guid.NewGuid();
        var formulaId = Guid.NewGuid();

        resultado.ConfigurarValorConstante(formulaId, "12.50", "mg/100 g");
        resultado.Completar(usuarioId, DateTime.UtcNow);

        Assert.Equal(EstadoResultadoAnalisis.Completado, resultado.Estado);
        Assert.Equal(formulaId, resultado.FormulaVersionId);
        Assert.Equal("12.50", resultado.ValorCalculado);
        Assert.Empty(resultado.Campos);
    }

    [Fact]
    public void ResultadoDirecto_MismaVarianteConservaValoresIndependientesPorOrden()
    {
        var formulaId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();
        var definicion = new[]
        {
            new DefinicionCampoResultado(
                "resultado", "Resultado obtenido", "mg/kg", TipoCampoResultado.Decimal, 0),
        };
        var primeraOrden = new ResultadoAnalisis(Guid.NewGuid());
        var segundaOrden = new ResultadoAnalisis(Guid.NewGuid());

        primeraOrden.ConfigurarFormula(formulaId, "mg/kg", definicion);
        primeraOrden.Guardar(
            new Dictionary<string, string?> { ["resultado"] = "10" },
            "10",
            usuarioId,
            DateTime.UtcNow);
        segundaOrden.ConfigurarFormula(formulaId, "mg/kg", definicion);
        segundaOrden.Guardar(
            new Dictionary<string, string?> { ["resultado"] = "11" },
            "11",
            usuarioId,
            DateTime.UtcNow);

        Assert.Equal(formulaId, primeraOrden.FormulaVersionId);
        Assert.Equal(formulaId, segundaOrden.FormulaVersionId);
        Assert.Equal("10", primeraOrden.ValorCalculado);
        Assert.Equal("11", segundaOrden.ValorCalculado);
        Assert.Equal("10", Assert.Single(primeraOrden.Campos).Valor);
        Assert.Equal("11", Assert.Single(segundaOrden.Campos).Valor);
    }

    [Fact]
    public void CompletarAnalisis_AvanzaOrdenSinEnviarlaAInforme()
    {
        var orden = new OrdenTrabajo(Guid.NewGuid(), Guid.NewGuid(), "2026-00001", [
            new AnalisisOrdenTrabajoEntrada(Guid.NewGuid(), "Muestra", Guid.NewGuid(), "ANA", "Análisis", null, "mg"),
        ]);
        var detalle = Assert.Single(orden.Analisis);
        var usuarioId = Guid.NewGuid();
        detalle.Resultado.ConfigurarDirecto("mg");
        detalle.Resultado.Guardar(new Dictionary<string, string?> { ["valor"] = "10.50" }, null, usuarioId, DateTime.UtcNow);

        orden.IniciarAnalisis(detalle.Id);
        detalle.Resultado.Completar(usuarioId, DateTime.UtcNow);
        orden.CompletarAnalisis(detalle.Id);

        Assert.Equal(EstadoOrdenTrabajo.Completada, orden.Estado);
        Assert.NotEqual(EstadoOrdenTrabajo.EnviadaAInforme, orden.Estado);
        Assert.Equal(EstadoOrdenTrabajoAnalisis.Completado, detalle.Estado);
    }

    [Fact]
    public void Corregir_CompletadoExigeMotivoYConservaInstantaneas()
    {
        var resultado = new ResultadoAnalisis(Guid.NewGuid());
        var usuarioId = Guid.NewGuid();
        resultado.ConfigurarDirecto("mg");
        resultado.Guardar(
            new Dictionary<string, string?> { ["valor"] = "10.50" },
            null,
            usuarioId,
            DateTime.UtcNow);
        resultado.Completar(usuarioId, DateTime.UtcNow);

        Assert.Throws<ArgumentException>(() => resultado.Corregir(
            new Dictionary<string, string?> { ["valor"] = "10.80" },
            null,
            " ",
            usuarioId,
            DateTime.UtcNow));

        var correccion = resultado.Corregir(
            new Dictionary<string, string?> { ["valor"] = "10.80" },
            null,
            "Transcripción verificada contra la hoja técnica.",
            usuarioId,
            DateTime.UtcNow);

        Assert.Equal(EstadoResultadoAnalisis.Completado, resultado.Estado);
        Assert.Equal("10.80", Assert.Single(resultado.Campos).Valor);
        Assert.Contains("10.50", correccion.AntesJson, StringComparison.Ordinal);
        Assert.Contains("10.80", correccion.DespuesJson, StringComparison.Ordinal);
        Assert.Equal("Transcripción verificada contra la hoja técnica.", correccion.Motivo);
        Assert.Single(resultado.Correcciones);
    }

    [Fact]
    public void Guardar_ConservaPresentacionUniversalParaElInforme()
    {
        var resultado = new ResultadoAnalisis(Guid.NewGuid());
        resultado.ConfigurarDirecto("mg/100 g");

        resultado.Guardar(
            new Dictionary<string, string?> { ["valor"] = "4.2" },
            null,
            Guid.NewGuid(),
            DateTime.UtcNow,
            new PresentacionResultado(
                TipoOrigenResultado.Instrumental,
                "<",
                "± 0.1",
                "*",
                "Resultado bajo el límite de cuantificación.",
                "NTE INEN 123",
                "Máximo 5 mg/100 g"));

        Assert.Equal(TipoOrigenResultado.Instrumental, resultado.Origen);
        Assert.Equal("<", resultado.Operador);
        Assert.Equal("± 0.1", resultado.Incertidumbre);
        Assert.Equal("*", resultado.Simbolo);
        Assert.Equal("NTE INEN 123", resultado.Metodo);
        Assert.Equal("Máximo 5 mg/100 g", resultado.Referencia);
        Assert.Equal("Resultado bajo el límite de cuantificación.", resultado.Observacion);
    }

    [Fact]
    public void Guardar_RechazaOperadorNoPermitido()
    {
        var resultado = new ResultadoAnalisis(Guid.NewGuid());
        resultado.ConfigurarDirecto("mg");

        Assert.Throws<ArgumentException>(() => resultado.Guardar(
            new Dictionary<string, string?> { ["valor"] = "10" },
            null,
            Guid.NewGuid(),
            DateTime.UtcNow,
            new PresentacionResultado(
                TipoOrigenResultado.Manual,
                "!=",
                null,
                null,
                null,
                null,
                null)));
    }

    [Fact]
    public void Guardar_DistingueReferenciaVaciaDeReferenciaNoDefinida()
    {
        var resultado = new ResultadoAnalisis(Guid.NewGuid());
        resultado.ConfigurarDirecto("g/100 g");
        resultado.Guardar(
            new Dictionary<string, string?> { ["valor"] = "1.87" },
            null,
            Guid.NewGuid(),
            DateTime.UtcNow,
            new PresentacionResultado(TipoOrigenResultado.Manual, null, null, null, null, null, string.Empty));

        Assert.Equal(string.Empty, resultado.Referencia);
    }
}
