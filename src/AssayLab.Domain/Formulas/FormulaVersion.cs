using System.Text.RegularExpressions;
using AssayLab.Domain.Common;

namespace AssayLab.Domain.Formulas;

public enum EstadoFormula
{
    Borrador,
    Activa,
    Retirada,
}

public enum TipoVariableFormula
{
    Decimal,
    Entero,
}

public sealed record VariableFormulaEntrada(string Nombre, string Etiqueta, string Unidad, TipoVariableFormula Tipo);

[Auditable]
public sealed class FormulaVersion : Entidad
{
    private static readonly Regex NombreVariableValido = new(
        "^[A-Za-z][A-Za-z0-9_]{0,49}$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    private FormulaVersion() { }

    public FormulaVersion(
        Guid analisisId,
        int numeroVersion,
        string expresion,
        string unidadResultado,
        int escalaResultado,
        IEnumerable<VariableFormulaEntrada> variables,
        bool esPrototipo = true)
    {
        if (analisisId == Guid.Empty) throw new ArgumentException("El análisis es obligatorio.", nameof(analisisId));
        if (numeroVersion <= 0) throw new ArgumentOutOfRangeException(nameof(numeroVersion));
        if (escalaResultado is < 0 or > 12)
            throw new ArgumentOutOfRangeException(nameof(escalaResultado), "La escala debe estar entre 0 y 12.");

        AnalisisId = analisisId;
        NumeroVersion = numeroVersion;
        Expresion = Requerido(expresion, nameof(expresion), 2000);
        UnidadResultado = Requerido(unidadResultado, nameof(unidadResultado), 50);
        EscalaResultado = escalaResultado;
        Estado = EstadoFormula.Borrador;
        EsPrototipo = esPrototipo;

        ArgumentNullException.ThrowIfNull(variables);
        var definiciones = variables.ToArray();
        if (definiciones.Length is < 1 or > 32)
            throw new ArgumentException("La fórmula debe declarar entre 1 y 32 variables.", nameof(variables));
        if (definiciones.Select(x => x.Nombre.Trim()).Distinct(StringComparer.Ordinal).Count() != definiciones.Length)
            throw new ArgumentException("Los nombres de variable no se pueden repetir.", nameof(variables));

        for (var indice = 0; indice < definiciones.Length; indice++)
        {
            var variable = definiciones[indice];
            if (!NombreVariableValido.IsMatch(variable.Nombre.Trim()))
                throw new ArgumentException("Cada variable debe iniciar con una letra y contener solo letras ASCII, números o guion bajo.", nameof(variables));
            Variables.Add(new FormulaVariable(Id, variable.Nombre, variable.Etiqueta, variable.Unidad, variable.Tipo, indice));
        }
    }

    public Guid AnalisisId { get; private set; }
    public int NumeroVersion { get; private set; }
    public string Expresion { get; private set; } = null!;
    public string UnidadResultado { get; private set; } = null!;
    public int EscalaResultado { get; private set; }
    public EstadoFormula Estado { get; private set; }
    public DateTime? VigenteDesde { get; private set; }
    public DateTime? VigenteHasta { get; private set; }
    public bool EsPrototipo { get; private set; }
    public ICollection<FormulaVariable> Variables { get; } = [];

    public void Activar(DateTime ahoraUtc)
    {
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahoraUtc));
        if (Estado != EstadoFormula.Borrador) throw new InvalidOperationException("Solo una fórmula en borrador se puede activar.");
        Estado = EstadoFormula.Activa;
        VigenteDesde = ahoraUtc;
    }

    public void Retirar(DateTime ahoraUtc)
    {
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahoraUtc));
        if (Estado != EstadoFormula.Activa) throw new InvalidOperationException("Solo una fórmula activa se puede retirar.");
        if (VigenteDesde is null || ahoraUtc < VigenteDesde)
            throw new ArgumentException("La fecha de retiro no puede preceder a la activación.", nameof(ahoraUtc));
        Estado = EstadoFormula.Retirada;
        VigenteHasta = ahoraUtc;
    }

    private static string Requerido(string? valor, string nombre, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) throw new ArgumentException("El valor es obligatorio.", nombre);
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.", nombre);
        return limpio;
    }
}

public sealed class FormulaVariable : Entidad
{
    private FormulaVariable() { }

    internal FormulaVariable(Guid formulaVersionId, string nombre, string etiqueta, string unidad, TipoVariableFormula tipo, int orden)
    {
        FormulaVersionId = formulaVersionId;
        Nombre = nombre.Trim();
        Etiqueta = string.IsNullOrWhiteSpace(etiqueta)
            ? throw new ArgumentException("La etiqueta es obligatoria.", nameof(etiqueta))
            : etiqueta.Trim();
        if (Etiqueta.Length > 100) throw new ArgumentException("La etiqueta admite hasta 100 caracteres.", nameof(etiqueta));
        Unidad = string.IsNullOrWhiteSpace(unidad)
            ? throw new ArgumentException("La unidad es obligatoria.", nameof(unidad))
            : unidad.Trim();
        if (Unidad.Length > 50) throw new ArgumentException("La unidad admite hasta 50 caracteres.", nameof(unidad));
        Tipo = tipo;
        Orden = orden;
    }

    public Guid FormulaVersionId { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string Etiqueta { get; private set; } = null!;
    public string Unidad { get; private set; } = null!;
    public TipoVariableFormula Tipo { get; private set; }
    public int Orden { get; private set; }
    public FormulaVersion FormulaVersion { get; private set; } = null!;
}
