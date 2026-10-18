using AssayLab.Domain.Pagos;

namespace AssayLab.UnitTests.Pagos;

public sealed class RegistroPagoTests
{
    [Fact]
    public void RegistraYRectificaConDatosNormalizados()
    {
        var pago = new RegistroPago(Guid.NewGuid(), true, DateOnly.FromDateTime(DateTime.UtcNow), Guid.NewGuid(), " pago-1 ", " ref-1 ", " verificado ");

        Assert.True(pago.Pagado);
        Assert.Equal("pago-1", pago.ClaveIdempotencia);
        Assert.Equal("ref-1", pago.Referencia);

        pago.Actualizar(false, DateOnly.FromDateTime(DateTime.UtcNow), Guid.NewGuid(), "pago-2", null, "rectificación");
        Assert.False(pago.Pagado);
        Assert.Null(pago.Referencia);
    }

    [Fact]
    public void RechazaFechaFutura()
    {
        Assert.Throws<ArgumentException>(() => new RegistroPago(
            Guid.NewGuid(), true, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2), Guid.NewGuid(), "pago", null, null));
    }
}
