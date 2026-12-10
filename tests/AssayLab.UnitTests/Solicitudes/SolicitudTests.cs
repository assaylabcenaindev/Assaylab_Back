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
    { var cliente = new Cliente("0991234567001", "Cliente sintético"); var solicitud = new Solicitud(cliente); solicitud.Actualizar(null, null, [new MuestraEntrada("Agua")], []); Assert.False(solicitud.Validar()); Assert.Contains("analisis", solicitud.Faltantes()); Completar(solicitud, [MuestraCompleta("Agua")], [Guid.NewGuid()]); Assert.True(solicitud.Validar()); Assert.Equal(EstadoSolicitud.Completa, solicitud.Estado); }

    [Fact]
    public void NumeroNoPuedeCambiar()
    { var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético")); solicitud.AsignarNumero(2026, 1, "2026-00001"); Assert.Throws<InvalidOperationException>(() => solicitud.AsignarNumero(2026, 2, "2026-00002")); }

    [Fact]
    public void Solicitud_PasaPorCorreccionYRequiereAprobacionAntesDeCotizar()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        Completar(solicitud, [MuestraCompleta("Agua")], [Guid.CreateVersion7()]);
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
        Completar(solicitud, [MuestraCompleta("Agua")], [Guid.CreateVersion7()]);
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
        Assert.DoesNotContain(solicitud.Faltantes(), x => x.Contains("informacionSanitariaNutricional", StringComparison.Ordinal));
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

    [Fact]
    public void Solicitud_AsignaAnalisisIndependientesAPorCadaMuestra()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        var humedad = Guid.CreateVersion7();
        var grasa = Guid.CreateVersion7();

        Completar(solicitud,
        [
            MuestraCompleta("Panela", [humedad, grasa]),
            MuestraCompleta("Agua", [humedad]),
        ], null);

        Assert.True(solicitud.Validar());
        Assert.Equal(3, solicitud.AnalisisSolicitados.Count);
        Assert.Equal(2, solicitud.Muestras.Count);
        Assert.All(solicitud.AnalisisSolicitados, x => Assert.NotNull(x.MuestraId));
        var panela = solicitud.Muestras.Single(x => x.Nombre == "Panela");
        var agua = solicitud.Muestras.Single(x => x.Nombre == "Agua");
        Assert.Equal(2, solicitud.AnalisisSolicitados.Count(x => x.MuestraId == panela.Id));
        Assert.Single(solicitud.AnalisisSolicitados, x => x.MuestraId == agua.Id);
    }

    [Fact]
    public void Solicitud_ConservaSeccionesOpcionalesPorMuestraSinCasoObligatorio()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        var humedad = Guid.NewGuid();
        var plomo = Guid.NewGuid();
        solicitud.Actualizar("ENSAYO", null,
        [
            new MuestraEntrada("Panela", AnalisisIds: [humedad, plomo],
                SeccionesAnalisis: [new("Ensayos fisicoquímicos", [humedad]), new("Metales pesados", [plomo])]),
        ], null);

        Assert.Null(solicitud.CasoEstudioId);
        Assert.Equal("Ensayos fisicoquímicos", solicitud.AnalisisSolicitados.Single(x => x.AnalisisId == humedad).Seccion);
        Assert.Equal("Metales pesados", solicitud.AnalisisSolicitados.Single(x => x.AnalisisId == plomo).Seccion);
        Assert.Equal(1, solicitud.AnalisisSolicitados.Single(x => x.AnalisisId == plomo).OrdenSeccion);
        Assert.DoesNotContain("casoEstudioId", solicitud.Faltantes());
    }

    [Fact]
    public void Solicitud_IndicaLaMuestraQueAunNoTieneAnalisis()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));

        solicitud.Actualizar(null, null,
        [
            new MuestraEntrada("Panela", AnalisisIds: [Guid.CreateVersion7()]),
            new MuestraEntrada("Agua", AnalisisIds: []),
        ], null);

        Assert.False(solicitud.Validar());
        var agua = solicitud.Muestras.Single(x => x.Nombre == "Agua");
        Assert.Contains($"muestras.{agua.Id}.analisis", solicitud.Faltantes());
    }

    [Fact]
    public void Solicitud_ConservaFlujoOperativoHastaLaEmisionFinal()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        Completar(solicitud,
            [MuestraCompleta("Panela", [Guid.CreateVersion7()])], null);
        Assert.True(solicitud.Validar());
        solicitud.EnviarARevisionCliente();
        solicitud.RegistrarDecisionSolicitud(DecisionSolicitudCliente.Aprobar);
        solicitud.MarcarCotizada();
        solicitud.AprobarCotizacion();
        solicitud.RegistrarPago(true);

        solicitud.IniciarAnalisis();
        Assert.Equal(EstadoSolicitud.EnAnalisis, solicitud.Estado);
        solicitud.EnviarAInforme();
        Assert.Equal(EstadoSolicitud.EnInforme, solicitud.Estado);
        solicitud.Finalizar();
        Assert.Equal(EstadoSolicitud.Finalizada, solicitud.Estado);
    }

    [Fact]
    public void Solicitud_ActualizaTrazabilidadSinReabrirDatosComerciales()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        Completar(solicitud,
            [MuestraCompleta("Panela", [Guid.CreateVersion7()])], null);
        Assert.True(solicitud.Validar());
        solicitud.EnviarARevisionCliente();
        solicitud.RegistrarDecisionSolicitud(DecisionSolicitudCliente.Aprobar);
        var muestra = Assert.Single(solicitud.Muestras);

        solicitud.ActualizarTrazabilidad([
            new MuestraTrazabilidadEntrada(muestra.Id,
                FechaRecepcion: new DateOnly(2026, 2, 9),
                TemperaturaRecepcion: "Ambiente",
                ContenidoEncontrado: "4 unidades de 100 g c/u",
                Organolepticos: new(Color: "Característico", Estado: "Sólido")),
        ]);

        Assert.Equal(new DateOnly(2026, 2, 9), muestra.FechaRecepcion);
        Assert.Equal("Ambiente", muestra.TemperaturaRecepcion);
        Assert.Equal("Característico", muestra.Color);
        Assert.Equal("Sólido", muestra.EstadoOrganoleptico);
        Assert.Equal(EstadoSolicitud.SolicitudAprobada, solicitud.Estado);
    }

    private static MuestraEntrada MuestraCompleta(string nombre, IReadOnlyList<Guid>? analisisIds = null) => new(
        nombre,
        Matriz: "Alimentos",
        Cantidad: "1 unidad",
        Conservacion: ConservacionMuestra.Ambiente,
        Descripcion: nombre,
        MuestraTomadaPor: "Cliente",
        ContenidoDeclarado: "1 unidad",
        TipoEnvase: "Funda plástica",
        AnalisisIds: analisisIds);

    [Fact]
    public void Solicitud_MinimosNoExigenDatosQueSoloSeConocenEnRecepcionOInforme()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        Completar(solicitud, [new MuestraEntrada("Producto sintético", "Alimento", "1 unidad",
            Conservacion: ConservacionMuestra.Ambiente,
            InformacionSanitariaNutricional: new(true))], [Guid.NewGuid()]);
        Assert.True(solicitud.Validar());
        Assert.Null(Assert.Single(solicitud.Muestras).FechaRecepcion);
        Assert.Null(Assert.Single(solicitud.Muestras).ContenidoDeclarado);
    }

    [Fact]
    public void Trazabilidad_CompletaDescriptivosSinCambiarAnalisisNiIdentificacionInicial()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        var analisis = Guid.NewGuid();
        Completar(solicitud, [MuestraCompleta("Producto")], [analisis]);
        solicitud.Validar();
        solicitud.EnviarARevisionCliente();
        solicitud.RegistrarDecisionSolicitud(DecisionSolicitudCliente.Aprobar);
        var muestra = Assert.Single(solicitud.Muestras);
        solicitud.ActualizarTrazabilidad([new(muestra.Id, Descripcion: "Descripción verificada",
            Lote: "001", ContenidoDeclarado: "No consta")]);
        Assert.Equal("Descripción verificada", muestra.Descripcion);
        Assert.Equal("001", muestra.Lote);
        Assert.Equal("Producto", muestra.Nombre);
        Assert.Equal(analisis, Assert.Single(solicitud.AnalisisSolicitados).AnalisisId);
        Assert.Throws<ArgumentException>(() => solicitud.ActualizarTrazabilidad([
            new(muestra.Id, FechaElaboracion: new(2027, 1, 1), FechaVencimiento: new(2026, 1, 1))]));
    }

    private static void Completar(
        Solicitud solicitud,
        IEnumerable<MuestraEntrada> muestras,
        IEnumerable<Guid>? analisis) => solicitud.Actualizar(
        "FISICOQUIMICO",
        Guid.CreateVersion7(),
        muestras,
        analisis,
        new("Cliente sintético", "Quito", "0991234567001", null, null, "cliente@prueba.local"),
        new("Cliente sintético", "Quito", "Cliente sintético", "0991234567001", null, "cliente@prueba.local"),
        new(FormaEntregaInforme.Digital, null, null, null, null));
}
