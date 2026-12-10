using AssayLab.Domain.Portal;
namespace AssayLab.UnitTests.Portal;

public sealed class RespuestaHistoricaTests
{
    [Fact]
    public void AnularCorreccionConservaDecisionYCuentaOriginales()
    {
        var cuenta = Guid.NewGuid(); var cotizacion = Guid.NewGuid();
        var r = new RespuestaCotizacionCliente(cuenta, cotizacion, DecisionCotizacionCliente.Aprobar, null, "prueba", DateTime.UtcNow);
        r.AnularPorCorreccion(DateTime.UtcNow, "No consta una respuesta en la fuente histórica");
        Assert.NotNull(r.AnuladaEn); Assert.Equal(DecisionCotizacionCliente.Aprobar, r.Decision);
        Assert.Equal(cuenta, r.CuentaPortalId); Assert.Equal(cotizacion, r.CotizacionId);
    }
}
