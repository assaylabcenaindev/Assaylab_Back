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
    public void DejarAnalista_RetiraSoloSuAsignacionSinAfectarAOtros()
    {
        var orden = CrearOrden();
        var primero = Guid.NewGuid();
        var segundo = Guid.NewGuid();
        orden.AsignarAnalista(primero);
        orden.AsignarAnalista(segundo);

        Assert.NotNull(orden.DejarAnalista(primero));
        Assert.Single(orden.Asignaciones);
        Assert.Equal(segundo, orden.Asignaciones.Single().UsuarioId);
        Assert.Null(orden.DejarAnalista(primero));
    }

    [Fact]
    public void DejarAnalista_ExigeLiberarPrimeroTodosSusAnalisis()
    {
        var orden = CrearOrden();
        var analista = Guid.NewGuid();
        orden.AsignarAnalista(analista);
        var analisis = Assert.Single(orden.Analisis);
        analisis.Tomar(analista, DateTime.UtcNow);

        var error = Assert.Throws<InvalidOperationException>(() => orden.DejarAnalista(analista));
        Assert.Contains("Libera primero", error.Message, StringComparison.Ordinal);
        Assert.Single(orden.Asignaciones);

        analisis.Liberar(analista);
        Assert.NotNull(orden.DejarAnalista(analista));
        Assert.Empty(orden.Asignaciones);
    }

    [Fact]
    public void DejarAnalista_NoBorraResponsabilidadDeUnAnalisisCompletado()
    {
        var orden = CrearOrden();
        var analista = Guid.NewGuid();
        var analisis = Assert.Single(orden.Analisis);
        orden.AsignarAnalista(analista);
        analisis.Tomar(analista, DateTime.UtcNow);
        analisis.Resultado.ConfigurarDirecto("%");
        analisis.Resultado.Guardar(
            new Dictionary<string, string?> { ["valor"] = "1.87" }, null, analista, DateTime.UtcNow);
        orden.IniciarAnalisis(analisis.Id);
        analisis.Resultado.Completar(analista, DateTime.UtcNow);
        orden.CompletarAnalisis(analisis.Id);

        Assert.Throws<InvalidOperationException>(() => orden.DejarAnalista(analista));
        Assert.Throws<InvalidOperationException>(() => analisis.Liberar(analista));
        Assert.Single(orden.Asignaciones);
    }

    private static OrdenTrabajo CrearOrden() => new(
        Guid.NewGuid(), Guid.NewGuid(), "2026-00010",
        [new AnalisisOrdenTrabajoEntrada(
            Guid.NewGuid(), "Muestra", Guid.NewGuid(), "ANA", "Análisis", null, null)]);

    [Fact]
    public void TomarAnalisis_EsExclusivoYSePuedeLiberarAntesDeCompletar()
    {
        var orden = new OrdenTrabajo(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "2026-00004",
            [new AnalisisOrdenTrabajoEntrada(
                Guid.NewGuid(), "Muestra", Guid.NewGuid(), "ANA", "Análisis", null, null)]);
        var detalle = Assert.Single(orden.Analisis);
        var analistaUno = Guid.NewGuid();
        var analistaDos = Guid.NewGuid();
        var ahora = DateTime.UtcNow;

        Assert.True(detalle.Tomar(analistaUno, ahora));
        Assert.False(detalle.Tomar(analistaUno, ahora));
        Assert.Equal(analistaUno, detalle.AnalistaAsignadoId);
        Assert.Equal(ahora, detalle.AnalistaAsignadoEn);
        Assert.Throws<InvalidOperationException>(() => detalle.Tomar(analistaDos, ahora));

        Assert.True(detalle.Liberar(analistaUno));
        Assert.Null(detalle.AnalistaAsignadoId);
        Assert.Null(detalle.AnalistaAsignadoEn);
        Assert.True(detalle.Tomar(analistaDos, ahora));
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
