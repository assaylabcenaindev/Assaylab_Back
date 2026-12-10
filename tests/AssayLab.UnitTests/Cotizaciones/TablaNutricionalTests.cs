using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Cotizaciones;

namespace AssayLab.UnitTests.Cotizaciones;

public sealed class TablaNutricionalTests
{
    [Fact]
    public void TN_CreaFormulaDirectaDocumentadaSinUnidadNiLimite()
    {
        var formula = ProductoTablaNutricional.CrearFormula(Guid.NewGuid(), 1, DateTime.UtcNow);
        Assert.Equal("TN", ProductoTablaNutricional.Codigo);
        Assert.Equal("Tabla Nutricional", formula.Nombre);
        Assert.Equal("Cálculo según Norma INEN 1334-2", formula.MetodoNorma);
        Assert.True(formula.EsResultadoDirecto());
        Assert.True(formula.SoloCotizacion);
        Assert.Equal("", formula.UnidadResultado);
        Assert.Null(formula.LimiteCuantificacion);
        Assert.Equal(5m, ProductoTablaNutricional.PrecioSinIva);
    }

    [Theory]
    [InlineData("TN", false, true)]
    [InlineData("tn", false, true)]
    [InlineData("TN", true, true)]
    [InlineData("TNFDA", false, false)]
    [InlineData("OTRO", true, true)]
    [InlineData("HUMEDAD", false, false)]
    public void FiltroLaboratorio_ExcluyeTNSinDependerDeUnaMarcaLegada(string codigo, bool marca, bool esperado) =>
        Assert.Equal(esperado, ProductoTablaNutricional.EsSoloCotizacion(codigo, marca));

    [Fact]
    public void SustitucionComercial_ConservaOtrosItemsImportesYOrden_EsIdempotente()
    {
        var anteriorId = Guid.NewGuid();
        var destino = Guid.NewGuid();
        var c = Crear(anteriorId);
        var tecnica = c.Lineas.Single(l => l.Codigo == "ENSAYO");
        var total = c.Total;
        var reemplazo = new LineaCotizacionEntrada(destino, "TN", ProductoTablaNutricional.Nombre,
            ProductoTablaNutricional.Metodo, "", 1, 5, Guid.NewGuid(), null, true);
        Assert.True(c.SustituirServicioComercial(anteriorId, reemplazo));
        Assert.Same(tecnica, c.Lineas.Single(l => l.Codigo == "ENSAYO"));
        Assert.Equal(total, c.Total);
        Assert.Equal(2, c.Lineas.Count);
        var tn = c.Lineas.Single(l => l.Codigo == "TN");
        Assert.Equal(1, tn.Orden);
        Assert.True(tn.SoloCotizacion);
        Assert.Null(tn.Unidad);
        Assert.False(c.SustituirServicioComercial(anteriorId, reemplazo));
    }

    [Fact]
    public void SustitucionComercial_NoReescribeEmitidosNiCambiaPrecios()
    {
        var origenId = Guid.NewGuid();
        var c = Crear(origenId);
        var reemplazo = new LineaCotizacionEntrada(Guid.NewGuid(), "TN", ProductoTablaNutricional.Nombre,
            ProductoTablaNutricional.Metodo, "", 1, 6, Guid.NewGuid(), null, true);
        Assert.Throws<ArgumentException>(() => c.SustituirServicioComercial(origenId, reemplazo));
        c.Emitir("prueba-inmutable", Guid.NewGuid(), DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => c.SustituirServicioComercial(origenId, reemplazo));
        Assert.Contains(c.Lineas, l => l.AnalisisId == origenId);
    }

    private static Cotizacion Crear(Guid anteriorId) => new(Guid.NewGuid(), "SINTETICO-1", 1,
        new DatosClienteCotizacion("0999999999001", "Sintético", null, null, null, null),
        [
            new(Guid.NewGuid(), "ENSAYO", "Ensayo sintético", "Método", "%", 1, 10),
            new(anteriorId, "TAB-NUT", "Tabla Nutricional", "Método", "", 1, 5, Guid.NewGuid(), null, true),
        ], porcentajeImpuesto: 15);
}
