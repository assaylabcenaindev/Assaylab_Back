using AssayLab.Domain.Cotizaciones;

namespace AssayLab.UnitTests.Cotizaciones;

public sealed class CalculadorCotizacionTests
{
    [Fact]
    public void Calcular_RedondeaCadaLineaDescuentoEImpuestoDeFormaExplicita()
    {
        var resultado = CalculadorCotizacion.Calcular(
            [
                new LineaCotizacion(2.5m, 10.005m),
                new LineaCotizacion(1m, 4.994m),
            ],
            new ParametrosCalculoCotizacion(3m, 12.5m));

        Assert.Collection(
            resultado.Lineas,
            linea => Assert.Equal(25.01m, linea.Subtotal),
            linea => Assert.Equal(4.99m, linea.Subtotal));
        Assert.Equal(30.00m, resultado.Subtotal);
        Assert.Equal(3.00m, resultado.Descuento);
        Assert.Equal(3.38m, resultado.Impuesto);
        Assert.Equal(30.38m, resultado.Total);
    }

    [Theory]
    [MemberData(nameof(CasosDePropiedadDelTotal))]
    public void Calcular_ConservaPropiedadTotalIgualSubtotalMenosDescuentoMasImpuesto(
        IReadOnlyCollection<LineaCotizacion> lineas,
        ParametrosCalculoCotizacion parametros)
    {
        var resultado = CalculadorCotizacion.Calcular(lineas, parametros);

        Assert.Equal(resultado.Subtotal - resultado.Descuento + resultado.Impuesto, resultado.Total);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Calcular_ConCantidadNoPositiva_RechazaLaLinea(decimal cantidad)
    {
        var excepcion = Assert.Throws<ArgumentOutOfRangeException>(() => CalculadorCotizacion.Calcular(
            [new LineaCotizacion(cantidad, 10m)]));

        Assert.Equal("cantidad", excepcion.ParamName);
    }

    [Fact]
    public void Calcular_ConImporteNegativo_RechazaLaLinea()
    {
        var excepcion = Assert.Throws<ArgumentOutOfRangeException>(() => CalculadorCotizacion.Calcular(
            [new LineaCotizacion(1m, -0.01m)]));

        Assert.Equal("precioUnitario", excepcion.ParamName);
    }

    [Fact]
    public void Calcular_SinLineas_RechazaLaCotizacion()
    {
        var excepcion = Assert.Throws<ArgumentException>(() => CalculadorCotizacion.Calcular([]));

        Assert.Equal("lineas", excepcion.ParamName);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    public void Calcular_ConDescuentoInvalido_RechazaElCalculo(decimal descuento)
    {
        var excepcion = Assert.Throws<ArgumentOutOfRangeException>(() => CalculadorCotizacion.Calcular(
            [new LineaCotizacion(1m, 100m)],
            new ParametrosCalculoCotizacion(descuento, 0m)));

        Assert.Equal("descuento", excepcion.ParamName);
    }

    [Theory]
    [InlineData(-0.001)]
    [InlineData(100.001)]
    public void Calcular_ConDescuentoFueraDeRangoAntesDeRedondear_RechazaElCalculo(decimal descuento)
    {
        var excepcion = Assert.Throws<ArgumentOutOfRangeException>(() => CalculadorCotizacion.Calcular(
            [new LineaCotizacion(1m, 100m)],
            new ParametrosCalculoCotizacion(descuento, 0m)));

        Assert.Equal("descuento", excepcion.ParamName);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    public void Calcular_ConPorcentajeImpuestoFueraDeRango_RechazaElCalculo(decimal porcentajeImpuesto)
    {
        var excepcion = Assert.Throws<ArgumentOutOfRangeException>(() => CalculadorCotizacion.Calcular(
            [new LineaCotizacion(1m, 100m)],
            new ParametrosCalculoCotizacion(0m, porcentajeImpuesto)));

        Assert.Equal("porcentajeImpuesto", excepcion.ParamName);
    }

    public static IEnumerable<object[]> CasosDePropiedadDelTotal =>
    [
        [new[] { new LineaCotizacion(1m, 10m) }, new ParametrosCalculoCotizacion()],
        [
            new[] { new LineaCotizacion(3m, 9.99m), new LineaCotizacion(0.5m, 8.88m) },
            new ParametrosCalculoCotizacion(2.50m, 15m),
        ],
        [new[] { new LineaCotizacion(2.25m, 1.333m) }, new ParametrosCalculoCotizacion(0.50m, 12.5m)],
    ];
}
