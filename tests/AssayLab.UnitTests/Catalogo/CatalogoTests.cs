using AssayLab.Domain.Catalogo;

namespace AssayLab.UnitTests.Catalogo;

public sealed class CatalogoTests
{
    [Fact]
    public void AnalisisImportadoPermaneceInactivoHastaCompletarFichaTecnica()
    {
        var analisis = Analisis.PendienteDeLista("LAB-01", "Análisis recibido");
        Assert.False(analisis.Activo);
        Assert.Equal(TipoAnalisis.SinClasificar, analisis.Tipo);
        Assert.Throws<InvalidOperationException>(() => analisis.Activar());
        analisis.Actualizar("Análisis recibido", TipoAnalisis.Fisicoquimico,
            "Método confirmado", "mg/L", "Referencia confirmada", false);
        analisis.Activar();
        Assert.True(analisis.Activo);
    }

    [Fact]
    public void AnalisisSinFormula_IndicaValorDirecto()
    {
        var analisis = new Analisis("A-01", "Acidez", TipoAnalisis.Fisicoquimico, "NTE", "mg/L", "0-10", false);
        Assert.False(analisis.TieneFormula);
    }

    [Fact]
    public void ListaPrecio_PuedeDesactivarseConFechaDeCierre()
    {
        var lista = new ListaPrecio("2026", new DateOnly(2026, 1, 1));
        lista.Activar();
        lista.Desactivar(new DateOnly(2026, 6, 30));
        Assert.False(lista.Activa);
        Assert.Equal(new DateOnly(2026, 6, 30), lista.VigenteHasta);
    }

    [Fact]
    public void Precio_NoAceptaValoresNoPositivos()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PrecioAnalisis(Guid.NewGuid(), Guid.NewGuid(), -1));
        Assert.Equal(0, new PrecioAnalisis(Guid.NewGuid(), Guid.NewGuid(), 0).Precio);
    }

    [Fact]
    public void Entidad_NoAceptaTextoVacio()
    {
        Assert.Throws<ArgumentException>(() => new ListaPrecio(" ", new DateOnly(2026, 1, 1)));
    }
}
