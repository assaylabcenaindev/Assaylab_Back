using AssayLab.Domain.Formulas;
namespace AssayLab.UnitTests.Formulas;

public sealed class SimulacionComparadaTests
{
    [Fact]
    public void RechazaDiferenciaSinAceptacionExpresa() => Assert.Throws<ArgumentException>(() =>
        CasoPruebaFormula.DesdeSimulacion(Guid.NewGuid(), "Prueba", "{}", 20m, 19.75m, false));
    [Fact]
    public void ConservaAmbosResultadosYAceptacionSinRelajarComprobacionesFuturas()
    {
        var c = CasoPruebaFormula.DesdeSimulacion(Guid.NewGuid(), "Prueba", "{}", 20m, 19.75m, true);
        Assert.Equal(20m, c.ResultadoEsperado);
        Assert.Equal(19.75m, c.ResultadoCalculado);
        Assert.True(c.DiferenciaAceptada);
        Assert.Equal(0m, c.Tolerancia);
        Assert.True(c.Verificar(19.75m));
        Assert.False(c.Verificar(19.8m));
        Assert.False(c.Verificar(20m));
    }
    [Fact]
    public void CoincidenciaExactaNoSeRegistraComoDiferenciaAceptada()
    {
        var c = CasoPruebaFormula.DesdeSimulacion(Guid.NewGuid(), "Prueba", "{}", 20m, 20m, true);
        Assert.False(c.DiferenciaAceptada);
        Assert.True(c.Verificar(20m));
    }
}
