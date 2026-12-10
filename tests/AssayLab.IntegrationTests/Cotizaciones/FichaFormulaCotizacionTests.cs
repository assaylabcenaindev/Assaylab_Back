using AssayLab.Api.Cotizaciones;
using AssayLab.Domain.Formulas;

namespace AssayLab.IntegrationTests.Cotizaciones;

public sealed class FichaFormulaCotizacionTests
{
    [Theory]
    [InlineData("resultado", 1, 0, 0, 0, 0, TipoConfiguracionFormula.ResultadoDirecto)]
    [InlineData("resultado", 4, 0, 0, 0, 1, TipoConfiguracionFormula.ResultadoDirecto)]
    [InlineData("resultado", 1, 0, 0, 1, 1, TipoConfiguracionFormula.Formula)]
    [InlineData("masa*2", 1, 0, 0, 0, 1, TipoConfiguracionFormula.Formula)]
    [InlineData("0", 0, 0, 0, 0, 0, TipoConfiguracionFormula.ValorConstante)]
    [InlineData("12.5", 0, 0, 0, 0, 0, TipoConfiguracionFormula.ValorConstante)]
    [InlineData("1+2", 0, 0, 0, 0, 0, TipoConfiguracionFormula.Formula)]
    public void ClasificacionCoincideConLaDefinicionSinUsarElNombre(
        string expresion, int variables, int constantes, int dependencias, int calculos, int casos,
        TipoConfiguracionFormula esperado) =>
        Assert.Equal(esperado, EndpointsCotizaciones.ClasificarFormulaCotizacion(
            expresion, variables, constantes, dependencias, calculos, casos));
}
