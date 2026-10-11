using AssayLab.Domain.Solicitudes;

namespace AssayLab.UnitTests.Solicitudes;

public sealed class SolicitudTests
{
    [Fact]
    public void Cliente_RechazaIdentificacionInvalida()
    { var ex = Assert.Throws<ArgumentException>(() => new Cliente("ABC", "Cliente sintético")); Assert.Contains("identificación", ex.Message); }

    [Fact]
    public void Solicitud_IncompletaLuegoCompleta()
    { var cliente = new Cliente("0991234567001", "Cliente sintético"); var solicitud = new Solicitud(cliente); solicitud.Actualizar(null, null, [new MuestraEntrada("Agua")], []); Assert.False(solicitud.Validar()); Assert.Contains("analisis", solicitud.Faltantes()); solicitud.Actualizar(null, null, [new MuestraEntrada("Agua")], [Guid.NewGuid()]); Assert.True(solicitud.Validar()); Assert.Equal(EstadoSolicitud.Completa, solicitud.Estado); }

    [Fact]
    public void NumeroNoPuedeCambiar()
    { var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético")); solicitud.AsignarNumero(2026, 1, "2026-00001"); Assert.Throws<InvalidOperationException>(() => solicitud.AsignarNumero(2026, 2, "2026-00002")); }
}
