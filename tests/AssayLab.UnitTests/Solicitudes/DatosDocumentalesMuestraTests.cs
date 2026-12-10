using AssayLab.Domain.Portal;
using AssayLab.Domain.Solicitudes;

namespace AssayLab.UnitTests.Solicitudes;

public sealed class DatosDocumentalesMuestraTests
{
    [Fact]
    public void OmitirServicioYOfertaNoBorraLosMetadatosHistoricos()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        solicitud.Actualizar("Servicio histórico", null, [new("")], [], numeroOfertaServicios: "OFERTA-HISTORICA");
        solicitud.Actualizar(null, null, null, null);
        Assert.Equal("Servicio histórico", solicitud.TipoServicio);
        Assert.Equal("OFERTA-HISTORICA", solicitud.NumeroOfertaServicios);
    }

    [Fact]
    public void SolicitudCompletaNoExigeServicioOfertaNiIdentificacionAdelantada()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Cliente sintético"));
        solicitud.Actualizar(null, null, [new("")], [Guid.NewGuid()],
            new("Cliente", "Dirección", "0991234567001", null, null, "prueba@example.test"),
            new("Informe", "Dirección", "Calidad", "0991234567001", null, "prueba@example.test"),
            new(FormaEntregaInforme.Digital, null, null, null, null));
        Assert.True(solicitud.Validar());
        Assert.Null(solicitud.TipoServicio);
        Assert.Null(solicitud.NumeroOfertaServicios);
    }

    [Fact]
    public void FechasAutomaticasSonDistintasIdempotentesYUsanElDiaDeEcuador()
    {
        var muestra = new Muestra(Guid.NewGuid(), new(""));
        var llegada = new DateTime(2026, 12, 8, 2, 30, 0, DateTimeKind.Utc);
        muestra.RegistrarLlegadaLaboratorio(llegada);
        Assert.Equal(new DateOnly(2026, 12, 7), muestra.FechaRecepcion);
        Assert.Null(muestra.PeriodoEnsayoInicio);
        muestra.RegistrarInicioEnsayo(llegada.AddDays(1));
        Assert.Equal(new DateOnly(2026, 12, 8), muestra.PeriodoEnsayoInicio);
        Assert.Null(muestra.PeriodoEnsayoFin);
        muestra.RegistrarInicioEnsayo(llegada.AddDays(2));
        muestra.RegistrarFinEnsayo(llegada.AddDays(3));
        var fechas = muestra.DatosDocumentalesJson;
        muestra.RegistrarLlegadaLaboratorio(llegada.AddDays(9));
        muestra.RegistrarFinEnsayo(llegada.AddDays(9));
        Assert.Equal(fechas, muestra.DatosDocumentalesJson);
        Assert.Equal(new DateOnly(2026, 12, 10), muestra.PeriodoEnsayoFin);
        Assert.Equal(new DateOnly(2026, 12, 8), muestra.PeriodoEnsayoInicio);
    }

    [Fact]
    public void AutomatizacionNoReinterpretaFechasHistoricas()
    {
        var muestra = new Muestra(Guid.NewGuid(), new("Histórica",
            DatosDocumentales: new(FechaRecepcion: "11/2026", PeriodoEnsayo: "Noviembre 2026")));
        var anterior = muestra.DatosDocumentalesJson;
        muestra.RegistrarLlegadaLaboratorio(DateTime.UtcNow);
        muestra.RegistrarInicioEnsayo(DateTime.UtcNow);
        muestra.RegistrarFinEnsayo(DateTime.UtcNow);
        Assert.Equal(anterior, muestra.DatosDocumentalesJson);
        Assert.Null(muestra.PeriodoEnsayoInicio);
        Assert.Null(muestra.PeriodoEnsayoFin);
    }

    [Fact]
    public void FechasAutomaticasRechazanHoraLocal() =>
        Assert.Throws<ArgumentException>(() => new Muestra(Guid.NewGuid(), new(""))
            .RegistrarLlegadaLaboratorio(new DateTime(2026, 12, 8)));

    [Theory]
    [InlineData("10-2026", "09-2026")]
    [InlineData("2026-10", "2026-09-23")]
    [InlineData("2026-10-01T13:05", "2026-09-23")]
    public void RechazaElaboracionPosteriorInclusoConDistintaPrecision(string elaboracion, string vencimiento)
    {
        Assert.Throws<ArgumentException>(() => new Muestra(Guid.NewGuid(), new("Producto sintético",
            DatosDocumentales: new(elaboracion, vencimiento))));
    }

    [Fact]
    public void FechasMensualesYDesconocidas_SeConservanSinInventarDia()
    {
        var muestra = new Muestra(Guid.NewGuid(), new("Producto sintético",
            DatosDocumentales: new("09/2026", "2028-09", "24-09-2026", "No consta/No consta")));
        Assert.Null(muestra.FechaElaboracion);
        Assert.Null(muestra.FechaVencimiento);
        Assert.Null(muestra.FechaHoraToma);
        Assert.Equal(new DateOnly(2026, 9, 24), muestra.FechaRecepcion);
        Assert.Equal("09/2026", muestra.DatosDocumentales.FechaElaboracion);
        muestra.ActualizarTrazabilidad(new(muestra.Id, DatosDocumentales: new(FechaElaboracion: "2026-09-20")));
        Assert.Equal(new DateOnly(2026, 9, 20), muestra.FechaElaboracion);
        Assert.Equal("2028-09", muestra.DatosDocumentales.FechaVencimiento);
        muestra.ActualizarTrazabilidad(new(muestra.Id, DatosDocumentales: new(FechaElaboracion: "")));
        Assert.Null(muestra.FechaElaboracion);
        Assert.Equal("", muestra.DatosDocumentales.FechaElaboracion);
    }

    [Fact]
    public void CalendarioYPeriodo_ActualizanFechasOperativasYRechazanRangosIncoherentes()
    {
        var muestra = new Muestra(Guid.NewGuid(), new("Producto sintético",
            DatosDocumentales: new("2026-01-01", "2027-01-01", FechaHoraToma: "2026-02-01T12:20",
                PeriodoEnsayo: "09-02-2026 — 04-03-2026")));
        Assert.Equal(new DateOnly(2026, 2, 9), muestra.PeriodoEnsayoInicio);
        Assert.Equal(new DateOnly(2026, 3, 4), muestra.PeriodoEnsayoFin);
        Assert.Equal(DateTimeKind.Utc, muestra.FechaHoraToma!.Value.Kind);
        Assert.Throws<ArgumentException>(() => muestra.ActualizarTrazabilidad(new(muestra.Id,
            DatosDocumentales: new(PeriodoEnsayo: "2026-03-10 — 2026-03-01"))));
    }

    [Fact]
    public void VerificacionInforme_SincronizaSoloDatosCompartidosYConservaFacturacionAnalisisYEstado()
    {
        var solicitud = new Solicitud(new Cliente("0991234567001", "Facturación sintética"));
        var analisis = Guid.NewGuid();
        solicitud.Actualizar("ENSAYO", null, [new("Producto sintético", "Alimento", "1 unidad",
            Conservacion: ConservacionMuestra.Ambiente)], [analisis],
            new("Facturación sintética", "Dirección fiscal", "0991234567001", null, null, "prueba@example.test"),
            new("Informe original", "Dirección original", "Destino", "0991234567001", null, "prueba@example.test"),
            new(FormaEntregaInforme.Digital, null, null, null, null));
        Assert.True(solicitud.Validar());
        solicitud.EnviarARevisionCliente();
        solicitud.RegistrarDecisionSolicitud(DecisionSolicitudCliente.Aprobar);
        solicitud.MarcarCotizada(); solicitud.AprobarCotizacion(); solicitud.RegistrarPago(true);
        solicitud.IniciarAnalisis(); solicitud.EnviarAInforme();
        var verificados = new DatosMuestraVerificados("Suplemento", "Descripción verificada", "001", "Frasco", "100 g", "95 g",
            "Lugar declarado", "Cliente", "Ambiente", null, new("09/2026", "09/2028", "24-09-2026"),
            new(Otros: [new("Consistencia", "Espesa")]));
        solicitud.VerificarDatosDesdeInforme("Informe corregido", "Dirección corregida", verificados);
        Assert.Equal("Informe corregido", solicitud.InformeRazonSocial);
        Assert.Equal("Facturación sintética", solicitud.FacturacionRazonSocial);
        Assert.Equal(EstadoSolicitud.EnInforme, solicitud.Estado);
        Assert.Equal(analisis, Assert.Single(solicitud.AnalisisSolicitados).AnalisisId);
        var muestra = Assert.Single(solicitud.Muestras);
        Assert.Equal("Suplemento", muestra.Matriz);
        Assert.Equal("Producto sintético", muestra.Nombre);
        Assert.Equal("Descripción verificada", muestra.Descripcion);
        Assert.Equal("09/2026", muestra.DatosDocumentales.FechaElaboracion);
        Assert.Null(muestra.FechaElaboracion);
        Assert.Single(muestra.OtrosOrganolepticos);
        solicitud.Finalizar();
        Assert.Throws<InvalidOperationException>(() => solicitud.VerificarDatosDesdeInforme(
            "Revisión posterior", "Dirección corregida", verificados));
        solicitud.VerificarDatosDesdeInforme("Revisión posterior", "Dirección corregida", verificados,
            revisarProcesoFinalizado: true);
        Assert.Equal(EstadoSolicitud.Finalizada, solicitud.Estado);
        Assert.Equal("Facturación sintética", solicitud.FacturacionRazonSocial);
        Assert.Equal(analisis, Assert.Single(solicitud.AnalisisSolicitados).AnalisisId);
    }
}
