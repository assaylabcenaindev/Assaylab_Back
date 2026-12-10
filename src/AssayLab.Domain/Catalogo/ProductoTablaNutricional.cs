using AssayLab.Domain.Formulas;

namespace AssayLab.Domain.Catalogo;

public static class ProductoTablaNutricional
{
    public const string Codigo = "TN";
    public const string Nombre = "Tabla Nutricional";
    public const string Metodo = "Cálculo según Norma INEN 1334-2";
    public const decimal PrecioSinIva = 5m;

    public static bool EsCodigo(string codigo) =>
        string.Equals(codigo, Codigo, StringComparison.OrdinalIgnoreCase);

    public static bool EsSoloCotizacion(string codigo, bool marcaCongelada) =>
        marcaCongelada || EsCodigo(codigo);

    public static FormulaVersion CrearFormula(Guid analisisId, int numeroVersion, DateTime ahoraUtc)
    {
        var formula = FormulaVersion.CrearResultadoDirecto(analisisId, numeroVersion, "N/A", ahoraUtc, nombre: Nombre);
        formula.Documentar(Metodo, null, soloCotizacion: true);
        return formula;
    }
}
