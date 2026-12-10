using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using AssayLab.Api.Identidad;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.Portal;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Cotizaciones;

[Trait("Categoria", "HTTP")]
public sealed class CotizacionesHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private const string Clave = "ClaveLocalPrueba!2026";

    [Fact]
    public async Task Cotizacion_CongelaPrecios_EmiteIdempotenteYQuedaInmutable()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "cotizacion-qa", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);

        var solicitud = await CrearSolicitudAsync(cliente, fabrica.Services, completa: true);
        var crear = await cliente.PostAsJsonAsync($"/api/v1/solicitudes/{solicitud.Id}/cotizaciones", new { });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var cotizacion = (await crear.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await cliente.SendAsync(CrearEmision(cotizacion.Id, cotizacion.Version, "sin-datos"))).StatusCode);
        cotizacion = await CotizacionDocumentadaPrueba.PrepararAsync<JsonCotizacion>(cliente, fabrica.Services, cotizacion.Id);
        Assert.Equal("borrador", cotizacion.Estado);
        Assert.Equal(solicitud.NumeroOrden, cotizacion.NumeroOrden);
        Assert.Equal("Cliente cotización sintético", cotizacion.Cliente.RazonSocial);
        var lineaInicial = Assert.Single(cotizacion.Lineas);
        Assert.True(lineaInicial.PrecioUnitario > 0m);
        Assert.Equal(lineaInicial.Subtotal, cotizacion.Subtotal);
        Assert.Equal(cotizacion.Subtotal, cotizacion.Total);

        await CambiarListaVigenteAsync(fabrica.Services, lineaInicial.AnalisisId, 99m);
        var actualizar = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/cotizaciones/{cotizacion.Id}")
        {
            Content = JsonContent.Create(new
            {
                lineas = new[] { new { analisisId = lineaInicial.AnalisisId, cantidad = 2m } },
                descuento = 1m,
                porcentajeImpuesto = 15m,
                observaciones = "BORRADOR - DATOS SINTÉTICOS",
            }),
        };
        actualizar.Headers.TryAddWithoutValidation("If-Match", $"\"{cotizacion.Version}\"");
        var actualizadaHttp = await cliente.SendAsync(actualizar);
        Assert.Equal(HttpStatusCode.OK, actualizadaHttp.StatusCode);
        var actualizada = (await actualizadaHttp.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        Assert.Equal(lineaInicial.PrecioUnitario, Assert.Single(actualizada.Lineas).PrecioUnitario);
        Assert.Equal(decimal.Round((lineaInicial.PrecioUnitario * 2m - 1m) * .15m, 2, MidpointRounding.AwayFromZero), actualizada.Impuesto);
        Assert.Equal(actualizada.Subtotal - actualizada.Descuento + actualizada.Impuesto, actualizada.Total);

        const string claveIdempotencia = "emitir-cotizacion-prueba-001";
        var emitir = CrearEmision(cotizacion.Id, actualizada.Version, claveIdempotencia);
        var emitidaHttp = await cliente.SendAsync(emitir);
        Assert.Equal(HttpStatusCode.OK, emitidaHttp.StatusCode);
        var emitida = (await emitidaHttp.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        Assert.Equal("emitida", emitida.Estado);
        Assert.NotNull(emitida.EmitidaEn);
        Assert.Equal(lineaInicial.PrecioUnitario, Assert.Single(emitida.Lineas).PrecioUnitario);

        var repetida = await cliente.SendAsync(CrearEmision(cotizacion.Id, actualizada.Version, claveIdempotencia));
        Assert.Equal(HttpStatusCode.OK, repetida.StatusCode);
        var emitidaRepetida = (await repetida.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        Assert.Equal(emitida.Id, emitidaRepetida.Id);
        Assert.Equal(emitida.Version, emitidaRepetida.Version);
        Assert.Equal(emitida.EmitidaEn!.Value, emitidaRepetida.EmitidaEn!.Value, TimeSpan.FromMilliseconds(1));
        Assert.Equal(emitida.Total, emitidaRepetida.Total);

        var otraClave = await cliente.SendAsync(CrearEmision(cotizacion.Id, emitida.Version, "otra-clave"));
        Assert.Equal(HttpStatusCode.Conflict, otraClave.StatusCode);

        var editarEmitida = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/cotizaciones/{cotizacion.Id}")
        {
            Content = JsonContent.Create(new { lineas = new[] { new { analisisId = lineaInicial.AnalisisId, cantidad = 3m } } }),
        };
        editarEmitida.Headers.TryAddWithoutValidation("If-Match", $"\"{emitida.Version}\"");
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.SendAsync(editarEmitida)).StatusCode);

        var historial = await cliente.GetFromJsonAsync<IReadOnlyList<JsonCotizacion>>($"/api/v1/procesos/{solicitud.NumeroOrden}/cotizaciones");
        var registrada = Assert.Single(historial!);
        Assert.Equal(emitida.Id, registrada.Id);
        Assert.Equal(emitida.Version, registrada.Version);
        Assert.Equal(emitida.Total, registrada.Total);
        await using var db = fixture.CrearContexto();
        Assert.Equal(EstadoSolicitud.Cotizada, (await db.Solicitudes.SingleAsync(x => x.Id == solicitud.Id)).Estado);
        Assert.True(await db.AuditoriaEventos.AnyAsync(x => x.EntidadId == cotizacion.Id.ToString() && x.Accion == "COTIZACION_EMITIDA"));
    }

    [Fact]
    public async Task Cotizacion_RechazaSolicitudIncompletaYUsuariosSinPermiso()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "cotizacion-incompleta", "SECRETARIA");
        await AutenticarAsync(cliente, secretaria.Email!);
        var solicitud = await CrearSolicitudAsync(cliente, fabrica.Services, completa: false);

        var incompleta = await cliente.PostAsJsonAsync($"/api/v1/solicitudes/{solicitud.Id}/cotizaciones", new { });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, incompleta.StatusCode);

        var anonimo = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync($"/api/v1/cotizaciones/{Guid.CreateVersion7()}")).StatusCode);
        var analista = await CrearUsuarioAsync(fabrica.Services, "cotizacion-sin-permiso", "ANALISTA");
        await AutenticarAsync(cliente, analista.Email!);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync($"/api/v1/cotizaciones/{Guid.CreateVersion7()}")).StatusCode);
    }

    [Fact]
    public async Task NuevaVersion_CopiaSnapshot_EsIdempotenteYReemplazaLaEmitidaAnterior()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "recotizacion-qa", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);

        var solicitud = await CrearSolicitudAsync(cliente, fabrica.Services, completa: true);
        var crearV1 = await cliente.PostAsJsonAsync($"/api/v1/solicitudes/{solicitud.Id}/cotizaciones", new { descuento = 1m, porcentajeImpuesto = 15m });
        Assert.Equal(HttpStatusCode.Created, crearV1.StatusCode);
        var borradorV1 = (await crearV1.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        borradorV1 = await CotizacionDocumentadaPrueba.PrepararAsync<JsonCotizacion>(cliente, fabrica.Services, borradorV1.Id);
        var emitirV1 = await cliente.SendAsync(CrearEmision(borradorV1.Id, borradorV1.Version, "emitir-rec-v1"));
        Assert.Equal(HttpStatusCode.OK, emitirV1.StatusCode);
        var v1 = (await emitirV1.Content.ReadFromJsonAsync<JsonCotizacion>())!;

        var sinMotivo = await cliente.SendAsync(CrearNuevaVersion(v1.Id, v1.Version, "version-sin-motivo", " "));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, sinMotivo.StatusCode);

        const string claveVersion = "recotizacion-version-v2";
        const string motivo = "Ajuste interno de alcance con datos sintéticos";
        var crearV2 = await cliente.SendAsync(CrearNuevaVersion(v1.Id, v1.Version, claveVersion, motivo));
        Assert.Equal(HttpStatusCode.Created, crearV2.StatusCode);
        var v2 = (await crearV2.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        Assert.Equal(2, v2.NumeroVersion);
        Assert.Equal("borrador", v2.Estado);
        Assert.Equal(v1.Id, v2.CotizacionOrigenId);
        Assert.Equal(motivo, v2.MotivoVersion);
        Assert.Equal(v1.Cliente, v2.Cliente);
        Assert.Equal(v1.Total, v2.Total);
        Assert.Equal(v1.Lineas.Single().PrecioUnitario, v2.Lineas.Single().PrecioUnitario);
        Assert.NotEqual(v1.Lineas.Single().Id, v2.Lineas.Single().Id);

        var repetirV2 = await cliente.SendAsync(CrearNuevaVersion(v1.Id, v1.Version, claveVersion, motivo));
        Assert.Equal(HttpStatusCode.OK, repetirV2.StatusCode);
        Assert.Equal(v2.Id, (await repetirV2.Content.ReadFromJsonAsync<JsonCotizacion>())!.Id);

        var otraSolicitud = await CrearSolicitudAsync(cliente, fabrica.Services, completa: true);
        var crearOtraV1 = await cliente.PostAsJsonAsync($"/api/v1/solicitudes/{otraSolicitud.Id}/cotizaciones", new { });
        var otroBorradorV1 = (await crearOtraV1.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        otroBorradorV1 = await CotizacionDocumentadaPrueba.PrepararAsync<JsonCotizacion>(cliente, fabrica.Services, otroBorradorV1.Id);
        var emitirOtraV1 = await cliente.SendAsync(CrearEmision(otroBorradorV1.Id, otroBorradorV1.Version, "emitir-otro-origen-v1"));
        var otraV1 = (await emitirOtraV1.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        var mismaClaveOtroOrigen = await cliente.SendAsync(CrearNuevaVersion(otraV1.Id, otraV1.Version, claveVersion, "Ajuste independiente"));
        Assert.Equal(HttpStatusCode.Created, mismaClaveOtroOrigen.StatusCode);
        Assert.NotEqual(v2.Id, (await mismaClaveOtroOrigen.Content.ReadFromJsonAsync<JsonCotizacion>())!.Id);

        var editarV2 = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/cotizaciones/{v2.Id}")
        {
            Content = JsonContent.Create(new
            {
                lineas = new[] { new { analisisId = v2.Lineas.Single().AnalisisId, cantidad = 2m } },
                descuento = 0m,
                porcentajeImpuesto = 15m,
                observaciones = "RECOTIZACIÓN - DATOS SINTÉTICOS",
            }),
        };
        editarV2.Headers.TryAddWithoutValidation("If-Match", $"\"{v2.Version}\"");
        var editarV2Http = await cliente.SendAsync(editarV2);
        Assert.Equal(HttpStatusCode.OK, editarV2Http.StatusCode);
        var v2Editada = (await editarV2Http.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        Assert.Equal(2m, v2Editada.Lineas.Single().Cantidad);
        Assert.NotEqual(v1.Total, v2Editada.Total);

        var emitirV2 = await cliente.SendAsync(CrearEmision(v2.Id, v2Editada.Version, "emitir-rec-v2"));
        Assert.Equal(HttpStatusCode.OK, emitirV2.StatusCode);
        var v2Emitida = (await emitirV2.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        Assert.Equal("emitida", v2Emitida.Estado);

        var historial = await cliente.GetFromJsonAsync<IReadOnlyList<JsonCotizacion>>($"/api/v1/procesos/{solicitud.NumeroOrden}/cotizaciones");
        Assert.Equal(2, historial!.Count);
        Assert.Equal("emitida", historial.Single(x => x.Id == v2.Id).Estado);
        var v1Reemplazada = historial.Single(x => x.Id == v1.Id);
        Assert.Equal("reemplazada", v1Reemplazada.Estado);
        Assert.Equal(v1.Total, v1Reemplazada.Total);
        Assert.Equal(v1.Lineas.Single().PrecioUnitario, v1Reemplazada.Lineas.Single().PrecioUnitario);
        Assert.Equal(motivo, historial.Single(x => x.Id == v2.Id).MotivoVersion);

        var recotizarReemplazada = await cliente.SendAsync(CrearNuevaVersion(v1.Id, v1Reemplazada.Version, "version-vieja", "No permitido"));
        Assert.Equal(HttpStatusCode.Conflict, recotizarReemplazada.StatusCode);

        await using var db = fixture.CrearContexto();
        Assert.Equal(1, await db.Cotizaciones.CountAsync(x => x.SolicitudId == solicitud.Id && x.Estado == EstadoCotizacion.Emitida));
        Assert.True(await db.AuditoriaEventos.AnyAsync(x => x.EntidadId == v2.Id.ToString() && x.Accion == "COTIZACION_NUEVA_VERSION_CREADA"));
        Assert.True(await db.AuditoriaEventos.AnyAsync(x => x.EntidadId == v1.Id.ToString() && x.Accion == "COTIZACION_REEMPLAZADA"));
    }

    [Fact]
    public async Task NuevaVersion_Concurrente_DejaUnSoloBorradorYLaOtraOperacionRespondeConflicto()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "recotizacion-concurrente", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);

        var solicitud = await CrearSolicitudAsync(cliente, fabrica.Services, completa: true);
        var crear = await cliente.PostAsJsonAsync($"/api/v1/solicitudes/{solicitud.Id}/cotizaciones", new { });
        var borrador = (await crear.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        borrador = await CotizacionDocumentadaPrueba.PrepararAsync<JsonCotizacion>(cliente, fabrica.Services, borrador.Id);
        var emitir = await cliente.SendAsync(CrearEmision(borrador.Id, borrador.Version, "emitir-concurrente-v1"));
        var emitida = (await emitir.Content.ReadFromJsonAsync<JsonCotizacion>())!;

        var resultados = await Task.WhenAll(
            cliente.SendAsync(CrearNuevaVersion(emitida.Id, emitida.Version, "concurrente-a", "Ajuste concurrente A")),
            cliente.SendAsync(CrearNuevaVersion(emitida.Id, emitida.Version, "concurrente-b", "Ajuste concurrente B")));

        Assert.Single(resultados, x => x.StatusCode == HttpStatusCode.Created);
        Assert.Single(resultados, x => x.StatusCode == HttpStatusCode.Conflict);
        await using var db = fixture.CrearContexto();
        Assert.Equal(1, await db.Cotizaciones.CountAsync(x => x.SolicitudId == solicitud.Id && x.Estado == EstadoCotizacion.Borrador));
        Assert.Equal(2, await db.Cotizaciones.CountAsync(x => x.SolicitudId == solicitud.Id));
    }

    [Fact]
    public async Task DocumentoCotizacion_GeneraPdfInmutable_VerificaIntegridadYVersionaPlantilla()
    {
        await PrepararBaseAsync();
        var directorio = Path.Combine(Path.GetTempPath(), "assaylab-documentos-http", Guid.CreateVersion7().ToString("N"));
        using var fabrica = new FabricaApi(fixture.Conexion, "Development", directorio);
        using var cliente = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "documento-secretaria", "SECRETARIA");
        var direccion = await CrearUsuarioAsync(fabrica.Services, "documento-direccion", "DIRECCION_TECNICA");

        await AutenticarAsync(cliente, secretaria.Email!);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/v1/plantillas-documento")).StatusCode);
        var primera = await CrearYEmitirCotizacionAsync(cliente, fabrica.Services, "documento-pdf-v1");
        Assert.NotNull(primera.DocumentoId);

        var descarga = await cliente.GetAsync($"/api/v1/cotizaciones/{primera.Id}/documento");
        Assert.Equal(HttpStatusCode.OK, descarga.StatusCode);
        Assert.Equal("application/pdf", descarga.Content.Headers.ContentType?.MediaType);
        var pdfInicial = await descarga.Content.ReadAsByteArrayAsync();
        Assert.True(pdfInicial.Length > 1_000);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(pdfInicial, 0, 5));

        ArchivoDocumento archivoInicial;
        await using (var db = fixture.CrearContexto())
        {
            archivoInicial = await db.ArchivosDocumento.AsNoTracking().SingleAsync(x => x.Id == primera.DocumentoId);
            Assert.Equal(CategoriaDocumento.Cotizacion, archivoInicial.Categoria);
            Assert.Equal(nameof(Cotizacion), archivoInicial.EntidadTipo);
            Assert.Equal(primera.Id, archivoInicial.EntidadId);
            Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(pdfInicial)), archivoInicial.Sha256);
            Assert.Equal(pdfInicial.LongLength, archivoInicial.TamanoBytes);
        }

        var salidaMuestra = Environment.GetEnvironmentVariable("ASSAYLAB_PDF_SAMPLE_OUTPUT");
        if (!string.IsNullOrWhiteSpace(salidaMuestra))
        {
            var rutaMuestra = Path.GetFullPath(salidaMuestra);
            Directory.CreateDirectory(Path.GetDirectoryName(rutaMuestra)!);
            await File.WriteAllBytesAsync(rutaMuestra, pdfInicial);
        }

        await AutenticarAsync(cliente, direccion.Email!);
        var plantillas = (await cliente.GetFromJsonAsync<IReadOnlyList<JsonPlantilla>>("/api/v1/plantillas-documento"))!;
        var plantillaInicial = Assert.Single(plantillas, x => x.Tipo == "cotizacion" && x.Activa);
        Assert.True(plantillaInicial.Activa);

        var vistaPrevia = await cliente.PostAsJsonAsync("/api/v1/plantillas-documento/vista-previa", new
        {
            nombre = "Vista previa de cotización",
            tipo = "cotizacion",
            configuracionJson = "{\"organizacion\":\"Laboratorio CENAIN\",\"titulo\":\"Documento de laboratorio\",\"aviso\":\"Documento generado por AssayLab\",\"colorPrimario\":\"#44ad33\",\"piePagina\":\"Documento generado por AssayLab\"}",
        });
        Assert.Equal(HttpStatusCode.OK, vistaPrevia.StatusCode);
        Assert.Equal("application/pdf", vistaPrevia.Content.Headers.ContentType?.MediaType);
        var pdfVistaPrevia = await vistaPrevia.Content.ReadAsByteArrayAsync();
        Assert.True(pdfVistaPrevia.Length > 1_000);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(pdfVistaPrevia, 0, 5));

        var vistaPreviaOrdenSinRegistro = await cliente.PostAsJsonAsync("/api/v1/plantillas-documento/vista-previa", new
        {
            nombre = "Vista previa de orden",
            tipo = "ordenTrabajo",
            configuracionJson = "{\"organizacion\":\"Laboratorio CENAIN\",\"titulo\":\"Orden de trabajo\",\"aviso\":\"Documento interno\",\"colorPrimario\":\"#44ad33\",\"piePagina\":\"Documento generado por AssayLab\"}",
        });
        Assert.Equal(HttpStatusCode.Conflict, vistaPreviaOrdenSinRegistro.StatusCode);

        var invalida = await cliente.PostAsJsonAsync("/api/v1/plantillas-documento", new
        {
            nombre = "Plantilla inválida de prueba",
            configuracionJson = "{\"organizacion\":\"AssayLab\",\"titulo\":\"Cotización\",\"aviso\":\"Configuración inválida\",\"colorPrimario\":\"#ZZZZZZ\",\"piePagina\":\"Prueba\"}",
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalida.StatusCode);

        var crearPlantilla = await cliente.PostAsJsonAsync("/api/v1/plantillas-documento", new
        {
            nombre = "Cotización institucional azul v2",
            configuracionJson = "{\"organizacion\":\"AssayLab QA\",\"titulo\":\"Cotización de servicios\",\"aviso\":\"Documento de prueba automatizada\",\"colorPrimario\":\"#164E63\",\"piePagina\":\"Plantilla v2 para pruebas.\"}",
        });
        Assert.Equal(HttpStatusCode.Created, crearPlantilla.StatusCode);
        var plantillaV2 = (await crearPlantilla.Content.ReadFromJsonAsync<JsonPlantilla>())!;
        Assert.Equal(plantillaInicial.NumeroVersion + 1, plantillaV2.NumeroVersion);
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsync($"/api/v1/plantillas-documento/{plantillaV2.Id}/activar", null)).StatusCode);

        await AutenticarAsync(cliente, secretaria.Email!);
        var segunda = await CrearYEmitirCotizacionAsync(cliente, fabrica.Services, "documento-pdf-v2");
        Assert.NotNull(segunda.DocumentoId);
        await using (var db = fixture.CrearContexto())
        {
            var primeroPersistido = await db.ArchivosDocumento.AsNoTracking().SingleAsync(x => x.Id == primera.DocumentoId);
            var segundoPersistido = await db.ArchivosDocumento.AsNoTracking().SingleAsync(x => x.Id == segunda.DocumentoId);
            Assert.Equal(plantillaInicial.Id, primeroPersistido.PlantillaDocumentoId);
            Assert.Equal(plantillaV2.Id, segundoPersistido.PlantillaDocumentoId);
            Assert.Equal(archivoInicial.Sha256, primeroPersistido.Sha256);

            var rastreado = await db.ArchivosDocumento.SingleAsync(x => x.Id == primera.DocumentoId);
            db.Entry(rastreado).Property(x => x.Nombre).CurrentValue = "intento-modificacion.pdf";
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        }

        var rutaFisica = Path.Combine(directorio, archivoInicial.RutaRelativa.Replace('/', Path.DirectorySeparatorChar));
        Assert.False(File.Exists(rutaFisica));
        Assert.NotNull(archivoInicial.OrigenGeneracionJson);
        Directory.CreateDirectory(Path.GetDirectoryName(rutaFisica)!);
        await File.WriteAllBytesAsync(rutaFisica, "archivo alterado"u8.ToArray());
        Assert.Equal(pdfInicial, await cliente.GetByteArrayAsync($"/api/v1/cotizaciones/{primera.Id}/documento"));
        // La integridad ahora protege la fuente congelada; un archivo externo no sustituye el PDF generado.
        await using (var db = fixture.CrearContexto())
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE assaylab.archivo_documento SET origen_generacion_json = {"{}"} WHERE id = {archivoInicial.Id}");
        var alterado = await cliente.GetAsync($"/api/v1/cotizaciones/{primera.Id}/documento");
        Assert.Equal(HttpStatusCode.Conflict, alterado.StatusCode);
        await using var comprobacion = fixture.CrearContexto();
        Assert.True(await comprobacion.AuditoriaEventos.AnyAsync(x => x.EntidadId == primera.Id.ToString() && x.Accion == "INTEGRIDAD_DOCUMENTO_FALLIDA"));
    }

    [Fact]
    public async Task Procesos_BuscaPorCamposYExigeNuevaVersionParaReenviarFormatoOficial()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "procesos-qa", "SECRETARIA");
        await AutenticarAsync(cliente, secretaria.Email!);
        var emitida = await CrearYEmitirCotizacionAsync(cliente, fabrica.Services, "emitir-proceso-t024");

        var porNombre = await cliente.GetFromJsonAsync<JsonPaginaProcesos>("/api/v1/procesos?nombre=cotizaci%C3%B3n&page=1&pageSize=20");
        var proceso = Assert.Single(porNombre!.Items, x => x.NumeroOrden == emitida.NumeroOrden);
        Assert.Equal(emitida.Id, proceso.CotizacionId);
        Assert.Equal("Emitida", proceso.EstadoCotizacion);

        var porIdentificacion = await cliente.GetFromJsonAsync<JsonPaginaProcesos>($"/api/v1/procesos?identificacion={proceso.ClienteIdentificacion}");
        Assert.Contains(porIdentificacion!.Items, x => x.NumeroOrden == emitida.NumeroOrden);
        var porOrden = await cliente.GetFromJsonAsync<JsonPaginaProcesos>($"/api/v1/procesos?numeroOrden={Uri.EscapeDataString(emitida.NumeroOrden)}");
        Assert.Single(porOrden!.Items);

        int activacionesAntes;
        await using (var antes = fixture.CrearContexto())
            activacionesAntes = await antes.CorreosSalida.CountAsync(x => x.ClaveIdempotencia.StartsWith("portal-activacion:"));

        var reenvio = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/cotizaciones/{emitida.Id}/reenviar");
        reenvio.Headers.TryAddWithoutValidation("Idempotency-Key", "reenvio-t024-001");
        var reenvioRespuesta = await cliente.SendAsync(reenvio);
        Assert.Equal(HttpStatusCode.Conflict, reenvioRespuesta.StatusCode);
        Assert.Contains("nueva revisión comercial", await reenvioRespuesta.Content.ReadAsStringAsync());
        var repetido = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/cotizaciones/{emitida.Id}/reenviar");
        repetido.Headers.TryAddWithoutValidation("Idempotency-Key", "reenvio-t024-001");
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.SendAsync(repetido)).StatusCode);

        await using var db = fixture.CrearContexto();
        Assert.Equal(activacionesAntes, await db.CorreosSalida.CountAsync(x => x.ClaveIdempotencia.StartsWith("portal-activacion:")));
        Assert.Equal(0, await db.CorreosSalida.CountAsync(x => x.ClaveIdempotencia == $"reenvio:{emitida.Id:N}:reenvio-t024-001"));
        Assert.False(await db.AuditoriaEventos.AnyAsync(x => x.EntidadId == emitida.Id.ToString() && x.Accion == "COTIZACION_REENVIO_SOLICITADO"));
    }

    private static async Task<JsonCotizacion> CrearYEmitirCotizacionAsync(HttpClient cliente, IServiceProvider servicios, string clave)
    {
        var solicitud = await CrearSolicitudAsync(cliente, servicios, completa: true);
        var crear = await cliente.PostAsJsonAsync($"/api/v1/solicitudes/{solicitud.Id}/cotizaciones", new { });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var borrador = (await crear.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        borrador = await CotizacionDocumentadaPrueba.PrepararAsync<JsonCotizacion>(cliente, servicios, borrador.Id);
        var emitir = await cliente.SendAsync(CrearEmision(borrador.Id, borrador.Version, clave));
        Assert.Equal(HttpStatusCode.OK, emitir.StatusCode);
        return (await emitir.Content.ReadFromJsonAsync<JsonCotizacion>())!;
    }

    private static HttpRequestMessage CrearEmision(Guid id, uint version, string clave)
    {
        var mensaje = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/cotizaciones/{id}/emitir");
        mensaje.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        mensaje.Headers.TryAddWithoutValidation("Idempotency-Key", clave);
        return mensaje;
    }

    private static HttpRequestMessage CrearNuevaVersion(Guid id, uint version, string clave, string motivo)
    {
        var mensaje = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/cotizaciones/{id}/nueva-version")
        {
            Content = JsonContent.Create(new { motivo }),
        };
        mensaje.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        mensaje.Headers.TryAddWithoutValidation("Idempotency-Key", clave);
        return mensaje;
    }

    private static async Task<JsonSolicitud> CrearSolicitudAsync(HttpClient cliente, IServiceProvider servicios, bool completa)
    {
        Guid casoEstudioId;
        Guid analisisId;
        using (var alcance = servicios.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var relacion = await db.CasoEstudioAnalisis.AsNoTracking()
                .FirstAsync(x => db.FormulasVersion.Any(f => f.AnalisisId == x.AnalisisId
                    && f.Estado == EstadoFormula.Activa));
            casoEstudioId = relacion.CasoEstudioId;
            analisisId = relacion.AnalisisId;
        }

        var crear = await cliente.PostAsJsonAsync("/api/v1/solicitudes", new
        {
            cliente = new
            {
                identificacion = $"09{Random.Shared.Next(10000000, 99999999)}",
                razonSocial = "Cliente cotización sintético",
                direccion = "Dirección sintética",
                telefono = "022000001",
                celular = "0990000001",
                email = "cotizacion@prueba.local",
            },
            datosInforme = completa ? new { razonSocial = "Cliente cotización sintético", direccion = "Dirección sintética", destinatario = "Calidad", identificacion = "0999999999001", email = "informe@prueba.local" } : null,
            tipoServicio = completa ? "FISICOQUIMICO" : null,
            casoEstudioId = completa ? casoEstudioId : (Guid?)null,
            muestras = completa ? new[] { new { nombre = "Muestra para cotización", matriz = "Agua", cantidad = "1 L", conservacion = "ambiente", descripcion = "Muestra sintética", muestraTomadaPor = "Cliente" } } : Array.Empty<object>(),
            analisisIds = completa ? new[] { analisisId } : Array.Empty<Guid>(),
            entrega = completa ? new { formaInforme = "digital" } : null,
        });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var solicitud = (await crear.Content.ReadFromJsonAsync<JsonSolicitud>())!;
        if (!completa) return solicitud;
        var validar = await cliente.PostAsync($"/api/v1/solicitudes/{solicitud.Id}/validar", null);
        Assert.Equal(HttpStatusCode.OK, validar.StatusCode);
        Assert.True((await validar.Content.ReadFromJsonAsync<JsonValidacion>())!.Completa);
        var enviarRevision = await cliente.PostAsync($"/api/v1/solicitudes/{solicitud.Id}/enviar-revision", null);
        Assert.Equal(HttpStatusCode.Accepted, enviarRevision.StatusCode);
        await AprobarSolicitudAsync(servicios, solicitud.Id);
        return solicitud;
    }

    private static async Task AprobarSolicitudAsync(IServiceProvider servicios, Guid solicitudId)
    {
        using var alcance = servicios.CreateScope();
        var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        var solicitud = await db.Solicitudes.Include(x => x.RevisionesCliente)
            .SingleAsync(x => x.Id == solicitudId);
        var revision = solicitud.RevisionesCliente.OrderByDescending(x => x.NumeroRevision).First();
        revision.Responder(DecisionSolicitudCliente.Aprobar, null,
            $"prueba-aprobar-{Guid.CreateVersion7():N}", DateTime.UtcNow);
        solicitud.RegistrarDecisionSolicitud(DecisionSolicitudCliente.Aprobar);
        await db.SaveChangesAsync();
    }

    private static async Task CambiarListaVigenteAsync(IServiceProvider servicios, Guid objetivoId, decimal precioNuevo)
    {
        using var alcance = servicios.CreateScope();
        var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        var fecha = DateOnly.FromDateTime(DateTime.UtcNow);
        foreach (var activa in await db.ListasPrecio.Where(x => x.Activa).ToListAsync()) activa.Desactivar(fecha.AddDays(-1));
        var analisis = await db.Analisis.Where(x => x.Activo).Select(x => x.Id).ToListAsync();
        var lista = new ListaPrecio($"Lista sintética {Guid.CreateVersion7()}", fecha);
        foreach (var id in analisis) lista.Precios.Add(new PrecioAnalisis(lista.Id, id, id == objetivoId ? precioNuevo : 77m));
        lista.Activar();
        db.ListasPrecio.Add(lista);
        await db.SaveChangesAsync();
    }

    private async Task PrepararBaseAsync()
    {
        await using var db = fixture.CrearContexto();
        await db.Database.MigrateAsync();
    }

    private static async Task<UsuarioAssayLab> CrearUsuarioAsync(IServiceProvider servicios, string prefijo, string rol)
    {
        using var scope = servicios.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var email = $"{prefijo}-{Guid.CreateVersion7()}@prueba.local";
        var user = new UsuarioAssayLab { Id = Guid.CreateVersion7(), UserName = email, Email = email, EmailConfirmed = true, Nombre = prefijo, LockoutEnabled = true };
        Assert.True((await users.CreateAsync(user, Clave)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, rol)).Succeeded);
        return user;
    }

    private static async Task AutenticarAsync(HttpClient cliente, string email)
    {
        cliente.DefaultRequestHeaders.Authorization = null;
        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email, clave = Clave });
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);
    }

    private sealed record JsonSolicitud(Guid Id, string NumeroOrden);
    private sealed record JsonValidacion(bool Completa, uint Version);
    private sealed record JsonCliente(string Identificacion, string RazonSocial);
    private sealed record JsonLinea(Guid Id, Guid AnalisisId, string Codigo, decimal Cantidad, decimal PrecioUnitario, decimal Subtotal);
    private sealed record JsonCotizacion(Guid Id, Guid SolicitudId, string NumeroOrden, int NumeroVersion, string Estado, JsonCliente Cliente, IReadOnlyList<JsonLinea> Lineas, decimal Subtotal, decimal Descuento, decimal PorcentajeImpuesto, decimal Impuesto, decimal Total, DateOnly? VigenteHasta, string? Observaciones, DateTime? EmitidaEn, Guid? EmitidaPor, Guid? CotizacionOrigenId, string? MotivoVersion, Guid? DocumentoId, uint Version);
    private sealed record JsonPlantilla(Guid Id, string Tipo, int NumeroVersion, string Nombre, bool Activa, uint Version);
    private sealed record JsonPaginaProcesos(IReadOnlyList<JsonProceso> Items, int Page, int PageSize, int Total);
    private sealed record JsonProceso(Guid SolicitudId, string NumeroOrden, string ClienteNombre, string ClienteIdentificacion, Guid? CotizacionId, int? CotizacionVersion, string? EstadoCotizacion);
}
