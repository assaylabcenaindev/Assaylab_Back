using AssayLab.Domain.Cotizaciones;

namespace AssayLab.UnitTests.Cotizaciones;

public sealed class CotizacionTests
{
    [Fact]
    public void Crear_CongelaClienteLineasYTotalesDecimales()
    {
        var analisisId = Guid.NewGuid();
        var cotizacion = CrearCotizacion(analisisId, cantidad: 2m, precio: 10.125m, descuento: 1m, impuesto: 12m);

        Assert.Equal(EstadoCotizacion.Borrador, cotizacion.Estado);
        Assert.Equal("0999999999001", cotizacion.ClienteIdentificacion);
        Assert.Equal("Cliente sintético", cotizacion.ClienteRazonSocial);
        var linea = Assert.Single(cotizacion.Lineas);
        Assert.Equal(analisisId, linea.AnalisisId);
        Assert.Equal(20.25m, linea.Subtotal);
        Assert.Equal(20.25m, cotizacion.Subtotal);
        Assert.Equal(1m, cotizacion.Descuento);
        Assert.Equal(2.31m, cotizacion.Impuesto);
        Assert.Equal(21.56m, cotizacion.Total);
    }

    [Fact]
    public void Actualizar_RechazaAnalisisDuplicados()
    {
        var analisisId = Guid.NewGuid();
        var cotizacion = CrearCotizacion(analisisId);
        var lineas = new[]
        {
            Linea(analisisId, 1m, 5m),
            Linea(analisisId, 2m, 5m),
        };

        var error = Assert.Throws<ArgumentException>(() => cotizacion.Actualizar(lineas, 0m, 0m, null, null));
        Assert.Contains("repetir", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Emitir_EsIdempotenteConLaMismaClaveEInmutable()
    {
        var cotizacion = CrearCotizacion(Guid.NewGuid());
        var usuarioId = Guid.NewGuid();

        Assert.True(cotizacion.Emitir("emision-001", usuarioId, DateTime.UtcNow));
        Assert.False(cotizacion.Emitir("emision-001", usuarioId, DateTime.UtcNow));
        Assert.Equal(EstadoCotizacion.Emitida, cotizacion.Estado);
        Assert.Throws<InvalidOperationException>(() => cotizacion.Emitir("otra-clave", usuarioId, DateTime.UtcNow));
        Assert.Throws<InvalidOperationException>(() => cotizacion.Actualizar(
            [Linea(cotizacion.Lineas.Single().AnalisisId, 2m, 5m)],
            0m,
            0m,
            null,
            null));
    }

    [Fact]
    public void CrearNuevaVersion_CopiaSnapshotImportesYLineasSinMutarOrigen()
    {
        var origen = CrearCotizacion(Guid.NewGuid(), cantidad: 2m, precio: 10.125m, descuento: 1m, impuesto: 12m);
        origen.Emitir("emitir-v1", Guid.NewGuid(), DateTime.UtcNow);

        var nueva = Cotizacion.CrearNuevaVersion(origen, 2, "Ajuste interno solicitado", "version-v2");

        Assert.Equal(EstadoCotizacion.Emitida, origen.Estado);
        Assert.Equal(EstadoCotizacion.Borrador, nueva.Estado);
        Assert.Equal(origen.Id, nueva.CotizacionOrigenId);
        Assert.Equal("Ajuste interno solicitado", nueva.MotivoVersion);
        Assert.Equal(2, nueva.NumeroVersion);
        Assert.Equal(origen.ClienteIdentificacion, nueva.ClienteIdentificacion);
        Assert.Equal(origen.Subtotal, nueva.Subtotal);
        Assert.Equal(origen.Descuento, nueva.Descuento);
        Assert.Equal(origen.Impuesto, nueva.Impuesto);
        Assert.Equal(origen.Total, nueva.Total);
        Assert.Equal(origen.Lineas.Single().PrecioUnitario, nueva.Lineas.Single().PrecioUnitario);
        Assert.NotEqual(origen.Lineas.Single().Id, nueva.Lineas.Single().Id);
    }

    [Fact]
    public void CrearNuevaVersion_ExigeOrigenEmitidoMotivoYVersionPosterior()
    {
        var borrador = CrearCotizacion(Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(() => Cotizacion.CrearNuevaVersion(borrador, 2, "Motivo", "version-v2"));

        borrador.Emitir("emitir-v1", Guid.NewGuid(), DateTime.UtcNow);
        Assert.Throws<ArgumentException>(() => Cotizacion.CrearNuevaVersion(borrador, 2, " ", "version-v2"));
        Assert.Throws<ArgumentOutOfRangeException>(() => Cotizacion.CrearNuevaVersion(borrador, 1, "Motivo", "version-v2"));
    }

    [Fact]
    public void Reemplazar_SoloPermiteTransicionDesdeEmitida()
    {
        var cotizacion = CrearCotizacion(Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(cotizacion.MarcarReemplazada);

        cotizacion.Emitir("emitir-v1", Guid.NewGuid(), DateTime.UtcNow);
        cotizacion.MarcarReemplazada();

        Assert.Equal(EstadoCotizacion.Reemplazada, cotizacion.Estado);
        cotizacion.MarcarReemplazada();
        Assert.Throws<InvalidOperationException>(() => cotizacion.Emitir("emitir-otra", Guid.NewGuid(), DateTime.UtcNow));
    }

    private static Cotizacion CrearCotizacion(
        Guid analisisId,
        decimal cantidad = 1m,
        decimal precio = 5m,
        decimal descuento = 0m,
        decimal impuesto = 0m) => new(
            Guid.NewGuid(),
            "2026-00001",
            1,
            new DatosClienteCotizacion("0999999999001", "Cliente sintético", null, null, null, "cliente@ejemplo.invalid"),
            [Linea(analisisId, cantidad, precio)],
            descuento,
            impuesto);

    private static LineaCotizacionEntrada Linea(Guid analisisId, decimal cantidad, decimal precio) =>
        new(analisisId, "AN-01", "Análisis sintético", "MÉTODO-PROTOTIPO", "u", cantidad, precio);
}
