using AssayLab.Domain.Numeracion;

namespace AssayLab.UnitTests.Numeracion;

public sealed class NumeroOrdenTests
{
    [Fact]
    public void Crear_ConAnioYSecuenciaValidos_UsaFormatoConfigurado()
    {
        var numero = NumeroOrden.Crear(2026, 42);

        Assert.Equal("2026-00042", numero.ToString());
        Assert.Equal(2026, numero.Anio);
        Assert.Equal(42, numero.Secuencia);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100_000)]
    public void Crear_ConSecuenciaFueraDeRango_LanzaExcepcion(int secuencia)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => NumeroOrden.Crear(2026, secuencia));

        Assert.Equal("secuencia", exception.ParamName);
    }
}
