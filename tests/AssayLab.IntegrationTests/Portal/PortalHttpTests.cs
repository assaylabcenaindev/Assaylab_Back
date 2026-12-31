using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AssayLab.Api.Correo;
using AssayLab.Api.Identidad;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.Informes;
using AssayLab.Domain.Portal;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Correo;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Portal;

[Trait("Categoria", "HTTP")]
public sealed partial class PortalHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private const string ClaveInterna = "ClaveLocalPrueba!2026";
    private const string ClaveCliente = "PortalCliente!2026";

    [Fact]
    public async Task Portal_ClienteValidoSinProcesos_RecibeListasVacias()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "portal-sin-procesos", "CLIENTE");
        await AutenticarAsync(cliente, usuario.Email!, ClaveInterna);

        var procesos = await cliente.GetFromJsonAsync<IReadOnlyList<JsonProcesoResumen>>("/api/v1/portal/procesos");
        var informes = await cliente.GetFromJsonAsync<IReadOnlyList<JsonInformePortal>>("/api/v1/portal/informes");
        var historicos = await cliente.GetFromJsonAsync<IReadOnlyList<JsonInformeHistoricoPortal>>("/api/v1/portal/informes-historicos");

        Assert.Empty(procesos!);
        Assert.Empty(informes!);
        Assert.Empty(historicos!);
    }

    [Fact]
    public async Task Portal_ActivaCuentaUnaVez_AislaClientesYRegistraDecisionIdempotente()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var interno = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "portal-secretaria", "SECRETARIA");
        await AutenticarAsync(interno, secretaria.Email!, ClaveInterna);
        using var internoDos = fabrica.CreateClient();
        var secretariaDos = await CrearUsuarioAsync(fabrica.Services, "portal-secretaria-dos", "SECRETARIA");
        await AutenticarAsync(internoDos, secretariaDos.Email!, ClaveInterna);
        using var analista = fabrica.CreateClient();
        var usuarioAnalista = await CrearUsuarioAsync(fabrica.Services, "portal-analista", "ANALISTA");
        await AutenticarAsync(analista, usuarioAnalista.Email!, ClaveInterna);
        using var analistaDos = fabrica.CreateClient();
        var usuarioAnalistaDos = await CrearUsuarioAsync(fabrica.Services, "portal-analista-dos", "ANALISTA");
        await AutenticarAsync(analistaDos, usuarioAnalistaDos.Email!, ClaveInterna);
        using var direccion = fabrica.CreateClient();
        var usuarioDireccion = await CrearUsuarioAsync(fabrica.Services, "portal-direccion", "DIRECCION_TECNICA");
        await AutenticarAsync(direccion, usuarioDireccion.Email!, ClaveInterna);

        var configuracionResultados = await PrepararAnalisisConFormulaAsync(direccion, interno, fabrica.Services);

        var plantillas = (await direccion.GetFromJsonAsync<IReadOnlyList<JsonPlantilla>>("/api/v1/plantillas-documento"))!;
        var plantillaOtInicial = Assert.Single(plantillas, x => x.Tipo == "ordenTrabajo" && x.Activa);
        Assert.True(plantillaOtInicial.Activa);
        var crearPlantillaOt = await direccion.PostAsJsonAsync("/api/v1/plantillas-documento", new
        {
            nombre = "Orden de trabajo institucional QA v2",
            tipo = "ordenTrabajo",
            configuracionJson = "{\"organizacion\":\"AssayLab QA\",\"titulo\":\"Orden de trabajo\",\"aviso\":\"Documento de prueba automatizada\",\"colorPrimario\":\"#164E63\",\"piePagina\":\"Plantilla v2 para pruebas.\"}",
        });
        Assert.Equal(HttpStatusCode.Created, crearPlantillaOt.StatusCode);
        var plantillaOtV2 = (await crearPlantillaOt.Content.ReadFromJsonAsync<JsonPlantilla>())!;
        Assert.Equal(plantillaOtInicial.NumeroVersion + 1, plantillaOtV2.NumeroVersion);
        Assert.Equal(HttpStatusCode.OK, (await direccion.PostAsync($"/api/v1/plantillas-documento/{plantillaOtV2.Id}/activar", null)).StatusCode);

        var procesoA = await CrearYEmitirAsync(
            interno,
            fabrica.Services,
            "cliente-a",
            "portal-a@prueba.local",
            [configuracionResultados.AnalisisDirectoId, configuracionResultados.AnalisisFormulaId]);
        var procesoB = await CrearYEmitirAsync(interno, fabrica.Services, "cliente-b", "portal-b@prueba.local");

        string tokenA;
        await using (var db = fixture.CrearContexto())
        {
            var usuariosPortal = await db.Users
                .Where(x => x.Email == "portal-a@prueba.local" || x.Email == "portal-b@prueba.local")
                .Select(x => x.Id)
                .ToListAsync();
            var cuentasPortal = await db.CuentasPortal.Where(x => usuariosPortal.Contains(x.UsuarioId)).ToListAsync();
            Assert.Equal(2, cuentasPortal.Count);
            var cuentasIds = cuentasPortal.Select(x => x.Id).ToArray();
            Assert.Equal(2, await db.CuentasPortalClientes.CountAsync(x => cuentasIds.Contains(x.CuentaPortalId)));
            Assert.All(await db.TokensActivacionPortal.Where(x => cuentasIds.Contains(x.CuentaPortalId)).ToListAsync(),
                token => Assert.Matches("^[0-9a-f]{64}$", token.Hash));
        }
        tokenA = await LeerTokenActivacionAsync(fabrica.Services, "portal-a@prueba.local");
        Assert.DoesNotContain(tokenA, await LeerAuditoriaSerializadaAsync());

        using var clienteA = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await clienteA.PostAsJsonAsync("/api/v1/auth/login", new { email = "portal-a@prueba.local", clave = ClaveCliente })).StatusCode);
        var activar = await clienteA.PostAsJsonAsync("/api/v1/portal/activar", new { token = tokenA, nuevaClave = ClaveCliente });
        Assert.Equal(HttpStatusCode.NoContent, activar.StatusCode);
        var reutilizar = await clienteA.PostAsJsonAsync("/api/v1/portal/activar", new { token = tokenA, nuevaClave = ClaveCliente });
        Assert.Equal(HttpStatusCode.BadRequest, reutilizar.StatusCode);
        await AutenticarAsync(clienteA, "portal-a@prueba.local", ClaveCliente);

        var procesos = await clienteA.GetFromJsonAsync<IReadOnlyList<JsonProcesoResumen>>("/api/v1/portal/procesos");
        var propio = Assert.Single(procesos!);
        Assert.Equal(procesoA.NumeroOrden, propio.NumeroOrden);
        Assert.NotNull(propio.CotizacionVigente);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.GetAsync($"/api/v1/portal/procesos/{procesoB.NumeroOrden}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.GetAsync($"/api/v1/portal/cotizaciones/{procesoB.CotizacionId}/documento")).StatusCode);

        var descarga = await clienteA.GetAsync($"/api/v1/portal/cotizaciones/{procesoA.CotizacionId}/documento");
        Assert.Equal(HttpStatusCode.OK, descarga.StatusCode);
        var hashDescarga = Convert.ToHexString(SHA256.HashData(await descarga.Content.ReadAsByteArrayAsync())).ToLowerInvariant();
        await using (var db = fixture.CrearContexto())
        {
            var documentoId = await db.Cotizaciones.Where(x => x.Id == procesoA.CotizacionId).Select(x => x.DocumentoId).SingleAsync();
            var hashPersistido = await db.ArchivosDocumento.Where(x => x.Id == documentoId).Select(x => x.Sha256).SingleAsync();
            Assert.Equal(hashPersistido, hashDescarga);
        }

        var sinComentario = CrearRespuesta(procesoA.CotizacionId, "decision-a", "RECOTIZAR", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await clienteA.SendAsync(sinComentario)).StatusCode);

        var aprobar = CrearRespuesta(procesoA.CotizacionId, "decision-a", "APROBAR", "Conforme");
        var aprobadaHttp = await clienteA.SendAsync(aprobar);
        Assert.Equal(HttpStatusCode.OK, aprobadaHttp.StatusCode);
        var aprobada = (await aprobadaHttp.Content.ReadFromJsonAsync<JsonRespuesta>())!;
        Assert.Equal("APROBAR", aprobada.Decision);
        Assert.Equal(HttpStatusCode.OK, (await clienteA.SendAsync(CrearRespuesta(procesoA.CotizacionId, "decision-a", "APROBAR", "Conforme"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await clienteA.SendAsync(CrearRespuesta(procesoA.CotizacionId, "decision-a", "RECHAZAR", null))).StatusCode);

        var noAprobada = CrearPago(procesoB.NumeroOrden, "pago-no-aprobado", true);
        Assert.Equal(HttpStatusCode.Conflict, (await interno.SendAsync(noAprobada)).StatusCode);
        var pagosConcurrentes = await Task.WhenAll(
            interno.SendAsync(CrearPago(procesoA.NumeroOrden, "pago-aprobado", true, "TRANSF-QA", "Verificado en prueba integrada")),
            interno.SendAsync(CrearPago(procesoA.NumeroOrden, "pago-aprobado", true, "TRANSF-QA", "Verificado en prueba integrada")));
        Assert.All(pagosConcurrentes, respuesta => Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode));
        var pagoRegistrado = (await pagosConcurrentes[0].Content.ReadFromJsonAsync<JsonPago>())!;
        Assert.True(pagoRegistrado.Pagado);
        Assert.Equal("TRANSF-QA", pagoRegistrado.Referencia);
        Assert.Equal(HttpStatusCode.OK, (await interno.SendAsync(CrearPago(procesoA.NumeroOrden, "pago-aprobado", true))).StatusCode);

        var procesosInternos = await interno.GetFromJsonAsync<JsonPaginaProcesos>($"/api/v1/procesos?numeroOrden={procesoA.NumeroOrden}");
        var procesoPagado = Assert.Single(procesosInternos!.Items);
        Assert.Equal("Pagada", procesoPagado.EstadoProceso);
        Assert.True(procesoPagado.Pagado);

        var bandeja = await interno.GetFromJsonAsync<JsonBandejaNotificaciones>("/api/v1/notificaciones?noLeidas=true");
        Assert.Contains(bandeja!.Items, x => x.EntidadId == procesoA.CotizacionId.ToString() && x.Evento == "COTIZACION_ENVIADA");
        var notificacion = Assert.Single(bandeja.Items, x => x.EntidadId == procesoA.CotizacionId.ToString() && x.Evento == "COTIZACION_APROBAR");
        Assert.Equal("COTIZACION_APROBAR", notificacion.Evento);
        Assert.True(bandeja.TotalNoLeidas > 0);
        Assert.Equal(HttpStatusCode.NoContent, (await interno.PostAsync($"/api/v1/notificaciones/{notificacion.Id}/leer", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await interno.PostAsync($"/api/v1/notificaciones/{notificacion.Id}/leer", null)).StatusCode);
        var despuesLectura = await interno.GetFromJsonAsync<JsonBandejaNotificaciones>("/api/v1/notificaciones?noLeidas=true");
        Assert.DoesNotContain(despuesLectura!.Items, x => x.Id == notificacion.Id);
        var bandejaSegundoDestinatario = await internoDos.GetFromJsonAsync<JsonBandejaNotificaciones>("/api/v1/notificaciones?noLeidas=true");
        Assert.Contains(bandejaSegundoDestinatario!.Items, x => x.Id == notificacion.Id && x.LeidaEn == null);

        var detalle = await clienteA.GetFromJsonAsync<JsonProcesoDetalle>($"/api/v1/portal/procesos/{procesoA.NumeroOrden}");
        Assert.Equal("Pagada", detalle!.Estado);
        Assert.Equal("APROBAR", Assert.Single(detalle.Cotizaciones).Decision);
        Assert.False(Assert.Single(detalle.Cotizaciones).PuedeResponder);
        Assert.Contains(detalle.LineaTiempo, x => x.Titulo == "Cotización aprobada");
        Guid ordenTrabajoId;
        await using (var db = fixture.CrearContexto())
        {
            Assert.Equal(1, await db.RegistrosPago.CountAsync(x => x.SolicitudId == procesoPagado.SolicitudId));
            var orden = await db.OrdenesTrabajo.Include(x => x.Analisis)
                .SingleAsync(x => x.SolicitudId == procesoPagado.SolicitudId);
            ordenTrabajoId = orden.Id;
            Assert.Equal(procesoA.NumeroOrden, orden.NumeroOrden);
            Assert.Equal(Domain.OrdenesTrabajo.EstadoOrdenTrabajo.Pendiente, orden.Estado);
            Assert.Equal(2, orden.Analisis.Count);
            Assert.NotNull(orden.DocumentoId);
            var archivoOt = await db.ArchivosDocumento.AsNoTracking().SingleAsync(x => x.Id == orden.DocumentoId);
            Assert.Equal(Domain.Documentos.CategoriaDocumento.OrdenTrabajo, archivoOt.Categoria);
            Assert.Equal(nameof(Domain.OrdenesTrabajo.OrdenTrabajo), archivoOt.EntidadTipo);
            Assert.Equal(plantillaOtV2.Id, archivoOt.PlantillaDocumentoId);
            Assert.True(await db.AuditoriaEventos.AnyAsync(x => x.Accion == "PAGO_ADMINISTRATIVO_REGISTRADO"));
            Assert.True(await db.AuditoriaEventos.AnyAsync(x => x.Accion == "ORDEN_TRABAJO_CREADA" && x.EntidadId == orden.Id.ToString()));
            Assert.True(await db.AuditoriaEventos.AnyAsync(x => x.Accion == "DOCUMENTO_OT_GENERADO" && x.EntidadId == orden.Id.ToString()));
            Assert.True(await db.NotificacionesInternas.AnyAsync(x => x.Evento == "PAGO_CONFIRMADO" && x.EntidadId == procesoPagado.SolicitudId.ToString()));
            Assert.True(await db.NotificacionesInternas.AnyAsync(x => x.Evento == "OT_CREADA" && x.EntidadId == orden.Id.ToString()));
        }

        Assert.Equal(HttpStatusCode.OK, (await interno.GetAsync($"/api/v1/ot/{ordenTrabajoId}")).StatusCode);
        var ordenHttp = await analista.GetAsync($"/api/v1/ot/{ordenTrabajoId}");
        Assert.Equal(HttpStatusCode.OK, ordenHttp.StatusCode);
        var ordenRespuesta = (await ordenHttp.Content.ReadFromJsonAsync<JsonOrdenTrabajo>())!;
        Assert.Equal(procesoA.NumeroOrden, ordenRespuesta.NumeroOrden);
        Assert.Equal("Pendiente", ordenRespuesta.Estado);
        Assert.NotNull(ordenRespuesta.DocumentoId);
        Assert.Equal(2, ordenRespuesta.Analisis.Count);
        Assert.Equal(0, ordenRespuesta.AvancePorcentaje);
        Assert.Empty(ordenRespuesta.AnalistasAsignados);
        using (var progreso = System.Text.Json.JsonDocument.Parse(await clienteA.GetStringAsync($"/api/v1/portal/procesos/{procesoA.NumeroOrden}")))
        {
            var seguimiento = progreso.RootElement.GetProperty("seguimiento");
            Assert.Equal("PorEmpezar", seguimiento.GetProperty("analisis").GetProperty("estado").GetString());
            Assert.Equal(2, seguimiento.GetProperty("analisis").GetProperty("total").GetInt32());
        }
        Assert.Equal(HttpStatusCode.OK, (await interno.GetAsync("/api/v1/ot/bandeja-general")).StatusCode);

        var generalInicial = (await analista.GetFromJsonAsync<IReadOnlyList<JsonOrdenBandeja>>("/api/v1/ot/bandeja-general"))!;
        var ordenGeneral = Assert.Single(generalInicial, x => x.Id == ordenTrabajoId);
        Assert.Equal(0, ordenGeneral.AvancePorcentaje);
        Assert.Empty(ordenGeneral.AnalistasAsignados);
        var paginaGeneral = await analista.GetFromJsonAsync<JsonPaginaOrdenes>("/api/v1/ot/bandeja?vista=general&pagina=1");
        Assert.Empty(Assert.Single(paginaGeneral!.Items, x => x.Id == ordenTrabajoId).AnalistasAsignados);
        var generalSerializada = await (await analista.GetAsync("/api/v1/ot/bandeja-general")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("precio", generalSerializada, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("subtotal", generalSerializada, StringComparison.OrdinalIgnoreCase);

        var rutaMuestras = $"/api/v1/ot/{ordenTrabajoId}/muestras";
        var fichaInicial = (await analista.GetFromJsonAsync<AssayLab.Api.OrdenesTrabajo.EndpointsOrdenesTrabajo.DatosMuestraOrdenRespuesta>(rutaMuestras))!;
        var muestraCompartida = Assert.Single(fichaInicial.Muestras);
        Assert.False(fichaInicial.PuedeEditar);
        Assert.NotNull(muestraCompartida.FechaRecepcion);
        Assert.Null(muestraCompartida.PeriodoEnsayoInicio);
        var fichaJson = await analista.GetStringAsync(rutaMuestras);
        Assert.DoesNotContain("facturacion", fichaJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("precio", fichaJson, StringComparison.OrdinalIgnoreCase);
        using (var prohibido = new HttpRequestMessage(HttpMethod.Put, rutaMuestras + "/identificacion")
        {
            Content = JsonContent.Create(new { muestras = new[] { new MuestraTrazabilidadEntrada(muestraCompartida.Id, Lote: "001") } }),
        })
        {
            prohibido.Headers.TryAddWithoutValidation("If-Match", $"\"{fichaInicial.Version}\"");
            Assert.Equal(HttpStatusCode.Forbidden, (await analista.SendAsync(prohibido)).StatusCode);
        }

        var tomasConcurrentes = await Task.WhenAll(
            analista.PostAsync($"/api/v1/ot/{ordenTrabajoId}/tomar", null),
            analista.PostAsync($"/api/v1/ot/{ordenTrabajoId}/tomar", null));
        Assert.Contains(tomasConcurrentes, x => x.StatusCode == HttpStatusCode.Created);
        Assert.All(tomasConcurrentes, x => Assert.Contains(x.StatusCode, new[] { HttpStatusCode.Created, HttpStatusCode.OK }));
        var asignacionUno = (await tomasConcurrentes[0].Content.ReadFromJsonAsync<JsonAsignacionOrden>())!;
        Assert.Equal(usuarioAnalista.Id, asignacionUno.UsuarioId);
        Assert.Equal(HttpStatusCode.OK, (await analista.PostAsync($"/api/v1/ot/{ordenTrabajoId}/tomar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await analistaDos.PostAsync($"/api/v1/ot/{ordenTrabajoId}/tomar", null)).StatusCode);

        var fichaTomada = (await analista.GetFromJsonAsync<AssayLab.Api.OrdenesTrabajo.EndpointsOrdenesTrabajo.DatosMuestraOrdenRespuesta>(rutaMuestras))!;
        Assert.True(fichaTomada.PuedeResultados);
        Assert.NotNull(Assert.Single(fichaTomada.Muestras).PeriodoEnsayoInicio);
        using (var guardarIdentificacion = new HttpRequestMessage(HttpMethod.Put, rutaMuestras + "/identificacion")
        {
            Content = JsonContent.Create(new
            {
                muestras = new[] { new MuestraTrazabilidadEntrada(muestraCompartida.Id,
                Descripcion: "Descripción corregida desde OT", DatosDocumentales: new(FechaElaboracion: "2026-09")) }
            }),
        })
        {
            guardarIdentificacion.Headers.TryAddWithoutValidation("If-Match", $"\"{fichaTomada.Version}\"");
            Assert.Equal(HttpStatusCode.OK, (await analista.SendAsync(guardarIdentificacion)).StatusCode);
        }
        using (var obsoleta = new HttpRequestMessage(HttpMethod.Put, rutaMuestras + "/recepcion")
        {
            Content = JsonContent.Create(new { muestras = new[] { new MuestraTrazabilidadEntrada(muestraCompartida.Id, TipoEnvase: "Botella") } }),
        })
        {
            obsoleta.Headers.TryAddWithoutValidation("If-Match", $"\"{fichaTomada.Version}\"");
            Assert.Equal(HttpStatusCode.PreconditionFailed, (await analista.SendAsync(obsoleta)).StatusCode);
        }
        var fichaVigente = (await analista.GetFromJsonAsync<AssayLab.Api.OrdenesTrabajo.EndpointsOrdenesTrabajo.DatosMuestraOrdenRespuesta>(rutaMuestras))!;
        using (var mezclada = new HttpRequestMessage(HttpMethod.Put, rutaMuestras + "/recepcion")
        {
            Content = JsonContent.Create(new
            {
                muestras = new[] { new MuestraTrazabilidadEntrada(muestraCompartida.Id,
                Lote: "No permitido", TipoEnvase: "Botella") }
            }),
        })
        {
            mezclada.Headers.TryAddWithoutValidation("If-Match", $"\"{fichaVigente.Version}\"");
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await analista.SendAsync(mezclada)).StatusCode);
        }
        using (var recepcion = new HttpRequestMessage(HttpMethod.Put, rutaMuestras + "/recepcion")
        {
            Content = JsonContent.Create(new
            {
                muestras = new[] { new MuestraTrazabilidadEntrada(muestraCompartida.Id,
                TemperaturaRecepcion: "Ambiente", ContenidoDeclarado: "1 L", ContenidoEncontrado: "1 L", TipoEnvase: "Botella") }
            }),
        })
        {
            recepcion.Headers.TryAddWithoutValidation("If-Match", $"\"{fichaVigente.Version}\"");
            Assert.Equal(HttpStatusCode.OK, (await interno.SendAsync(recepcion)).StatusCode);
        }
        await using (var origenDb = fixture.CrearContexto())
        {
            var canonica = await origenDb.Muestras.AsNoTracking().SingleAsync(x => x.Id == muestraCompartida.Id);
            Assert.Equal("Descripción corregida desde OT", canonica.Descripcion);
            Assert.Equal("2026-09", canonica.DatosDocumentales.FechaElaboracion);
            Assert.Null(canonica.FechaElaboracion);
        }
        var consultaOtVigente = (await analista.GetFromJsonAsync<JsonOrdenTrabajo>($"/api/v1/ot/{ordenTrabajoId}"))!;
        Assert.All(consultaOtVigente.Analisis, a => Assert.Equal("Descripción corregida desde OT", a.MuestraNombre));

        var personalUno = (await analista.GetFromJsonAsync<IReadOnlyList<JsonOrdenBandeja>>("/api/v1/ot/bandeja-personal?estado=editables"))!;
        Assert.Contains(personalUno, x => x.Id == ordenTrabajoId);
        var personalDos = (await analistaDos.GetFromJsonAsync<IReadOnlyList<JsonOrdenBandeja>>("/api/v1/ot/bandeja-personal?estado=editables"))!;
        Assert.Contains(personalDos, x => x.Id == ordenTrabajoId);
        Assert.Equal(HttpStatusCode.BadRequest, (await analista.GetAsync("/api/v1/ot/bandeja-personal?estado=desconocido")).StatusCode);

        var generalColaborativa = (await analista.GetFromJsonAsync<IReadOnlyList<JsonOrdenBandeja>>("/api/v1/ot/bandeja-general"))!;
        var ordenColaborativa = Assert.Single(generalColaborativa, x => x.Id == ordenTrabajoId);
        Assert.Equal(2, ordenColaborativa.AnalistasAsignados.Count);
        Assert.Contains(ordenColaborativa.AnalistasAsignados, x => x.UsuarioId == usuarioAnalista.Id);
        Assert.Contains(ordenColaborativa.AnalistasAsignados, x => x.UsuarioId == usuarioAnalistaDos.Id);
        var paginaEditable = await analista.GetFromJsonAsync<JsonPaginaOrdenes>("/api/v1/ot/bandeja?vista=editables&pagina=1");
        Assert.Equal(2, Assert.Single(paginaEditable!.Items, x => x.Id == ordenTrabajoId).AnalistasAsignados.Count);
        await using (var db = fixture.CrearContexto())
        {
            Assert.Equal(2, await db.AsignacionesOrdenTrabajo.CountAsync(x => x.OrdenTrabajoId == ordenTrabajoId));
            Assert.Equal(2, await db.AuditoriaEventos.CountAsync(x =>
                x.Accion == "ORDEN_TRABAJO_TOMADA" && x.EntidadId == ordenTrabajoId.ToString()));
        }

        Assert.Equal(HttpStatusCode.NoContent,
            (await analistaDos.PostAsync($"/api/v1/ot/{ordenTrabajoId}/dejar", null)).StatusCode);
        var personalTrasDejar = (await analistaDos.GetFromJsonAsync<IReadOnlyList<JsonOrdenBandeja>>(
            "/api/v1/ot/bandeja-personal?estado=editables"))!;
        Assert.DoesNotContain(personalTrasDejar, x => x.Id == ordenTrabajoId);
        await using (var db = fixture.CrearContexto())
        {
            Assert.True(await db.AuditoriaEventos.AnyAsync(x =>
                x.Accion == "ORDEN_TRABAJO_DEJADA" && x.EntidadId == ordenTrabajoId.ToString()));
        }
        Assert.Equal(HttpStatusCode.Created,
            (await analistaDos.PostAsync($"/api/v1/ot/{ordenTrabajoId}/tomar", null)).StatusCode);

        Guid otAnalisisDirectoId;
        Guid otAnalisisFormulaId;
        await using (var db = fixture.CrearContexto())
        {
            var analisisOt = await db.OrdenesTrabajoAnalisis
                .Where(x => x.OrdenTrabajoId == ordenTrabajoId)
                .Select(x => new { x.Id, x.AnalisisId })
                .ToListAsync();
            otAnalisisDirectoId = Assert.Single(
                analisisOt, x => x.AnalisisId == configuracionResultados.AnalisisDirectoId).Id;
            otAnalisisFormulaId = Assert.Single(
                analisisOt, x => x.AnalisisId == configuracionResultados.AnalisisFormulaId).Id;
        }
        Assert.Equal(HttpStatusCode.OK,
            (await analista.PostAsync($"/api/v1/ot/{ordenTrabajoId}/analisis/{otAnalisisDirectoId}/tomar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await analistaDos.PostAsync($"/api/v1/ot/{ordenTrabajoId}/analisis/{otAnalisisFormulaId}/tomar", null)).StatusCode);
        var salidaBloqueada = await analistaDos.PostAsync($"/api/v1/ot/{ordenTrabajoId}/dejar", null);
        Assert.Equal(HttpStatusCode.Conflict, salidaBloqueada.StatusCode);
        Assert.Contains("Libera primero", await salidaBloqueada.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        var formularioHttp = await analista.GetAsync($"/api/v1/ot/{ordenTrabajoId}/analisis/{otAnalisisDirectoId}/formulario");
        Assert.Equal(HttpStatusCode.OK, formularioHttp.StatusCode);
        var etagInicial = formularioHttp.Headers.ETag?.Tag;
        Assert.False(string.IsNullOrWhiteSpace(etagInicial));
        var formulario = (await formularioHttp.Content.ReadFromJsonAsync<JsonFormularioResultado>())!;
        Assert.Equal("directa", formulario.TipoCaptura);
        Assert.True(Assert.Single(formulario.Campos).Requerido);

        var guardar = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/resultados/{formulario.ResultadoId}")
        {
            Content = JsonContent.Create(new { formulaVersionId = (Guid?)null, valores = new Dictionary<string, string?> { ["valor"] = "10.50" } }),
        };
        guardar.Headers.TryAddWithoutValidation("If-Match", etagInicial);
        var guardadoHttp = await analista.SendAsync(guardar);
        Assert.Equal(HttpStatusCode.OK, guardadoHttp.StatusCode);
        var etagGuardado = guardadoHttp.Headers.ETag?.Tag;
        var guardado = (await guardadoHttp.Content.ReadFromJsonAsync<JsonFormularioResultado>())!;
        Assert.Equal("10.50", Assert.Single(guardado.Campos).Valor);
        Assert.Equal(usuarioAnalista.Id, guardado.EditadoPor?.Id);
        Assert.Equal(usuarioAnalista.Nombre, guardado.EditadoPor?.Nombre);

        var obsoleto = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/resultados/{formulario.ResultadoId}")
        {
            Content = JsonContent.Create(new { formulaVersionId = (Guid?)null, valores = new Dictionary<string, string?> { ["valor"] = "11.00" } }),
        };
        obsoleto.Headers.TryAddWithoutValidation("If-Match", etagInicial);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await analista.SendAsync(obsoleto)).StatusCode);

        var completar = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/ot/{ordenTrabajoId}/analisis/{otAnalisisDirectoId}/completar");
        completar.Headers.TryAddWithoutValidation("If-Match", etagGuardado);
        var completadoDirectoHttp = await analista.SendAsync(completar);
        Assert.Equal(HttpStatusCode.OK, completadoDirectoHttp.StatusCode);
        using (var progreso = System.Text.Json.JsonDocument.Parse(await clienteA.GetStringAsync($"/api/v1/portal/procesos/{procesoA.NumeroOrden}")))
        {
            var avance = progreso.RootElement.GetProperty("seguimiento").GetProperty("analisis");
            Assert.Equal(1, avance.GetProperty("completados").GetInt32());
            Assert.Equal(50, avance.GetProperty("porcentaje").GetInt32());
            Assert.False(avance.TryGetProperty("formula", out _));
            Assert.False(avance.TryGetProperty("valor", out _));
        }
        var etagDirectoCompletado = completadoDirectoHttp.Headers.ETag?.Tag;
        Assert.False(string.IsNullOrWhiteSpace(etagDirectoCompletado));
        var consultaOtroAnalista = await analistaDos.GetAsync(
            $"/api/v1/ot/{ordenTrabajoId}/analisis/{otAnalisisDirectoId}/formulario");
        Assert.Equal(HttpStatusCode.OK, consultaOtroAnalista.StatusCode);
        var formularioCompletado = (await consultaOtroAnalista.Content.ReadFromJsonAsync<JsonFormularioResultado>())!;
        Assert.Equal(usuarioAnalista.Id, formularioCompletado.CompletadoPor?.Id);
        Assert.False(formularioCompletado.CorreccionPermitida);
        var consultaAutor = await analista.GetAsync(
            $"/api/v1/ot/{ordenTrabajoId}/analisis/{otAnalisisDirectoId}/formulario");
        Assert.True((await consultaAutor.Content.ReadFromJsonAsync<JsonFormularioResultado>())!.CorreccionPermitida);
        var correccionProhibida = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/v1/resultados/{formulario.ResultadoId}/correcciones")
        {
            Content = JsonContent.Create(new
            {
                motivo = "Solo lectura para analistas",
                valores = new Dictionary<string, string?> { ["valor"] = "10.80" },
            }),
        };
        correccionProhibida.Headers.TryAddWithoutValidation("If-Match", etagDirectoCompletado);
        Assert.Equal(HttpStatusCode.Forbidden, (await analistaDos.SendAsync(correccionProhibida)).StatusCode);
        var correccionPropia = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/v1/resultados/{formulario.ResultadoId}/correcciones")
        {
            Content = JsonContent.Create(new
            {
                motivo = "Revisión de la medición original.",
                valores = new Dictionary<string, string?> { ["valor"] = "10.60" },
            }),
        };
        correccionPropia.Headers.TryAddWithoutValidation("If-Match", etagDirectoCompletado);
        var correccionPropiaHttp = await analista.SendAsync(correccionPropia);
        Assert.Equal(HttpStatusCode.OK, correccionPropiaHttp.StatusCode);
        etagDirectoCompletado = correccionPropiaHttp.Headers.ETag?.Tag;
        var corregidoPorAutor = (await correccionPropiaHttp.Content.ReadFromJsonAsync<JsonFormularioResultado>())!;
        Assert.Equal(usuarioAnalista.Id, Assert.Single(corregidoPorAutor.Correcciones).CorregidoPor.Id);
        Assert.Equal("10.50", Assert.Single(corregidoPorAutor.Correcciones).ValoresAnteriores["valor"]);
        Assert.Equal("10.60", Assert.Single(corregidoPorAutor.Correcciones).ValoresNuevos["valor"]);
        Assert.Equal(HttpStatusCode.Conflict,
            (await analista.PostAsync($"/api/v1/ot/{ordenTrabajoId}/enviar-a-informe", null)).StatusCode);
        await using (var db = fixture.CrearContexto())
        {
            var auditoriasCampo = await db.AuditoriaEventos.AsNoTracking()
                .Where(x => x.TipoEntidad == "ResultadoCampo")
                .Select(x => x.DespuesJson)
                .ToListAsync();
            Assert.Contains(auditoriasCampo, json => json?.Contains("10.50", StringComparison.Ordinal) == true);
            var ordenParcial = await db.OrdenesTrabajo.AsNoTracking().SingleAsync(x => x.Id == ordenTrabajoId);
            Assert.Equal(Domain.OrdenesTrabajo.EstadoOrdenTrabajo.EnProceso, ordenParcial.Estado);
        }

        var formularioFormulaHttp = await analistaDos.GetAsync(
            $"/api/v1/ot/{ordenTrabajoId}/analisis/{otAnalisisFormulaId}/formulario");
        Assert.Equal(HttpStatusCode.OK, formularioFormulaHttp.StatusCode);
        var etagFormulaInicial = formularioFormulaHttp.Headers.ETag?.Tag;
        Assert.False(string.IsNullOrWhiteSpace(etagFormulaInicial));
        var formularioFormula = (await formularioFormulaHttp.Content.ReadFromJsonAsync<JsonFormularioResultado>())!;
        Assert.Equal("formula", formularioFormula.TipoCaptura);
        Assert.Equal(configuracionResultados.FormulaVersionId, formularioFormula.Formula?.Id);
        Assert.Equal(2, formularioFormula.Campos.Count);

        var guardarFormula = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/resultados/{formularioFormula.ResultadoId}")
        {
            Content = JsonContent.Create(new
            {
                formulaVersionId = configuracionResultados.FormulaVersionId,
                valores = new Dictionary<string, string?>
                {
                    ["masa_inicial"] = "10.00",
                    ["masa_final"] = "2.00",
                },
            }),
        };
        guardarFormula.Headers.TryAddWithoutValidation("If-Match", etagFormulaInicial);
        var guardadoFormulaHttp = await analistaDos.SendAsync(guardarFormula);
        Assert.Equal(HttpStatusCode.OK, guardadoFormulaHttp.StatusCode);
        var etagFormulaGuardada = guardadoFormulaHttp.Headers.ETag?.Tag;
        var guardadoFormula = (await guardadoFormulaHttp.Content.ReadFromJsonAsync<JsonFormularioResultado>())!;
        Assert.Equal("80.00", guardadoFormula.ResultadoCalculado?.Valor);
        Assert.Equal("%", guardadoFormula.ResultadoCalculado?.Unidad);
        Assert.Equal(usuarioAnalistaDos.Id, guardadoFormula.EditadoPor?.Id);
        Assert.Equal(usuarioAnalistaDos.Nombre, guardadoFormula.EditadoPor?.Nombre);

        var completarFormula = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/v1/ot/{ordenTrabajoId}/analisis/{otAnalisisFormulaId}/completar");
        completarFormula.Headers.TryAddWithoutValidation("If-Match", etagFormulaGuardada);
        Assert.Equal(HttpStatusCode.OK, (await analistaDos.SendAsync(completarFormula)).StatusCode);

        var correccionSinMotivo = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/v1/resultados/{formulario.ResultadoId}/correcciones")
        {
            Content = JsonContent.Create(new
            {
                motivo = " ",
                valores = new Dictionary<string, string?> { ["valor"] = "10.80" },
            }),
        };
        correccionSinMotivo.Headers.TryAddWithoutValidation("If-Match", etagDirectoCompletado);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await direccion.SendAsync(correccionSinMotivo)).StatusCode);

        var corregir = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/v1/resultados/{formulario.ResultadoId}/correcciones")
        {
            Content = JsonContent.Create(new
            {
                motivo = "Transcripción verificada contra la hoja técnica sintética.",
                valores = new Dictionary<string, string?> { ["valor"] = "10.80" },
            }),
        };
        corregir.Headers.TryAddWithoutValidation("If-Match", etagDirectoCompletado);
        var corregidoHttp = await direccion.SendAsync(corregir);
        Assert.Equal(HttpStatusCode.OK, corregidoHttp.StatusCode);
        var corregido = (await corregidoHttp.Content.ReadFromJsonAsync<JsonFormularioResultado>())!;
        Assert.Equal("10.80", Assert.Single(corregido.Campos).Valor);
        Assert.Equal(usuarioAnalista.Id, corregido.CompletadoPor?.Id);
        Assert.Equal(2, corregido.Correcciones.Count);
        var historial = corregido.Correcciones.Single(x => x.CorregidoPor.Id != usuarioAnalista.Id);
        Assert.Equal("Transcripción verificada contra la hoja técnica sintética.", historial.Motivo);
        Assert.Equal("10.60", historial.ValoresAnteriores["valor"]);
        Assert.Equal("10.80", historial.ValoresNuevos["valor"]);
        Assert.NotNull(historial.PresentacionAnterior);
        Assert.NotNull(historial.PresentacionNueva);

        var ordenFinal = await analista.GetFromJsonAsync<JsonOrdenTrabajo>($"/api/v1/ot/{ordenTrabajoId}");
        Assert.Equal("Completada", ordenFinal!.Estado);
        Assert.Equal(100, ordenFinal.AvancePorcentaje);
        Assert.All(ordenFinal.Analisis, x => Assert.Equal("Completado", x.Estado));
        var analisisDirectoFinal = Assert.Single(ordenFinal.Analisis, x => x.AnalisisId == configuracionResultados.AnalisisDirectoId);
        Assert.Equal("directa", analisisDirectoFinal.TipoCaptura);
        Assert.Equal("10.80", analisisDirectoFinal.ValorResultado);
        var analisisFormulaFinal = Assert.Single(ordenFinal.Analisis, x => x.AnalisisId == configuracionResultados.AnalisisFormulaId);
        Assert.Equal("formula", analisisFormulaFinal.TipoCaptura);
        Assert.Equal(1, analisisFormulaFinal.FormulaVersion);
        Assert.Equal("80.00", analisisFormulaFinal.ValorResultado);
        await using (var db = fixture.CrearContexto())
        {
            var resultadoFormula = await db.ResultadosAnalisis.AsNoTracking()
                .SingleAsync(x => x.OrdenTrabajoAnalisisId == otAnalisisFormulaId);
            Assert.Equal(configuracionResultados.FormulaVersionId, resultadoFormula.FormulaVersionId);
            Assert.Equal("80.00", resultadoFormula.ValorCalculado);
            Assert.Equal(usuarioAnalistaDos.Id, resultadoFormula.EditadoPorId);
            var ordenCompletada = await db.OrdenesTrabajo.AsNoTracking().SingleAsync(x => x.Id == ordenTrabajoId);
            Assert.Equal(Domain.OrdenesTrabajo.EstadoOrdenTrabajo.Completada, ordenCompletada.Estado);
            var correccionesPersistidas = await db.CorreccionesResultado.AsNoTracking()
                .Where(x => x.ResultadoAnalisisId == formulario.ResultadoId).ToListAsync();
            Assert.Equal(2, correccionesPersistidas.Count);
            Assert.Contains(correccionesPersistidas, x => x.CorregidoPorId == usuarioAnalista.Id
                && x.AntesJson.Contains("10.50", StringComparison.Ordinal));
            Assert.True(await db.AuditoriaEventos.CountAsync(x => x.TipoEntidad == "CorreccionResultado"
                && (x.ActorId == usuarioAnalista.Id || x.ActorId == usuarioDireccion.Id)) >= 2);
        }
        var cierreHttp = await analista.PostAsync($"/api/v1/ot/{ordenTrabajoId}/enviar-a-informe", null);
        Assert.Equal(HttpStatusCode.OK, cierreHttp.StatusCode);
        var ordenCerrada = (await cierreHttp.Content.ReadFromJsonAsync<JsonOrdenTrabajo>())!;
        Assert.Equal("EnviadaAInforme", ordenCerrada.Estado);
        Assert.Equal(usuarioAnalista.Id, ordenCerrada.EnviadaAInformePorId);
        Assert.NotNull(ordenCerrada.EnviadaAInformeEn);
        Assert.Equal(HttpStatusCode.OK,
            (await analista.PostAsync($"/api/v1/ot/{ordenTrabajoId}/enviar-a-informe", null)).StatusCode);
        var generalCerrada = (await analista.GetFromJsonAsync<IReadOnlyList<JsonOrdenBandeja>>(
            "/api/v1/ot/bandeja-general"))!;
        Assert.DoesNotContain(generalCerrada, x => x.Id == ordenTrabajoId);
        var personalCompletada = (await analista.GetFromJsonAsync<IReadOnlyList<JsonOrdenBandeja>>(
            "/api/v1/ot/bandeja-personal?estado=completadas"))!;
        Assert.Contains(personalCompletada, x => x.Id == ordenTrabajoId && x.Estado == "EnviadaAInforme");

        using var adminOrdenes = fabrica.CreateClient();
        var usuarioAdminOrdenes = await CrearUsuarioAsync(fabrica.Services, "portal-admin-ordenes", "ADMIN");
        await AutenticarAsync(adminOrdenes, usuarioAdminOrdenes.Email!, ClaveInterna);
        var rutaFinalizadas = $"/api/v1/ot/bandeja?vista=completadas&pagina=1&buscar={procesoA.NumeroOrden}&estado=EnviadaAInforme";
        foreach (var participante in new[] { adminOrdenes, analista, analistaDos })
        {
            var pagina = await participante.GetFromJsonAsync<JsonPaginaOrdenes>(rutaFinalizadas);
            Assert.Equal(ordenTrabajoId, Assert.Single(pagina!.Items).Id);
        }
        var ajenas = await direccion.GetFromJsonAsync<JsonPaginaOrdenes>(rutaFinalizadas);
        Assert.Empty(ajenas!.Items);
        var porAnalista = await adminOrdenes.GetFromJsonAsync<JsonPaginaOrdenes>(
            $"{rutaFinalizadas}&analista={Uri.EscapeDataString(usuarioAnalistaDos.Email!)}");
        Assert.Equal(ordenTrabajoId, Assert.Single(porAnalista!.Items).Id);
        var sinCoincidencias = await adminOrdenes.GetFromJsonAsync<JsonPaginaOrdenes>($"{rutaFinalizadas}&prioridad=Urgente");
        Assert.Empty(sinCoincidencias!.Items);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await analista.GetAsync("/api/v1/ot/bandeja?vista=todas&pagina=1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await interno.GetAsync($"/api/v1/ot/{ordenTrabajoId}/documento")).StatusCode);
        var documentoOtHttp = await analista.GetAsync($"/api/v1/ot/{ordenTrabajoId}/documento");
        Assert.Equal(HttpStatusCode.OK, documentoOtHttp.StatusCode);
        Assert.Equal("application/pdf", documentoOtHttp.Content.Headers.ContentType?.MediaType);
        var pdfOt = await documentoOtHttp.Content.ReadAsByteArrayAsync();
        Assert.True(pdfOt.Length > 1_000);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfOt, 0, 5));
        var salidaMuestraOt = Environment.GetEnvironmentVariable("ASSAYLAB_PDF_OT_SAMPLE_OUTPUT");
        if (!string.IsNullOrWhiteSpace(salidaMuestraOt))
        {
            var rutaMuestraOt = Path.GetFullPath(salidaMuestraOt);
            Directory.CreateDirectory(Path.GetDirectoryName(rutaMuestraOt)!);
            await File.WriteAllBytesAsync(rutaMuestraOt, pdfOt);
        }
        await using (var db = fixture.CrearContexto())
        {
            var hashPersistido = await db.ArchivosDocumento.AsNoTracking()
                .Where(x => x.Id == ordenRespuesta.DocumentoId)
                .Select(x => x.Sha256)
                .SingleAsync();
            Assert.Equal(hashPersistido, Convert.ToHexStringLower(SHA256.HashData(pdfOt)));
        }

        using var previa = await direccion.PostAsync($"/api/v1/ot/{ordenTrabajoId}/informes/vista-previa", null);
        Assert.Equal(HttpStatusCode.OK, previa.StatusCode);
        var informe = (await previa.Content.ReadFromJsonAsync<AssayLab.Api.Informes.InformeRespuesta>())!;
        await ComprobarVistaPreviaSinLogosAsync(informe.Id);
        var datosIniciales = (await direccion.GetFromJsonAsync<AssayLab.Api.Informes.DatosInformeEditable>(
            $"/api/v1/informes/{informe.Id}/datos"))!;
        var iniciales = datosIniciales.Datos;
        using var intentoIncompleto = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/informes/{informe.Id}/emitir-final")
        { Content = JsonContent.Create(new { conFirmaYSello = false }) };
        intentoIncompleto.Headers.TryAddWithoutValidation("Idempotency-Key", "informe-incompleto-no-emite");
        var rechazoIncompleto = await direccion.SendAsync(intentoIncompleto);
        Assert.Equal(HttpStatusCode.Conflict, rechazoIncompleto.StatusCode);
        Assert.Contains("Reabre y guarda la revisión antes de emitir", await rechazoIncompleto.Content.ReadAsStringAsync());
        var entradaBorrador = new AssayLab.Api.Informes.ComplementosInforme(datosIniciales.SnapshotSha256,
                iniciales.FechaHoraTomaMuestra, iniciales.LugarTomaMuestra, iniciales.ResponsableToma, iniciales.MuestraTomadaPor,
                iniciales.PeriodoEnsayo, iniciales.TemperaturaRecepcion, iniciales.CondicionRecepcion, iniciales.ContenidoEncontrado,
                iniciales.Organolepticos, iniciales.Equivalencias, "Nota del borrador actualizada", iniciales.NotaDescargo, iniciales.Comentarios,
                iniciales.Anexos, iniciales.TituloComplementario, NumeroInforme: $" {iniciales.NumeroInforme} ",
                SincronizarOrigen: true, OrigenSha256: datosIniciales.Origen!.Sha256);
        using var numeroDistinto = await direccion.PutAsJsonAsync($"/api/v1/informes/{informe.Id}/complementos",
            entradaBorrador with { NumeroInforme = "SINTETICO-DIFERENTE" });
        Assert.Equal(HttpStatusCode.BadRequest, numeroDistinto.StatusCode);
        Assert.Contains("debe coincidir", await numeroDistinto.Content.ReadAsStringAsync());
        using var origenObsoleto = await direccion.PutAsJsonAsync($"/api/v1/informes/{informe.Id}/complementos",
            entradaBorrador with { OrigenSha256 = "obsoleto" });
        Assert.Equal(HttpStatusCode.Conflict, origenObsoleto.StatusCode);
        using var guardarBorrador = await direccion.PutAsJsonAsync($"/api/v1/informes/{informe.Id}/complementos", entradaBorrador);
        Assert.Equal(HttpStatusCode.OK, guardarBorrador.StatusCode);
        await using (var db = fixture.CrearContexto())
        {
            var origen = await db.Solicitudes.Include(x => x.Muestras)
                .SingleAsync(x => x.Id == datosIniciales.Origen.SolicitudId);
            Assert.Equal(iniciales.Cliente, origen.InformeRazonSocial);
            Assert.Equal(iniciales.FechaElaboracion ?? "", Assert.Single(origen.Muestras).DatosDocumentales.FechaElaboracion);
        }
        var identificados = (await guardarBorrador.Content.ReadFromJsonAsync<AssayLab.Api.Informes.DatosInformeEditable>())!;
        Assert.Equal(iniciales.NumeroInforme, identificados.Datos.NumeroInforme);
        Assert.Equal(iniciales.Resultados, identificados.Datos.Resultados);
        var originales = (await direccion.GetFromJsonAsync<AssayLab.Api.Informes.DatosInformeEditable>(
            $"/api/v1/informes/{informe.Id}/datos"))!;
        Assert.Equal(iniciales.NumeroInforme, originales.Datos.NumeroInforme);
        var borradorActualizado = await direccion.PostAsync($"/api/v1/ot/{ordenTrabajoId}/informes/vista-previa", null);
        var siguiente = (await borradorActualizado.Content.ReadFromJsonAsync<AssayLab.Api.Informes.InformeRespuesta>())!;
        await ComprobarVistaPreviaSinLogosAsync(siguiente.Id);
        Assert.Equal(informe.NumeroVersion + 1, siguiente.NumeroVersion);
        Assert.NotEqual(informe.Id, siguiente.Id);
        var pdfFormato = await direccion.GetAsync($"/api/v1/ot/{ordenTrabajoId}/informes/previsualizar-final?conFirmaYSello=false");
        Assert.Equal(HttpStatusCode.OK, pdfFormato.StatusCode);
        Assert.Equal("application/pdf", pdfFormato.Content.Headers.ContentType?.MediaType);
        informe = siguiente;
        Assert.Equal(HttpStatusCode.NotFound,
            (await clienteA.GetAsync($"/api/v1/portal/informes/{informe.Id}/vista-previa")).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted,
            (await direccion.PostAsync($"/api/v1/informes/{informe.Id}/enviar-vista-previa", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await clienteA.GetAsync($"/api/v1/portal/informes/{informe.Id}/vista-previa")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await clienteA.PostAsJsonAsync(
            $"/api/v1/portal/informes/{informe.Id}/correccion", new { motivo = "Revisar el resultado de la muestra." })).StatusCode);
        var ordenConObservacion = (await analista.GetFromJsonAsync<JsonOrdenTrabajo>($"/api/v1/ot/{ordenTrabajoId}"))!;
        Assert.Equal("EnviadaAInforme", ordenConObservacion.Estado);
        Assert.Equal(HttpStatusCode.Conflict, (await direccion.PostAsync(
            $"/api/v1/ot/{ordenTrabajoId}/informes/vista-previa", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await direccion.PostAsJsonAsync(
            $"/api/v1/informes/{informe.Id}/solicitar-correccion", new { motivo = "Revisar el cálculo de la muestra." })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await analista.PostAsync($"/api/v1/ot/{ordenTrabajoId}/enviar-a-informe", null)).StatusCode);
        using var nuevaPrevia = await direccion.PostAsync($"/api/v1/ot/{ordenTrabajoId}/informes/vista-previa", null);
        Assert.Equal(HttpStatusCode.OK, nuevaPrevia.StatusCode);
        var vigente = (await nuevaPrevia.Content.ReadFromJsonAsync<AssayLab.Api.Informes.InformeRespuesta>())!;
        Assert.Equal(informe.NumeroVersion + 1, vigente.NumeroVersion);
        var datosTrasCorreccion = (await direccion.GetFromJsonAsync<AssayLab.Api.Informes.DatosInformeEditable>(
            $"/api/v1/informes/{vigente.Id}/datos"))!;
        Assert.Equal(iniciales.NumeroInforme, datosTrasCorreccion.Datos.NumeroInforme);

        Assert.Equal(HttpStatusCode.Accepted, (await direccion.PostAsync(
            $"/api/v1/informes/{vigente.Id}/enviar-vista-previa", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await clienteA.PostAsJsonAsync(
            $"/api/v1/portal/informes/{vigente.Id}/correccion", new { motivo = "Completar la descripción de la muestra." })).StatusCode);
        var editable = (await direccion.GetFromJsonAsync<AssayLab.Api.Informes.DatosInformeEditable>(
            $"/api/v1/informes/{vigente.Id}/datos"))!;
        var datos = editable.Datos;
        var complementos = new AssayLab.Api.Informes.ComplementosInforme(editable.SnapshotSha256,
            datos.FechaHoraTomaMuestra, datos.LugarTomaMuestra, datos.ResponsableToma, datos.MuestraTomadaPor,
            "20-11-2026 — 21-11-2026", "Ambiente", datos.CondicionRecepcion, "1 L (dato sintético)",
            datos.Organolepticos, datos.Equivalencias, datos.Notas, datos.NotaDescargo, datos.Comentarios,
            datos.Anexos, datos.TituloComplementario, new(datos.Cliente, datos.DireccionCliente, datos.Muestra,
                "Descripción verificada", datos.Lote, datos.FechaElaboracion, datos.FechaVencimiento,
                 "20-11-2026", datos.ContenidoDeclarado, datos.TipoEnvase),
             SincronizarOrigen: true, OrigenSha256: editable.Origen!.Sha256);
        using var ajuste = await direccion.PutAsJsonAsync($"/api/v1/informes/{vigente.Id}/complementos", complementos);
        Assert.Equal(HttpStatusCode.OK, ajuste.StatusCode);
        var ajustados = (await ajuste.Content.ReadFromJsonAsync<AssayLab.Api.Informes.DatosInformeEditable>())!.Datos;
        Assert.Equal(iniciales.NumeroInforme, ajustados.NumeroInforme);
        Assert.Equal("Descripción verificada", ajustados.Descripcion);
        Assert.Equal(datos.Resultados.Select(f => f with { Muestra = "Descripción verificada" }), ajustados.Resultados);
        var ordenConAjuste = (await analista.GetFromJsonAsync<JsonOrdenTrabajo>($"/api/v1/ot/{ordenTrabajoId}"))!;
        Assert.Equal("EnviadaAInforme", ordenConAjuste.Estado);
        Guid ajustadoId;
        await using (var db = fixture.CrearContexto())
        {
            ajustadoId = await db.InformesResultados.AsNoTracking()
                .Where(x => x.OrdenTrabajoId == ordenTrabajoId && x.NumeroVersion == vigente.NumeroVersion + 1)
                .Select(x => x.Id).SingleAsync();
        }
        Assert.Equal(HttpStatusCode.NotFound,
            (await clienteA.GetAsync($"/api/v1/portal/informes/{ajustadoId}/vista-previa")).StatusCode);

        using var emitir = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/informes/{ajustadoId}/emitir-final")
        { Content = JsonContent.Create(new { conFirmaYSello = false }) };
        emitir.Headers.TryAddWithoutValidation("Idempotency-Key", "emision-final-sin-firma-qa");
        var final = await direccion.SendAsync(emitir);
        Assert.Equal(HttpStatusCode.OK, final.StatusCode);
        var finalEmitido = (await final.Content.ReadFromJsonAsync<AssayLab.Api.Informes.InformeRespuesta>())!;
        Assert.Equal(HttpStatusCode.OK,
            (await clienteA.GetAsync($"/api/v1/portal/informes/{ajustadoId}/documento")).StatusCode);
        await using (var db = fixture.CrearContexto())
        {
            var persistido = await db.InformesResultados.AsNoTracking().SingleAsync(x => x.Id == ajustadoId);
            Assert.NotNull(persistido.QrTokenHash);
            Assert.Null(persistido.FirmaUsuarioId);
            Assert.Null(persistido.SelloUsuarioId);
            var opcionesJson = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
            var snapshotAnterior = System.Text.Json.JsonSerializer.Deserialize<
                AssayLab.Application.Abstractions.Documentos.InformeResultadosDatos>(
                    persistido.DatosSnapshotJson, opcionesJson)! with
            { VersionFormato = null };
            var jsonAnterior = System.Text.Json.JsonSerializer.Serialize(snapshotAnterior, opcionesJson);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE assaylab.informe_resultados
                SET datos_snapshot_json = CAST({jsonAnterior} AS jsonb)
                WHERE id = {ajustadoId}
                """);
        }

        using var reemitir = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/informes/{ajustadoId}/reemitir-formato");
        reemitir.Headers.TryAddWithoutValidation("Idempotency-Key", "reemitir-formato-4474-qa");
        var reemitidoHttp = await direccion.SendAsync(reemitir);
        Assert.Equal(HttpStatusCode.OK, reemitidoHttp.StatusCode);
        var reemitido = (await reemitidoHttp.Content.ReadFromJsonAsync<AssayLab.Api.Informes.InformeRespuesta>())!;
        Assert.NotEqual(ajustadoId, reemitido.Id);
        Assert.Equal(finalEmitido.NumeroVersion + 1, reemitido.NumeroVersion);
        Assert.Equal("Emitido", reemitido.Estado);
        Assert.NotNull(reemitido.DocumentoFinalId);
        Assert.Equal(HttpStatusCode.OK,
            (await clienteA.GetAsync($"/api/v1/portal/informes/{reemitido.Id}/documento")).StatusCode);

        using var repetirReemision = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/informes/{ajustadoId}/reemitir-formato");
        repetirReemision.Headers.TryAddWithoutValidation("Idempotency-Key", "reemitir-formato-4474-qa");
        var repetidoHttp = await direccion.SendAsync(repetirReemision);
        Assert.Equal(HttpStatusCode.OK, repetidoHttp.StatusCode);
        Assert.Equal(reemitido.Id,
            (await repetidoHttp.Content.ReadFromJsonAsync<AssayLab.Api.Informes.InformeRespuesta>())!.Id);

        using var asegurarVigente = new HttpRequestMessage(HttpMethod.Post,
            $"/api/v1/informes/{reemitido.Id}/reemitir-formato");
        asegurarVigente.Headers.TryAddWithoutValidation("Idempotency-Key", "asegurar-formato-4474-vigente-qa");
        var vigenteHttp = await direccion.SendAsync(asegurarVigente);
        Assert.Equal(HttpStatusCode.OK, vigenteHttp.StatusCode);
        Assert.Equal(reemitido.Id,
            (await vigenteHttp.Content.ReadFromJsonAsync<AssayLab.Api.Informes.InformeRespuesta>())!.Id);
        await using (var db = fixture.CrearContexto())
        {
            var anterior = await db.InformesResultados.AsNoTracking().SingleAsync(x => x.Id == ajustadoId);
            var vigenteReemitido = await db.InformesResultados.AsNoTracking().SingleAsync(x => x.Id == reemitido.Id);
            Assert.Equal(EstadoInformeResultados.Anulado, anterior.Estado);
            Assert.Contains($"versión {reemitido.NumeroVersion}", anterior.MotivoAnulacion);
            Assert.Equal(EstadoInformeResultados.Emitido, vigenteReemitido.Estado);
            Assert.NotEqual(anterior.DocumentoFinalId, vigenteReemitido.DocumentoFinalId);
            Assert.True(await db.ArchivosDocumento.AsNoTracking().AnyAsync(x => x.Id == anterior.DocumentoFinalId));
            Assert.True(await db.ArchivosDocumento.AsNoTracking().AnyAsync(x => x.Id == vigenteReemitido.DocumentoFinalId));
            Assert.Equal(reemitido.NumeroVersion,
                await db.InformesResultados.AsNoTracking().Where(x => x.OrdenTrabajoId == ordenTrabajoId)
                    .MaxAsync(x => x.NumeroVersion));
        }

        var rectificar = await interno.SendAsync(CrearPago(procesoA.NumeroOrden, "pago-rectificacion-posterior-ot", false));
        Assert.Equal(HttpStatusCode.Conflict, rectificar.StatusCode);

        // Un borrador posterior no devuelve el proceso pagado a seguimiento
        // ni reemplaza el archivo que dio origen a la OT.
        Guid cotizacionPagadaId;
        Guid? documentoPagadoId;
        await using (var db = fixture.CrearContexto())
        {
            cotizacionPagadaId = await db.OrdenesTrabajo.Where(o => o.Id == ordenTrabajoId).Select(o => o.CotizacionId).SingleAsync();
            var cotizacionPagada = await db.Cotizaciones.Include(c => c.Lineas).SingleAsync(c => c.Id == cotizacionPagadaId);
            documentoPagadoId = cotizacionPagada.DocumentoId;
            var siguienteVersion = await db.Cotizaciones.Where(c => c.SolicitudId == cotizacionPagada.SolicitudId)
                .MaxAsync(c => c.NumeroVersion) + 1;
            db.Cotizaciones.Add(Domain.Cotizaciones.Cotizacion.CrearNuevaVersion(cotizacionPagada,
                siguienteVersion, "Borrador correctivo sintético posterior al pago", "historial-pagado-borrador"));
            await db.SaveChangesAsync();
        }
        var pendientesFinal = await interno.GetFromJsonAsync<Api.Procesos.EndpointsProcesos.PaginaProcesosRespuesta>(
            $"/api/v1/procesos?bandeja=seguimiento&numeroOrden={procesoA.NumeroOrden}");
        Assert.Empty(pendientesFinal!.Items);
        var historialPagado = await interno.GetFromJsonAsync<Api.Procesos.EndpointsProcesos.PaginaProcesosRespuesta>(
            $"/api/v1/procesos?bandeja=finalizadas&numeroOrden={procesoA.NumeroOrden}");
        var finalizada = Assert.Single(historialPagado!.Items);
        Assert.Equal("PAGADO", finalizada.EstadoSeguimiento);
        Assert.True(finalizada.Pagado);
        Assert.Equal(cotizacionPagadaId, finalizada.CotizacionId);
        Assert.Equal(documentoPagadoId, finalizada.DocumentoId);
        Assert.NotEqual("Borrador", finalizada.EstadoCotizacion);
        Assert.Equal(HttpStatusCode.OK, (await interno.GetAsync($"/api/v1/cotizaciones/{cotizacionPagadaId}/documento")).StatusCode);
    }

    private static HttpRequestMessage CrearPago(string numeroOrden, string clave, bool pagado, string? referencia = null, string? observacion = null)
    {
        var mensaje = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/procesos/{numeroOrden}/pago")
        {
            Content = JsonContent.Create(new { pagado, fecha = DateOnly.FromDateTime(DateTime.UtcNow), referencia, observacion }),
        };
        mensaje.Headers.TryAddWithoutValidation("Idempotency-Key", clave);
        return mensaje;
    }

    [Fact]
    public async Task Revision_CorreoInterno_RechazaSinCrearCuentaNiCotizarParcialmente()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "colision-portal", "SECRETARIA", "colision@prueba.local");
        await AutenticarAsync(cliente, secretaria.Email!, ClaveInterna);
        var solicitud = await CrearSolicitudAsync(
            cliente,
            fabrica.Services,
            "colision",
            "colision@prueba.local",
            enviarRevision: false);
        var enviarRevision = await cliente.PostAsync($"/api/v1/solicitudes/{solicitud.Id}/enviar-revision", null);
        Assert.Equal(HttpStatusCode.Conflict, enviarRevision.StatusCode);

        await using var db = fixture.CrearContexto();
        Assert.False(await db.CuentasPortal.AnyAsync(x => x.UsuarioId == secretaria.Id));
        Assert.False(await db.Cotizaciones.AnyAsync(x => x.SolicitudId == solicitud.Id));
    }

    [Fact]
    public async Task Emision_ClienteExistenteConClave_SeVinculaAlPortalSinToken()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var interno = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "portal-cliente-existente-secretaria", "SECRETARIA");
        await AutenticarAsync(interno, secretaria.Email!, ClaveInterna);
        var email = $"portal-cliente-existente-{Guid.CreateVersion7()}@prueba.local";
        var usuarioCliente = await CrearUsuarioAsync(fabrica.Services, "portal-cliente-existente", "CLIENTE", email);

        var proceso = await CrearYEmitirAsync(interno, fabrica.Services, "cliente-existente", email);

        await using (var db = fixture.CrearContexto())
        {
            var cuenta = await db.CuentasPortal.SingleAsync(x => x.UsuarioId == usuarioCliente.Id);
            Assert.NotNull(cuenta.ActivadaEn);
            Assert.Single(await db.CuentasPortalClientes.Where(x => x.CuentaPortalId == cuenta.Id).ToListAsync());
            Assert.False(await db.TokensActivacionPortal.AnyAsync(x => x.CuentaPortalId == cuenta.Id));
        }

        using var cliente = fabrica.CreateClient();
        await AutenticarAsync(cliente, email, ClaveInterna);
        var procesos = await cliente.GetFromJsonAsync<IReadOnlyList<JsonProcesoResumen>>("/api/v1/portal/procesos");
        Assert.Equal(proceso.NumeroOrden, Assert.Single(procesos!).NumeroOrden);
    }

    [Fact]
    public async Task Portal_MismoCorreoReutilizaCuenta_YRegistraRechazoYRecotizacion()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var interno = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "portal-decisiones", "SECRETARIA");
        await AutenticarAsync(interno, secretaria.Email!, ClaveInterna);
        var email = $"portal-compartido-{Guid.CreateVersion7()}@prueba.local";

        var procesoRechazo = await CrearYEmitirAsync(interno, fabrica.Services, "rechazo", email);
        var procesoRecotizacion = await CrearYEmitirAsync(interno, fabrica.Services, "recotizacion", email);

        await using (var db = fixture.CrearContexto())
        {
            var usuario = await db.Users.SingleAsync(x => x.Email == email);
            var cuenta = await db.CuentasPortal.SingleAsync(x => x.UsuarioId == usuario.Id);
            Assert.Equal(2, await db.CuentasPortalClientes.CountAsync(x => x.CuentaPortalId == cuenta.Id));
            Assert.Equal(1, await db.CorreosSalida.CountAsync(x => x.Destinatario == email && x.Plantilla.Tipo == TipoPlantillaCorreo.Activacion));
            Assert.Equal(2, await db.CorreosSalida.CountAsync(x => x.Destinatario == email && x.Plantilla.Tipo == TipoPlantillaCorreo.Cotizacion));
        }

        var token = await LeerTokenActivacionAsync(fabrica.Services, email);
        using var cliente = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.NoContent, (await cliente.PostAsJsonAsync(
            "/api/v1/portal/activar", new { token, nuevaClave = ClaveCliente })).StatusCode);
        await AutenticarAsync(cliente, email, ClaveCliente);

        var rechazoHttp = await cliente.SendAsync(CrearRespuesta(
            procesoRechazo.CotizacionId, "decision-rechazo", "RECHAZAR", "No continuaremos con el proceso"));
        Assert.Equal(HttpStatusCode.OK, rechazoHttp.StatusCode);
        Assert.Equal("RECHAZAR", (await rechazoHttp.Content.ReadFromJsonAsync<JsonRespuesta>())!.Decision);
        var detalleRechazo = await cliente.GetFromJsonAsync<JsonProcesoDetalle>($"/api/v1/portal/procesos/{procesoRechazo.NumeroOrden}");
        Assert.Equal("CerradaRechazada", detalleRechazo!.Estado);

        const string comentario = "Incluir el análisis adicional indicado";
        var recotizacionHttp = await cliente.SendAsync(CrearRespuesta(
            procesoRecotizacion.CotizacionId, "decision-recotizacion", "RECOTIZAR", comentario));
        Assert.Equal(HttpStatusCode.OK, recotizacionHttp.StatusCode);
        var recotizacion = (await recotizacionHttp.Content.ReadFromJsonAsync<JsonRespuesta>())!;
        Assert.Equal("RECOTIZAR", recotizacion.Decision);
        Assert.Equal(comentario, recotizacion.Comentario);
        var detalleRecotizacion = await cliente.GetFromJsonAsync<JsonProcesoDetalle>($"/api/v1/portal/procesos/{procesoRecotizacion.NumeroOrden}");
        var respuesta = Assert.Single(detalleRecotizacion!.Cotizaciones, x => x.Id == procesoRecotizacion.CotizacionId);
        Assert.Equal("RECOTIZAR", respuesta.Decision);
        Assert.Equal(comentario, respuesta.ComentarioRespuesta);
        Assert.Contains(detalleRecotizacion.LineaTiempo, x => x.Titulo == "Recotización solicitada");
    }

    [Fact]
    public async Task Activacion_TokenVencido_RespondeMensajeGenericoYNoActivaCuenta()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var interno = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "portal-vencimiento", "SECRETARIA");
        await AutenticarAsync(interno, secretaria.Email!, ClaveInterna);
        var email = $"portal-vencido-{Guid.CreateVersion7()}@prueba.local";
        await CrearYEmitirAsync(interno, fabrica.Services, "vencimiento", email);
        var token = await LeerTokenActivacionAsync(fabrica.Services, email);

        await using (var db = fixture.CrearContexto())
        {
            var usuario = await db.Users.SingleAsync(x => x.Email == email);
            var cuenta = await db.CuentasPortal.SingleAsync(x => x.UsuarioId == usuario.Id);
            await db.TokensActivacionPortal
                .Where(x => x.CuentaPortalId == cuenta.Id)
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.ExpiraEn, DateTime.UtcNow.AddMinutes(-1)));
        }

        using var cliente = fabrica.CreateClient();
        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/portal/activar", new { token, nuevaClave = ClaveCliente });
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonProblema>();
        Assert.Equal("El enlace no es válido, expiró o ya fue utilizado.", Assert.Single(problema!.Errors["token"]));

        await using var verificacion = fixture.CrearContexto();
        var usuarioVerificado = await verificacion.Users.SingleAsync(x => x.Email == email);
        var cuentaVerificada = await verificacion.CuentasPortal.SingleAsync(x => x.UsuarioId == usuarioVerificado.Id);
        Assert.Null(cuentaVerificada.ActivadaEn);
        Assert.Null((await verificacion.TokensActivacionPortal.SingleAsync(x => x.CuentaPortalId == cuentaVerificada.Id)).ConsumidoEn);
    }

    private async Task PrepararBaseAsync()
    {
        await using var db = fixture.CrearContexto();
        await db.Database.MigrateAsync();
    }

    private static async Task<(string NumeroOrden, Guid CotizacionId)> CrearYEmitirAsync(
        HttpClient cliente,
        IServiceProvider servicios,
        string prefijo,
        string email,
        IReadOnlyList<Guid>? analisisIds = null)
    {
        var solicitud = await CrearSolicitudAsync(cliente, servicios, prefijo, email, analisisIds);
        var crear = await cliente.PostAsJsonAsync($"/api/v1/solicitudes/{solicitud.Id}/cotizaciones", new { });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var borrador = (await crear.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        borrador = await CotizacionDocumentadaPrueba.PrepararAsync<JsonCotizacion>(cliente, servicios, borrador.Id);
        var emitir = await cliente.SendAsync(CrearEmision(borrador.Id, borrador.Version, $"emitir-{prefijo}"));
        Assert.Equal(HttpStatusCode.OK, emitir.StatusCode);
        var emitida = (await emitir.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        return (solicitud.NumeroOrden, emitida.Id);
    }

    private static async Task<JsonSolicitud> CrearSolicitudAsync(
        HttpClient cliente,
        IServiceProvider servicios,
        string prefijo,
        string email,
        IReadOnlyList<Guid>? analisisSeleccionados = null,
        bool enviarRevision = true)
    {
        Guid casoEstudioId;
        Guid[] analisisIds;
        using (var alcance = servicios.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            if (analisisSeleccionados is { Count: > 0 })
            {
                var relaciones = await db.CasoEstudioAnalisis.AsNoTracking()
                    .Where(x => analisisSeleccionados.Contains(x.AnalisisId))
                    .ToListAsync();
                Assert.Equal(analisisSeleccionados.Count, relaciones.Count);
                casoEstudioId = Assert.Single(relaciones.Select(x => x.CasoEstudioId).Distinct());
                analisisIds = analisisSeleccionados.ToArray();
            }
            else
            {
                var relacion = await db.CasoEstudioAnalisis.AsNoTracking()
                    .Where(x => x.CasoEstudio.Activo
                        && db.FormulasVersion.Any(f => f.AnalisisId == x.AnalisisId
                            && f.Estado == EstadoFormula.Activa))
                    .FirstAsync();
                casoEstudioId = relacion.CasoEstudioId;
                analisisIds = [relacion.AnalisisId];
            }

            var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
            foreach (var actual in await db.ListasPrecio.Where(x => x.Activa).ToListAsync())
                actual.Desactivar(hoy.AddDays(-1));
            var lista = new ListaPrecio($"Lista de prueba {Guid.CreateVersion7()}", hoy);
            foreach (var analisisId in analisisIds)
                lista.Precios.Add(new PrecioAnalisis(lista.Id, analisisId, 10m));
            lista.Activar();
            db.ListasPrecio.Add(lista);
            await db.SaveChangesAsync();
        }
        var identificacion = $"09{Random.Shared.Next(10000000, 99999999)}";
        var crear = await cliente.PostAsJsonAsync("/api/v1/solicitudes", new
        {
            cliente = new
            {
                identificacion,
                razonSocial = $"Cliente {prefijo}",
                email,
                direccion = "Dirección sintética",
            },
            datosInforme = new
            {
                razonSocial = $"Cliente {prefijo}",
                destinatario = "Calidad",
                identificacion,
                email,
                direccion = "Dirección sintética",
            },
            tipoServicio = "FISICOQUIMICO",
            casoEstudioId,
            muestras = new[]
            {
                new
                {
                    nombre = "Muestra sintética",
                    matriz = "Agua",
                    cantidad = "1 L",
                    conservacion = "ambiente",
                    descripcion = "Muestra sintética para pruebas del portal",
                    muestraTomadaPor = "Cliente",
                    analisisIds,
                },
            },
            analisisIds,
            entrega = new { formaInforme = "digital" },
        });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var solicitud = (await crear.Content.ReadFromJsonAsync<JsonSolicitud>())!;
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsync($"/api/v1/solicitudes/{solicitud.Id}/validar", null)).StatusCode);
        if (!enviarRevision) return solicitud;
        var revision = await cliente.PostAsync($"/api/v1/solicitudes/{solicitud.Id}/enviar-revision", null);
        Assert.True(revision.StatusCode == HttpStatusCode.Accepted, await revision.Content.ReadAsStringAsync());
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

    private static async Task<ConfiguracionResultados> PrepararAnalisisConFormulaAsync(
        HttpClient direccion,
        HttpClient interno,
        IServiceProvider servicios)
    {
        Guid analisisDirectoId;
        JsonAnalisisCatalogo analisisFormula;
        using (var alcance = servicios.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var casoEstudioId = await db.CasoEstudioAnalisis.AsNoTracking()
                .Where(x => x.CasoEstudio.Activo)
                .GroupBy(x => x.CasoEstudioId)
                .Where(x => x.Any(y => !y.Analisis.TieneFormula)
                    && x.Any(y => y.Analisis.TieneFormula
                        && db.FormulasVersion.Any(f => f.AnalisisId == y.AnalisisId
                            && f.Estado == EstadoFormula.Activa)))
                .Select(x => x.Key)
                .FirstAsync();
            var analisis = await db.CasoEstudioAnalisis.AsNoTracking()
                .Where(x => x.CasoEstudioId == casoEstudioId)
                .OrderBy(x => x.Analisis.Codigo)
                .Select(x => new
                {
                    Catalogo = new JsonAnalisisCatalogo(
                        x.Analisis.Id,
                        x.Analisis.Codigo,
                        x.Analisis.Nombre,
                        x.Analisis.Tipo.ToString(),
                        x.Analisis.MetodoNorma,
                        x.Analisis.Unidad,
                        x.Analisis.Referencia),
                    x.Analisis.TieneFormula,
                    TieneFormulaActiva = db.FormulasVersion.Any(f => f.AnalisisId == x.AnalisisId
                        && f.Estado == EstadoFormula.Activa),
                })
                .ToListAsync();
            var analisisDirecto = analisis.First(x => x.TieneFormula && x.TieneFormulaActiva).Catalogo;
            analisisDirectoId = analisisDirecto.Id;
            analisisFormula = analisis.First(x => !x.TieneFormula).Catalogo;

            var directoPersistido = await db.Analisis.SingleAsync(x => x.Id == analisisDirecto.Id);
            directoPersistido.Actualizar(
                directoPersistido.Nombre,
                directoPersistido.Tipo,
                directoPersistido.MetodoNorma,
                directoPersistido.Unidad,
                directoPersistido.Referencia,
                false);
            await db.SaveChangesAsync();
        }

        var actualizar = await interno.PutAsJsonAsync($"/api/v1/catalogo/analisis/{analisisFormula.Id}", new
        {
            codigo = analisisFormula.Codigo,
            nombre = analisisFormula.Nombre,
            tipo = analisisFormula.Tipo,
            metodoNorma = analisisFormula.MetodoNorma,
            unidad = analisisFormula.Unidad,
            referencia = analisisFormula.Referencia,
            tieneFormula = true,
        });
        Assert.Equal(HttpStatusCode.NoContent, actualizar.StatusCode);

        var crearFormula = await direccion.PostAsJsonAsync("/api/v1/formulas", new
        {
            analisisId = analisisFormula.Id,
            nombre = "Humedad de referencia",
            metodoNorma = "Método sintético de humedad",
            expresion = "(masa_inicial-masa_final)/masa_inicial*100",
            unidadResultado = "%",
            escalaResultado = 2,
            variables = new[]
            {
                new { nombre = "masa_inicial", etiqueta = "Masa inicial", unidad = "g", tipo = "Decimal" },
                new { nombre = "masa_final", etiqueta = "Masa final", unidad = "g", tipo = "Decimal" },
            },
            casosPrueba = new[]
            {
                new
                {
                    nombre = "Caso sintético",
                    valores = new Dictionary<string, string>
                    {
                        ["masa_inicial"] = "3",
                        ["masa_final"] = "2",
                    },
                    resultadoEsperado = 33.33m,
                    tolerancia = 0.01m,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, crearFormula.StatusCode);
        var formula = (await crearFormula.Content.ReadFromJsonAsync<JsonFormulaVersion>())!;
        Assert.Equal(HttpStatusCode.OK,
            (await direccion.PostAsync($"/api/v1/formulas/{formula.Id}/validar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await direccion.PostAsync($"/api/v1/formulas/{formula.Id}/aprobar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await direccion.PostAsync($"/api/v1/formulas/{formula.Id}/activar", null)).StatusCode);
        return new ConfiguracionResultados(analisisDirectoId, analisisFormula.Id, formula.Id);
    }

    private static async Task<UsuarioAssayLab> CrearUsuarioAsync(IServiceProvider servicios, string prefijo, string rol, string? emailFijo = null)
    {
        using var scope = servicios.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var email = emailFijo ?? $"{prefijo}-{Guid.CreateVersion7()}@prueba.local";
        var user = new UsuarioAssayLab { Id = Guid.CreateVersion7(), UserName = email, Email = email, EmailConfirmed = true, Nombre = prefijo, LockoutEnabled = true };
        Assert.True((await users.CreateAsync(user, ClaveInterna)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, rol)).Succeeded);
        return user;
    }

    private static async Task AutenticarAsync(HttpClient cliente, string email, string clave)
    {
        cliente.DefaultRequestHeaders.Authorization = null;
        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email, clave });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);
    }

    private static HttpRequestMessage CrearEmision(Guid id, uint version, string clave)
    {
        var mensaje = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/cotizaciones/{id}/emitir");
        mensaje.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        mensaje.Headers.TryAddWithoutValidation("Idempotency-Key", clave);
        return mensaje;
    }

    private static HttpRequestMessage CrearRespuesta(Guid id, string clave, string decision, string? comentario)
    {
        var mensaje = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/portal/cotizaciones/{id}/respuesta")
        {
            Content = JsonContent.Create(new { decision, comentario }),
        };
        mensaje.Headers.TryAddWithoutValidation("Idempotency-Key", clave);
        return mensaje;
    }

    private static async Task<string> LeerTokenActivacionAsync(IServiceProvider servicios, string destinatario)
    {
        using var scope = servicios.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        var bandeja = scope.ServiceProvider.GetRequiredService<ServicioBandejaCorreo>();
        var correo = await db.CorreosSalida.Include(x => x.Plantilla)
            .SingleAsync(x => x.Destinatario == destinatario && x.Plantilla.Tipo == TipoPlantillaCorreo.Activacion);
        var cuerpo = bandeja.Desproteger(correo).CuerpoTexto;
        var coincidencia = TokenRegex().Match(cuerpo);
        Assert.True(coincidencia.Success);
        return Uri.UnescapeDataString(coincidencia.Groups[1].Value);
    }

    private async Task<string> LeerAuditoriaSerializadaAsync()
    {
        await using var db = fixture.CrearContexto();
        var valores = await db.AuditoriaEventos.AsNoTracking()
            .Select(x => new { x.AntesJson, x.DespuesJson })
            .ToListAsync();
        return string.Join('|', valores.Select(x => (x.AntesJson ?? "") + (x.DespuesJson ?? "")));
    }

    [GeneratedRegex(@"token=([A-Za-z0-9_-]+)", RegexOptions.CultureInvariant)]
    private static partial Regex TokenRegex();

    private sealed record JsonSolicitud(Guid Id, string NumeroOrden);
    private sealed record JsonCotizacion(Guid Id, uint Version);
    private sealed record JsonCotizacionResumen(Guid Id, string? Decision);
    private sealed record JsonProcesoResumen(string NumeroOrden, JsonCotizacionResumen? CotizacionVigente);
    private sealed record JsonInformePortal(Guid Id);
    private sealed record JsonInformeHistoricoPortal(Guid Id);
    private sealed record JsonCotizacionDetalle(Guid Id, string? Decision, string? ComentarioRespuesta, bool PuedeResponder);
    private sealed record JsonHito(string Titulo);
    private sealed record JsonProcesoDetalle(string NumeroOrden, string Estado, IReadOnlyList<JsonCotizacionDetalle> Cotizaciones, IReadOnlyList<JsonHito> LineaTiempo);
    private sealed record JsonRespuesta(Guid Id, string Decision, string? Comentario);
    private sealed record JsonProblema(Dictionary<string, string[]> Errors);
    private sealed record JsonNotificacion(Guid Id, string Evento, string? EntidadId, DateTime? LeidaEn);
    private sealed record JsonBandejaNotificaciones(IReadOnlyList<JsonNotificacion> Items, int TotalNoLeidas);
    private sealed record JsonPago(bool Pagado, string? Referencia);
    private sealed record JsonOrdenTrabajo(
        string NumeroOrden,
        string Estado,
        Guid? DocumentoId,
        Guid? EnviadaAInformePorId,
        DateTime? EnviadaAInformeEn,
        int AvancePorcentaje,
        IReadOnlyList<JsonAnalistaAsignado> AnalistasAsignados,
        IReadOnlyList<JsonOrdenTrabajoAnalisis> Analisis);
    private sealed record JsonOrdenTrabajoAnalisis(
        Guid MuestraId,
        string MuestraNombre,
        Guid AnalisisId,
        string Estado,
        string TipoCaptura,
        int? FormulaVersion,
        string? ValorResultado);
    private sealed record JsonAnalistaAsignado(Guid UsuarioId, string Nombre, DateTime TomadaEn);
    private sealed record JsonPaginaOrdenes(IReadOnlyList<JsonOrdenBandeja> Items);
    private sealed record JsonOrdenBandeja(
        Guid Id,
        string NumeroOrden,
        string Estado,
        string Prioridad,
        int AvancePorcentaje,
        IReadOnlyList<JsonAnalistaAsignado> AnalistasAsignados);
    private sealed record JsonAsignacionOrden(Guid UsuarioId, string NombreAnalista, DateTime TomadaEn);
    private sealed record JsonCampoResultado(string Clave, bool Requerido, string? Valor);
    private sealed record JsonEditorResultado(Guid Id, string Nombre);
    private sealed record JsonFormulaFormulario(Guid Id);
    private sealed record JsonResultadoCalculado(string Valor, string Unidad);
    private sealed record JsonCorreccionResultado(
        string Motivo,
        JsonEditorResultado CorregidoPor,
        IReadOnlyDictionary<string, string?> ValoresAnteriores,
        IReadOnlyDictionary<string, string?> ValoresNuevos,
        JsonPresentacionResultado? PresentacionAnterior,
        JsonPresentacionResultado? PresentacionNueva);
    private sealed record JsonPresentacionResultado(string? Metodo, string? Referencia, string? Observacion);
    private sealed record JsonFormularioResultado(
        Guid ResultadoId,
        string TipoCaptura,
        JsonFormulaFormulario? Formula,
        IReadOnlyList<JsonCampoResultado> Campos,
        JsonResultadoCalculado? ResultadoCalculado,
        JsonEditorResultado? EditadoPor,
        JsonEditorResultado? CompletadoPor,
        bool CorreccionPermitida,
        IReadOnlyList<JsonCorreccionResultado> Correcciones);
    private sealed record JsonAnalisisCatalogo(
        Guid Id, string Codigo, string Nombre, string Tipo, string MetodoNorma, string Unidad, string Referencia);
    private sealed record JsonFormulaVersion(Guid Id);
    private sealed record ConfiguracionResultados(
        Guid AnalisisDirectoId, Guid AnalisisFormulaId, Guid FormulaVersionId);
    private sealed record JsonPlantilla(Guid Id, string Tipo, int NumeroVersion, bool Activa);
    private sealed record JsonProcesoInterno(Guid SolicitudId, string EstadoProceso, bool? Pagado);
    private sealed record JsonPaginaProcesos(IReadOnlyList<JsonProcesoInterno> Items);
}
