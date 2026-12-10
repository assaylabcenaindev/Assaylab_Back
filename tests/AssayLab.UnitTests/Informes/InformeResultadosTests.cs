using AssayLab.Domain.Informes;

namespace AssayLab.UnitTests.Informes;

public sealed class InformeResultadosTests
{
    [Fact]
    public void EmisionConservaElSnapshotFinalYNoPermiteCambiarloDespues()
    {
        var usuario = Guid.NewGuid();
        var informe = new InformeResultados(Guid.NewGuid(), Guid.NewGuid(), 1,
            "{\"fechaEmision\":\"2026-12-01\"}", usuario);
        informe.Autorizar(null, null, usuario, DateTime.UtcNow);
        const string final = "{\"fechaEmision\":\"2026-12-08\"}";
        informe.Emitir(Guid.NewGuid(), new string('a', 64), "emision-fecha-real", usuario, DateTime.UtcNow, final);
        Assert.Equal(final, informe.DatosSnapshotJson);
        Assert.Throws<InvalidOperationException>(() => informe.Emitir(Guid.NewGuid(),
            new string('a', 64), "otra", usuario, DateTime.UtcNow, "{}"));
        Assert.Equal(final, informe.DatosSnapshotJson);
    }

    [Fact]
    public void FlujoCompletoExigeRevisionAutorizacionEmisionYMotivoDeAnulacion()
    {
        var usuario = Guid.CreateVersion7();
        var firma = Guid.CreateVersion7();
        var sello = Guid.CreateVersion7();
        var informe = new InformeResultados(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            1,
            "{\"numeroInforme\":\"AL-2026-00001\"}",
            usuario);
        var ahora = DateTime.SpecifyKind(new DateTime(2026, 10, 24, 1, 0, 0), DateTimeKind.Utc);

        Assert.Equal(EstadoInformeResultados.EnRevision, informe.Estado);
        informe.Autorizar(firma, sello, usuario, ahora);
        Assert.Equal(EstadoInformeResultados.Autorizado, informe.Estado);
        informe.Emitir(Guid.CreateVersion7(), new string('a', 64), "emision-1", usuario, ahora.AddMinutes(1));
        Assert.Equal(EstadoInformeResultados.Emitido, informe.Estado);
        Assert.Throws<ArgumentException>(() => informe.Anular(" ", usuario, ahora.AddMinutes(2)));
        informe.Anular("Se corrige la identificación del lote.", usuario, ahora.AddMinutes(2));

        Assert.Equal(EstadoInformeResultados.Anulado, informe.Estado);
        Assert.Equal("Se corrige la identificación del lote.", informe.MotivoAnulacion);
        Assert.NotNull(informe.DocumentoFinalId);
    }

    [Fact]
    public void PuedeEmitirSinCredencialesPeroNoConUnaSola()
    {
        var usuario = Guid.NewGuid();
        var informe = new InformeResultados(Guid.NewGuid(), Guid.NewGuid(), 1, "{}", usuario);
        var ahora = DateTime.UtcNow;

        Assert.Throws<ArgumentException>(() => informe.Autorizar(Guid.NewGuid(), null, usuario, ahora));
        informe.Autorizar(null, null, usuario, ahora);
        informe.Emitir(Guid.NewGuid(), new string('a', 64), "emision-sin-imagenes", usuario, ahora);

        Assert.Equal(EstadoInformeResultados.Emitido, informe.Estado);
        Assert.Equal(usuario, informe.AutorizadoPorId);
        Assert.Null(informe.FirmaUsuarioId);
        Assert.Null(informe.SelloUsuarioId);
        Assert.NotNull(informe.QrTokenHash);
    }

    [Fact]
    public void CorreccionImpideAutorizarLaMismaVersion()
    {
        var usuario = Guid.CreateVersion7();
        var informe = new InformeResultados(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            3,
            "{\"resultados\":[]}",
            usuario);

        informe.SolicitarCorreccion();

        Assert.Equal(EstadoInformeResultados.CorreccionSolicitada, informe.Estado);
        Assert.Throws<InvalidOperationException>(() => informe.Autorizar(
            Guid.CreateVersion7(), Guid.CreateVersion7(), usuario, DateTime.UtcNow));
    }

    [Fact]
    public void ComplementosSoloCambianAntesDeLaAutorizacion()
    {
        var usuario = Guid.CreateVersion7();
        var informe = new InformeResultados(Guid.CreateVersion7(), Guid.CreateVersion7(), 1,
            "{\"notas\":null}", usuario);
        var vistaPrevia = Guid.CreateVersion7();
        informe.AsociarVistaPrevia(vistaPrevia);
        var nuevaVistaPrevia = Guid.CreateVersion7();

        informe.ActualizarBorrador("{\"notas\":\"Dato comprobado\"}", nuevaVistaPrevia);

        Assert.Equal(nuevaVistaPrevia, informe.VistaPreviaDocumentoId);
        Assert.Contains("Dato comprobado", informe.DatosSnapshotJson);
        informe.Autorizar(Guid.CreateVersion7(), Guid.CreateVersion7(), usuario, DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => informe.ActualizarBorrador(
            "{\"notas\":\"Cambio tardío\"}", Guid.CreateVersion7()));
    }

    [Fact]
    public void ReabrirDevuelveElInformeARevisionYLimpiaLaEmision()
    {
        var usuario = Guid.CreateVersion7();
        var informe = new InformeResultados(Guid.CreateVersion7(), Guid.CreateVersion7(), 1,
            "{\"notas\":null}", usuario);
        var ahora = DateTime.SpecifyKind(new DateTime(2026, 11, 20, 1, 0, 0), DateTimeKind.Utc);
        informe.Autorizar(null, null, usuario, ahora);
        informe.Emitir(Guid.CreateVersion7(), new string('d', 64), "emision-reabrir", usuario, ahora.AddMinutes(1));

        informe.Reabrir();

        Assert.Equal(EstadoInformeResultados.EnRevision, informe.Estado);
        Assert.Null(informe.DocumentoFinalId);
        Assert.Null(informe.QrTokenHash);
        Assert.Null(informe.ClaveIdempotenciaEmision);
        Assert.Null(informe.EmitidoEn);
        Assert.Null(informe.AutorizadoEn);
        Assert.Null(informe.FirmaUsuarioId);
        Assert.InRange(informe.DatosSnapshotJson.Length, 1, 100_000);
    }

    [Fact]
    public void ReabrirSoloAplicaAUnInformeEmitido()
    {
        var informe = new InformeResultados(Guid.CreateVersion7(), Guid.CreateVersion7(), 1, "{}", Guid.CreateVersion7());

        Assert.Throws<InvalidOperationException>(() => informe.Reabrir());
    }

    [Fact]
    public void FirmaSoloPermiteDesactivacionSinPerderMetadatos()
    {
        var firma = new FirmaUsuario(
            Guid.CreateVersion7(),
            "firma.png",
            "image/png",
            "firmas/usuario/firma.png",
            new string('b', 64),
            1200);

        firma.Desactivar();

        Assert.False(firma.Activa);
        Assert.Equal("firma.png", firma.NombreArchivo);
        Assert.Equal(1200, firma.TamanoBytes);
    }

    [Fact]
    public void SelloSoloPermiteDesactivacionSinPerderMetadatos()
    {
        var sello = new SelloUsuario(
            Guid.CreateVersion7(),
            "sello.png",
            "image/png",
            "sellos/usuario/sello.png",
            new string('c', 64),
            900);

        sello.Desactivar();

        Assert.False(sello.Activa);
        Assert.Equal("sello.png", sello.NombreArchivo);
        Assert.Equal(900, sello.TamanoBytes);
    }
}
