using AssayLab.Api.Procesos;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Portal;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.IntegrationTests.Procesos;

public sealed class BandejaComercialTests
{
    [Fact]
    public void SoloUnaActualizacionEmitidaConPdfSustituyeLaVistaAnterior()
    {
        var original = Guid.NewGuid();
        var actualizada = Guid.NewGuid();
        var borrador = Guid.NewGuid();
        var versiones = new[]
        {
            new EndpointsProcesos.VersionDocumental(original, 1, true, true),
            new EndpointsProcesos.VersionDocumental(actualizada, 2, true, true),
            new EndpointsProcesos.VersionDocumental(borrador, 3, false, false),
        };
        Assert.Equal(actualizada, EndpointsProcesos.ElegirVersionDocumental(versiones, original));
        Assert.Equal(original, EndpointsProcesos.ElegirVersionDocumental(
            versiones.Where(c => c.Id != actualizada), original));
    }
    [Theory]
    [InlineData(EstadoSolicitud.Cotizada, true, false)]
    [InlineData(EstadoSolicitud.Pagada, null, false)]
    [InlineData(EstadoSolicitud.EnAnalisis, null, false)]
    [InlineData(EstadoSolicitud.EnInforme, null, false)]
    [InlineData(EstadoSolicitud.Finalizada, null, false)]
    [InlineData(EstadoSolicitud.Cotizada, null, true)]
    public void PagoOEtapaTecnicaPasanAlHistorialAunqueNoHayaRespuesta(EstadoSolicitud estado, bool? pago, bool ot)
    {
        var finalizada = EndpointsProcesos.EsFinalizada(estado, pago, ot);
        Assert.True(finalizada);
        Assert.Equal("PAGADO", EndpointsProcesos.EstadoSeguimiento(estado, EstadoCotizacion.Borrador, null, finalizada));
    }

    [Fact]
    public void RecotizacionSinPagoSiguePendienteInclusoConBorrador()
    {
        Assert.False(EndpointsProcesos.EsFinalizada(EstadoSolicitud.Cotizada, false, false));
        Assert.Equal("CORRECCION_SOLICITADA", EndpointsProcesos.EstadoSeguimiento(EstadoSolicitud.Cotizada,
            EstadoCotizacion.Borrador, DecisionCotizacionCliente.Recotizar, false));
        Assert.Equal("PAGADO", EndpointsProcesos.EstadoSeguimiento(EstadoSolicitud.Cotizada,
            EstadoCotizacion.Emitida, DecisionCotizacionCliente.Recotizar, true));
    }

    [Fact]
    public void FiltroDeHistorialYExclusionSeTraducenASqlSinLeerDatos()
    {
        using var db = new AssayLabDbContext(new DbContextOptionsBuilder<AssayLabDbContext>()
            .UseNpgsql("Host=localhost;Database=solo_traduccion_sintetica").Options);
        var idsFinalizados = EndpointsProcesos.ConsultaFinalizadas(db).Select(s => s.Id);
        var historial = db.Solicitudes.Where(s => idsFinalizados.Contains(s.Id)).ToQueryString();
        var pendientes = db.Solicitudes.Where(s => !idsFinalizados.Contains(s.Id)).ToQueryString();
        Assert.Contains("EXISTS", historial, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("NOT", pendientes, StringComparison.OrdinalIgnoreCase);
    }
}
