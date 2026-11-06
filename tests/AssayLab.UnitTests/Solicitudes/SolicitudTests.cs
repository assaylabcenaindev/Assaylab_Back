using AssayLab.Domain.Portal;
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

    [Fact]
    public void Solicitud_PasaPorCorreccionYRequiereAprobacionAntesDeCotizar()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        solicitud.Actualizar("FISICOQUIMICO", Guid.CreateVersion7(), [new MuestraEntrada("Agua")], [Guid.CreateVersion7()]);
        Assert.True(solicitud.Validar());

        solicitud.EnviarARevisionCliente();
        Assert.Equal(EstadoSolicitud.PendienteRevisionCliente, solicitud.Estado);
        Assert.Throws<InvalidOperationException>(() => solicitud.Actualizar(null, null, null, null));

        solicitud.RegistrarDecisionSolicitud(DecisionSolicitudCliente.Corregir);
        Assert.Equal(EstadoSolicitud.CorreccionSolicitada, solicitud.Estado);
        solicitud.Actualizar("FISICOQUIMICO", solicitud.CasoEstudioId, null, null);
        Assert.True(solicitud.Validar());

        solicitud.EnviarARevisionCliente();
        solicitud.RegistrarDecisionSolicitud(DecisionSolicitudCliente.Aprobar);
        Assert.Equal(EstadoSolicitud.SolicitudAprobada, solicitud.Estado);
        solicitud.MarcarCotizada();
        Assert.Equal(EstadoSolicitud.Cotizada, solicitud.Estado);
    }

    [Fact]
    public void Solicitud_RechazadaQuedaCerrada()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        solicitud.Actualizar(null, null, [new MuestraEntrada("Agua")], [Guid.CreateVersion7()]);
        Assert.True(solicitud.Validar());

        solicitud.EnviarARevisionCliente();
        solicitud.RegistrarDecisionSolicitud(DecisionSolicitudCliente.Rechazar);

        Assert.Equal(EstadoSolicitud.CerradaRechazada, solicitud.Estado);
        Assert.Throws<InvalidOperationException>(() => solicitud.EnviarARevisionCliente());
    }

    [Fact]
    public void Solicitud_ExigeDatosDeBloquesCondicionalesCuandoAplican()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        solicitud.Actualizar(null, null,
        [
            new MuestraEntrada(
                "Producto",
                InformacionSanitariaNutricional: new(Aplica: true),
                Superficie: new(Aplica: true),
                ValidacionDesinfectante: new(Aplica: true)),
        ],
        [Guid.NewGuid()]);

        Assert.False(solicitud.Validar());
        Assert.Contains(solicitud.Faltantes(), x => x.EndsWith("informacionSanitariaNutricional.tipoEmpaque", StringComparison.Ordinal));
        Assert.Contains(solicitud.Faltantes(), x => x.EndsWith("superficie.tipo", StringComparison.Ordinal));
        Assert.Contains(solicitud.Faltantes(), x => x.EndsWith("validacionDesinfectante.tiemposAccion", StringComparison.Ordinal));
    }

    [Fact]
    public void Muestra_PreservaBloquesNuevosCuandoUnaEdicionAnteriorLosOmite()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        solicitud.Actualizar(null, null,
        [
            new MuestraEntrada(
                "Producto",
                Marca: "Marca sintética",
                Conservacion: ConservacionMuestra.Refrigeracion,
                InformacionSanitariaNutricional: new(true, "Frasco", "100 ml", "30 días", "10 ml")),
        ],
        []);
        var muestra = Assert.Single(solicitud.Muestras);

        solicitud.Actualizar(null, null, [new MuestraEntrada("Producto editado", Id: muestra.Id)], []);

        Assert.Equal("Marca sintética", muestra.Marca);
        Assert.Equal(ConservacionMuestra.Refrigeracion, muestra.Conservacion);
        Assert.True(muestra.AplicaInformacionSanitariaNutricional);
        Assert.Equal("Frasco", muestra.TipoEmpaque);
    }

    [Fact]
    public void Muestra_RechazaElaboracionPosteriorAlVencimiento()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));

        var error = Assert.Throws<ArgumentException>(() => solicitud.Actualizar(null, null,
            [new MuestraEntrada("Producto", FechaElaboracion: new DateOnly(2026, 2, 1), FechaVencimiento: new DateOnly(2026, 1, 1))],
            []));

        Assert.Contains("elaboración", error.Message);
    }
}
