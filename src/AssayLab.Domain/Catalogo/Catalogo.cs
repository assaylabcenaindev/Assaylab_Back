using AssayLab.Domain.Common;

namespace AssayLab.Domain.Catalogo;

public enum TipoAnalisis { Fisicoquimico, Microbiologico, SinClasificar }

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

public sealed class Analisis : Entidad
{
    private Analisis() { }
    public Analisis(string codigo, string nombre, TipoAnalisis tipo, string metodoNorma, string unidad, string referencia, bool tieneFormula)
    { Codigo = Requerido(codigo, nameof(codigo)); Nombre = Requerido(nombre, nameof(nombre)); Tipo = tipo; MetodoNorma = Requerido(metodoNorma, nameof(metodoNorma)); Unidad = Requerido(unidad, nameof(unidad)); Referencia = Requerido(referencia, nameof(referencia)); TieneFormula = tieneFormula; }
    public static Analisis PendienteDeLista(string codigo, string nombre) => new()
    {
        Codigo = Requerido(codigo, nameof(codigo)),
        Nombre = Requerido(nombre, nameof(nombre)),
        Tipo = TipoAnalisis.SinClasificar,
        MetodoNorma = string.Empty,
        Unidad = string.Empty,
        Referencia = string.Empty,
        TieneFormula = false,
        Activo = false,
    };
    public string Codigo { get; private set; } = null!;
    public string Nombre { get; private set; } = null!;
    public TipoAnalisis Tipo { get; private set; }
    public string MetodoNorma { get; private set; } = null!;
    public string Unidad { get; private set; } = null!;
    public string Referencia { get; private set; } = null!;
    public bool TieneFormula { get; private set; }
    public bool Activo { get; private set; } = true;
    public ICollection<CasoEstudioAnalisis> CasosEstudio { get; } = [];
    public ICollection<PrecioAnalisis> Precios { get; } = [];
    public void Desactivar() => Activo = false;
    public void Activar()
    {
        if (Tipo == TipoAnalisis.SinClasificar || string.IsNullOrWhiteSpace(MetodoNorma)
            || string.IsNullOrWhiteSpace(Unidad) || string.IsNullOrWhiteSpace(Referencia))
            throw new InvalidOperationException("Completa tipo, método, unidad y referencia antes de activar el análisis.");
        Activo = true;
    }
    public void Actualizar(string nombre, TipoAnalisis tipo, string metodoNorma, string unidad, string referencia, bool tieneFormula)
    { Nombre = Requerido(nombre, nameof(nombre)); Tipo = tipo; MetodoNorma = Requerido(metodoNorma, nameof(metodoNorma)); Unidad = Requerido(unidad, nameof(unidad)); Referencia = Requerido(referencia, nameof(referencia)); TieneFormula = tieneFormula; }
    private static string Requerido(string valor, string nombre) => string.IsNullOrWhiteSpace(valor) ? throw new ArgumentException("El valor es obligatorio.", nombre) : valor.Trim();
}

public sealed class CasoEstudioAnalisis : Entidad
{
    private CasoEstudioAnalisis() { }
    public CasoEstudioAnalisis(Guid casoEstudioId, Guid analisisId) { CasoEstudioId = casoEstudioId; AnalisisId = analisisId; }
    public Guid CasoEstudioId { get; private set; }
    public Guid AnalisisId { get; private set; }
    public CasoEstudio CasoEstudio { get; private set; } = null!;
    public Analisis Analisis { get; private set; } = null!;
}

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
