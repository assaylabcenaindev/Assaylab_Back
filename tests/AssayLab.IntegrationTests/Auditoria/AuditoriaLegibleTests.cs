using AssayLab.Api.Auditoria;
using AssayLab.Infrastructure.Auditoria;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.IntegrationTests.Auditoria;

public sealed class AuditoriaLegibleTests
{
    [Fact]
    public void CadaEntidadTieneUnModuloSeparadoSinAgruparSolicitudesCotizacionesYPagos()
    {
        Assert.Equal("solicitudes", CatalogoAuditoria.Modulo("Solicitud").Codigo);
        Assert.Equal("cotizaciones", CatalogoAuditoria.Modulo("Cotizacion").Codigo);
        Assert.Equal("pagos", CatalogoAuditoria.Modulo("RegistroPago").Codigo);
        Assert.Equal("roles", CatalogoAuditoria.Modulo("Rol").Codigo);
        Assert.Equal("formulas", CatalogoAuditoria.Modulo("FormulaVersion").Codigo);
        Assert.Equal("sistema", CatalogoAuditoria.Modulo("EntidadFutura").Codigo);
        var entidades = CatalogoAuditoria.Modulos.SelectMany(x => x.Entidades).ToArray();
        Assert.Equal(entidades.Length, entidades.Distinct().Count());
    }

    [Theory]
    [InlineData("CREACION", "creacion", "cambio")]
    [InlineData("MODIFICACION", "modificacion", "cambio")]
    [InlineData("ELIMINACION", "eliminacion", "cambio")]
    [InlineData("ROL_CREADO", "creacion", "accion")]
    [InlineData("USUARIO_ACTUALIZADO", "modificacion", "accion")]
    [InlineData("INFORME_AUTORIZADO", "decision", "accion")]
    [InlineData("INFORME_EMITIDO", "emision", "accion")]
    [InlineData("PDF_DESCARGADO", "descarga", "accion")]
    [InlineData("COTIZACION_REENVIADA", "envio", "accion")]
    [InlineData("LOGIN_EXITOSO", "acceso", "accion")]
    [InlineData("OT_CERRADA", "flujo", "accion")]
    [InlineData("OPERACION_FUTURA", "otras", "accion")]
    public void CategoriaPresentadaYFiltroSonLaMismaClasificacionExcluyente(string accion, string operacion, string tipo)
    {
        Assert.Equal(operacion, CatalogoAuditoria.Operacion(accion));
        Assert.Equal(tipo, CatalogoAuditoria.TipoRegistro(accion));
        var evento = AuditoriaEvento.Crear("Solicitud", "sintetico", accion, "OK", null, null, null, null, null, null, DateTime.UtcNow);
        foreach (var opcion in CatalogoAuditoria.Operaciones.Select(x => x.Codigo).Append("otras"))
            Assert.Equal(opcion == operacion, CatalogoAuditoria.FiltroOperacion(opcion).Compile()(evento));
    }

    [Fact]
    public void DetalleComparaSoloLosCamposModificadosYConservaMotivo()
    {
        const string antes = """{"nombre":"Muestra anterior","activo":true,"sinCambios":"Igual"}""";
        const string despues = """{"nombre":"Muestra corregida","activo":false,"sinCambios":"Igual","motivo":"Corrección verificada"}""";
        var comparacion = DetalleCambiosAuditoria.Construir(antes, despues, "MODIFICACION");
        Assert.Equal(3, comparacion.Cambios.Count);
        Assert.DoesNotContain(comparacion.Cambios, x => x.Ruta == "sinCambios");
        var nombre = Assert.Single(comparacion.Cambios, x => x.Ruta == "nombre");
        Assert.Equal("Nombre", nombre.Campo);
        Assert.Equal("Muestra anterior", nombre.Antes);
        Assert.Equal("Muestra corregida", nombre.Despues);
        Assert.Equal("Corrección verificada", comparacion.Motivo);
    }

    [Fact]
    public void DistingueCampoNuloDeValorQueNuncaSeRegistro()
    {
        var comparacion = DetalleCambiosAuditoria.Construir("""{"lote":null}""",
            """{"lote":"L-1","descripcion":"Dato posterior"}""", "MODIFICACION");
        var lote = Assert.Single(comparacion.Cambios, x => x.Ruta == "lote");
        Assert.True(lote.AntesRegistrado);
        Assert.Null(lote.Antes);
        var descripcion = Assert.Single(comparacion.Cambios, x => x.Ruta == "descripcion");
        Assert.False(descripcion.AntesRegistrado);
        Assert.Equal("sin_anterior", descripcion.Tipo);
    }

    [Fact]
    public void DespliegaSnapshotsAnidadosYSuprimeSecretosInclusoDentroDeJsonSerializado()
    {
        const string json = """
            {"datosSnapshotJson":"{\"muestra\":\"Muestra sintética\",\"passwordHash\":\"PELIGRO\",\"anexos\":[{\"titulo\":\"Anexo\"}]}",
             "credenciales":{"refreshToken":"PELIGRO","apiKey":"PELIGRO"},"sha256":"huella-documental"}
            """;
        var comparacion = DetalleCambiosAuditoria.Construir(null, json, "CREACION");
        Assert.Contains(comparacion.Cambios, x => x.Ruta == "datosSnapshotJson.muestra");
        Assert.Contains(comparacion.Cambios, x => x.Ruta == "datosSnapshotJson.anexos[0].titulo");
        Assert.DoesNotContain("PELIGRO", comparacion.DespuesJson);
        Assert.Contains("huella-documental", comparacion.DespuesJson);
        Assert.DoesNotContain("PELIGRO", DetalleCambiosAuditoria.Proteger(json));
        Assert.Contains(comparacion.Advertencias, x => x.Contains("credenciales"));
    }

    [Fact]
    public void JsonAnidadoMalformadoNoExponeCredencialesComoTexto()
    {
        const string json = """{"datos":"{\"passwordHash\":\"PELIGRO\","}""";
        var comparacion = DetalleCambiosAuditoria.Construir(null, json, "CREACION");
        Assert.DoesNotContain("PELIGRO", comparacion.DespuesJson);
        Assert.DoesNotContain("PELIGRO", DetalleCambiosAuditoria.Proteger(json));
        Assert.Contains(comparacion.Advertencias, x => x.Contains("no verificable"));
    }

    [Fact]
    public void RegistrosLegadosOAccionesSinAntesDespuesNoSeReconstruyenNiFallan()
    {
        var vacio = DetalleCambiosAuditoria.Construir(null, null, "LOGIN_EXITOSO");
        Assert.Empty(vacio.Cambios);
        Assert.Contains(vacio.Advertencias, x => x.Contains("No se reconstruye"));
        var legado = DetalleCambiosAuditoria.Construir("texto sin JSON", null, "MODIFICACION");
        Assert.Contains(legado.Advertencias, x => x.Contains("legado"));
        Assert.DoesNotContain("texto sin JSON", legado.AntesJson);
    }

    [Theory]
    [InlineData("persona", "solicitudes", "creacion", "SECRETARIA", "")]
    [InlineData("", "roles", "modificacion", "ADMIN", "")]
    [InlineData("valor % literal", "informes", "otras", "", "4474-00-FQ1")]
    [InlineData("", "", "", "ANALISTA", "2026-00001")]
    public void FiltrosSeTraducenAPostgreSqlSinEvaluacionDeTablaEnMemoria(
        string busqueda, string modulo, string operacion, string rol, string numero)
    {
        using var db = new AssayLabDbContext(new DbContextOptionsBuilder<AssayLabDbContext>()
            .UsarPostgreSqlAssayLab("Host=localhost;Database=solo_traduccion_sintetica;Username=sintetico").Options);
        var filtros = new FiltrosAuditoria(Busqueda: busqueda, Modulo: modulo, Operacion: operacion, Rol: rol,
            NumeroOrden: numero, Usuario: "Persona sintética", Desde: new DateOnly(2026, 11, 1),
            Hasta: new DateOnly(2026, 11, 30), DesfaseMinutos: -300);
        var sql = EndpointsAuditoria.ConstruirConsulta(db, filtros).OrderBy(x => x.OcurridoEn).Take(20).ToQueryString();
        Assert.Contains("SELECT", sql);
        Assert.Contains("auditoria_evento", sql);
        Assert.Contains("LIMIT", sql);
        if (busqueda.Length > 0) Assert.Contains("::text ILIKE", sql);
        if (numero.Length > 0) Assert.Contains("numeroInforme", sql);
    }
}
