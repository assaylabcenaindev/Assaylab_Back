using System.Text.RegularExpressions;
using AssayLab.Domain.Common;

namespace AssayLab.Domain.Formulas;

public enum EstadoFormula
{
    Borrador,
    Validada,
    Aprobada,
    Activa,
    Retirada,
}

public enum TipoVariableFormula
{
    Decimal,
    Entero,
    Texto,
}

public enum TipoConfiguracionFormula
{
    Formula,
    ResultadoDirecto,
    // Se conserva únicamente para interpretar versiones históricas creadas antes
    // de que el laboratorio aclarara que el valor se captura por cada orden.
    ValorConstante,
}

public sealed record VariableFormulaEntrada(string Nombre, string Etiqueta, string Unidad, TipoVariableFormula Tipo);
public sealed record ConstanteFormulaEntrada(string Nombre, string Etiqueta, string Unidad, decimal Valor);
public sealed record DependenciaFormulaEntrada(Guid AnalisisId, string Nombre, string Etiqueta, string Unidad);
public sealed record CalculoDerivadoFormulaEntrada(string Nombre, string Etiqueta, string Unidad, string Expresion, bool EsResultado = false);

[Auditable]
public sealed class FormulaVersion : Entidad
{
    private static readonly Regex NombreVariableValido = new(
        "^[A-Za-z][A-Za-z0-9_]{0,49}$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    private FormulaVersion() { }

    public static FormulaVersion CrearResultadoDirecto(
        Guid analisisId,
        int numeroVersion,
        string unidadResultado,
        DateTime ahoraUtc,
        Guid? varianteId = null,
        TipoVariableFormula tipoResultado = TipoVariableFormula.Decimal,
        string? nombre = null)
    {
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahoraUtc));

        var formula = new FormulaVersion(
            analisisId,
            numeroVersion,
            "resultado",
            unidadResultado,
            12,
            [new VariableFormulaEntrada(
                "resultado",
                "Resultado obtenido",
                unidadResultado,
                tipoResultado)],
            varianteId: varianteId,
            nombre: nombre)
        {
            Estado = EstadoFormula.Activa,
            VigenteDesde = ahoraUtc,
        };
        return formula;
    }

    public static FormulaVersion CrearValorConstante(
        Guid analisisId,
        int numeroVersion,
        decimal valor,
        string unidadResultado,
        DateTime ahoraUtc,
        Guid? varianteId = null)
    {
        if (analisisId == Guid.Empty) throw new ArgumentException("El análisis es obligatorio.", nameof(analisisId));
        if (numeroVersion <= 0) throw new ArgumentOutOfRangeException(nameof(numeroVersion));
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahoraUtc));

        var formula = new FormulaVersion
        {
            AnalisisId = analisisId,
            NumeroVersion = numeroVersion,
            Expresion = valor.ToString(System.Globalization.CultureInfo.InvariantCulture),
            UnidadResultado = Requerido(unidadResultado, nameof(unidadResultado), 50),
            EscalaResultado = ObtenerEscala(valor),
            Estado = EstadoFormula.Activa,
            VigenteDesde = ahoraUtc,
        };
        formula.VarianteId = varianteId is null || varianteId == Guid.Empty ? formula.Id : varianteId.Value;
        return formula;
    }

    public FormulaVersion(
        Guid analisisId,
        int numeroVersion,
        string expresion,
        string unidadResultado,
        int escalaResultado,
        IEnumerable<VariableFormulaEntrada> variables,
        IEnumerable<ConstanteFormulaEntrada>? constantes = null,
        IEnumerable<DependenciaFormulaEntrada>? dependencias = null,
        IEnumerable<CalculoDerivadoFormulaEntrada>? calculosDerivados = null,
        Guid? varianteId = null,
        string? nombre = null)
    {
        if (analisisId == Guid.Empty) throw new ArgumentException("El análisis es obligatorio.", nameof(analisisId));
        if (numeroVersion <= 0) throw new ArgumentOutOfRangeException(nameof(numeroVersion));
        if (escalaResultado is < 0 or > 12)
            throw new ArgumentOutOfRangeException(nameof(escalaResultado), "La escala debe estar entre 0 y 12.");

        AnalisisId = analisisId;
        VarianteId = varianteId is null || varianteId == Guid.Empty ? Id : varianteId.Value;
        NumeroVersion = numeroVersion;
        Nombre = Limpiar(nombre, 200);
        Expresion = Requerido(expresion, nameof(expresion), 2000);
        UnidadResultado = Requerido(unidadResultado, nameof(unidadResultado), 50);
        EscalaResultado = escalaResultado;
        Estado = EstadoFormula.Borrador;

        ArgumentNullException.ThrowIfNull(variables);
        var definiciones = variables.ToArray();
        if (definiciones.Length > 32)
            throw new ArgumentException("La fórmula admite hasta 32 variables.", nameof(variables));
        if (definiciones.Select(x => x.Nombre.Trim()).Distinct(StringComparer.Ordinal).Count() != definiciones.Length)
            throw new ArgumentException("Los nombres de variable no se pueden repetir.", nameof(variables));

        for (var indice = 0; indice < definiciones.Length; indice++)
        {
            var variable = definiciones[indice];
            if (!NombreVariableValido.IsMatch(variable.Nombre.Trim()))
                throw new ArgumentException("Cada variable debe iniciar con una letra y contener solo letras ASCII, números o guion bajo.", nameof(variables));
            Variables.Add(new FormulaVariable(Id, variable.Nombre, variable.Etiqueta, variable.Unidad, variable.Tipo, indice));
        }

        var constantesDefinidas = constantes?.ToArray() ?? [];
        if (constantesDefinidas.Length > 32)
            throw new ArgumentException("La fórmula admite hasta 32 constantes.", nameof(constantes));
        for (var indice = 0; indice < constantesDefinidas.Length; indice++)
        {
            var constante = constantesDefinidas[indice];
            ValidarNombre(constante.Nombre, nameof(constantes));
            Constantes.Add(new FormulaConstante(
                Id, constante.Nombre, constante.Etiqueta, constante.Unidad, constante.Valor, indice));
        }

        var dependenciasDefinidas = dependencias?.ToArray() ?? [];
        if (definiciones.Length == 0 && dependenciasDefinidas.Length == 0)
            throw new ArgumentException("La fórmula debe declarar al menos una variable o dependencia.", nameof(variables));
        if (dependenciasDefinidas.Length > 32)
            throw new ArgumentException("La fórmula admite hasta 32 dependencias.", nameof(dependencias));
        if (dependenciasDefinidas.Any(x => x.AnalisisId == Guid.Empty || x.AnalisisId == analisisId))
            throw new ArgumentException("Cada dependencia debe apuntar a otro análisis.", nameof(dependencias));
        if (dependenciasDefinidas.Select(x => x.AnalisisId).Distinct().Count() != dependenciasDefinidas.Length)
            throw new ArgumentException("No se puede repetir el análisis dependiente.", nameof(dependencias));
        for (var indice = 0; indice < dependenciasDefinidas.Length; indice++)
        {
            var dependencia = dependenciasDefinidas[indice];
            ValidarNombre(dependencia.Nombre, nameof(dependencias));
            Dependencias.Add(new FormulaDependencia(
                Id, dependencia.AnalisisId, dependencia.Nombre, dependencia.Etiqueta, dependencia.Unidad, indice));
        }

        var calculosDefinidos = calculosDerivados?.ToArray() ?? [];
        if (calculosDefinidos.Length > 64)
            throw new ArgumentException("La fórmula admite hasta 64 cálculos intermedios.", nameof(calculosDerivados));
        for (var indice = 0; indice < calculosDefinidos.Length; indice++)
        {
            var calculo = calculosDefinidos[indice];
            ValidarNombre(calculo.Nombre, nameof(calculosDerivados));
            CalculosDerivados.Add(new FormulaCalculoDerivado(
                Id, calculo.Nombre, calculo.Etiqueta, calculo.Unidad, calculo.Expresion, indice, calculo.EsResultado));
        }

        var nombres = Variables.Select(x => x.Nombre)
            .Concat(Constantes.Select(x => x.Nombre))
            .Concat(Dependencias.Select(x => x.Nombre))
            .Concat(CalculosDerivados.Select(x => x.Nombre))
            .ToArray();
        if (nombres.Distinct(StringComparer.Ordinal).Count() != nombres.Length)
            throw new ArgumentException("Los nombres de variables, constantes y dependencias no se pueden repetir.");
    }

    public Guid AnalisisId { get; private set; }
    public Guid VarianteId { get; private set; }
    public int NumeroVersion { get; private set; }
    public string? Nombre { get; private set; }
    public string Expresion { get; private set; } = null!;
    public string UnidadResultado { get; private set; } = null!;
    public int EscalaResultado { get; private set; }
    public EstadoFormula Estado { get; private set; }
    public DateTime? VigenteDesde { get; private set; }
    public DateTime? VigenteHasta { get; private set; }
    public DateTime? ValidadaEn { get; private set; }
    public DateTime? AprobadaEn { get; private set; }
    public Guid? AprobadaPorId { get; private set; }
    public ICollection<FormulaVariable> Variables { get; } = [];
    public ICollection<FormulaConstante> Constantes { get; } = [];
    public ICollection<FormulaDependencia> Dependencias { get; } = [];
    public ICollection<FormulaCalculoDerivado> CalculosDerivados { get; } = [];
    public ICollection<CasoPruebaFormula> CasosPrueba { get; } = [];

    public bool EsValorConstante() =>
        Variables.Count == 0
        && Constantes.Count == 0
        && Dependencias.Count == 0
        && CalculosDerivados.Count == 0
        && CasosPrueba.Count == 0
        && decimal.TryParse(
            Expresion,
            System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,
            out _);

    public bool EsResultadoDirecto() =>
        string.Equals(Expresion, "resultado", StringComparison.Ordinal)
        && Variables.Count >= 1
        && Constantes.Count == 0
        && Dependencias.Count == 0
        && CalculosDerivados.Count == 0;

    public void Validar(DateTime ahoraUtc)
    {
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahoraUtc));
        if (Estado != EstadoFormula.Borrador) throw new InvalidOperationException("Solo una fórmula en borrador se puede validar.");
        if (CasosPrueba.Count == 0) throw new InvalidOperationException("Agregue al menos un caso de prueba antes de validar la fórmula.");
        Estado = EstadoFormula.Validada;
        ValidadaEn = ahoraUtc;
    }

    public void Aprobar(Guid usuarioId, DateTime ahoraUtc)
    {
        if (usuarioId == Guid.Empty) throw new ArgumentException("El usuario aprobador es obligatorio.", nameof(usuarioId));
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahoraUtc));
        if (Estado != EstadoFormula.Validada) throw new InvalidOperationException("Solo una fórmula validada se puede aprobar.");
        Estado = EstadoFormula.Aprobada;
        AprobadaPorId = usuarioId;
        AprobadaEn = ahoraUtc;
    }

    public void Activar(DateTime ahoraUtc)
    {
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahoraUtc));
        if (Estado != EstadoFormula.Aprobada) throw new InvalidOperationException("Solo una fórmula aprobada se puede activar.");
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

    private static string? Limpiar(string? valor, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.", nameof(valor));
        return limpio;
    }

    private static void ValidarNombre(string nombre, string parametro)
    {
        if (!NombreVariableValido.IsMatch(nombre?.Trim() ?? string.Empty))
            throw new ArgumentException("Cada nombre debe iniciar con una letra y contener solo letras ASCII, números o guion bajo.", parametro);
    }

    private static int ObtenerEscala(decimal valor)
    {
        var escala = (decimal.GetBits(valor)[3] >> 16) & 0x7F;
        return Math.Min(escala, 12);
    }
}

[Auditable]
public sealed class FormulaCalculoDerivado : Entidad
{
    private FormulaCalculoDerivado() { }

    internal FormulaCalculoDerivado(
        Guid formulaVersionId,
        string nombre,
        string etiqueta,
        string unidad,
        string expresion,
        int orden,
        bool esResultado = false)
    {
        FormulaVersionId = formulaVersionId;
        Nombre = Requerido(nombre, nameof(nombre), 50);
        Etiqueta = Requerido(etiqueta, nameof(etiqueta), 100);
        Unidad = Limpiar(unidad, 50) ?? string.Empty;
        Expresion = Requerido(expresion, nameof(expresion), 2000);
        Orden = orden;
        EsResultado = esResultado;
    }

    public Guid FormulaVersionId { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string Etiqueta { get; private set; } = null!;
    public string Unidad { get; private set; } = null!;
    public string Expresion { get; private set; } = null!;
    public int Orden { get; private set; }
    public bool EsResultado { get; private set; }
    public FormulaVersion FormulaVersion { get; private set; } = null!;

    private static string Requerido(string? valor, string nombre, int maximo) =>
        Limpiar(valor, maximo) ?? throw new ArgumentException("El valor es obligatorio.", nombre);
    private static string? Limpiar(string? valor, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.");
        return limpio;
    }
}

[Auditable]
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

[Auditable]
public sealed class FormulaConstante : Entidad
{
    private FormulaConstante() { }

    internal FormulaConstante(
        Guid formulaVersionId,
        string nombre,
        string etiqueta,
        string unidad,
        decimal valor,
        int orden)
    {
        FormulaVersionId = formulaVersionId;
        Nombre = Requerido(nombre, nameof(nombre), 50);
        Etiqueta = Requerido(etiqueta, nameof(etiqueta), 100);
        Unidad = Limpiar(unidad, 50) ?? string.Empty;
        Valor = valor;
        Orden = orden;
    }

    public Guid FormulaVersionId { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string Etiqueta { get; private set; } = null!;
    public string Unidad { get; private set; } = null!;
    public decimal Valor { get; private set; }
    public int Orden { get; private set; }
    public FormulaVersion FormulaVersion { get; private set; } = null!;

    private static string Requerido(string? valor, string nombre, int maximo) =>
        Limpiar(valor, maximo) ?? throw new ArgumentException("El valor es obligatorio.", nombre);
    private static string? Limpiar(string? valor, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.");
        return limpio;
    }
}

[Auditable]
public sealed class FormulaDependencia : Entidad
{
    private FormulaDependencia() { }

    internal FormulaDependencia(
        Guid formulaVersionId,
        Guid analisisId,
        string nombre,
        string etiqueta,
        string unidad,
        int orden)
    {
        FormulaVersionId = formulaVersionId;
        AnalisisId = analisisId;
        Nombre = Requerido(nombre, nameof(nombre), 50);
        Etiqueta = Requerido(etiqueta, nameof(etiqueta), 100);
        Unidad = Limpiar(unidad, 50) ?? string.Empty;
        Orden = orden;
    }

    public Guid FormulaVersionId { get; private set; }
    public Guid AnalisisId { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string Etiqueta { get; private set; } = null!;
    public string Unidad { get; private set; } = null!;
    public int Orden { get; private set; }
    public FormulaVersion FormulaVersion { get; private set; } = null!;

    private static string Requerido(string? valor, string nombre, int maximo) =>
        Limpiar(valor, maximo) ?? throw new ArgumentException("El valor es obligatorio.", nombre);
    private static string? Limpiar(string? valor, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.");
        return limpio;
    }
}

[Auditable]
public sealed class CasoPruebaFormula : Entidad
{
    private CasoPruebaFormula() { }

    public CasoPruebaFormula(
        Guid formulaVersionId,
        string nombre,
        string valoresJson,
        decimal resultadoEsperado,
        decimal tolerancia)
    {
        if (formulaVersionId == Guid.Empty) throw new ArgumentException("La fórmula es obligatoria.", nameof(formulaVersionId));
        if (tolerancia < 0) throw new ArgumentOutOfRangeException(nameof(tolerancia));
        FormulaVersionId = formulaVersionId;
        Nombre = string.IsNullOrWhiteSpace(nombre) ? throw new ArgumentException("El nombre es obligatorio.", nameof(nombre)) : nombre.Trim();
        if (Nombre.Length > 150) throw new ArgumentException("El nombre admite hasta 150 caracteres.", nameof(nombre));
        ValoresJson = string.IsNullOrWhiteSpace(valoresJson) ? throw new ArgumentException("Los valores son obligatorios.", nameof(valoresJson)) : valoresJson;
        ResultadoEsperado = resultadoEsperado;
        Tolerancia = tolerancia;
    }

    public Guid FormulaVersionId { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string ValoresJson { get; private set; } = null!;
    public decimal ResultadoEsperado { get; private set; }
    public decimal Tolerancia { get; private set; }
    public FormulaVersion FormulaVersion { get; private set; } = null!;
}
