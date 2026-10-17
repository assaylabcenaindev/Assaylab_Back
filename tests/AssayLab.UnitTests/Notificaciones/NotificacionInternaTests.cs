using AssayLab.Domain.Notificaciones;

namespace AssayLab.UnitTests.Notificaciones;

public sealed class NotificacionInternaTests
{
    [Fact]
    public void Destinatarios_NoSeDuplican_YLaLecturaEsIdempotente()
    {
        var usuarioId = Guid.CreateVersion7();
        var notificacion = new NotificacionInterna(
            "COTIZACION_APROBADA", "Cotización aprobada", "El cliente aprobó.", "Cotizacion", Guid.CreateVersion7().ToString());

        notificacion.AgregarDestinatario(usuarioId);
        notificacion.AgregarDestinatario(usuarioId);
        var destinatario = Assert.Single(notificacion.Destinatarios);
        var primeraLectura = DateTime.UtcNow;
        destinatario.MarcarLeida(primeraLectura);
        destinatario.MarcarLeida(primeraLectura.AddMinutes(1));

        Assert.Equal(primeraLectura, destinatario.LeidaEn);
    }
}
