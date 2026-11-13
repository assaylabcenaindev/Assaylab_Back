using AssayLab.Domain.Formulas;

namespace AssayLab.UnitTests.Formulas;

public sealed class EvaluadorFormulaVersionTests
{
    [Fact]
    public void Fibra4474_UsaTresPesadasYResultadosPreviosDeLaMuestra()
    {
        var muestra = Guid.CreateVersion7();
        var formula = new FormulaVersion(
            Guid.CreateVersion7(), 3, "fibra", "%", 2,
            [
                new("pesoMuestraSeca", "Peso de muestra seca y desengrasada", "g", TipoVariableFormula.Decimal),
                new("pesoPapelCeniza", "Peso del papel o peso del residuo de cenizas", "g", TipoVariableFormula.Decimal),
                new("pesoPapelResiduo", "Peso del papel+residuo o peso del residuo de fibra", "g", TipoVariableFormula.Decimal),
            ],
            dependencias: [
                new(muestra, "humedad", "% Humedad", "%"),
                new(Guid.CreateVersion7(), "grasa1", "% Grasa - réplica 1", "%"),
            ],
            calculosDerivados: [
                new("pesoResiduo", "Peso del residuo", "g", "pesoPapelResiduo - pesoPapelCeniza"),
                new("humedadGrasa", "% Humedad + % Grasa", "%", "humedad + grasa1"),
                new("materiaSeca", "100 - (% Humedad + % Grasa)", "%", "100 - humedadGrasa"),
                new("x", "x", "g", "pesoMuestraSeca * humedadGrasa / materiaSeca"),
                new("pesoMuestraDirecta", "Peso de muestra directa", "g", "pesoMuestraSeca + x"),
                new("fibra", "% Fibra", "%", "pesoResiduo / pesoMuestraDirecta * 100", true),
            ]);
        var resultado = EvaluadorFormulaVersion.EvaluarConPasos(formula,
            new Dictionary<string, decimal>
            {
                ["pesoMuestraSeca"] = 1.509m,
                ["pesoPapelCeniza"] = 1.2958m,
                ["pesoPapelResiduo"] = 1.2958m,
                ["humedad"] = 1.874337793363m,
                ["grasa1"] = 0.103471700042m,
            }, new EvaluadorFormulaDecimal());

        Assert.Equal(3, formula.Variables.Count);
        Assert.Equal(2, formula.Dependencias.Count);
        Assert.Equal(0m, resultado.Valor);
        Assert.True(EvaluadorFormulaVersion.FibraConResiduoNulo(formula, 1.509m, 1.2958m, 1.2958m));
        Assert.False(EvaluadorFormulaVersion.FibraConResiduoNulo(formula, 1.509m, 1.2959m, 1.2958m));
        Assert.False(EvaluadorFormulaVersion.FibraConResiduoNulo(formula, 0m, 1.2958m, 1.2958m));
        Assert.InRange(resultado.Pasos["x"], 0.0304473355m, 0.0304473356m);
    }

    [Fact]
    public void Energia4474_ConservaD139YUsaD140ComoResultadoFinal()
    {
        var formula = new FormulaVersion(Guid.CreateVersion7(), 2, "energiaPorGramo", "cal/g", 2,
            [], dependencias: [
                new(Guid.CreateVersion7(), "carbohidratos", "Carbohidratos", "%"),
                new(Guid.CreateVersion7(), "proteina", "Proteína", "%"),
                new(Guid.CreateVersion7(), "grasa", "Grasa", "%"),
            ], calculosDerivados: [
                new("energiaTotal", "D139", "cal/100 g", "carbohidratos * 4 + proteina * 4 + grasa * 9", true),
                new("energiaPorGramo", "D140", "cal/g", "energiaTotal / 100", true),
            ]);
        var resultado = EvaluadorFormulaVersion.EvaluarConPasos(formula,
            new Dictionary<string, decimal>
            {
                ["carbohidratos"] = 96.275886285717m,
                ["proteina"] = 0.667909126518m,
                ["grasa"] = 0.103471700042m,
            }, new EvaluadorFormulaDecimal());

        Assert.InRange(resultado.Pasos["energiaTotal"], 388.70642694m, 388.70642696m);
        Assert.Equal(3.89m, resultado.Valor);
        Assert.Equal(2, formula.CalculosDerivados.Count(x => x.EsResultado));
    }

    [Fact]
    public void CarbohidratosTotales_EvaluaVariablesDerivadasEnOrden()
    {
        var formula = new FormulaVersion(
            Guid.CreateVersion7(), 2, "carbohidratos", "%", 2,
            [
                new("humedad", "Humedad", "%", TipoVariableFormula.Decimal),
                new("cenizas", "Cenizas", "%", TipoVariableFormula.Decimal),
                new("proteina", "Proteína", "%", TipoVariableFormula.Decimal),
                new("grasa", "Grasa total", "%", TipoVariableFormula.Decimal),
                new("fibra", "Fibra cruda", "%", TipoVariableFormula.Decimal),
            ],
            calculosDerivados:
            [
                new("totalComponentes", "Total de componentes medidos", "%",
                    "humedad + cenizas + proteina + grasa + fibra"),
                new("carbohidratos", "Carbohidratos totales", "%", "100 - totalComponentes"),
            ]);
        var valores = new Dictionary<string, decimal>
        {
            ["humedad"] = 1.87m,
            ["cenizas"] = 1.08m,
            ["proteina"] = 0.67m,
            ["grasa"] = 0.10m,
            ["fibra"] = 0m,
        };

        var resultado = EvaluadorFormulaVersion.EvaluarConPasos(formula, valores, new EvaluadorFormulaDecimal());

        Assert.Equal(3.72m, resultado.Pasos["totalComponentes"]);
        Assert.Equal(96.28m, resultado.Pasos["carbohidratos"]);
        Assert.Equal(96.28m, resultado.Valor);
        Assert.DoesNotContain("totalComponentes", valores.Keys);
    }
}
