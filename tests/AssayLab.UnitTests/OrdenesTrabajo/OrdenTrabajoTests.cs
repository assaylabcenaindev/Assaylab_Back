using AssayLab.Domain.OrdenesTrabajo;

namespace AssayLab.UnitTests.OrdenesTrabajo;

public sealed class OrdenTrabajoTests
{
    [Fact]
    public void Crear_CongelaDetalleYQuedaPendiente()
    {
        var muestraId = Guid.NewGuid();
        var analisisId = Guid.NewGuid();

        var orden = new OrdenTrabajo(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "2026-00001",
            [new AnalisisOrdenTrabajoEntrada(
                muestraId, " Muestra A ", analisisId, " ANA-01 ", " Humedad ", " INEN 1 ", " % ")]);

        Assert.Equal(EstadoOrdenTrabajo.Pendiente, orden.Estado);
        Assert.Equal(PrioridadOrdenTrabajo.Normal, orden.Prioridad);
        var detalle = Assert.Single(orden.Analisis);
        Assert.Equal(EstadoOrdenTrabajoAnalisis.Pendiente, detalle.Estado);
        Assert.Equal("Muestra A", detalle.MuestraNombre);
        Assert.Equal("ANA-01", detalle.CodigoAnalisis);
        Assert.Equal("Humedad", detalle.DescripcionAnalisis);
        Assert.Equal("INEN 1", detalle.MetodoNorma);
        Assert.Equal("%", detalle.Unidad);
        Assert.Null(orden.DocumentoId);

        var documentoId = Guid.NewGuid();
        orden.AsociarDocumento(documentoId);
        orden.AsociarDocumento(documentoId);
        Assert.Equal(documentoId, orden.DocumentoId);
        Assert.Throws<InvalidOperationException>(() => orden.AsociarDocumento(Guid.NewGuid()));
    }

    [Fact]
    public void Crear_RechazaOrdenVaciaODetalleDuplicado()
    {
        Assert.Throws<ArgumentException>(() => new OrdenTrabajo(
            Guid.NewGuid(), Guid.NewGuid(), "2026-00001", []));

        var muestraId = Guid.NewGuid();
        var analisisId = Guid.NewGuid();
        var detalle = new AnalisisOrdenTrabajoEntrada(
            muestraId, "Muestra", analisisId, "ANA", "Análisis", null, null);
        Assert.Throws<ArgumentException>(() => new OrdenTrabajo(
            Guid.NewGuid(), Guid.NewGuid(), "2026-00001", [detalle, detalle]));
    }

    [Fact]
    public void AsignarAnalista_EsIdempotenteYPermiteColaboracion()
    {
        var orden = new OrdenTrabajo(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "2026-00002",
            [new AnalisisOrdenTrabajoEntrada(
                Guid.NewGuid(), "Muestra", Guid.NewGuid(), "ANA", "Análisis", null, null)]);
        var analistaUno = Guid.NewGuid();
        var analistaDos = Guid.NewGuid();

        Assert.True(orden.AsignarAnalista(analistaUno));
        Assert.False(orden.AsignarAnalista(analistaUno));
        Assert.True(orden.AsignarAnalista(analistaDos));
        Assert.Equal(2, orden.Asignaciones.Count);
        Assert.Throws<ArgumentException>(() => orden.AsignarAnalista(Guid.Empty));
    }

    [Fact]
    public void EnviarAInforme_BloqueaPendientesYEsIdempotenteAlCompletar()
    {
        var orden = new OrdenTrabajo(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "2026-00003",
            [new AnalisisOrdenTrabajoEntrada(
                Guid.NewGuid(), "Muestra", Guid.NewGuid(), "ANA", "Análisis", null, null)]);
        var detalle = Assert.Single(orden.Analisis);
        var usuarioId = Guid.NewGuid();

        Assert.Throws<InvalidOperationException>(() => orden.EnviarAInforme(usuarioId, DateTime.UtcNow));
        detalle.Resultado.ConfigurarDirecto(string.Empty);
        detalle.Resultado.Guardar(
            new Dictionary<string, string?> { ["valor"] = "Conforme" },
            null,
            usuarioId,
            DateTime.UtcNow);
        orden.IniciarAnalisis(detalle.Id);
        detalle.Resultado.Completar(usuarioId, DateTime.UtcNow);
        orden.CompletarAnalisis(detalle.Id);

        Assert.True(orden.EnviarAInforme(usuarioId, DateTime.UtcNow));
        Assert.False(orden.EnviarAInforme(usuarioId, DateTime.UtcNow));
        Assert.Equal(EstadoOrdenTrabajo.EnviadaAInforme, orden.Estado);
        Assert.Equal(usuarioId, orden.EnviadaAInformePorId);
        Assert.NotNull(orden.EnviadaAInformeEn);

        orden.ReabrirParaCorreccion();
        Assert.Equal(EstadoOrdenTrabajo.Completada, orden.Estado);
        Assert.True(orden.EnviarAInforme(usuarioId, DateTime.UtcNow));
    }
}
