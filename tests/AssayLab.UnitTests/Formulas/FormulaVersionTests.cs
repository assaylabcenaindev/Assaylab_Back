using AssayLab.Domain.Formulas;

namespace AssayLab.UnitTests.Formulas;

public sealed class FormulaVersionTests
{
    [Fact]
    public void ResultadoDirecto_ConservaCamposCualitativosYPerfilSinFijarResultados()
    {
        var formula = FormulaVersion.CrearResultadoDirecto(Guid.NewGuid(), 1, "g/100g", DateTime.UtcNow,
            nombre: "Perfil sintético", campos:
            [
                new("saturados", "Total Ácidos Grasos Saturados", "g/100g", TipoVariableFormula.Decimal),
                new("deteccion", "Detección cualitativa", "Ausencia o presencia/25g", TipoVariableFormula.Texto),
            ]);
        Assert.True(formula.EsResultadoDirecto());
        Assert.Equal(EstadoFormula.Activa, formula.Estado);
        Assert.Equal("resultado", formula.Expresion);
        Assert.Equal(["saturados", "deteccion"], formula.Variables.OrderBy(v => v.Orden).Select(v => v.Nombre));
        Assert.Equal(TipoVariableFormula.Texto, formula.Variables.Single(v => v.Nombre == "deteccion").Tipo);
        Assert.Empty(formula.Constantes);
    }

    [Fact]
    public void Crear_ConservaDefinicionYOrdenDeVariables()
    {
        var formula = Crear();

        Assert.Equal(EstadoFormula.Borrador, formula.Estado);
        Assert.Equal(["masa_inicial", "masa_final"], formula.Variables.OrderBy(x => x.Orden).Select(x => x.Nombre));
        Assert.All(formula.Variables, x => Assert.False(string.IsNullOrWhiteSpace(x.Etiqueta)));
    }

    [Fact]
    public void Crear_RechazaNombresDuplicadosOInseguros()
    {
        Assert.Throws<ArgumentException>(() => new FormulaVersion(
            Guid.CreateVersion7(), 1, "x", "%", 2,
            [new("x", "X", "g", TipoVariableFormula.Decimal), new("x", "Otra", "g", TipoVariableFormula.Decimal)]));
        Assert.Throws<ArgumentException>(() => new FormulaVersion(
            Guid.CreateVersion7(), 1, "x", "%", 2,
            [new("x.valor", "X", "g", TipoVariableFormula.Decimal)]));
    }

    [Fact]
    public void ActivarYRetirar_RespetaTransicionesYUtc()
    {
        var formula = Crear();
        var activacion = DateTime.SpecifyKind(new DateTime(2026, 10, 20, 18, 0, 0), DateTimeKind.Utc);
        formula.CasosPrueba.Add(new CasoPruebaFormula(
            formula.Id,
            "Caso control",
            "{\"masa_inicial\":\"10\",\"masa_final\":\"8\"}",
            20m,
            0m));
        formula.Validar(activacion.AddMinutes(-2));
        formula.Aprobar(Guid.CreateVersion7(), activacion.AddMinutes(-1));
        formula.Activar(activacion);
        Assert.Equal(EstadoFormula.Activa, formula.Estado);
        Assert.Equal(activacion, formula.VigenteDesde);
        Assert.Throws<InvalidOperationException>(() => formula.Activar(activacion));

        var retiro = activacion.AddMinutes(10);
        formula.Retirar(retiro);
        Assert.Equal(EstadoFormula.Retirada, formula.Estado);
        Assert.Equal(retiro, formula.VigenteHasta);
        formula.Activar(retiro.AddMinutes(1));
        Assert.Equal(EstadoFormula.Activa, formula.Estado);
        Assert.Null(formula.VigenteHasta);
        Assert.Equal(1, formula.NumeroVersion);
    }

    [Fact]
    public void IdentidadDocumental_DistingueMayusculasYNumeroVarianteEstable()
    {
        var formula = Crear();
        formula.Documentar("Kjeldahl (Interno PEE/LC/06; Norma INEN 519)", null);
        Assert.True(formula.TieneMismaIdentidadDocumental(formula.Nombre!, "Kjeldahl (Interno PEE/LC/06; Norma INEN 519)"));
        Assert.False(formula.TieneMismaIdentidadDocumental(formula.Nombre!, "KJELDAHL (Interno PEE/LC/06; Norma INEN 519)"));
        formula.AsignarNumeroVariante(3);
        formula.AsignarNumeroVariante(3);
        Assert.Throws<InvalidOperationException>(() => formula.AsignarNumeroVariante(1));
    }

    [Fact]
    public void NuevaVersionExplicita_ConservaVarianteAunqueCambieLaDocumentacion()
    {
        var formula = Crear(); formula.Documentar("Método original", null);
        Assert.Equal(formula.VarianteId, formula.ResolverVarianteDestino("Nuevo nombre", "Nuevo método", true));
        Assert.Null(formula.ResolverVarianteDestino("Nuevo nombre", "Nuevo método", false));
        Assert.Equal(formula.VarianteId, formula.ResolverVarianteDestino(formula.Nombre, "Método original", false));
    }

    [Fact]
    public void Crear_AdmiteVariosResultadosQueSeMapearanEnLaOrden()
    {
        var analisis = Guid.CreateVersion7();
        var formula = new FormulaVersion(analisis, 1, "otra1 + otra2", "%", 2, [],
            dependencias: [new(analisis, "otra1", "Valor de otra fórmula N1", ""),
                new(analisis, "otra2", "Valor de otra fórmula N2", "")]);
        Assert.Equal(2, formula.Dependencias.Count);
    }

    [Fact]
    public void Crear_ConservaConstantesDependenciasYCasosInmutables()
    {
        var formula = new FormulaVersion(
            Guid.CreateVersion7(),
            1,
            "(lectura-factor)*base",
            "%",
            2,
            [new("lectura", "Lectura", "g", TipoVariableFormula.Decimal)],
            [new("factor", "Factor", "", 0.1m)],
            [new(Guid.CreateVersion7(), "base", "Resultado base", "%")]);
        formula.CasosPrueba.Add(new CasoPruebaFormula(
            formula.Id,
            "Nominal",
            "{\"lectura\":\"2\",\"base\":\"10\"}",
            19m,
            0.01m));

        Assert.Single(formula.Constantes);
        Assert.Single(formula.Dependencias);
        Assert.Single(formula.CasosPrueba);
    }

    [Fact]
    public void CrearValorConstante_QuedaActivoSinCamposNiSimulacion()
    {
        var ahora = DateTime.SpecifyKind(new DateTime(2026, 11, 9, 20, 0, 0), DateTimeKind.Utc);

        var formula = FormulaVersion.CrearValorConstante(
            Guid.CreateVersion7(), 3, 12.50m, "mg/100 g", ahora);

        Assert.Equal(EstadoFormula.Activa, formula.Estado);
        Assert.Equal("12.50", formula.Expresion);
        Assert.Equal("mg/100 g", formula.UnidadResultado);
        Assert.Empty(formula.Variables);
        Assert.Empty(formula.CasosPrueba);
        Assert.True(formula.EsValorConstante());
        Assert.Equal(ahora, formula.VigenteDesde);
    }

    [Fact]
    public void CrearResultadoDirecto_SoloDefineUnidadYDejaElValorParaLaOrden()
    {
        var ahora = DateTime.SpecifyKind(new DateTime(2026, 11, 12, 9, 0, 0), DateTimeKind.Utc);

        var formula = FormulaVersion.CrearResultadoDirecto(
            Guid.CreateVersion7(), 1, "mg/kg", ahora);

        Assert.Equal(EstadoFormula.Activa, formula.Estado);
        Assert.Equal("resultado", formula.Expresion);
        Assert.Equal("mg/kg", formula.UnidadResultado);
        var campo = Assert.Single(formula.Variables);
        Assert.Equal("resultado", campo.Nombre);
        Assert.Equal("Resultado obtenido", campo.Etiqueta);
        Assert.True(formula.EsResultadoDirecto());
        Assert.False(formula.EsValorConstante());
        Assert.Equal(ahora, formula.VigenteDesde);
    }

    [Fact]
    public void CrearResultadoDirecto_Cualitativo_AceptaTextoSinConvertirloEnConstante()
    {
        var ahora = DateTime.SpecifyKind(new DateTime(2026, 11, 12, 10, 0, 0), DateTimeKind.Utc);

        var formula = FormulaVersion.CrearResultadoDirecto(
            Guid.CreateVersion7(),
            1,
            "Ausencia o presencia /25g",
            ahora,
            tipoResultado: TipoVariableFormula.Texto);

        var campo = Assert.Single(formula.Variables);
        Assert.Equal(TipoVariableFormula.Texto, campo.Tipo);
        Assert.True(formula.EsResultadoDirecto());
        Assert.False(formula.EsValorConstante());
    }

    [Fact]
    public void ResultadoDirectoMultiple_ConservaTodosLosParametrosDelPerfil()
    {
        var formula = new FormulaVersion(
            Guid.CreateVersion7(), 1, "resultado", "Según parámetro", 2,
            [
                new("saturados", "Total Ácidos Grasos Saturados", "g/100 g", TipoVariableFormula.Decimal),
                new("monoinsaturados", "Total Ácidos Grasos Monoinsaturados", "g/100 g", TipoVariableFormula.Decimal),
            ]);

        Assert.True(formula.EsResultadoDirecto());
        Assert.Equal(2, formula.Variables.Count);
    }

    [Fact]
    public void CrearVersion_ConservaLaVarianteIndicada()
    {
        var varianteId = Guid.CreateVersion7();

        var formula = new FormulaVersion(
            Guid.CreateVersion7(), 2, "masa", "g", 2,
            [new("masa", "Masa", "g", TipoVariableFormula.Decimal)],
            varianteId: varianteId);
        var constante = FormulaVersion.CrearValorConstante(
            formula.AnalisisId, 3, 10m, "g", DateTime.UtcNow, varianteId);

        Assert.Equal(varianteId, formula.VarianteId);
        Assert.Equal(varianteId, constante.VarianteId);
    }

    private static FormulaVersion Crear() => new(
        Guid.CreateVersion7(), 1, "(masa_inicial-masa_final)/masa_inicial*100", "%", 2,
        [
            new("masa_inicial", "Masa inicial", "g", TipoVariableFormula.Decimal),
            new("masa_final", "Masa final", "g", TipoVariableFormula.Decimal),
        ]);
}
