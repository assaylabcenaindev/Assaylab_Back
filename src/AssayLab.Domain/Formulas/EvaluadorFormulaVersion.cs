namespace AssayLab.Domain.Formulas;

/// <summary>Evalúa una versión completa, incluidos sus cálculos intermedios en el orden publicado.</summary>
public static class EvaluadorFormulaVersion
{
    public sealed record Resultado(
        decimal Valor, IReadOnlyDictionary<string, decimal> Pasos, decimal ValorPrecisionTrabajo);

    /// <summary>Reconoce un cero provisional de fibra cuando el residuo medido es nulo.</summary>
    public static bool FibraConResiduoNulo(
        FormulaVersion formula, decimal pesoMuestraSeca, decimal pesoPapelResiduo, decimal pesoPapelCeniza) =>
        formula.Expresion == "fibra"
        && formula.CalculosDerivados.Any(x => x.Nombre == "pesoResiduo"
            && x.Expresion == "pesoPapelResiduo - pesoPapelCeniza")
        && pesoMuestraSeca > 0
        && pesoPapelResiduo == pesoPapelCeniza;

    public static decimal Evaluar(
        FormulaVersion formula,
        IReadOnlyDictionary<string, decimal> entradas,
        EvaluadorFormulaDecimal evaluador) => EvaluarConPasos(formula, entradas, evaluador).Valor;

    public static Resultado EvaluarConPasos(
        FormulaVersion formula,
        IReadOnlyDictionary<string, decimal> entradas,
        EvaluadorFormulaDecimal evaluador)
    {
        ArgumentNullException.ThrowIfNull(formula);
        ArgumentNullException.ThrowIfNull(entradas);
        ArgumentNullException.ThrowIfNull(evaluador);

        var valores = new Dictionary<string, decimal>(entradas, StringComparer.Ordinal);
        var permitidos = formula.Variables.Select(x => x.Nombre)
            .Concat(formula.Constantes.Select(x => x.Nombre))
            .Concat(formula.Dependencias.Select(x => x.Nombre))
            .ToList();
        foreach (var constante in formula.Constantes)
            valores[constante.Nombre] = constante.Valor;

        var pasos = new Dictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var calculo in formula.CalculosDerivados.OrderBy(x => x.Orden))
        {
            valores[calculo.Nombre] = evaluador.Evaluar(calculo.Expresion, valores, 12, permitidos);
            pasos[calculo.Nombre] = valores[calculo.Nombre];
            permitidos.Add(calculo.Nombre);
        }

        return new Resultado(
            evaluador.Evaluar(formula.Expresion, valores, formula.EscalaResultado, permitidos),
            pasos,
            evaluador.Evaluar(formula.Expresion, valores, 12, permitidos));
    }
}
