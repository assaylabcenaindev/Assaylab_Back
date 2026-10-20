using System.Globalization;
using AssayLab.Domain.Formulas;

namespace AssayLab.UnitTests.Formulas;

public sealed class EvaluadorFormulaDecimalTests
{
    private readonly EvaluadorFormulaDecimal evaluador = new();

    [Fact]
    public void Evaluar_UsaPrecedenciaDecimalYRedondeoExplicito()
    {
        var resultado = evaluador.Evaluar(
            "(masa_inicial - masa_final) / masa_inicial * 100",
            new Dictionary<string, decimal> { ["masa_inicial"] = 3m, ["masa_final"] = 2m },
            4);

        Assert.Equal(33.3333m, resultado);
        Assert.Equal(0.3m, evaluador.Evaluar("0.1 + 0.2", new Dictionary<string, decimal>(), 2));
        Assert.Equal(2.35m, evaluador.Evaluar("2.345", new Dictionary<string, decimal>(), 2));
    }

    [Fact]
    public void Evaluar_EsInvarianteALaCulturaActual()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-EC");
            Assert.Equal(1.5m, evaluador.Evaluar("1.25 + 0.25", new Dictionary<string, decimal>(), 2));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData("System.Console.WriteLine(1)", "FORMULA_VARIABLE_NO_DECLARADA")]
    [InlineData("x = 2", "FORMULA_CARACTER_NO_PERMITIDO")]
    [InlineData("SIN(x)", "FORMULA_FUNCION_NO_PERMITIDA")]
    [InlineData("desconocida + 1", "FORMULA_VARIABLE_NO_DECLARADA")]
    public void Validar_RechazaEjecucionArbitrariaYElementosFueraDeListaBlanca(string expresion, string codigo)
    {
        var error = Assert.Throws<FormulaEvaluacionException>(() => evaluador.Validar(expresion, ["x"]));
        Assert.Equal(codigo, error.Codigo);
    }

    [Fact]
    public void Evaluar_ExplicaVariableFaltanteYDivisionPorCero()
    {
        var faltante = Assert.Throws<FormulaEvaluacionException>(() => evaluador.Evaluar(
            "x + y", new Dictionary<string, decimal> { ["x"] = 1m }, 2, ["x", "y"]));
        Assert.Equal("FORMULA_VARIABLE_FALTANTE", faltante.Codigo);

        var division = Assert.Throws<FormulaEvaluacionException>(() => evaluador.Evaluar(
            "x / y", new Dictionary<string, decimal> { ["x"] = 1m, ["y"] = 0m }, 2));
        Assert.Equal("FORMULA_DIVISION_CERO", division.Codigo);
    }

    [Fact]
    public void Evaluar_SoloPermiteFuncionesDecimalesDeclaradas()
    {
        var valores = new Dictionary<string, decimal> { ["a"] = -2.555m, ["b"] = 3m };
        Assert.Equal(3m, evaluador.Evaluar("MAX(ABS(a), b)", valores, 3));
        Assert.Equal(2.56m, evaluador.Evaluar("ROUND(ABS(a), 2)", valores, 2));
    }

    [Fact]
    public void Validar_LimitaProfundidadYComplejidad()
    {
        var profunda = new string('-', EvaluadorFormulaDecimal.MaximaProfundidad + 2) + "x";
        var profundidad = Assert.Throws<FormulaEvaluacionException>(() => evaluador.Validar(profunda, ["x"]));
        Assert.Equal("FORMULA_PROFUNDIDAD", profundidad.Codigo);

        var extensa = $"MIN({string.Join(",", Enumerable.Repeat("x", 260))})";
        var complejidad = Assert.Throws<FormulaEvaluacionException>(() => evaluador.Validar(extensa, ["x"]));
        Assert.Equal("FORMULA_COMPLEJIDAD", complejidad.Codigo);
    }
}
