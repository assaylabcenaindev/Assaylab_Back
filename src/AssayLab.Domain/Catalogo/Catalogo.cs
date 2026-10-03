using AssayLab.Domain.Common;

namespace AssayLab.Domain.Catalogo;

public enum TipoAnalisis { Fisicoquimico, Microbiologico }

public sealed class CasoEstudio : Entidad
{
    private CasoEstudio() { }
    public CasoEstudio(string codigo, string nombre) { Codigo = codigo; Nombre = nombre; }
    public string Codigo { get; private set; } = null!;
    public string Nombre { get; private set; } = null!;
    public bool Activo { get; private set; } = true;
    public ICollection<CasoEstudioAnalisis> Analisis { get; } = [];
}

public sealed class Analisis : Entidad
{
    private Analisis() { }
    public Analisis(string codigo, string nombre, TipoAnalisis tipo, string metodoNorma, string unidad, string referencia, bool tieneFormula)
    { Codigo = codigo; Nombre = nombre; Tipo = tipo; MetodoNorma = metodoNorma; Unidad = unidad; Referencia = referencia; TieneFormula = tieneFormula; }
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
    public void Actualizar(string nombre, TipoAnalisis tipo, string metodoNorma, string unidad, string referencia, bool tieneFormula)
    { Nombre = nombre; Tipo = tipo; MetodoNorma = metodoNorma; Unidad = unidad; Referencia = referencia; TieneFormula = tieneFormula; }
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
    public ListaPrecio(string nombre, DateOnly vigenteDesde) { Nombre = nombre; VigenteDesde = vigenteDesde; }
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
    public PrecioAnalisis(Guid listaPrecioId, Guid analisisId, decimal precio) { ListaPrecioId = listaPrecioId; AnalisisId = analisisId; Precio = precio; }
    public Guid ListaPrecioId { get; private set; }
    public Guid AnalisisId { get; private set; }
    public decimal Precio { get; private set; }
    public ListaPrecio ListaPrecio { get; private set; } = null!;
    public Analisis Analisis { get; private set; } = null!;
}
