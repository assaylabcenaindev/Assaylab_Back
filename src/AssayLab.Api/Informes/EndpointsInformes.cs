using System.Security.Claims;
using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Informes;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Informes;

public static partial class EndpointsInformes
{
    public static IEndpointRouteBuilder MapearInformes(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/ot/{ordenId:guid}/informes/vista-previa", CrearVistaPrevia)
            .RequireAuthorization("INFORME_REVISAR")
            .WithTags("Informes de resultados")
            .WithName("CrearVistaPreviaInforme");
        app.MapGet("/api/v1/ot/{ordenId:guid}/informes/previsualizar-final", PrevisualizarFinal)
            .RequireAuthorization("INFORME_AUTORIZAR", "INFORME_FIRMAR")
            .WithTags("Informes de resultados").WithName("PrevisualizarFormatoFinalInforme");

        var grupo = app.MapGroup("/api/v1/informes").WithTags("Informes de resultados");
        grupo.MapGet("", Listar).RequireAuthorization("INFORME_REVISAR").Produces<IReadOnlyList<InformeBandejaRespuesta>>();
        grupo.MapGet("/conteos", ContarBandejas).RequireAuthorization("INFORME_REVISAR");
        grupo.MapGet("/pagina", ListarPagina).RequireAuthorization("INFORME_REVISAR").WithName("ListarPaginaInformes");
        grupo.MapGet("/{informeId:guid}/datos", ObtenerDatos).RequireAuthorization("INFORME_REVISAR");
        grupo.MapPut("/{informeId:guid}/complementos", GuardarComplementos).RequireAuthorization("INFORME_REVISAR");
        grupo.MapGet("/{informeId:guid}/vista-previa", DescargarVistaPrevia).RequireAuthorization("INFORME_REVISAR");
        grupo.MapPost("/{informeId:guid}/enviar-vista-previa", EnviarVistaPrevia).RequireAuthorization("VISTA_PREVIA_ENVIAR");
        grupo.MapPost("/{informeId:guid}/solicitar-correccion", SolicitarCorreccion).RequireAuthorization("INFORME_REVISAR");
        grupo.MapPost("/{informeId:guid}/autorizar", Autorizar).RequireAuthorization("INFORME_AUTORIZAR");
        grupo.MapPost("/{informeId:guid}/emitir-final", EmitirFinal)
            .RequireAuthorization("INFORME_AUTORIZAR", "INFORME_FIRMAR")
            .WithName("EmitirInformeFinalConFormato")
            .Produces<InformeRespuesta>();
        grupo.MapPost("/{informeId:guid}/emitir", Emitir)
            .RequireAuthorization("INFORME_FIRMAR")
            .WithName("EmitirInformeResultados");
        grupo.MapPost("/{informeId:guid}/reemitir-formato", ReemitirFormato)
            .RequireAuthorization("INFORME_AUTORIZAR")
            .WithName("ReemitirInformeResultadosConFormatoVigente")
            .Produces<InformeRespuesta>();
        grupo.MapPost("/{informeId:guid}/anular", Anular).RequireAuthorization("INFORME_AUTORIZAR");
        grupo.MapPost("/{informeId:guid}/reabrir", Reabrir)
            .RequireAuthorization("INFORME_AUTORIZAR")
            .WithName("ReabrirInformeResultados")
            .Produces<InformeRespuesta>();
        grupo.MapGet("/{informeId:guid}/documento", Descargar).RequireAuthorization("INFORME_REVISAR");

        var firmas = app.MapGroup("/api/v1/firmas").WithTags("Firmas").RequireAuthorization("INFORME_FIRMAR");
        firmas.MapPost("", RegistrarFirma).DisableAntiforgery();
        firmas.MapGet("/activa", ObtenerFirmaActiva);
        firmas.MapGet("/activa/imagen", ObtenerFirmaActivaImagen);
        firmas.MapGet("", async (ServicioInformesResultados s, CancellationToken ct) => Results.Ok(
            (await s.ListarFirmasAsync(ct)).Select(f => new FirmaUsuarioRespuesta(f.Id, NombreFirmaVisible(f.NombreArchivo, f.TipoContenido), f.TipoContenido, f.Sha256, f.CreadoEn))));
        firmas.MapGet("/{id:guid}/imagen", (Guid id, ServicioInformesResultados s, HttpResponse respuesta, CancellationToken ct) => ImagenCredencial(id, true, s, respuesta, ct));
        firmas.MapDelete("/{id:guid}", (Guid id, ServicioInformesResultados s, IAuditoria a, CancellationToken ct) => RetirarCredencial(id, true, s, a, ct));

        var sellos = app.MapGroup("/api/v1/sellos").WithTags("Sellos").RequireAuthorization("INFORME_FIRMAR");
        sellos.MapPost("", RegistrarSello).DisableAntiforgery();
        sellos.MapGet("/activo", ObtenerSelloActivo);
        sellos.MapGet("/activo/imagen", ObtenerSelloActivoImagen);
        sellos.MapGet("", async (ServicioInformesResultados s, CancellationToken ct) => Results.Ok(
            (await s.ListarSellosAsync(ct)).Select(f => new FirmaUsuarioRespuesta(f.Id, NombreSelloVisible(f.TipoContenido), f.TipoContenido, f.Sha256, f.CreadoEn))));
        sellos.MapGet("/{id:guid}/imagen", (Guid id, ServicioInformesResultados s, HttpResponse respuesta, CancellationToken ct) => ImagenCredencial(id, false, s, respuesta, ct));
        sellos.MapDelete("/{id:guid}", (Guid id, ServicioInformesResultados s, IAuditoria a, CancellationToken ct) => RetirarCredencial(id, false, s, a, ct));

        app.MapGet("/api/v1/public/informes/verificar/{token}", VerificarInformePublico)
            .AllowAnonymous().WithTags("Informes de resultados").WithName("VerificarInformePublico")
            .Produces<VerificacionInformePublica>().Produces(404);
        app.MapGet("/api/v1/qr/{token}", ResolverQr)
            .AllowAnonymous()
            .WithTags("Informes de resultados")
            .WithName("ResolverQrInforme");
        return app;
    }

    private static IQueryable<OrdenTrabajo> OrdenesParaInforme(AssayLabDbContext db) =>
        db.OrdenesTrabajo.AsNoTracking().Where(orden =>
            (orden.Estado == EstadoOrdenTrabajo.EnviadaAInforme || db.InformesResultados.Any(i => i.OrdenTrabajoId == orden.Id))
            && !db.InformesHistoricos.Any(i => i.NumeroOriginal == orden.NumeroOrden));

    private static IQueryable<Guid> OrdenesConInformeFinal(AssayLabDbContext db) =>
        db.InformesResultados.AsNoTracking()
            .Where(i => (i.Estado == EstadoInformeResultados.Emitido || i.Estado == EstadoInformeResultados.Anulado)
                && !db.InformesResultados.Any(v => v.OrdenTrabajoId == i.OrdenTrabajoId && v.NumeroVersion > i.NumeroVersion))
            .Select(i => i.OrdenTrabajoId);

    private static async Task<IResult> ContarBandejas(AssayLabDbContext db, CancellationToken ct)
    {
        var ordenes = OrdenesParaInforme(db);
        var finales = OrdenesConInformeFinal(db);
        return Results.Ok(new
        {
            pendientes = await ordenes.CountAsync(x => !finales.Contains(x.Id), ct),
            finales = await ordenes.CountAsync(x => finales.Contains(x.Id), ct)
                + await db.InformesHistoricos.CountAsync(ct),
        });
    }

    private static async Task<IResult> ListarPagina(string vista, int pagina, string? codigo, string? correo,
        AssayLabDbContext db, CancellationToken ct)
    {
        if (pagina is < 1 or > 1_000_000 || vista is not ("pendientes" or "finales")) return Results.BadRequest();
        var ordenes = from orden in OrdenesParaInforme(db)
                      join solicitud in db.Solicitudes on orden.SolicitudId equals solicitud.Id
                      join cliente in db.Clientes on solicitud.ClienteId equals cliente.Id
                      let informe = db.InformesResultados.Where(i => i.OrdenTrabajoId == orden.Id)
                          .OrderByDescending(i => i.NumeroVersion).FirstOrDefault()
                      select new
                      {
                          orden.Id,
                          orden.NumeroOrden,
                          orden.EnviadaAInformeEn,
                          Email = solicitud.InformeEmail ?? solicitud.FacturacionEmail ?? cliente.Email ?? "",
                          Informe = informe,
                      };
        var finales = OrdenesConInformeFinal(db);
        if (vista == "pendientes")
        {
            var pendientes = await ordenes.Where(x => !finales.Contains(x.Id))
                .OrderByDescending(x => x.EnviadaAInformeEn).ThenBy(x => x.Id)
                .Skip((pagina - 1) * 20).Take(21).Select(x => x.Id).ToArrayAsync(ct);
            var detalle = await ConsultarBandeja(db, pendientes.Take(20).ToArray(), ct);
            return Results.Ok(new { items = detalle, pagina, haySiguiente = pendientes.Length > 20 });
        }

        var patronCodigo = $"%{codigo?.Trim()}%";
        var patronCorreo = $"%{correo?.Trim()}%";
        var generados = ordenes.Where(x => finales.Contains(x.Id) && EF.Functions.ILike(x.Email, patronCorreo))
            .AsEnumerable()
            .Where(x =>
            {
                if (string.IsNullOrWhiteSpace(codigo)) return true;
                var numero = x.NumeroOrden;
                try
                {
                    using var snapshot = JsonDocument.Parse(x.Informe!.DatosSnapshotJson);
                    if (snapshot.RootElement.TryGetProperty("numeroInforme", out var numeroElemento))
                        numero = numeroElemento.GetString() ?? numero;
                }
                catch (JsonException) { }
                return numero.Contains(codigo.Trim(), StringComparison.OrdinalIgnoreCase);
            })
            .Select(x => new
            {
                x.Id,
                Fecha = x.Informe!.EmitidoEn.HasValue
                ? (DateOnly?)DateOnly.FromDateTime(x.Informe.EmitidoEn.Value) : null,
                Historico = false
            });
        var resumenesHistoricos = (await EndpointsInformesHistoricos.ResumenesAsync(db, patronCodigo, ct))
            .Where(x => string.IsNullOrWhiteSpace(correo) || x.ClienteEmail.Contains(correo.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToDictionary(x => x.Id);
        var archivo = resumenesHistoricos.Values.Select(informe =>
            new { informe.Id, Fecha = (DateOnly?)informe.FechaEmisionOriginal, Historico = true });
        var generadosArray = generados.ToArray();
        var consulta = generadosArray.Concat(archivo);
        var total = consulta.Count();
        var claves = consulta.OrderByDescending(x => x.Fecha ?? DateOnly.MinValue)
            .ThenBy(x => x.Historico).ThenBy(x => x.Id).Skip((pagina - 1) * 20).Take(20).ToArray();
        var bandeja = (await ConsultarBandeja(db, claves.Where(x => !x.Historico).Select(x => x.Id).ToArray(), ct))
            .ToDictionary(x => x.OrdenTrabajoId);
        var items = claves.Select(x => new
        {
            informe = x.Historico ? null : bandeja.GetValueOrDefault(x.Id),
            historico = x.Historico ? resumenesHistoricos.GetValueOrDefault(x.Id) : null,
        }).Where(x => x.informe != null || x.historico != null);
        return Results.Ok(new { items, pagina, total });
    }

    private static async Task<IResult> Listar(AssayLabDbContext db, CancellationToken ct) =>
        Results.Ok(await ConsultarBandeja(db, null, ct));

    private static async Task<InformeBandejaRespuesta[]> ConsultarBandeja(AssayLabDbContext db, Guid[]? ordenesIds, CancellationToken ct)
    {
        if (ordenesIds is { Length: 0 }) return [];
        var ordenes = await (from orden in db.OrdenesTrabajo.AsNoTracking()
                             join solicitud in db.Solicitudes.AsNoTracking() on orden.SolicitudId equals solicitud.Id
                             join cliente in db.Clientes.AsNoTracking() on solicitud.ClienteId equals cliente.Id
                             where (ordenesIds == null || ordenesIds.Contains(orden.Id))
                                 && (orden.Estado == EstadoOrdenTrabajo.EnviadaAInforme
                                     || db.InformesResultados.Any(informe => informe.OrdenTrabajoId == orden.Id))
                                 && !db.InformesHistoricos.Any(i => i.NumeroOriginal == orden.NumeroOrden)
                             orderby orden.EnviadaAInformeEn descending, orden.Id
                             select new
                             {
                                 orden.Id,
                                 orden.NumeroOrden,
                                 orden.EnviadaAInformeEn,
                                 EstadoOrden = orden.Estado,
                                 CantidadAnalisis = orden.Analisis.Count,
                                 ClienteNombre = solicitud.InformeRazonSocial ?? solicitud.FacturacionRazonSocial ?? cliente.RazonSocial,
                                 ClienteEmail = solicitud.InformeEmail ?? solicitud.FacturacionEmail ?? cliente.Email ?? string.Empty,
                             })
            .ToListAsync(ct);
        var ids = ordenes.Select(x => x.Id).ToArray();
        var informes = await db.InformesResultados.AsNoTracking()
            .Where(x => ids.Contains(x.OrdenTrabajoId))
            .OrderByDescending(x => x.NumeroVersion)
            .ToListAsync(ct);
        var idsInformes = informes.GroupBy(x => x.OrdenTrabajoId).Select(x => x.First().Id).ToArray();
        var compartidas = await AssayLab.Api.Portal.SeguimientoPortal.VistasCompartidas(db)
            .Where(x => idsInformes.Contains(x)).ToArrayAsync(ct);
        var observaciones = await db.RevisionesInforme.AsNoTracking()
            .Where(x => idsInformes.Contains(x.InformeId) && x.EstadoNuevo == EstadoInformeResultados.CorreccionSolicitada)
            .OrderByDescending(x => x.CreadoEn).ThenByDescending(x => x.Id)
            .Select(x => new { x.InformeId, x.Motivo, x.CreadoEn }).ToListAsync(ct);
        var respuesta = ordenes.Select(orden =>
        {
            var informe = informes.FirstOrDefault(x => x.OrdenTrabajoId == orden.Id);
            var preferencias = informe is null ? null : JsonSerializer.Deserialize<AssayLab.Application.Abstractions.Documentos.InformeResultadosDatos>(
                informe.DatosSnapshotJson, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            var revision = observaciones.FirstOrDefault(x => x.InformeId == informe?.Id);
            var observacionCliente = observaciones.FirstOrDefault(x => x.InformeId == informe?.Id
                && x.Motivo?.StartsWith(ServicioInformesResultados.PrefijoObservacionCliente, StringComparison.Ordinal) == true);
            var estado = informe?.Estado.ToString();
            var numeroVisible = orden.NumeroOrden;
            if (informe is not null)
            {
                try
                {
                    using var snapshot = JsonDocument.Parse(informe.DatosSnapshotJson);
                    var codigoSnapshot = snapshot.RootElement.TryGetProperty("numeroInforme", out var numeroElemento)
                        ? numeroElemento.GetString()
                        : null;
                    if (!string.IsNullOrWhiteSpace(codigoSnapshot)) numeroVisible = codigoSnapshot.Trim();
                }
                catch (JsonException)
                {
                    // Conserva el número de la orden si un snapshot antiguo no es JSON válido.
                }
            }
            if (informe?.Estado == EstadoInformeResultados.CorreccionSolicitada)
            {
                estado = ServicioInformesResultados.VolvioDeAnalisis(orden.EstadoOrden, orden.EnviadaAInformeEn, revision?.CreadoEn)
                    ? "ListaParaNuevaVersion"
                    : orden.EstadoOrden == EstadoOrdenTrabajo.EnviadaAInforme ? "ObservacionesPendientes" : "EnCorreccionAnalisis";
            }
            return new InformeBandejaRespuesta(
                orden.Id,
                informe?.Id,
                numeroVisible,
                orden.ClienteNombre,
                orden.ClienteEmail,
                orden.EnviadaAInformeEn,
                orden.CantidadAnalisis,
                informe?.NumeroVersion,
                estado,
                informe?.VistaPreviaDocumentoId,
                informe?.DocumentoFinalId,
                informe?.AutorizadoEn,
                informe?.EmitidoEn,
                informe?.AnuladoEn,
                informe?.MotivoAnulacion,
                revision?.Motivo,
                informe is not null && compartidas.Contains(informe.Id),
                informe?.FirmaUsuarioId.HasValue == true && informe.SelloUsuarioId.HasValue,
                observacionCliente != revision ? observacionCliente?.Motivo : null,
                preferencias?.FirmaInstitucionalId, preferencias?.SelloInstitucionalId);
        }).ToArray();
        return respuesta;
    }

    private static async Task<IResult> CrearVistaPrevia(
        Guid ordenId,
        bool? actualizarResultados,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        try
        {
            var resultado = await servicio.CrearVistaPreviaAsync(ordenId, usuarioId, ct, actualizarResultados == true);
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", resultado.Informe.Id.ToString(), "VISTA_PREVIA_INFORME_GENERADA", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.Ok(Respuesta(resultado.Informe, resultado.Archivo));
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
        catch (DbUpdateException) { return Results.Conflict(new { title = "Otra operación creó primero la versión del informe." }); }
    }

    private static async Task<IResult> ObtenerDatos(Guid informeId, ServicioInformesResultados servicio, CancellationToken ct)
    {
        try { return Results.Ok(await servicio.ObtenerDatosAsync(informeId, ct)); }
        catch (KeyNotFoundException) { return Results.NotFound(); }
    }

    private static async Task<IResult> PrevisualizarFinal(Guid ordenId, bool conFirmaYSello, Guid? firmaId, Guid? selloId,
        ServicioInformesResultados servicio, HttpResponse respuesta, CancellationToken ct)
    {
        respuesta.Headers.CacheControl = "no-store";
        try
        {
            var pdf = await servicio.GenerarPrevisualizacionFinalAsync(ordenId, conFirmaYSello, ct, firmaId, selloId);
            return Results.File(pdf, "application/pdf", "vista-previa-formato-final.pdf");
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (InvalidDataException) { return IntegridadFallida(); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
    }

    private static async Task<IResult> GuardarComplementos(
        Guid informeId, ComplementosInforme entrada, ClaimsPrincipal principal,
        ServicioInformesResultados servicio, IAuditoria auditoria, IAuthorizationService autorizacion,
        AssayLabDbContext db, CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        if (!(await autorizacion.AuthorizeAsync(principal, "MUESTRA_TRAZABILIDAD_EDITAR")).Succeeded)
            return Results.Forbid();
        try
        {
            var resultado = await servicio.GuardarComplementosAsync(informeId, entrada, usuarioId, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", informeId.ToString(), resultado.Origen is not null
                    ? "DATOS_INFORME_Y_ORIGEN_ACTUALIZADOS" : "COMPLEMENTOS_INFORME_ACTUALIZADOS", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.Ok(resultado);
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (ArgumentException ex) { return Results.BadRequest(new { title = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
        catch (Exception ex) when (ConflictoDeEscritura(ex)) { return ActualizarBandeja(); }
    }

    private static async Task<IResult> DescargarVistaPrevia(
        Guid informeId,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        try
        {
            var resultado = await servicio.LeerVistaPreviaVerificadaAsync(informeId, ct);
            if (resultado is null) return Results.NotFound();
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", informeId.ToString(), "VISTA_PREVIA_INFORME_DESCARGADA", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.File(
                resultado.Value.Contenido,
                resultado.Value.Archivo.TipoContenido,
                resultado.Value.Archivo.Nombre,
                enableRangeProcessing: false);
        }
        catch (InvalidDataException)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", informeId.ToString(), "INTEGRIDAD_DOCUMENTO_FALLIDA", "RECHAZADO"));
            await db.SaveChangesAsync(ct);
            return IntegridadFallida();
        }
    }

    private static async Task<IResult> EnviarVistaPrevia(
        Guid informeId,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        try
        {
            var correoId = await servicio.EnviarVistaPreviaAsync(informeId, usuarioId, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", informeId.ToString(), "VISTA_PREVIA_ENCOLADA", "OK",
                DespuesJson: System.Text.Json.JsonSerializer.Serialize(new { correoId })));
            await db.SaveChangesAsync(ct);
            return Results.Accepted(value: new { informeId, correoId });
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
        catch (Exception ex) when (ConflictoDeEscritura(ex)) { return ActualizarBandeja(); }
    }

    private static async Task<IResult> SolicitarCorreccion(
        Guid informeId,
        SolicitarCorreccionInformeRequest? request,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        if (string.IsNullOrWhiteSpace(request?.Motivo))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["motivo"] = ["El motivo es obligatorio."] }, statusCode: 422);
        try
        {
            await servicio.SolicitarCorreccionAsync(informeId, request.Motivo, usuarioId, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio("InformeResultados", informeId.ToString(), "CORRECCION_INFORME_SOLICITADA", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (ArgumentException ex) { return EntradaInvalida("motivo", ex.Message); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
        catch (Exception ex) when (ConflictoDeEscritura(ex)) { return ActualizarBandeja(); }
    }

    private static async Task<IResult> Autorizar(
        Guid informeId,
        AutorizarInformeRequest? request,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        try
        {
            await servicio.AutorizarAsync(informeId, request?.FirmaId, request?.SelloId, usuarioId, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio("InformeResultados", informeId.ToString(), "INFORME_AUTORIZADO", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }
        catch (UnauthorizedAccessException) { return Results.Forbid(); }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
    }

    private static Task<IResult> Emitir(Guid informeId, HttpRequest http, ClaimsPrincipal principal,
        ServicioInformesResultados servicio, AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct) =>
        EmitirCore(informeId, http, principal, servicio, db, auditoria, ct, null);

    private static Task<IResult> EmitirFinal(Guid informeId, EmitirInformeFinalRequest request, HttpRequest http,
        ClaimsPrincipal principal, ServicioInformesResultados servicio, AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct) =>
        request.ConFirmaYSello is bool firmar
            ? EmitirCore(informeId, http, principal, servicio, db, auditoria, ct, firmar, request.FirmaId, request.SelloId)
            : Task.FromResult(EntradaInvalida("conFirmaYSello", "Selecciona el formato de emisión."));

    private static async Task<IResult> EmitirCore(Guid informeId, HttpRequest http, ClaimsPrincipal principal,
        ServicioInformesResultados servicio, AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct, bool? conFirmaYSello,
        Guid? firmaId = null, Guid? selloId = null)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        var clave = http.Headers["Idempotency-Key"].ToString();
        try
        {
            var resultado = await servicio.EmitirAsync(informeId, usuarioId, clave, ct, conFirmaYSello, firmaId, selloId);
            auditoria.Registrar(new EventoAuditoriaNegocio("InformeResultados", informeId.ToString(), "INFORME_RESULTADOS_EMITIDO", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.Ok(Respuesta(resultado.Informe, resultado.Archivo));
        }
        catch (ArgumentException ex) { return EntradaInvalida("Idempotency-Key", ex.Message); }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (InvalidDataException ex) { return Results.Problem(statusCode: 409, title: ex.Message); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
        catch (Exception ex) when (ex is DbUpdateException or Npgsql.PostgresException { SqlState: "40001" })
        { return Results.Conflict(new { title = "El informe cambió durante la emisión. Actualiza la bandeja y vuelve a intentarlo." }); }
        catch (UnauthorizedAccessException) { return Results.Forbid(); }
    }

    private static async Task<IResult> ReemitirFormato(
        Guid informeId,
        HttpRequest http,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        AssayLabDbContext db,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        var clave = http.Headers["Idempotency-Key"].ToString();
        try
        {
            var resultado = await servicio.ReemitirConFormatoVigenteAsync(informeId, usuarioId, clave, ct);
            if (resultado.Informe.Id != informeId)
            {
                auditoria.Registrar(new EventoAuditoriaNegocio(
                    "InformeResultados",
                    resultado.Informe.Id.ToString(),
                    "INFORME_RESULTADOS_REEMITIDO_FORMATO",
                    "OK",
                    AntesJson: JsonSerializer.Serialize(new { informeOrigenId = informeId })));
                await db.SaveChangesAsync(ct);
            }
            return Results.Ok(Respuesta(resultado.Informe, resultado.Archivo));
        }
        catch (ArgumentException ex) { return EntradaInvalida("Idempotency-Key", ex.Message); }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (InvalidDataException ex) { return Results.Problem(statusCode: 409, title: ex.Message); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
        catch (Exception ex) when (ConflictoDeEscritura(ex)) { return ActualizarBandeja(); }
        catch (UnauthorizedAccessException) { return Results.Forbid(); }
    }

    private static async Task<IResult> Anular(
        Guid informeId,
        AnularInformeRequest? request,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        if (string.IsNullOrWhiteSpace(request?.Motivo))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["motivo"] = ["El motivo es obligatorio."] }, statusCode: 422);
        try
        {
            await servicio.AnularAsync(informeId, request.Motivo, usuarioId, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio("InformeResultados", informeId.ToString(), "INFORME_ANULADO", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (ArgumentException ex) { return EntradaInvalida("motivo", ex.Message); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
    }

    private static async Task<IResult> Reabrir(
        Guid informeId,
        ReabrirInformeRequest? request,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        try
        {
            var informe = await servicio.ReabrirAsync(informeId, request?.Motivo, usuarioId, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", informeId.ToString(), "INFORME_REABIERTO_PARA_CORRECCION", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.Ok(Respuesta(informe, null));
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (ArgumentException ex) { return EntradaInvalida("motivo", ex.Message); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
        catch (Exception ex) when (ConflictoDeEscritura(ex)) { return ActualizarBandeja(); }
    }

    private static async Task<IResult> Descargar(
        Guid informeId,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        try
        {
            var resultado = await servicio.LeerDocumentoFinalVerificadoAsync(informeId, ct);
            if (resultado is null) return Results.NotFound();
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", informeId.ToString(), "DOCUMENTO_INFORME_DESCARGADO_INTERNO", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.File(
                resultado.Value.Contenido,
                resultado.Value.Archivo.TipoContenido,
                resultado.Value.Archivo.Nombre,
                enableRangeProcessing: false);
        }
        catch (InvalidDataException)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", informeId.ToString(), "INTEGRIDAD_DOCUMENTO_FALLIDA", "RECHAZADO"));
            await db.SaveChangesAsync(ct);
            return IntegridadFallida();
        }
    }

    private static async Task<IResult> RegistrarFirma(
        HttpRequest request,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        if (!request.HasFormContentType)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["archivo"] = ["Envía la firma como multipart/form-data."] }, statusCode: 422);
        var formulario = await request.ReadFormAsync(ct);
        var archivo = formulario.Files.GetFile("archivo");
        if (archivo is null)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["archivo"] = ["La imagen de firma es obligatoria."] }, statusCode: 422);
        await using var memoria = new MemoryStream();
        await archivo.CopyToAsync(memoria, ct);
        try
        {
            var firma = await servicio.RegistrarFirmaAsync(usuarioId, NombreFirmaVisible(archivo.FileName, archivo.ContentType), archivo.ContentType, memoria.ToArray(), ct);
            return Results.Created($"/api/v1/firmas/{firma.Id}", new FirmaUsuarioRespuesta(firma.Id, firma.NombreArchivo, firma.TipoContenido, firma.Sha256, firma.CreadoEn));
        }
        catch (ArgumentException ex) { return EntradaInvalida("archivo", ex.Message); }
        catch (Exception ex) when (ConflictoDeEscritura(ex)) { return ActualizarBandeja(); }
    }

    private static async Task<IResult> ObtenerFirmaActiva(
        ServicioInformesResultados servicio,
        CancellationToken ct)
    {
        var firma = await servicio.ObtenerFirmaActivaAsync(ct);
        return firma is null
            ? Results.NotFound()
            : Results.Ok(new FirmaUsuarioRespuesta(firma.Id, NombreFirmaVisible(firma.NombreArchivo, firma.TipoContenido), firma.TipoContenido, firma.Sha256, firma.CreadoEn));
    }

    private static async Task<IResult> ObtenerFirmaActivaImagen(
        ServicioInformesResultados servicio,
        CancellationToken ct)
    {
        try
        {
            var resultado = await servicio.LeerFirmaActivaAsync(ct);
            return resultado is null ? Results.NotFound()
                : Results.File(resultado.Value.Contenido, resultado.Value.Firma.TipoContenido, enableRangeProcessing: false);
        }
        catch (InvalidDataException) { return IntegridadFallida(); }
    }

    private static async Task<IResult> RegistrarSello(
        HttpRequest request,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        if (!request.HasFormContentType)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["archivo"] = ["Envía el sello como multipart/form-data."] }, statusCode: 422);
        var formulario = await request.ReadFormAsync(ct);
        var archivo = formulario.Files.GetFile("archivo");
        if (archivo is null)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["archivo"] = ["La imagen del sello es obligatoria."] }, statusCode: 422);
        await using var memoria = new MemoryStream();
        await archivo.CopyToAsync(memoria, ct);
        try
        {
            var sello = await servicio.RegistrarSelloAsync(usuarioId, NombreSelloVisible(archivo.ContentType), archivo.ContentType, memoria.ToArray(), ct);
            return Results.Created($"/api/v1/sellos/{sello.Id}", new SelloUsuarioRespuesta(sello.Id, sello.NombreArchivo, sello.TipoContenido, sello.Sha256, sello.CreadoEn));
        }
        catch (ArgumentException ex) { return EntradaInvalida("archivo", ex.Message); }
        catch (Exception ex) when (ConflictoDeEscritura(ex)) { return ActualizarBandeja(); }
    }

    private static async Task<IResult> ObtenerSelloActivo(
        ServicioInformesResultados servicio,
        CancellationToken ct)
    {
        var sello = await servicio.ObtenerSelloActivoAsync(ct);
        return sello is null
            ? Results.NotFound()
            : Results.Ok(new SelloUsuarioRespuesta(sello.Id, NombreSelloVisible(sello.TipoContenido), sello.TipoContenido, sello.Sha256, sello.CreadoEn));
    }

    private static string NombreSelloVisible(string tipo) => $"Sello institucional{ExtensionImagen(tipo)}";

    private static string NombreFirmaVisible(string nombre, string tipo) =>
        nombre.Contains("codex", StringComparison.OrdinalIgnoreCase) ||
        nombre.Contains("clipboard", StringComparison.OrdinalIgnoreCase) ||
        nombre.Contains("cloud", StringComparison.OrdinalIgnoreCase)
            ? $"Firma institucional{ExtensionImagen(tipo)}"
            : nombre;

    private static string ExtensionImagen(string tipo) =>
        string.Equals(tipo, "image/jpeg", StringComparison.OrdinalIgnoreCase) ? ".jpg" : ".png";

    private static async Task<IResult> ObtenerSelloActivoImagen(
        ServicioInformesResultados servicio,
        CancellationToken ct)
    {
        try
        {
            var resultado = await servicio.LeerSelloActivoAsync(ct);
            return resultado is null ? Results.NotFound()
                : Results.File(resultado.Value.Contenido, resultado.Value.Sello.TipoContenido, enableRangeProcessing: false);
        }
        catch (InvalidDataException) { return IntegridadFallida(); }
    }

    private static IResult ResolverQr(string token, IConfiguration configuracion)
    {
        if (token.Length > 200) return Results.NotFound();
        var baseUrl = (configuracion["Frontend:BaseUrl"] ?? configuracion["Portal:UrlBase"] ?? "http://127.0.0.1:460").TrimEnd('/');
        return Results.Redirect($"{baseUrl}/verificar-informe/{Uri.EscapeDataString(token)}");
    }

    private static async Task<IResult> VerificarInformePublico(string token, ServicioInformesResultados servicio,
        AssayLabDbContext db, HttpResponse response, CancellationToken ct)
    {
        response.Headers.CacheControl = "no-store";
        response.Headers["Referrer-Policy"] = "no-referrer";
        var informe = await servicio.ResolverQrAsync(token, ct);
        if (informe?.DocumentoFinalId is not Guid documentoId) return Results.NotFound();
        var archivo = await db.ArchivosDocumento.AsNoTracking().SingleOrDefaultAsync(x => x.Id == documentoId, ct);
        if (archivo is null) return Results.NotFound();
        var numero = await db.OrdenesTrabajo.AsNoTracking().Where(x => x.Id == informe.OrdenTrabajoId).Select(x => x.NumeroOrden).SingleAsync(ct);
        using var datos = JsonDocument.Parse(informe.DatosSnapshotJson);
        var snapshot = datos.RootElement;
        return Results.Ok(new VerificacionInformePublica(
            snapshot.TryGetProperty("numeroInforme", out var numeroInforme) ? numeroInforme.GetString() ?? numero : numero,
            numero, informe.NumeroVersion,
            snapshot.TryGetProperty("cliente", out var cliente) ? cliente.GetString() ?? "Cliente registrado" : "Cliente registrado",
            informe.EmitidoEn!.Value, archivo.Sha256, informe.Estado.ToString(), informe.QrTokenHash![..12]));
    }

    private static InformeRespuesta Respuesta(InformeResultados informe, AssayLab.Domain.Documentos.ArchivoDocumento? archivo) => new(
        informe.Id,
        informe.OrdenTrabajoId,
        informe.NumeroVersion,
        informe.Estado.ToString(),
        informe.VistaPreviaDocumentoId,
        informe.DocumentoFinalId,
        archivo?.Nombre,
        archivo?.Sha256,
        informe.AutorizadoEn,
        informe.EmitidoEn,
        informe.AnuladoEn,
        informe.MotivoAnulacion);

    private static bool TryUsuario(ClaimsPrincipal principal, out Guid usuarioId) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out usuarioId);

    private static IResult EntradaInvalida(string campo, string mensaje) => Results.ValidationProblem(
        new Dictionary<string, string[]> { [campo] = [mensaje] },
        statusCode: StatusCodes.Status422UnprocessableEntity);

    private static IResult Conflicto(Exception ex) => Results.Conflict(new { title = ex.Message });

    private static bool ConflictoDeEscritura(Exception ex) =>
        ex is DbUpdateConcurrencyException or Npgsql.PostgresException { SqlState: "40001" }
            or DbUpdateException { InnerException: Npgsql.PostgresException { SqlState: "40001" or "23505" } };

    private static IResult ActualizarBandeja() =>
        Results.Conflict(new { title = "El informe cambió durante la operación. Actualiza la bandeja y vuelve a intentarlo." });

    private static IResult IntegridadFallida() => Results.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "El informe no superó la verificación de integridad.");
}

public sealed record SolicitarCorreccionInformeRequest(string Motivo);
public sealed record AutorizarInformeRequest(Guid? FirmaId, Guid? SelloId);
public sealed record EmitirInformeFinalRequest(bool? ConFirmaYSello, Guid? FirmaId = null, Guid? SelloId = null);
public sealed record AnularInformeRequest(string Motivo);
public sealed record ReabrirInformeRequest(string? Motivo);
public sealed record FirmaUsuarioRespuesta(Guid Id, string NombreArchivo, string TipoContenido, string Sha256, DateTime CreadaEn);
public sealed record SelloUsuarioRespuesta(Guid Id, string NombreArchivo, string TipoContenido, string Sha256, DateTime CreadaEn);
public sealed record InformeRespuesta(
    Guid Id,
    Guid OrdenTrabajoId,
    int NumeroVersion,
    string Estado,
    Guid? VistaPreviaDocumentoId,
    Guid? DocumentoFinalId,
    string? Nombre,
    string? Sha256,
    DateTime? AutorizadoEn,
    DateTime? EmitidoEn,
    DateTime? AnuladoEn,
    string? MotivoAnulacion);
public sealed record InformeBandejaRespuesta(
    Guid OrdenTrabajoId,
    Guid? InformeId,
    string NumeroOrden,
    string ClienteNombre,
    string ClienteEmail,
    DateTime? EnviadaAInformeEn,
    int CantidadAnalisis,
    int? NumeroVersion,
    string? Estado,
    Guid? VistaPreviaDocumentoId,
    Guid? DocumentoFinalId,
    DateTime? AutorizadoEn,
    DateTime? EmitidoEn,
    DateTime? AnuladoEn,
    string? MotivoAnulacion,
    string? ObservacionRevision = null,
    bool VistaPreviaCompartida = false,
    bool ConFirmaYSello = false,
    string? ObservacionCliente = null,
    Guid? FirmaSugeridaId = null,
    Guid? SelloSugeridoId = null);

public sealed record VerificacionInformePublica(string NumeroInforme, string NumeroOrden, int NumeroVersion, string Cliente, DateTime EmitidoEn, string Sha256, string Estado, string CodigoVerificacion);
