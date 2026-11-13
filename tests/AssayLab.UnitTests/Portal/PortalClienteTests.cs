using AssayLab.Domain.Portal;
using AssayLab.Domain.Solicitudes;

namespace AssayLab.UnitTests.Portal;

public sealed class PortalClienteTests
{
    [Fact]
    public void TokenActivacion_ExpiraYSeConsumeUnaSolaVez()
    {
        var ahora = DateTime.UtcNow;
        var token = new TokenActivacionPortal(Guid.CreateVersion7(), new string('a', 64), ahora.AddHours(1));

        Assert.True(token.EstaActivo(ahora));
        token.Consumir(ahora.AddMinutes(1));
        Assert.False(token.EstaActivo(ahora.AddMinutes(2)));
        Assert.False(new TokenActivacionPortal(Guid.CreateVersion7(), new string('b', 64), ahora).EstaActivo(ahora));
    }

    [Fact]
    public void Respuesta_RecotizarExigeComentarioYClaveIdempotenteValida()
    {
        Assert.Throws<ArgumentException>(() => new RespuestaCotizacionCliente(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            DecisionCotizacionCliente.Recotizar,
            " ",
            "respuesta-1",
            DateTime.UtcNow));

        var respuesta = new RespuestaCotizacionCliente(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            DecisionCotizacionCliente.Recotizar,
            "Agregar el alcance faltante",
            "respuesta-2",
            DateTime.UtcNow);

        Assert.Equal("Agregar el alcance faltante", respuesta.Comentario);
        Assert.Equal(DecisionCotizacionCliente.Recotizar, respuesta.Decision);
    }

    [Fact]
    public void SolicitudCotizada_PuedeAprobarseORechazarse()
    {
        var aprobada = CrearCotizada();
        aprobada.AprobarCotizacion();
        Assert.Equal(EstadoSolicitud.Aprobada, aprobada.Estado);

        var rechazada = CrearCotizada();
        rechazada.RechazarCotizacion();
        Assert.Equal(EstadoSolicitud.CerradaRechazada, rechazada.Estado);
    }

    [Fact]
    public void RevisionSolicitud_ExigeComentarioParaCorregirYEsIdempotente()
    {
        var revision = new RevisionSolicitudCliente(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            1,
            DateTime.UtcNow);

        Assert.Throws<ArgumentException>(() => revision.Responder(
            DecisionSolicitudCliente.Corregir,
            " ",
            "revision-1",
            DateTime.UtcNow));

        Assert.True(revision.Responder(
            DecisionSolicitudCliente.Corregir,
            "Falta indicar la cantidad de muestra",
            "revision-2",
            DateTime.UtcNow));
        Assert.False(revision.Responder(
            DecisionSolicitudCliente.Corregir,
            "Falta indicar la cantidad de muestra",
            "revision-2",
            DateTime.UtcNow));
        Assert.Equal(EstadoRevisionSolicitudCliente.CorreccionSolicitada, revision.Estado);
        Assert.Throws<InvalidOperationException>(() => revision.Responder(
            DecisionSolicitudCliente.Aprobar,
            null,
            "revision-3",
            DateTime.UtcNow));
    }

    private static Solicitud CrearCotizada()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        solicitud.Actualizar(
            "FISICOQUIMICO",
            Guid.CreateVersion7(),
            [new MuestraEntrada(
                "Muestra",
                Matriz: "Alimentos",
                Cantidad: "1 unidad",
                Conservacion: ConservacionMuestra.Ambiente,
                Descripcion: "Muestra",
                MuestraTomadaPor: "Cliente",
                ContenidoDeclarado: "1 unidad",
                TipoEnvase: "Funda plástica")],
            [Guid.CreateVersion7()],
            new("Cliente sintético", "Quito", "0991234567001", null, null, "cliente@prueba.local"),
            new("Cliente sintético", "Quito", "Cliente sintético", "0991234567001", null, "cliente@prueba.local"),
            new(FormaEntregaInforme.Digital, null, null, null, null));
        Assert.True(solicitud.Validar());
        solicitud.EnviarARevisionCliente();
        solicitud.RegistrarDecisionSolicitud(DecisionSolicitudCliente.Aprobar);
        solicitud.MarcarCotizada();
        return solicitud;
    }
}
