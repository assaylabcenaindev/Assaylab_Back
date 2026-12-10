using System.Text.Json;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Common;
using AssayLab.Domain.OrdenesTrabajo;

namespace AssayLab.Domain.Resultados;

public enum EstadoResultadoAnalisis
{
    Pendiente,
    EnProceso,
    Completado,
}

public enum TipoCampoResultado
{
    Decimal,
    Entero,
    Texto,
}

public sealed record DefinicionCampoResultado(
    string Clave,
    string Etiqueta,
    string Unidad,
    TipoCampoResultado Tipo,
    int Orden);

public sealed record PresentacionResultado(
    TipoOrigenResultado Origen,
    string? Operador,
    string? Incertidumbre,
    string? Simbolo,
    string? Observacion,
    string? Metodo,
    string? Referencia);

[Auditable]
public sealed class ResultadoAnalisis : Entidad
{
    private ResultadoAnalisis() { }

    public ResultadoAnalisis(Guid ordenTrabajoAnalisisId)
    {
        if (ordenTrabajoAnalisisId == Guid.Empty)
            throw new ArgumentException("El análisis de la orden es obligatorio.", nameof(ordenTrabajoAnalisisId));
        OrdenTrabajoAnalisisId = ordenTrabajoAnalisisId;
        Estado = EstadoResultadoAnalisis.Pendiente;
    }

    public Guid OrdenTrabajoAnalisisId { get; private set; }
    public Guid? FormulaVersionId { get; private set; }
    public EstadoResultadoAnalisis Estado { get; private set; }
    public string? ValorCalculado { get; private set; }
    public string? UnidadResultado { get; private set; }
    public TipoOrigenResultado Origen { get; private set; } = TipoOrigenResultado.Manual;
    public string? Operador { get; private set; }
    public string? Incertidumbre { get; private set; }
    public string? Simbolo { get; private set; }
    public string? Observacion { get; private set; }
    public string? Metodo { get; private set; }
    public string? Referencia { get; private set; }
    public Guid? EditadoPorId { get; private set; }
    public DateTime? EditadoEn { get; private set; }
    public ICollection<ResultadoCampo> Campos { get; } = [];
    public ICollection<CorreccionResultado> Correcciones { get; } = [];
    public OrdenTrabajoAnalisis OrdenTrabajoAnalisis { get; private set; } = null!;

    public string DependenciasSeleccionadasJson { get; private set; } = "{}";

    public void MapearDependencias(IReadOnlyDictionary<string, Guid> seleccionadas)
    {
        if (Estado == EstadoResultadoAnalisis.Completado) throw new InvalidOperationException("El resultado completado no se puede mapear de nuevo.");
        DependenciasSeleccionadasJson = JsonSerializer.Serialize(seleccionadas);
    }

    public void ConfigurarFormula(
        Guid formulaVersionId,
        string unidadResultado,
        IEnumerable<DefinicionCampoResultado> definiciones)
    {
        if (formulaVersionId == Guid.Empty)
            throw new ArgumentException("La versión de fórmula es obligatoria.", nameof(formulaVersionId));
        if (FormulaVersionId is not null && FormulaVersionId != formulaVersionId)
            throw new InvalidOperationException("La versión de fórmula de un resultado iniciado es inmutable.");
        ConfigurarCampos(definiciones);
        FormulaVersionId = formulaVersionId;
        UnidadResultado = Requerido(unidadResultado, nameof(unidadResultado), 50);
    }

    public void ActualizarFormulaPendiente(
        Guid formulaVersionId,
        string unidadResultado,
        IEnumerable<DefinicionCampoResultado> definiciones,
        bool reiniciarMediciones = false)
    {
        if (formulaVersionId == Guid.Empty)
            throw new ArgumentException("La versión de fórmula es obligatoria.", nameof(formulaVersionId));
        if (Estado == EstadoResultadoAnalisis.Completado || ValorCalculado is not null)
            throw new InvalidOperationException("Una fórmula con cálculo iniciado o completado no puede cambiar de versión.");
        var nuevas = definiciones.OrderBy(x => x.Orden).ToArray();
        if (nuevas.Length == 0 || nuevas.Select(x => x.Clave).Distinct(StringComparer.Ordinal).Count() != nuevas.Length)
            throw new ArgumentException("La nueva fórmula debe tener campos únicos.", nameof(definiciones));

        var clavesNuevas = nuevas.Select(x => x.Clave).ToHashSet(StringComparer.Ordinal);
        if (!reiniciarMediciones && Campos.Any(x => !clavesNuevas.Contains(x.Clave) && !string.IsNullOrWhiteSpace(x.Valor)))
            throw new InvalidOperationException("Hay mediciones guardadas en campos que la fórmula nueva no utiliza. Revisa el análisis antes de cambiar la versión.");

        if (reiniciarMediciones) Campos.Clear();
        foreach (var anterior in Campos.Where(x => !clavesNuevas.Contains(x.Clave)).ToArray())
            Campos.Remove(anterior);
        foreach (var definicion in nuevas)
        {
            var campo = Campos.SingleOrDefault(x => x.Clave == definicion.Clave);
            if (campo is null) Campos.Add(new ResultadoCampo(Id, definicion));
            else campo.ActualizarDefinicion(definicion);
        }
        FormulaVersionId = formulaVersionId;
        UnidadResultado = Requerido(unidadResultado, nameof(unidadResultado), 50);
    }

    public void ConfigurarValorConstante(Guid formulaVersionId, string valor, string unidadResultado)
    {
        if (formulaVersionId == Guid.Empty)
            throw new ArgumentException("La variante constante es obligatoria.", nameof(formulaVersionId));
        if (Estado != EstadoResultadoAnalisis.Pendiente || Campos.Count > 0 || FormulaVersionId is not null)
            throw new InvalidOperationException("La variante de un resultado iniciado es inmutable.");
        FormulaVersionId = formulaVersionId;
        ValorCalculado = Requerido(valor, nameof(valor), 200);
        UnidadResultado = Requerido(unidadResultado, nameof(unidadResultado), 50);
        Origen = TipoOrigenResultado.Formula;
    }

    public void ConfigurarDirecto(string unidad, string etiqueta = "Resultado")
    {
        if (FormulaVersionId is not null)
            throw new InvalidOperationException("Un resultado asociado a una fórmula no puede convertirse en directo.");
        ConfigurarCampos([
            new DefinicionCampoResultado("valor", etiqueta, Limpiar(unidad, 50) ?? string.Empty, TipoCampoResultado.Texto, 0),
        ]);
        UnidadResultado = Limpiar(unidad, 50);
    }

    public void Guardar(
        IReadOnlyDictionary<string, string?> valores,
        string? valorCalculado,
        Guid usuarioId,
        DateTime ahoraUtc,
        PresentacionResultado? presentacion = null)
    {
        if (Estado == EstadoResultadoAnalisis.Completado)
            throw new InvalidOperationException("El análisis ya está completado; las correcciones pertenecen al flujo de cierre técnico.");
        if (usuarioId == Guid.Empty) throw new ArgumentException("El usuario editor es obligatorio.", nameof(usuarioId));
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahoraUtc));
        ArgumentNullException.ThrowIfNull(valores);

        var porClave = Campos.ToDictionary(x => x.Clave, StringComparer.Ordinal);
        foreach (var (clave, valor) in valores)
        {
            if (!porClave.TryGetValue(clave, out var campo))
                throw new ArgumentException($"El campo '{clave}' no pertenece al formulario.", nameof(valores));
            campo.ActualizarValor(valor);
        }

        AplicarPresentacion(presentacion);
        ValorCalculado = Limpiar(valorCalculado, 200);
        EditadoPorId = usuarioId;
        EditadoEn = ahoraUtc;
        Estado = EstadoResultadoAnalisis.EnProceso;
    }

    public void Completar(Guid usuarioId, DateTime ahoraUtc,
        IReadOnlySet<string>? dependenciasNoRequeridasParaCero = null)
    {
        if (Estado == EstadoResultadoAnalisis.Completado) return;
        if (dependenciasNoRequeridasParaCero is { Count: > 0 }
            && (FormulaVersionId is null || !decimal.TryParse(ValorCalculado,
                System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture,
                out var cero) || cero != 0m))
            throw new InvalidOperationException("Solo un resultado calculado igual a cero admite dependencias pendientes.");
        if ((Campos.Count == 0 && (FormulaVersionId is null || string.IsNullOrWhiteSpace(ValorCalculado)))
            || Campos.Any(x => string.IsNullOrWhiteSpace(x.Valor)
                && (dependenciasNoRequeridasParaCero is null || !dependenciasNoRequeridasParaCero.Contains(x.Clave))))
            throw new InvalidOperationException("Todos los campos del análisis deben tener un valor antes de completarlo.");
        if (FormulaVersionId is not null && string.IsNullOrWhiteSpace(ValorCalculado))
            throw new InvalidOperationException("La fórmula debe calcularse correctamente antes de completar el análisis.");
        if (usuarioId == Guid.Empty) throw new ArgumentException("El usuario editor es obligatorio.", nameof(usuarioId));
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahoraUtc));
        Estado = EstadoResultadoAnalisis.Completado;
        EditadoPorId = usuarioId;
        EditadoEn = ahoraUtc;
    }

    public CorreccionResultado Corregir(
        IReadOnlyDictionary<string, string?> valores,
        string? valorCalculado,
        string motivo,
        Guid usuarioId,
        DateTime ahoraUtc,
        PresentacionResultado? presentacion = null)
    {
        if (Estado != EstadoResultadoAnalisis.Completado)
            throw new InvalidOperationException("Solo se puede corregir un análisis completado.");
        if (usuarioId == Guid.Empty) throw new ArgumentException("El usuario corrector es obligatorio.", nameof(usuarioId));
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahoraUtc));
        ArgumentNullException.ThrowIfNull(valores);
        var motivoLimpio = Requerido(motivo, nameof(motivo), 1000);

        var porClave = Campos.ToDictionary(x => x.Clave, StringComparer.Ordinal);
        var extras = valores.Keys.Where(x => !porClave.ContainsKey(x)).Order().ToArray();
        if (extras.Length > 0)
            throw new ArgumentException($"Campos no declarados: {string.Join(", ", extras)}.", nameof(valores));
        foreach (var campo in Campos)
        {
            if (!valores.TryGetValue(campo.Clave, out var valor) || string.IsNullOrWhiteSpace(valor))
                throw new ArgumentException($"El campo '{campo.Clave}' requiere un valor para corregir el análisis.", nameof(valores));
        }
        if (FormulaVersionId is not null && string.IsNullOrWhiteSpace(valorCalculado))
            throw new ArgumentException("La fórmula debe calcularse correctamente para registrar una corrección.", nameof(valorCalculado));

        var antesJson = CrearInstantanea(Campos, ValorCalculado, PresentacionActual());
        foreach (var campo in Campos)
            campo.ActualizarValor(valores[campo.Clave]);
        AplicarPresentacion(presentacion);
        ValorCalculado = Limpiar(valorCalculado, 200);
        var despuesJson = CrearInstantanea(Campos, ValorCalculado, PresentacionActual());

        var correccion = new CorreccionResultado(
            Id, antesJson, despuesJson, motivoLimpio, usuarioId, ahoraUtc);
        Correcciones.Add(correccion);
        EditadoPorId = usuarioId;
        EditadoEn = ahoraUtc;
        return correccion;
    }

    private void ConfigurarCampos(IEnumerable<DefinicionCampoResultado> definiciones)
    {
        ArgumentNullException.ThrowIfNull(definiciones);
        var arreglo = definiciones.OrderBy(x => x.Orden).ToArray();
        if (arreglo.Length == 0) throw new ArgumentException("El formulario debe declarar al menos un campo.", nameof(definiciones));
        if (arreglo.Select(x => x.Clave).Distinct(StringComparer.Ordinal).Count() != arreglo.Length)
            throw new ArgumentException("Las claves del formulario no se pueden repetir.", nameof(definiciones));

        if (Campos.Count == 0)
        {
            foreach (var definicion in arreglo)
                Campos.Add(new ResultadoCampo(Id, definicion));
            return;
        }

        var actuales = Campos.OrderBy(x => x.Orden).ToArray();
        if (actuales.Length != arreglo.Length || actuales.Where((campo, indice) =>
                !campo.Coincide(arreglo[indice])).Any())
            throw new InvalidOperationException("La definición de campos de un resultado iniciado es inmutable.");
    }

    private static string Requerido(string? valor, string nombre, int maximo) =>
        Limpiar(valor, maximo) ?? throw new ArgumentException("El valor es obligatorio.", nombre);

    private void AplicarPresentacion(PresentacionResultado? presentacion)
    {
        if (presentacion is null) return;
        var operador = Limpiar(presentacion.Operador, 4);
        if (operador is not null && operador is not ("<" or ">" or "≤" or "≥" or "="))
            throw new ArgumentException("El operador del resultado no es válido.", nameof(presentacion));
        Origen = presentacion.Origen;
        Operador = operador;
        Incertidumbre = Limpiar(presentacion.Incertidumbre, 100);
        Simbolo = Limpiar(presentacion.Simbolo, 50);
        Observacion = Limpiar(presentacion.Observacion, 1000);
        Metodo = Limpiar(presentacion.Metodo, 500);
        // Una cadena vacía es una elección explícita: no usar la referencia del catálogo.
        Referencia = presentacion.Referencia == string.Empty
            ? string.Empty
            : Limpiar(presentacion.Referencia, 500);
    }

    private PresentacionResultado PresentacionActual() => new(
        Origen, Operador, Incertidumbre, Simbolo, Observacion, Metodo, Referencia);

    private static string CrearInstantanea(
        IEnumerable<ResultadoCampo> campos,
        string? valorCalculado,
        PresentacionResultado presentacion) =>
        JsonSerializer.Serialize(new
        {
            valores = campos.OrderBy(x => x.Orden)
                .ToDictionary(x => x.Clave, x => x.Valor, StringComparer.Ordinal),
            valorCalculado,
            presentacion,
        });

    private static string? Limpiar(string? valor, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.");
        return limpio;
    }
}

[Auditable]
public sealed class CorreccionResultado : Entidad
{
    private CorreccionResultado() { }

    internal CorreccionResultado(
        Guid resultadoAnalisisId,
        string antesJson,
        string despuesJson,
        string motivo,
        Guid corregidoPorId,
        DateTime corregidoEn)
    {
        if (resultadoAnalisisId == Guid.Empty)
            throw new ArgumentException("El resultado es obligatorio.", nameof(resultadoAnalisisId));
        if (corregidoPorId == Guid.Empty)
            throw new ArgumentException("El usuario corrector es obligatorio.", nameof(corregidoPorId));
        if (corregidoEn.Kind != DateTimeKind.Utc)
            throw new ArgumentException("La fecha debe usar UTC.", nameof(corregidoEn));
        ResultadoAnalisisId = resultadoAnalisisId;
        AntesJson = antesJson;
        DespuesJson = despuesJson;
        Motivo = motivo;
        CorregidoPorId = corregidoPorId;
        CorregidoEn = corregidoEn;
    }

    public Guid ResultadoAnalisisId { get; private set; }
    public string AntesJson { get; private set; } = null!;
    public string DespuesJson { get; private set; } = null!;
    public string Motivo { get; private set; } = null!;
    public Guid CorregidoPorId { get; private set; }
    public DateTime CorregidoEn { get; private set; }
    public ResultadoAnalisis ResultadoAnalisis { get; private set; } = null!;
}

[Auditable]
public sealed class ResultadoCampo : Entidad
{
    private ResultadoCampo() { }

    internal ResultadoCampo(Guid resultadoAnalisisId, DefinicionCampoResultado definicion)
    {
        if (resultadoAnalisisId == Guid.Empty)
            throw new ArgumentException("El resultado es obligatorio.", nameof(resultadoAnalisisId));
        ResultadoAnalisisId = resultadoAnalisisId;
        Clave = Requerido(definicion.Clave, nameof(definicion.Clave), 50);
        Etiqueta = Requerido(definicion.Etiqueta, nameof(definicion.Etiqueta), 100);
        Unidad = Limpiar(definicion.Unidad, 50) ?? string.Empty;
        Tipo = definicion.Tipo;
        Orden = definicion.Orden;
    }

    public Guid ResultadoAnalisisId { get; private set; }
    public string Clave { get; private set; } = null!;
    public string Etiqueta { get; private set; } = null!;
    public string Unidad { get; private set; } = null!;
    public TipoCampoResultado Tipo { get; private set; }
    public int Orden { get; private set; }
    public string? Valor { get; private set; }
    public ResultadoAnalisis ResultadoAnalisis { get; private set; } = null!;

    internal void ActualizarValor(string? valor) => Valor = Limpiar(valor, 4000);

    internal void ActualizarDefinicion(DefinicionCampoResultado definicion)
    {
        Etiqueta = Requerido(definicion.Etiqueta, nameof(definicion.Etiqueta), 100);
        Unidad = Limpiar(definicion.Unidad, 50) ?? string.Empty;
        Tipo = definicion.Tipo;
        Orden = definicion.Orden;
    }

    internal bool Coincide(DefinicionCampoResultado definicion) =>
        string.Equals(Clave, definicion.Clave, StringComparison.Ordinal)
        && string.Equals(Etiqueta, definicion.Etiqueta.Trim(), StringComparison.Ordinal)
        && string.Equals(Unidad, definicion.Unidad.Trim(), StringComparison.Ordinal)
        && Tipo == definicion.Tipo
        && Orden == definicion.Orden;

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
