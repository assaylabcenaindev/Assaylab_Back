using AssayLab.Api.Portal;
using AssayLab.Domain.Solicitudes;

namespace AssayLab.IntegrationTests.Portal;

public sealed class SeguimientoPortalTests
{
    private static readonly DateTime Ahora = new(2026, 11, 13, 14, 0, 0, DateTimeKind.Utc);
    private static DatosAvancePortal Datos(PortalAvanceAnalisis? avance = null, PortalInformeEstado? informe = null) =>
        new(Guid.NewGuid(), Ahora, avance, avance is not null, avance is not null ? Ahora : null, null, null, informe);

    [Fact]
    public void OrdenSinTomar_NoSePresentaComoEnEjecucion()
    {
        var seguimiento = SeguimientoPortal.Calcular(EstadoSolicitud.EnAnalisis, Ahora, true, "APROBAR",
            Datos(new("PorEmpezar", 12, 0, 0, 0)));
        Assert.Equal("Análisis", seguimiento.EtapaActual);
        Assert.Contains("por empezar", seguimiento.Mensaje);
        Assert.Equal(0, seguimiento.Analisis!.Porcentaje);
        Assert.False(seguimiento.Finalizado);
    }

    [Fact]
    public void Ejecucion_SeExpresaEnAnalisisCompletadosSinConfundirInformeFinal()
    {
        var seguimiento = SeguimientoPortal.Calcular(EstadoSolicitud.EnAnalisis, Ahora, true, "APROBAR",
            Datos(new("EnEjecucion", 12, 8, 2, 67)));
        Assert.Contains("8 de 12", seguimiento.Mensaje);
        Assert.Equal(67, seguimiento.Analisis!.Porcentaje);
        Assert.Equal("pendiente", seguimiento.Etapas.Single(x => x.Codigo == "informe").Estado);
        Assert.False(seguimiento.Finalizado);
    }

    [Fact]
    public void AnalisisTerminados_SiguenPendientesDeInforme()
    {
        var seguimiento = SeguimientoPortal.Calcular(EstadoSolicitud.EnInforme, Ahora, true, "APROBAR", Datos(new("Completado", 12, 12, 0, 100)));
        Assert.Equal("Informe", seguimiento.EtapaActual);
        Assert.False(seguimiento.Finalizado);
        Assert.Equal("actual", seguimiento.Etapas[^1].Estado);
    }

    [Fact]
    public void RevisionDeSolicitud_YRecotizacionIndicanQuienDebeActuar()
    {
        var revision = SeguimientoPortal.Calcular(EstadoSolicitud.PendienteRevisionCliente, Ahora, false, null, Datos());
        Assert.True(revision.RequiereAccionCliente);
        Assert.Equal("Cliente", revision.Responsable);
        var correccion = SeguimientoPortal.Calcular(EstadoSolicitud.CorreccionSolicitada, Ahora, false, null, Datos());
        Assert.False(correccion.RequiereAccionCliente);
        Assert.Contains("observaciones", correccion.Mensaje);
        var cotizacion = SeguimientoPortal.Calcular(EstadoSolicitud.Cotizada, Ahora, true, "RECOTIZAR", Datos());
        Assert.Equal("Laboratorio", cotizacion.Responsable);
        Assert.Contains("cambios", cotizacion.Mensaje);
    }

    [Fact]
    public void PagoPendiente_NoDaPorIniciadosLosAnalisis()
    {
        var seguimiento = SeguimientoPortal.Calcular(EstadoSolicitud.Aprobada, Ahora, true, "APROBAR", Datos());
        Assert.Equal("Pago", seguimiento.EtapaActual);
        Assert.Equal("pendiente", seguimiento.Etapas.Single(x => x.Codigo == "analisis").Estado);
    }

    [Fact]
    public void PreviaCompartidaRequiereRevision_FinalEmitidoCompletaElFlujo()
    {
        var previa = new PortalInformeEstado(Guid.NewGuid(), 1, "EnRevision", false, true, null, Ahora);
        var revision = SeguimientoPortal.Calcular(EstadoSolicitud.EnInforme, Ahora, true, "APROBAR", Datos(new("Completado", 12, 12, 0, 100), previa));
        Assert.True(revision.RequiereAccionCliente);
        Assert.False(revision.Finalizado);
        var emitido = previa with { Estado = "Emitido", DocumentoDisponible = true, VistaPreviaDisponible = false, EmitidoEn = Ahora };
        var final = SeguimientoPortal.Calcular(EstadoSolicitud.Finalizada, Ahora, true, "APROBAR", Datos(new("Completado", 12, 12, 0, 100), emitido));
        Assert.True(final.Finalizado);
        Assert.All(final.Etapas, etapa => Assert.Equal("completada", etapa.Estado));
    }

    [Fact]
    public void RechazoDeCotizacion_ConservaSolicitudAprobadaYPasosPosterioresDetenidos()
    {
        var seguimiento = SeguimientoPortal.Calcular(EstadoSolicitud.CerradaRechazada, Ahora, true, "RECHAZAR", Datos());
        Assert.Equal("Proceso cerrado", seguimiento.EtapaActual);
        Assert.Equal("completada", seguimiento.Etapas[0].Estado);
        Assert.Equal("rechazada", seguimiento.Etapas[1].Estado);
        Assert.False(seguimiento.RequiereAccionCliente);
    }
}
