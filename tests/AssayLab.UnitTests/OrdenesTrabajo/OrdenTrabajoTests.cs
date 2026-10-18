using AssayLab.Domain.OrdenesTrabajo;

namespace AssayLab.UnitTests.OrdenesTrabajo;

public sealed class OrdenTrabajoTests
{
    [Fact]
    public void Crear_CongelaDetalleYQuedaPendiente()
    {
        var muestraId = Guid.NewGuid();
        var analisisId = Guid.NewGuid();

        var orden = new OrdenTrabajo(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "2026-00001",
            [new AnalisisOrdenTrabajoEntrada(
                muestraId, " Muestra A ", analisisId, " ANA-01 ", " Humedad ", " INEN 1 ", " % ")]);

        Assert.Equal(EstadoOrdenTrabajo.Pendiente, orden.Estado);
        Assert.Equal(PrioridadOrdenTrabajo.Normal, orden.Prioridad);
        var detalle = Assert.Single(orden.Analisis);
        Assert.Equal(EstadoOrdenTrabajoAnalisis.Pendiente, detalle.Estado);
        Assert.Equal("Muestra A", detalle.MuestraNombre);
        Assert.Equal("ANA-01", detalle.CodigoAnalisis);
        Assert.Equal("Humedad", detalle.DescripcionAnalisis);
        Assert.Equal("INEN 1", detalle.MetodoNorma);
        Assert.Equal("%", detalle.Unidad);
    }

    [Fact]
    public void Crear_RechazaOrdenVaciaODetalleDuplicado()
    {
        Assert.Throws<ArgumentException>(() => new OrdenTrabajo(
            Guid.NewGuid(), Guid.NewGuid(), "2026-00001", []));

        var muestraId = Guid.NewGuid();
        var analisisId = Guid.NewGuid();
        var detalle = new AnalisisOrdenTrabajoEntrada(
            muestraId, "Muestra", analisisId, "ANA", "Análisis", null, null);
        Assert.Throws<ArgumentException>(() => new OrdenTrabajo(
            Guid.NewGuid(), Guid.NewGuid(), "2026-00001", [detalle, detalle]));
    }
}
