using AssayLab.Domain.Common;

namespace AssayLab.Domain.Catalogo;

public enum TipoAnalisis { Fisicoquimico, Microbiologico, SinClasificar }

public enum TipoOrigenResultado
{
    Formula,
    Derivado,
    Manual,
    Microbiologia,
    Instrumental,
    Subcontratado,
    PresenciaAusencia,
    Bibliografico,
    Externo,
}

[Auditable]
public sealed class CasoEstudio : Entidad
{
    private CasoEstudio() { }
    public CasoEstudio(string codigo, string nombre) { Codigo = Requerido(codigo, nameof(codigo)); Nombre = Requerido(nombre, nameof(nombre)); }
    public string Codigo { get; private set; } = null!;
    public string Nombre { get; private set; } = null!;
    public bool Activo { get; private set; } = true;
    public ICollection<CasoEstudioAnalisis> Analisis { get; } = [];
    public void Desactivar() => Activo = false;
    private static string Requerido(string valor, string nombre) => string.IsNullOrWhiteSpace(valor) ? throw new ArgumentException("El valor es obligatorio.", nombre) : valor.Trim();
}

[Auditable]
public sealed class Analisis : Entidad
{
    private Analisis() { }
    public Analisis(
        string codigo,
        string nombre,
        TipoAnalisis tipo,
        string metodoNorma,
        string unidad,
        string referencia,
        bool tieneFormula,
        TipoOrigenResultado tipoResultado = TipoOrigenResultado.Manual)
    {
        Codigo = Requerido(codigo, nameof(codigo));
        Nombre = Requerido(nombre, nameof(nombre));
        Tipo = tipo;
        MetodoNorma = Requerido(metodoNorma, nameof(metodoNorma));
        Unidad = Requerido(unidad, nameof(unidad));
        Referencia = Requerido(referencia, nameof(referencia));
        TieneFormula = tieneFormula;
        TipoResultado = NormalizarTipoResultado(tieneFormula, tipoResultado);
    }
    public static Analisis PendienteDeLista(string codigo, string nombre) => new()
    {
        Codigo = Requerido(codigo, nameof(codigo)),
        Nombre = Requerido(nombre, nameof(nombre)),
        Tipo = TipoAnalisis.SinClasificar,
        MetodoNorma = string.Empty,
        Unidad = string.Empty,
        Referencia = string.Empty,
        TieneFormula = false,
        TipoResultado = TipoOrigenResultado.Manual,
        Activo = false,
    };
    public static Analisis CrearBasico(string codigo, string descripcion) => new()
    {
        Codigo = Requerido(codigo, nameof(codigo)),
        Nombre = Requerido(descripcion, nameof(descripcion)),
        Tipo = TipoAnalisis.SinClasificar,
        MetodoNorma = "Por definir",
        Unidad = "Según método",
        Referencia = "Catálogo AssayLab",
        TieneFormula = false,
        TipoResultado = TipoOrigenResultado.Manual,
        Activo = true,
    };
    public string Codigo { get; private set; } = null!;
    public string Nombre { get; private set; } = null!;
    public TipoAnalisis Tipo { get; private set; }
    public string MetodoNorma { get; private set; } = null!;
    public string Unidad { get; private set; } = null!;
    public string Referencia { get; private set; } = null!;
    public bool TieneFormula { get; private set; }
    public TipoOrigenResultado TipoResultado { get; private set; } = TipoOrigenResultado.Manual;
    public bool Activo { get; private set; } = true;
    public ICollection<CasoEstudioAnalisis> CasosEstudio { get; } = [];
    public ICollection<PrecioAnalisis> Precios { get; } = [];
    public void Desactivar() => Activo = false;
    public void ActualizarDatosBasicos(string codigo, string descripcion)
    {
        Codigo = Requerido(codigo, nameof(codigo));
        Nombre = Requerido(descripcion, nameof(descripcion));
    }
    public void IncorporarDesdeListaOficial(string nombre, TipoAnalisis tipoSugerido)
    {
        Nombre = Requerido(nombre, nameof(nombre));
        if (Tipo == TipoAnalisis.SinClasificar) Tipo = tipoSugerido;
        if (string.IsNullOrWhiteSpace(MetodoNorma)) MetodoNorma = "Por confirmar con el laboratorio";
        if (string.IsNullOrWhiteSpace(Unidad)) Unidad = "Según método";
        if (string.IsNullOrWhiteSpace(Referencia)) Referencia = "Lista oficial del laboratorio";
        Activo = true;
    }
    public void Activar()
    {
        if (Tipo == TipoAnalisis.SinClasificar || string.IsNullOrWhiteSpace(MetodoNorma)
            || string.IsNullOrWhiteSpace(Unidad) || string.IsNullOrWhiteSpace(Referencia))
            throw new InvalidOperationException("Completa tipo, método, unidad y referencia antes de activar el análisis.");
        Activo = true;
    }
    public void Actualizar(
        string nombre,
        TipoAnalisis tipo,
        string metodoNorma,
        string unidad,
        string referencia,
        bool tieneFormula,
        TipoOrigenResultado tipoResultado = TipoOrigenResultado.Manual)
    {
        Nombre = Requerido(nombre, nameof(nombre));
        Tipo = tipo;
        MetodoNorma = Requerido(metodoNorma, nameof(metodoNorma));
        Unidad = Requerido(unidad, nameof(unidad));
        Referencia = Requerido(referencia, nameof(referencia));
        TieneFormula = tieneFormula;
        TipoResultado = NormalizarTipoResultado(tieneFormula, tipoResultado);
    }

    private static TipoOrigenResultado NormalizarTipoResultado(bool tieneFormula, TipoOrigenResultado tipoResultado) =>
        tieneFormula && tipoResultado == TipoOrigenResultado.Manual
            ? TipoOrigenResultado.Formula
            : tipoResultado;
    private static string Requerido(string valor, string nombre) => string.IsNullOrWhiteSpace(valor) ? throw new ArgumentException("El valor es obligatorio.", nombre) : valor.Trim();
}

[Auditable]
public sealed class CasoEstudioAnalisis : Entidad
{
    private CasoEstudioAnalisis() { }
    public CasoEstudioAnalisis(Guid casoEstudioId, Guid analisisId) { CasoEstudioId = casoEstudioId; AnalisisId = analisisId; }
    public Guid CasoEstudioId { get; private set; }
    public Guid AnalisisId { get; private set; }
    public CasoEstudio CasoEstudio { get; private set; } = null!;
    public Analisis Analisis { get; private set; } = null!;
}

[Auditable]
public sealed class ListaPrecio : Entidad
{
    private ListaPrecio() { }
    public ListaPrecio(string nombre, DateOnly vigenteDesde) { Nombre = string.IsNullOrWhiteSpace(nombre) ? throw new ArgumentException("El nombre es obligatorio.", nameof(nombre)) : nombre.Trim(); VigenteDesde = vigenteDesde; }
    public string Nombre { get; private set; } = null!;
    public DateOnly VigenteDesde { get; private set; }
    public DateOnly? VigenteHasta { get; private set; }
    public bool Activa { get; private set; }
    public ICollection<PrecioAnalisis> Precios { get; } = [];
    public void Activar() => Activa = true;
    public void Desactivar(DateOnly hasta) { Activa = false; VigenteHasta = hasta; }
}

[Auditable]
public sealed class PrecioAnalisis : Entidad
{
    private PrecioAnalisis() { }
    public PrecioAnalisis(Guid listaPrecioId, Guid analisisId, decimal precio) { if (listaPrecioId == Guid.Empty || analisisId == Guid.Empty) throw new ArgumentException("Las referencias son obligatorias."); if (precio <= 0) throw new ArgumentOutOfRangeException(nameof(precio)); ListaPrecioId = listaPrecioId; AnalisisId = analisisId; Precio = precio; }
    public Guid ListaPrecioId { get; private set; }
    public Guid AnalisisId { get; private set; }
    public decimal Precio { get; private set; }
    public ListaPrecio ListaPrecio { get; private set; } = null!;
    public Analisis Analisis { get; private set; } = null!;
}
