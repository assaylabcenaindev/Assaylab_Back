using AssayLab.Domain.Cotizaciones;

namespace AssayLab.UnitTests.Cotizaciones;

public sealed class CotizacionTests
{
    [Fact]
    public void Crear_CongelaClienteLineasYTotalesDecimales()
    {
        var analisisId = Guid.NewGuid();
        var cotizacion = CrearCotizacion(analisisId, cantidad: 2m, precio: 10.125m, descuento: 1m, impuesto: 12m);

        Assert.Equal(EstadoCotizacion.Borrador, cotizacion.Estado);
        Assert.Equal("0999999999001", cotizacion.ClienteIdentificacion);
        Assert.Equal("Cliente sintético", cotizacion.ClienteRazonSocial);
        var linea = Assert.Single(cotizacion.Lineas);
        Assert.Equal(analisisId, linea.AnalisisId);
        Assert.Equal(20.25m, linea.Subtotal);
        Assert.Equal(20.25m, cotizacion.Subtotal);
        Assert.Equal(1m, cotizacion.Descuento);
        Assert.Equal(2.31m, cotizacion.Impuesto);
        Assert.Equal(21.56m, cotizacion.Total);
    }

    [Fact]
    public void Actualizar_RechazaAnalisisDuplicados()
    {
        var analisisId = Guid.NewGuid();
        var cotizacion = CrearCotizacion(analisisId);
        var lineas = new[]
        {
            Linea(analisisId, 1m, 5m),
            Linea(analisisId, 2m, 5m),
        };

        var error = Assert.Throws<ArgumentException>(() => cotizacion.Actualizar(lineas, 0m, 0m, null, null));
        Assert.Contains("repetir", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Emitir_EsIdempotenteConLaMismaClaveEInmutable()
    {
        var cotizacion = CrearCotizacion(Guid.NewGuid());
        var usuarioId = Guid.NewGuid();

        Assert.True(cotizacion.Emitir("emision-001", usuarioId, DateTime.UtcNow));
        Assert.False(cotizacion.Emitir("emision-001", usuarioId, DateTime.UtcNow));
        Assert.Equal(EstadoCotizacion.Emitida, cotizacion.Estado);
        Assert.Throws<InvalidOperationException>(() => cotizacion.Emitir("otra-clave", usuarioId, DateTime.UtcNow));
        Assert.Throws<InvalidOperationException>(() => cotizacion.Actualizar(
            [Linea(cotizacion.Lineas.Single().AnalisisId, 2m, 5m)],
            0m,
            0m,
            null,
            null));
    }

    private static Cotizacion CrearCotizacion(
        Guid analisisId,
        decimal cantidad = 1m,
        decimal precio = 5m,
        decimal descuento = 0m,
        decimal impuesto = 0m) => new(
            Guid.NewGuid(),
            "2026-00001",
            1,
            new DatosClienteCotizacion("0999999999001", "Cliente sintético", null, null, null, "cliente@ejemplo.invalid"),
            [Linea(analisisId, cantidad, precio)],
            descuento,
            impuesto);

    private static LineaCotizacionEntrada Linea(Guid analisisId, decimal cantidad, decimal precio) =>
        new(analisisId, "AN-01", "Análisis sintético", "MÉTODO-PROTOTIPO", "u", cantidad, precio);
}
