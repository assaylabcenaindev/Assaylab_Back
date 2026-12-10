using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using AssayLab.IntegrationTests.Persistencia;

namespace AssayLab.IntegrationTests.OpenApi;

[Trait("Categoria", "HTTP")]
public sealed class OpenApiContratoTests
{
    [Fact]
    public async Task Procesos_PublicaBandejasSeparadasYReferenciaAlDocumentoConservado()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var http = fabrica.CreateClient();
        using var json = JsonDocument.Parse(await http.GetStringAsync("/openapi/v1.json"));
        var listar = json.RootElement.GetProperty("paths").GetProperty("/api/v1/procesos").GetProperty("get");
        Assert.Contains(listar.GetProperty("parameters").EnumerateArray(), p => p.GetProperty("name").GetString() == "bandeja");
        var propiedades = json.RootElement.GetProperty("components").GetProperty("schemas")
            .GetProperty("ProcesoInternoRespuesta").GetProperty("properties");
        Assert.True(propiedades.TryGetProperty("documentoId", out _));
    }

    [Fact]
    public async Task MuestraOrden_PublicaSeccionesProtegidasSinFacturacion()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var http = fabrica.CreateClient();
        var ruta = $"/api/v1/ot/{Guid.NewGuid()}/muestras";
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync(ruta)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.PutAsJsonAsync(ruta + "/recepcion", new { muestras = Array.Empty<object>() })).StatusCode);
        using var json = JsonDocument.Parse(await http.GetStringAsync("/openapi/v1.json"));
        var paths = json.RootElement.GetProperty("paths");
        Assert.True(paths.GetProperty("/api/v1/ot/{id}/muestras").TryGetProperty("get", out _));
        var editar = paths.GetProperty("/api/v1/ot/{id}/muestras/{seccion}").GetProperty("put");
        Assert.True(editar.GetProperty("responses").TryGetProperty("412", out _));
        var propiedades = json.RootElement.GetProperty("components").GetProperty("schemas")
            .GetProperty("DatosMuestraOrdenRespuesta").GetProperty("properties");
        Assert.True(propiedades.TryGetProperty("puedeResultados", out _));
        Assert.True(propiedades.TryGetProperty("version", out _));
        Assert.False(propiedades.TryGetProperty("cliente", out _));
    }

    [Fact]
    public async Task CotizacionOficial_PublicaEditorConcurrenciaYVistaPreviaProtegida()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var http = fabrica.CreateClient();
        var id = Guid.NewGuid();
        foreach (var ruta in new[] { $"/api/v1/cotizaciones/{id}/vista-previa",
            $"/api/v1/cotizaciones/{id}/datos-documento", $"/api/v1/cotizaciones/formulas/{id}",
            "/api/v1/plantillas-documento/modelo-cotizacion-oficial" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync(ruta)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.PostAsJsonAsync("/api/v1/cotizaciones/servicios/tabla-nutricional", new { })).StatusCode);
        using var json = JsonDocument.Parse(await http.GetStringAsync("/openapi/v1.json"));
        var rutas = json.RootElement.GetProperty("paths");
        var editar = rutas.GetProperty("/api/v1/cotizaciones/{id}/datos-documento").GetProperty("put");
        Assert.Contains(editar.GetProperty("parameters").EnumerateArray(),
            p => p.GetProperty("name").GetString() == "If-Match" && p.GetProperty("required").GetBoolean());
        var esquemas = json.RootElement.GetProperty("components").GetProperty("schemas");
        Assert.True(esquemas.GetProperty("CrearFormulaRequest").GetProperty("properties").TryGetProperty("metodoNorma", out _));
        Assert.True(esquemas.GetProperty("CrearFormulaRequest").GetProperty("properties").TryGetProperty("limiteCuantificacion", out _));
    }
    [Fact]
    public async Task DatosCompartidos_PublicanParametrosLibresFechasDocumentalesYControlDeOrigen()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var http = fabrica.CreateClient();
        using var json = JsonDocument.Parse(await http.GetStringAsync("/openapi/v1.json"));
        var esquemas = json.RootElement.GetProperty("components").GetProperty("schemas");
        Assert.True(esquemas.GetProperty("OrganolepticosEntrada").GetProperty("properties").TryGetProperty("otros", out _));
        Assert.True(esquemas.GetProperty("MuestraEntrada").GetProperty("properties").TryGetProperty("datosDocumentales", out _));
        var complementos = esquemas.GetProperty("ComplementosInforme").GetProperty("properties");
        Assert.True(complementos.TryGetProperty("sincronizarOrigen", out _));
        Assert.True(complementos.TryGetProperty("origenSha256", out _));
    }

    [Fact]
    public async Task CargaHistoricaYUsos_ExigenSesionYPublicanCamposDeProcedencia()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await cliente.GetAsync("/api/v1/informes-historicos/fuentes-carga")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await cliente.GetAsync($"/api/v1/formulas/variantes/{Guid.NewGuid()}/usos")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await cliente.PostAsJsonAsync("/api/v1/informes-historicos/preparar-carga-operativa", new { })).StatusCode);
        using var json = JsonDocument.Parse(await cliente.GetStringAsync("/openapi/v1.json"));
        var paths = json.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/v1/formulas/variantes/{varianteId}/usos", out _));
        var propiedades = json.RootElement.GetProperty("components").GetProperty("schemas")
            .GetProperty("CargaOperativaHistoricaEntrada").GetProperty("properties");
        Assert.True(propiedades.TryGetProperty("fuenteSha256", out _));
        Assert.True(propiedades.TryGetProperty("aceptacionPreviaConfirmada", out _));
        Assert.True(propiedades.TryGetProperty("motivo", out _));
    }

    [Fact]
    public async Task GuiaClientePublica_DistribuyeElPdfActualSinSesion()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        using var respuesta = await cliente.GetAsync("/api/v1/public/manual-cliente");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("application/pdf", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.True(respuesta.Headers.CacheControl?.NoCache);
        Assert.Contains("guia-cliente-assaylab-v2.pdf", respuesta.Content.Headers.ContentDisposition?.ToString());
        var contenido = await respuesta.Content.ReadAsByteArrayAsync();
        Assert.True(contenido.Length > 30_000);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(contenido, 0, 4));
        var original = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "manuales", "manual-cliente-v2.pdf"));
        Assert.Equal(System.Security.Cryptography.SHA256.HashData(original), System.Security.Cryptography.SHA256.HashData(contenido));
    }

    [Fact]
    public async Task VerificacionPublicaNoExponeResultados_YVistaPreviaExigeSesion()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync($"/api/v1/portal/informes/{Guid.NewGuid()}/vista-previa")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/api/v1/public/informes/verificar/invalido")).StatusCode);
        using var json = JsonDocument.Parse(await cliente.GetStringAsync("/openapi/v1.json"));
        var publico = json.RootElement.GetProperty("paths").GetProperty("/api/v1/public/informes/verificar/{token}").GetProperty("get");
        Assert.False(publico.TryGetProperty("security", out _));
        var propiedades = json.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("VerificacionInformePublica").GetProperty("properties");
        Assert.True(propiedades.TryGetProperty("sha256", out _));
        Assert.False(propiedades.TryGetProperty("resultados", out _));
        Assert.False(propiedades.TryGetProperty("email", out _));
    }

    [Fact]
    public async Task Informes_DeclaranRevisionFirmaEmisionQrYPortalAislado()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        using var documento = JsonDocument.Parse(await (await cliente.GetAsync("/openapi/v1.json")).Content.ReadAsStringAsync());
        var rutas = documento.RootElement.GetProperty("paths");

        foreach (var ruta in new[]
        {
            "/api/v1/ot/{ordenId}/informes/vista-previa",
            "/api/v1/informes/{informeId}/autorizar",
            "/api/v1/informes/{informeId}/emitir",
            "/api/v1/informes/{informeId}/emitir-final",
            "/api/v1/informes/{informeId}/anular",
            "/api/v1/informes/{informeId}/reemitir-formato",
            "/api/v1/firmas",
            "/api/v1/portal/informes",
            "/api/v1/portal/informes/{id}/documento",
        })
            Assert.True(rutas.TryGetProperty(ruta, out _), $"Falta publicar la ruta {ruta}.");

        var emitir = rutas.GetProperty("/api/v1/informes/{informeId}/emitir").GetProperty("post");
        Assert.True(emitir.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        var idempotencia = Assert.Single(emitir.GetProperty("parameters").EnumerateArray(), parametro =>
            parametro.GetProperty("in").GetString() == "header"
            && parametro.GetProperty("name").GetString() == "Idempotency-Key");
        Assert.True(idempotencia.GetProperty("required").GetBoolean());

        var reemitir = rutas.GetProperty("/api/v1/informes/{informeId}/reemitir-formato").GetProperty("post");
        Assert.True(reemitir.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        Assert.Single(reemitir.GetProperty("parameters").EnumerateArray(), parametro =>
            parametro.GetProperty("in").GetString() == "header"
            && parametro.GetProperty("name").GetString() == "Idempotency-Key"
            && parametro.GetProperty("required").GetBoolean());

        var qr = rutas.GetProperty("/api/v1/qr/{token}").GetProperty("get");
        Assert.False(qr.TryGetProperty("security", out _));
        var portal = rutas.GetProperty("/api/v1/portal/informes").GetProperty("get");
        Assert.True(portal.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        var complementos = documento.RootElement.GetProperty("components").GetProperty("schemas")
            .GetProperty("ComplementosInforme");
        Assert.True(complementos.GetProperty("properties").TryGetProperty("numeroInforme", out _));
        Assert.DoesNotContain(complementos.GetProperty("required").EnumerateArray(),
            campo => campo.GetString() == "numeroInforme");
    }

    [Fact]
    public async Task PortalPublicaActivacionAnonimaYDecisionIdempotenteSegura()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var documento = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var rutas = documento.RootElement.GetProperty("paths");
        var activar = rutas.GetProperty("/api/v1/portal/activar").GetProperty("post");
        Assert.False(activar.TryGetProperty("security", out _));

        var listar = rutas.GetProperty("/api/v1/portal/procesos").GetProperty("get");
        Assert.True(listar.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));

        var decision = rutas.GetProperty("/api/v1/portal/cotizaciones/{id}/respuesta").GetProperty("post");
        var cabecera = Assert.Single(decision.GetProperty("parameters").EnumerateArray(), parametro =>
            parametro.GetProperty("in").GetString() == "header"
            && parametro.GetProperty("name").GetString() == "Idempotency-Key");
        Assert.True(cabecera.GetProperty("required").GetBoolean());
        foreach (var estado in new[] { "200", "401", "403", "404", "409", "422" })
            Assert.True(decision.GetProperty("responses").TryGetProperty(estado, out _), $"Falta documentar {estado} en la decisión del portal.");
    }

    [Fact]
    public async Task NuevaVersionDeclaraCabecerasObligatoriasYReintentoIdempotente()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var documento = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var operacion = documento.RootElement
            .GetProperty("paths")
            .GetProperty("/api/v1/cotizaciones/{id}/nueva-version")
            .GetProperty("post");

        var parametros = operacion.GetProperty("parameters").EnumerateArray().ToArray();
        foreach (var nombre in new[] { "If-Match", "Idempotency-Key" })
        {
            var cabecera = Assert.Single(parametros, parametro =>
                parametro.GetProperty("in").GetString() == "header"
                && parametro.GetProperty("name").GetString() == nombre);
            Assert.True(cabecera.GetProperty("required").GetBoolean(), $"La cabecera {nombre} debe ser obligatoria.");
            Assert.Equal("string", cabecera.GetProperty("schema").GetProperty("type").GetString());
        }

        var respuestas = operacion.GetProperty("responses");
        Assert.True(respuestas.TryGetProperty("200", out _), "Falta documentar el reintento idempotente exitoso.");
        Assert.True(respuestas.TryGetProperty("201", out _), "Falta documentar la creación inicial.");
    }

    [Fact]
    public async Task ReintentoCorreo_DeclaraSeguridadYRespuestasOperativas()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var documento = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var operacion = documento.RootElement
            .GetProperty("paths")
            .GetProperty("/api/v1/correos/{id}/reintentar")
            .GetProperty("post");
        Assert.True(operacion.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        var respuestas = operacion.GetProperty("responses");
        foreach (var estado in new[] { "202", "401", "403", "404", "409" })
            Assert.True(respuestas.TryGetProperty(estado, out _), $"Falta documentar {estado} al reintentar un correo.");
    }

    [Fact]
    public async Task ConfirmacionPago_DeclaraIdempotenciaSeguridadYRespuestasOperativas()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var documento = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var operacion = documento.RootElement
            .GetProperty("paths")
            .GetProperty("/api/v1/procesos/{numeroOrden}/pago")
            .GetProperty("post");
        Assert.True(operacion.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        var cabecera = Assert.Single(operacion.GetProperty("parameters").EnumerateArray(), parametro =>
            parametro.GetProperty("in").GetString() == "header"
            && parametro.GetProperty("name").GetString() == "Idempotency-Key");
        Assert.True(cabecera.GetProperty("required").GetBoolean());
        Assert.Equal(120, cabecera.GetProperty("schema").GetProperty("maxLength").GetInt32());
        foreach (var estado in new[] { "200", "401", "403", "404", "409", "422" })
            Assert.True(operacion.GetProperty("responses").TryGetProperty(estado, out _), $"Falta documentar {estado} al confirmar el pago.");
    }

    [Fact]
    public async Task BandejasOrdenTrabajo_DeclaranSeguridadFiltrosYAsignacionColaborativa()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var documento = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var rutas = documento.RootElement.GetProperty("paths");
        var general = rutas.GetProperty("/api/v1/ot/bandeja-general").GetProperty("get");
        Assert.True(general.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        Assert.True(general.GetProperty("responses").TryGetProperty("200", out _));

        var personal = rutas.GetProperty("/api/v1/ot/bandeja-personal").GetProperty("get");
        Assert.True(personal.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        var estado = Assert.Single(personal.GetProperty("parameters").EnumerateArray(), parametro =>
            parametro.GetProperty("name").GetString() == "estado");
        Assert.False(estado.TryGetProperty("required", out var requerido) && requerido.GetBoolean());
        Assert.True(personal.GetProperty("responses").TryGetProperty("400", out _));

        var tomar = rutas.GetProperty("/api/v1/ot/{id}/tomar").GetProperty("post");
        Assert.True(tomar.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        foreach (var codigo in new[] { "200", "201", "401", "403", "404", "409" })
            Assert.True(tomar.GetProperty("responses").TryGetProperty(codigo, out _), $"Falta documentar {codigo} al tomar una OT.");
    }

    [Fact]
    public async Task Formulas_DeclaranAdministracionPruebaYActivacionSeguras()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var documento = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var rutas = documento.RootElement.GetProperty("paths");
        var formulas = rutas.GetProperty("/api/v1/formulas");
        Assert.True(formulas.GetProperty("get").GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        foreach (var estado in new[] { "201", "400", "401", "403", "409", "422" })
            Assert.True(formulas.GetProperty("post").GetProperty("responses").TryGetProperty(estado, out _));

        var probar = rutas.GetProperty("/api/v1/formulas/{id}/probar").GetProperty("post");
        foreach (var estado in new[] { "200", "401", "403", "404", "422" })
            Assert.True(probar.GetProperty("responses").TryGetProperty(estado, out _));

        var activar = rutas.GetProperty("/api/v1/formulas/{id}/activar").GetProperty("post");
        foreach (var estado in new[] { "204", "401", "403", "404", "409", "422" })
            Assert.True(activar.GetProperty("responses").TryGetProperty(estado, out _));

        var seleccionarVariante = rutas
            .GetProperty("/api/v1/ot/{id}/analisis/{otAnalisisId}/seleccionar-variante")
            .GetProperty("post");
        Assert.True(seleccionarVariante.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        foreach (var estado in new[] { "200", "401", "403", "404", "409", "422" })
            Assert.True(seleccionarVariante.GetProperty("responses").TryGetProperty(estado, out _));

        var tipos = documento.RootElement.GetProperty("components").GetProperty("schemas")
            .GetProperty("TipoConfiguracionFormula").GetProperty("enum")
            .EnumerateArray().Select(x => x.GetString()).ToArray();
        Assert.Contains("formula", tipos);
        Assert.Contains("resultadoDirecto", tipos);
        Assert.Contains("valorConstante", tipos);
        var formulaRespuesta = documento.RootElement.GetProperty("components").GetProperty("schemas")
            .GetProperty("FormulaRespuesta");
        Assert.Contains(formulaRespuesta.GetProperty("required").EnumerateArray(),
            propiedad => propiedad.GetString() == "varianteId");
        Assert.Equal("uuid", formulaRespuesta.GetProperty("properties")
            .GetProperty("varianteId").GetProperty("format").GetString());
    }

    [Fact]
    public async Task Resultados_DeclaranFormularioConcurrenciaYFinalizacionSeguras()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        using var documento = JsonDocument.Parse(await (await cliente.GetAsync("/openapi/v1.json")).Content.ReadAsStringAsync());
        var rutas = documento.RootElement.GetProperty("paths");

        var formulario = rutas.GetProperty("/api/v1/ot/{ordenId}/analisis/{otAnalisisId}/formulario").GetProperty("get");
        Assert.True(formulario.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));

        foreach (var operacion in new[]
        {
            rutas.GetProperty("/api/v1/resultados/{id}").GetProperty("put"),
            rutas.GetProperty("/api/v1/ot/{ordenId}/analisis/{otAnalisisId}/completar").GetProperty("post"),
            rutas.GetProperty("/api/v1/resultados/{id}/correcciones").GetProperty("post"),
        })
        {
            var ifMatch = Assert.Single(operacion.GetProperty("parameters").EnumerateArray(), parametro =>
                parametro.GetProperty("in").GetString() == "header"
                && parametro.GetProperty("name").GetString() == "If-Match");
            Assert.True(ifMatch.GetProperty("required").GetBoolean());
            Assert.True(operacion.GetProperty("responses").TryGetProperty("412", out _));
        }

        var corregir = rutas.GetProperty("/api/v1/resultados/{id}/correcciones").GetProperty("post");
        foreach (var estado in new[] { "200", "401", "403", "404", "409", "412", "422" })
            Assert.True(corregir.GetProperty("responses").TryGetProperty(estado, out _));

        var cerrar = rutas.GetProperty("/api/v1/ot/{id}/enviar-a-informe").GetProperty("post");
        foreach (var estado in new[] { "200", "401", "403", "404", "409", "412" })
            Assert.True(cerrar.GetProperty("responses").TryGetProperty(estado, out _));

        foreach (var ruta in new[]
        {
            "/api/v1/ot/{id}/analisis/{otAnalisisId}/tomar",
            "/api/v1/ot/{id}/analisis/{otAnalisisId}/liberar",
        })
        {
            var asignacion = rutas.GetProperty(ruta).GetProperty("post");
            foreach (var estado in new[] { "200", "401", "403", "404", "409", "412" })
                Assert.True(asignacion.GetProperty("responses").TryGetProperty(estado, out _));
        }
    }

    [Fact]
    public async Task RolesPersonalizadosYAuditoriaGranularDeclaranPermisosFiltrosYComparacion()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        using var documento = JsonDocument.Parse(await cliente.GetStringAsync("/openapi/v1.json"));
        var rutas = documento.RootElement.GetProperty("paths");
        var alta = rutas.GetProperty("/api/v1/usuarios/roles").GetProperty("post");
        foreach (var estado in new[] { "201", "400", "401", "403", "409" })
            Assert.True(alta.GetProperty("responses").TryGetProperty(estado, out _));
        Assert.True(alta.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        Assert.True(rutas.GetProperty("/api/v1/usuarios/permisos").TryGetProperty("get", out _));
        var parametros = rutas.GetProperty("/api/v1/auditoria/eventos").GetProperty("get").GetProperty("parameters")
            .EnumerateArray().Select(x => x.GetProperty("name").GetString()?.ToLowerInvariant()).ToArray();
        foreach (var campo in new[] { "usuario", "modulo", "operacion", "tipoRegistro", "rol", "desfaseMinutos", "desde", "hasta" })
            Assert.Contains(campo.ToLowerInvariant(), parametros);
        var esquemas = documento.RootElement.GetProperty("components").GetProperty("schemas");
        var detalle = esquemas.GetProperty("EventoAuditoriaRespuesta").GetProperty("properties");
        foreach (var campo in new[] { "moduloEtiqueta", "accionEtiqueta", "tipoRegistroEtiqueta", "cambios", "advertencias", "motivo" })
            Assert.True(detalle.TryGetProperty(campo, out _));
        Assert.True(esquemas.GetProperty("PermisoSeleccionable").GetProperty("properties").TryGetProperty("asignable", out _));
    }

    [Fact]
    public async Task PerfilPropioDeclaraReautenticacionYReingresoSinCambiarLaIdentidad()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        using var documento = JsonDocument.Parse(await cliente.GetStringAsync("/openapi/v1.json"));
        var operacion = documento.RootElement.GetProperty("paths").GetProperty("/api/v1/auth/perfil").GetProperty("put");
        foreach (var estado in new[] { "200", "400", "401", "409" })
            Assert.True(operacion.GetProperty("responses").TryGetProperty(estado, out _));
        Assert.True(operacion.TryGetProperty("security", out _));
        var esquemas = documento.RootElement.GetProperty("components").GetProperty("schemas");
        var entrada = esquemas.GetProperty("ActualizarPerfilEntrada").GetProperty("properties");
        foreach (var campo in new[] { "nombre", "email", "claveActual", "nuevaClave" })
            Assert.True(entrada.TryGetProperty(campo, out _));
        Assert.True(esquemas.GetProperty("PerfilActualizadoRespuesta").GetProperty("properties").TryGetProperty("requiereReingreso", out _));
    }

    [Fact]
    public async Task DocumentoPublicadoCoincideConRutasVersionadasYDeclaraSeguridad()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var textoPublicado = await respuesta.Content.ReadAsStringAsync();
        using var publicado = JsonDocument.Parse(textoPublicado);
        var rutaContrato = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "contracts", "openapi.v1.json"));
        if (Environment.GetEnvironmentVariable("ASSAYLAB_ACTUALIZAR_OPENAPI") == "1")
            await File.WriteAllTextAsync(rutaContrato, textoPublicado);
        var textoVersionado = await File.ReadAllTextAsync(rutaContrato);
        using var versionado = JsonDocument.Parse(textoVersionado);

        var contratoPublicado = JsonNode.Parse(textoPublicado)!.AsObject();
        var contratoVersionado = JsonNode.Parse(textoVersionado)!.AsObject();
        contratoPublicado.Remove("servers");
        contratoVersionado.Remove("servers");
        Assert.True(JsonNode.DeepEquals(contratoVersionado, contratoPublicado),
            "El contrato versionado difiere del documento publicado fuera de la URL del servidor.");

        var rutasPublicadas = publicado.RootElement.GetProperty("paths").EnumerateObject().Select(x => x.Name).Order().ToArray();
        var rutasVersionadas = versionado.RootElement.GetProperty("paths").EnumerateObject().Select(x => x.Name).Order().ToArray();
        Assert.True(rutasPublicadas.Length >= 22);
        Assert.Equal(rutasVersionadas, rutasPublicadas);

        var esquemasSeguridad = publicado.RootElement.GetProperty("components").GetProperty("securitySchemes");
        Assert.True(esquemasSeguridad.TryGetProperty("bearerAuth", out _));
        Assert.True(esquemasSeguridad.TryGetProperty("refreshCookie", out _));

        var listado = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/solicitudes").GetProperty("get");
        Assert.True(listado.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        foreach (var nombre in new[] { "pagina", "tamano", "filtro", "grupoEstado" })
        {
            var parametro = listado.GetProperty("parameters").EnumerateArray().Single(x => x.GetProperty("name").GetString() == nombre);
            Assert.False(parametro.TryGetProperty("required", out var requerido) && requerido.GetBoolean());
        }

        var recuperar = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/auth/recuperar").GetProperty("post");
        Assert.False(recuperar.TryGetProperty("security", out _));

        var refresh = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/auth/refresh").GetProperty("post");
        Assert.True(refresh.GetProperty("security")[0].TryGetProperty("refreshCookie", out _));
        Assert.True(refresh.GetProperty("responses").TryGetProperty("401", out _));

        var logout = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/auth/logout").GetProperty("post");
        Assert.False(logout.TryGetProperty("security", out _));
        Assert.True(logout.GetProperty("responses").TryGetProperty("204", out _));
        Assert.False(logout.GetProperty("responses").TryGetProperty("401", out _));

        var usuarios = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/usuarios");
        Assert.True(usuarios.GetProperty("get").GetProperty("responses").TryGetProperty("200", out _));
        var crear = usuarios.GetProperty("post").GetProperty("responses");
        Assert.True(crear.TryGetProperty("201", out _));
        Assert.True(crear.TryGetProperty("400", out _));
        Assert.True(crear.TryGetProperty("401", out _));
        Assert.True(crear.TryGetProperty("403", out _));

        var editar = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/usuarios/{id}").GetProperty("put").GetProperty("responses");
        Assert.True(editar.TryGetProperty("204", out _));
        Assert.True(editar.TryGetProperty("400", out _));
        Assert.True(editar.TryGetProperty("404", out _));

        var deshabilitar = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/usuarios/{id}/deshabilitar").GetProperty("post").GetProperty("responses");
        Assert.True(deshabilitar.TryGetProperty("204", out _));
        Assert.True(deshabilitar.TryGetProperty("404", out _));
        var eliminar = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/usuarios/{id}").GetProperty("delete").GetProperty("responses");
        Assert.True(eliminar.TryGetProperty("204", out _));
        Assert.True(eliminar.TryGetProperty("409", out _));
        Assert.True(eliminar.TryGetProperty("404", out _));

        var analisis = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/catalogo/analisis");
        Assert.True(analisis.GetProperty("get").GetProperty("responses").TryGetProperty("200", out _));
        var crearAnalisis = analisis.GetProperty("post").GetProperty("responses");
        Assert.True(crearAnalisis.TryGetProperty("201", out _));
        Assert.True(crearAnalisis.TryGetProperty("400", out _));
        Assert.True(crearAnalisis.TryGetProperty("409", out _));

        var editarAnalisis = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/catalogo/analisis/{id}").GetProperty("put").GetProperty("responses");
        Assert.True(editarAnalisis.TryGetProperty("204", out _));
        Assert.True(editarAnalisis.TryGetProperty("400", out _));
        Assert.True(editarAnalisis.TryGetProperty("404", out _));

        var listas = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/catalogo/listas-precio");
        Assert.True(listas.GetProperty("get").GetProperty("responses").TryGetProperty("200", out _));
        var crearLista = listas.GetProperty("post").GetProperty("responses");
        Assert.True(crearLista.TryGetProperty("201", out _));
        Assert.True(crearLista.TryGetProperty("400", out _));

        var activar = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/catalogo/listas-precio/{id}/activar").GetProperty("post").GetProperty("responses");
        foreach (var estado in new[] { "204", "404", "409", "422" })
        {
            Assert.True(activar.TryGetProperty(estado, out _), $"Falta documentar {estado} al activar una lista.");
        }

        var crearCotizacion = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/solicitudes/{id}/cotizaciones").GetProperty("post");
        Assert.True(crearCotizacion.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        foreach (var estado in new[] { "201", "409", "422" })
        {
            Assert.True(crearCotizacion.GetProperty("responses").TryGetProperty(estado, out _), $"Falta documentar {estado} al crear una cotización.");
        }

        var actualizarCotizacion = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/cotizaciones/{id}").GetProperty("put");
        foreach (var estado in new[] { "200", "409", "412", "422" })
        {
            Assert.True(actualizarCotizacion.GetProperty("responses").TryGetProperty(estado, out _), $"Falta documentar {estado} al actualizar una cotización.");
        }

        var emitirCotizacion = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/cotizaciones/{id}/emitir").GetProperty("post");
        foreach (var estado in new[] { "200", "409", "412", "422" })
        {
            Assert.True(emitirCotizacion.GetProperty("responses").TryGetProperty(estado, out _), $"Falta documentar {estado} al emitir una cotización.");
        }
    }
}
