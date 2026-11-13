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
    public void Sodio_CalculaPesoMolecularYMiligramosConUnaEntrada()
    {
        var metodo = typeof(EndpointsFormulas).GetMethod("PlantillasReales", BindingFlags.NonPublic | BindingFlags.Static)!;
        var plantillas = ((IEnumerable)metodo.Invoke(null, null)!).Cast<object>().Select(x => JsonSerializer.SerializeToElement(x)).ToArray();
        Assert.All(plantillas.SelectMany(x => x.GetProperty("CalculosDerivados").EnumerateArray()),
            x => Assert.DoesNotMatch(@"\([A-Z]{1,3}\d+\)", x.GetProperty("Etiqueta").GetString()!));
        var p = plantillas.Single(x => x.GetProperty("Nombre").GetString() == "Sodio desde cloruro de sodio");
        var variables = p.GetProperty("Variables").Deserialize<VariableFormulaEntrada[]>()!;
        var constantes = p.GetProperty("Constantes").Deserialize<ConstanteFormulaEntrada[]>()!;
        Assert.Single(variables);
        Assert.Equal(2, constantes.Length);
        var formula = new FormulaVersion(Guid.NewGuid(), 1, p.GetProperty("Expresion").GetString()!, p.GetProperty("Unidad").GetString()!, 2, variables, constantes,
            calculosDerivados: p.GetProperty("CalculosDerivados").Deserialize<CalculoDerivadoFormulaEntrada[]>()!);
        var resultado = EvaluadorFormulaVersion.EvaluarConPasos(formula,
            new Dictionary<string, decimal> { ["cloruroSodio"] = .0508421052631579m }, new EvaluadorFormulaDecimal());
        Assert.Equal(58.443m, resultado.Pasos["pesoMolecularNaCl"]);
        Assert.InRange(resultado.Pasos["sodioGramos"], .019999999999m, .020000000001m);
        Assert.Equal(20m, resultado.Valor);
    }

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
            // Datos del R2207: las dos columnas iguales siguen siendo dos entradas independientes.
            if (nombre == "Humedad")
                foreach (var replica in new[] { "1", "2" })
                {
                    valores["pesoCaja" + replica] = 36.4461m;
                    valores["pesoMuestra" + replica] = 10.6651m;
                    valores["pesoCajaResiduo" + replica] = 46.9113m;
                }
            if (nombre == "Cenizas")
                foreach (var replica in new[] { "1", "2" })
                {
                    valores["pesoCrisol" + replica] = 40.8705m;
                    valores["pesoMuestra" + replica] = 3.7834m;
                    valores["pesoCrisolResiduo" + replica] = 40.9113m;
                }
            if (nombre == "Grasa total")
            {
                valores["humedad"] = 1.87433779336346m;
                foreach (var replica in new[] { "1", "2" })
                {
                    valores["pesoMuestraSeca" + replica] = 2.5605m;
                    valores["pesoBalon" + replica] = 62.0008m;
                    valores["pesoBalonResiduo" + replica] = 62.0035m;
                }
            }
            var resultado = EvaluadorFormulaVersion.EvaluarConPasos(formula, valores, new EvaluadorFormulaDecimal());
            var esperado = nombre switch { "Humedad" => 1.87m, "Cenizas" => 1.08m, "Grasa total" => .10m, _ => p.GetProperty("Esperado").GetDecimal() };
            Assert.InRange(Math.Abs(resultado.Valor - esperado), 0, .001m);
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
