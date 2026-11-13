using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using AssayLab.Api.Formulas;
using AssayLab.Domain.Formulas;

namespace AssayLab.IntegrationTests.Formulas;

public sealed class PlantillasExcelTests
{
    [Fact]
    public void ReplicasYBlanco_RespetanEntradasYResultadosDel4474()
    {
        var metodo = typeof(EndpointsFormulas).GetMethod("PlantillasReales", BindingFlags.NonPublic | BindingFlags.Static)!;
        var plantillas = ((IEnumerable)metodo.Invoke(null, null)!).Cast<object>()
            .Select(x => JsonSerializer.SerializeToElement(x)).ToArray();
        foreach (var (nombre, cantidad) in new[] { ("Humedad", 8), ("Cenizas", 8), ("Proteína", 19), ("Grasa total", 6), ("Fibra cruda", 3), ("Carbohidratos totales", 0), ("Energía", 0) })
        {
            var p = plantillas.Single(x => x.GetProperty("Nombre").GetString() == nombre);
            Assert.Equal(cantidad, p.GetProperty("Variables").GetArrayLength());
            var variables = p.GetProperty("Variables").Deserialize<VariableFormulaEntrada[]>()!;
            var constantes = p.GetProperty("Constantes").Deserialize<ConstanteFormulaEntrada[]>()!;
            var pasos = p.GetProperty("CalculosDerivados").Deserialize<CalculoDerivadoFormulaEntrada[]>()!;
            var dependencias = p.GetProperty("Dependencias").ValueKind == JsonValueKind.Null ? [] : p.GetProperty("Dependencias").EnumerateArray()
                .Select(d => new DependenciaFormulaEntrada(Guid.NewGuid(), d.GetProperty("Nombre").GetString()!, d.GetProperty("Etiqueta").GetString()!, d.GetProperty("Unidad").GetString()!)).ToArray();
            var formula = new FormulaVersion(Guid.NewGuid(), 1, p.GetProperty("Expresion").GetString()!, p.GetProperty("Unidad").GetString()!, 2, variables, constantes, dependencias, pasos);
            var valores = p.GetProperty("Valores").Deserialize<Dictionary<string, string>>()!
                .Where(x => decimal.TryParse(x.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                .ToDictionary(x => x.Key, x => decimal.Parse(x.Value, CultureInfo.InvariantCulture));
            var resultado = EvaluadorFormulaVersion.EvaluarConPasos(formula, valores, new EvaluadorFormulaDecimal());
            Assert.InRange(Math.Abs(resultado.Valor - p.GetProperty("Esperado").GetDecimal()), 0, p.GetProperty("Tolerancia").GetDecimal());
            if (nombre == "Proteína")
            {
                Assert.Equal(.67m, resultado.Valor);
                Assert.Equal(.0085085m, resultado.Pasos["meqBlanco"]);
                Assert.Equal(.11m, Math.Round(resultado.Pasos["nitrogenoPromedio"], 2));
                valores["factorProteina2"] = 6.38m;
                Assert.NotEqual(resultado.Pasos["proteina2"], EvaluadorFormulaVersion.EvaluarConPasos(formula, valores, new EvaluadorFormulaDecimal()).Pasos["proteina2"]);
            }
        }
    }
}
