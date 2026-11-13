using System.Data;
using System.Security.Claims;
using System.Text.Json;
using AssayLab.Api.Documentos;
using AssayLab.Api.Informes;
using AssayLab.Api.Notificaciones;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Informes;
using AssayLab.Domain.Portal;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Portal;

public static class EndpointsPortal
{
    public static IEndpointRouteBuilder MapearPortal(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/portal/activar", Activar)
            .AllowAnonymous()
            .WithTags("Portal")
            .WithName("ActivarCuentaPortal")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        app.MapGet("/api/v1/public/manual-cliente", DescargarManual)
            .AllowAnonymous()
            .WithTags("Portal")
            .WithName("DescargarManualCliente")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .Produces(StatusCodes.Status404NotFound);

        var portal = app.MapGroup("/api/v1/portal")
            .RequireAuthorization(Permisos.PortalPropio)
            .RequireAuthorization(politica => politica.RequireRole("CLIENTE"))
            .WithTags("Portal");
        portal.MapGet("/procesos", ListarProcesos)
            .WithName("ListarProcesosPortal")
            .Produces<IReadOnlyList<PortalProcesoResumen>>();
        portal.MapGet("/procesos/{numeroOrden}", ObtenerProceso)
            .WithName("ObtenerProcesoPortal")
            .Produces<PortalProcesoDetalle>()
            .Produces(StatusCodes.Status404NotFound);
        portal.MapGet("/cotizaciones/{id:guid}/documento", DescargarCotizacion)
            .WithName("DescargarCotizacionPortal")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        portal.MapPost("/solicitudes/{id:guid}/respuesta", ResponderSolicitud)
            .WithName("ResponderSolicitudPortal")
            .Accepts<ResponderSolicitudRequest>("application/json")
            .Produces<RespuestaSolicitudPortal>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);
        portal.MapGet("/informes", ListarInformes)
            .WithName("ListarInformesPortal")
            .Produces<IReadOnlyList<PortalInformeResumen>>();
        portal.MapGet("/informes/{id:guid}/documento", DescargarInforme)
            .WithName("DescargarInformePortal")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        portal.MapPost("/cotizaciones/{id:guid}/respuesta", ResponderCotizacion)
            .WithName("ResponderCotizacionPortal")
            .Accepts<ResponderCotizacionRequest>("application/json")
            .Produces<RespuestaCotizacionPortal>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);
        return app;
    }

    private static async Task<IResult> Activar(
        ActivarCuentaPortalRequest? request,
        ServicioPortalCliente servicio,
        CancellationToken ct)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NuevaClave))
            return TokenInvalido();
        var resultado = await servicio.ActivarAsync(request.Token, request.NuevaClave, ct);
        if (resultado.Exitosa) return Results.NoContent();
        if (resultado.TokenInvalido) return TokenInvalido();
        return Results.ValidationProblem(
            new Dictionary<string, string[]> { ["nuevaClave"] = resultado.Errores.ToArray() },
            statusCode: StatusCodes.Status422UnprocessableEntity);
    }

    private static IResult TokenInvalido() => Results.ValidationProblem(
        new Dictionary<string, string[]> { ["token"] = ["El enlace no es válido, expiró o ya fue utilizado."] },
        statusCode: StatusCodes.Status400BadRequest);

    private static IResult DescargarManual()
    {
        var ruta = Path.Combine(AppContext.BaseDirectory, "manuales", "manual-cliente-v1.pdf");
        return File.Exists(ruta)
            ? Results.File(ruta, "application/pdf", "manual-cliente-v1.pdf", enableRangeProcessing: false)
            : Results.NotFound();
    }

    private static async Task<IResult> ListarProcesos(
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var cuenta = await ResolverCuentaAsync(principal, db, ct);
        // Un cliente puede haber creado su contraseña antes de que el laboratorio
        // le asocie la primera solicitud. Es un estado vacío válido, no un fallo de
        // autenticación: el grupo de rutas ya verificó sesión, permiso y rol.
        if (cuenta is null) return Results.Ok(Array.Empty<PortalProcesoResumen>());
        var clienteIds = ClientesDeCuenta(db, cuenta.Id);
        var solicitudes = await db.Solicitudes.AsNoTracking()
            .Where(x => clienteIds.Contains(x.ClienteId))
            .OrderByDescending(x => x.ActualizadoEn)
            .Select(x => new { x.Id, x.NumeroOrden, x.Estado, x.CreadoEn, x.ActualizadoEn })
            .ToListAsync(ct);
        var ids = solicitudes.Select(x => x.Id).ToArray();
        var cotizaciones = await db.Cotizaciones.AsNoTracking()
            .Where(x => ids.Contains(x.SolicitudId))
            .OrderByDescending(x => x.NumeroVersion)
            .ToListAsync(ct);
        var respuestas = await db.RespuestasCotizacionCliente.AsNoTracking()
            .Where(x => cotizaciones.Select(c => c.Id).Contains(x.CotizacionId))
            .ToDictionaryAsync(x => x.CotizacionId, ct);

        var resultado = solicitudes.Select(solicitud =>
        {
            var vigente = cotizaciones.FirstOrDefault(x => x.SolicitudId == solicitud.Id && x.Estado == EstadoCotizacion.Emitida);
            respuestas.TryGetValue(vigente?.Id ?? Guid.Empty, out var respuesta);
            return new PortalProcesoResumen(
                solicitud.NumeroOrden,
                solicitud.Estado.ToString(),
                solicitud.CreadoEn,
                solicitud.ActualizadoEn,
                vigente is null ? null : CotizacionResumen(vigente, respuesta));
        }).ToArray();
        return Results.Ok(resultado);
    }

    private static async Task<IResult> ObtenerProceso(
        string numeroOrden,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var cuenta = await ResolverCuentaAsync(principal, db, ct);
        if (cuenta is null) return Results.NotFound();
        var clienteIds = ClientesDeCuenta(db, cuenta.Id);
        var solicitud = await db.Solicitudes.AsNoTracking()
            .Include(x => x.Muestras)
            .Include(x => x.AnalisisSolicitados)
            .Include(x => x.RevisionesCliente)
            .AsSplitQuery()
            .SingleOrDefaultAsync(x => x.NumeroOrden == numeroOrden && clienteIds.Contains(x.ClienteId), ct);
        if (solicitud is null) return Results.NotFound();

        var cotizaciones = await db.Cotizaciones.AsNoTracking()
            .Include(x => x.Lineas)
            .Where(x => x.SolicitudId == solicitud.Id)
            .OrderByDescending(x => x.NumeroVersion)
            .ToListAsync(ct);
        var ids = cotizaciones.Select(x => x.Id).ToArray();
        var respuestas = await db.RespuestasCotizacionCliente.AsNoTracking()
            .Where(x => ids.Contains(x.CotizacionId))
            .ToDictionaryAsync(x => x.CotizacionId, ct);
        var versiones = cotizaciones.Select(x => CotizacionDetalle(x, respuestas.GetValueOrDefault(x.Id))).ToArray();
        var revisionesSolicitud = solicitud.RevisionesCliente.OrderBy(x => x.NumeroRevision).ToArray();
        var revisionActual = revisionesSolicitud.LastOrDefault();
        var analisisIds = solicitud.AnalisisSolicitados.Select(x => x.AnalisisId).ToArray();
        var analisisCatalogo = await db.Analisis.AsNoTracking()
            .Where(x => analisisIds.Contains(x.Id))
            .OrderBy(x => x.Codigo)
            .Select(x => new { x.Id, x.Codigo, x.Nombre })
            .ToArrayAsync(ct);
        var analisisSolicitud = analisisCatalogo
            .Select(x => new PortalAnalisisSolicitud(x.Codigo, x.Nombre)).ToArray();
        var solicitudDetalle = new PortalSolicitudDetalle(
            solicitud.Id,
            solicitud.Estado.ToString(),
            revisionActual?.NumeroRevision ?? 0,
            revisionActual?.Estado.ToString(),
            revisionActual?.Comentario,
            revisionActual?.EnviadaEn,
            revisionActual?.RespondidaEn,
            revisionActual?.Estado == EstadoRevisionSolicitudCliente.Pendiente,
            solicitud.NumeroOfertaServicios,
            solicitud.FormaEntregaInforme?.ToString(),
            new PortalContactoSolicitud(
                solicitud.FacturacionRazonSocial,
                solicitud.FacturacionIdentificacion,
                solicitud.FacturacionEmail,
                solicitud.FacturacionTelefono ?? solicitud.FacturacionCelular,
                solicitud.FacturacionDireccion),
            new PortalContactoSolicitud(
                solicitud.InformeRazonSocial,
                solicitud.InformeIdentificacion,
                solicitud.InformeEmail,
                solicitud.InformeTelefono,
                solicitud.InformeDireccion,
                solicitud.InformeDestinatario),
            solicitud.Muestras.OrderBy(x => x.CreadoEn)
                .Select(muestra => new PortalMuestraSolicitud(
                    muestra.Nombre,
                    muestra.Matriz,
                    muestra.Cantidad,
                    muestra.Observaciones,
                    muestra.Marca,
                    muestra.Lote,
                    muestra.Conservacion?.ToString(),
                    muestra.Descripcion,
                    muestra.TipoEnvase,
                    muestra.ContenidoDeclarado,
                    muestra.MuestraTomadaPor,
                    analisisCatalogo
                        .Where(analisis => solicitud.AnalisisSolicitados.Any(relacion =>
                            relacion.AnalisisId == analisis.Id
                            && (relacion.MuestraId == null || relacion.MuestraId == muestra.Id)))
                        .Select(analisis => new PortalAnalisisSolicitud(analisis.Codigo, analisis.Nombre))
                        .ToArray())).ToArray(),
            analisisSolicitud);
        var hitos = new List<PortalHito>
        {
            new(solicitud.CreadoEn, "Solicitud registrada", "Recibimos la solicitud de análisis."),
        };
        foreach (var revision in revisionesSolicitud)
        {
            hitos.Add(new(revision.EnviadaEn, $"Solicitud enviada para revisión · R{revision.NumeroRevision}", "Revisa muestras, análisis y datos antes de la cotización."));
            if (revision.RespondidaEn is { } respondidaEn)
                hitos.Add(new(respondidaEn, TituloDecisionSolicitud(revision.Estado), revision.Comentario));
        }
        foreach (var cotizacion in cotizaciones.OrderBy(x => x.NumeroVersion))
        {
            if (cotizacion.EmitidaEn is { } emitidaEn)
                hitos.Add(new(emitidaEn, $"Cotización V{cotizacion.NumeroVersion} emitida", "La cotización está disponible para revisión."));
            if (respuestas.TryGetValue(cotizacion.Id, out var respuesta))
                hitos.Add(new(respuesta.RespondidaEn, TituloDecision(respuesta.Decision), respuesta.Comentario));
        }
        return Results.Ok(new PortalProcesoDetalle(
            solicitud.NumeroOrden,
            solicitud.Estado.ToString(),
            solicitud.TipoServicio,
            solicitud.CreadoEn,
            solicitud.ActualizadoEn,
            solicitudDetalle,
            versiones,
            hitos.OrderBy(x => x.Fecha).ToArray()));
    }

    private static async Task<IResult> ResponderSolicitud(
        Guid id,
        ResponderSolicitudRequest? request,
        HttpRequest http,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        IAuditoria auditoria,
        ServicioNotificaciones notificaciones,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var clave = http.Headers["Idempotency-Key"].ToString().Trim();
        if (string.IsNullOrWhiteSpace(clave) || clave.Length > 128)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["Idempotency-Key"] = ["La cabecera es obligatoria y admite hasta 128 caracteres."] }, statusCode: 422);
        if (request is null || !TryDecisionSolicitud(request.Decision, out var decision))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["decision"] = ["Use APROBAR, CORREGIR o RECHAZAR."] }, statusCode: 422);
        if (decision == DecisionSolicitudCliente.Corregir && string.IsNullOrWhiteSpace(request.Comentario))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["comentario"] = ["El comentario es obligatorio al solicitar una corrección."] }, statusCode: 422);

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var cuenta = await ResolverCuentaAsync(principal, db, ct, seguimiento: true);
        if (cuenta is null) return Results.Unauthorized();
        var clienteIds = ClientesDeCuenta(db, cuenta.Id);
        var solicitud = await db.Solicitudes
            .Include(x => x.RevisionesCliente)
            .SingleOrDefaultAsync(x => x.Id == id && clienteIds.Contains(x.ClienteId), ct);
        if (solicitud is null) return Results.NotFound();
        var revision = solicitud.RevisionesCliente.OrderByDescending(x => x.NumeroRevision).FirstOrDefault();
        if (revision is null || revision.CuentaPortalId != cuenta.Id)
            return Results.NotFound();

        var repetida = await db.RevisionesSolicitudCliente
            .SingleOrDefaultAsync(x => x.ClaveIdempotencia == clave, ct);
        if (repetida is not null && repetida.Id != revision.Id)
            return Results.Conflict(new { title = "La clave de idempotencia ya se utilizó para otra respuesta." });

        try
        {
            var cambio = revision.Responder(decision, request.Comentario, clave, reloj.GetUtcNow().UtcDateTime);
            if (cambio)
            {
                solicitud.RegistrarDecisionSolicitud(decision);
                await notificaciones.PublicarParaRolesAsync(
                    ["ADMIN", "SECRETARIA", "DIRECCION_TECNICA"],
                    $"SOLICITUD_{DecisionSolicitud(decision)}",
                    TituloDecisionSolicitud(revision.Estado),
                    $"El cliente respondió la revisión R{revision.NumeroRevision} de la solicitud {solicitud.NumeroOrden}.",
                    "Solicitud",
                    solicitud.Id.ToString(),
                    ct);
                auditoria.Registrar(new EventoAuditoriaNegocio(
                    "Solicitud", solicitud.Id.ToString(), "SOLICITUD_RESPONDIDA_CLIENTE", "OK",
                    DespuesJson: JsonSerializer.Serialize(new { decision = decision.ToString(), revision = revision.NumeroRevision, comentarioPresente = revision.Comentario is not null })));
                await db.SaveChangesAsync(ct);
                await transaccion.CommitAsync(ct);
            }
            else await transaccion.RollbackAsync(ct);
            return Results.Ok(RespuestaSolicitud(revision));
        }
        catch (ArgumentException ex)
        {
            await transaccion.RollbackAsync(ct);
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["respuesta"] = [ex.Message] }, statusCode: 422);
        }
        catch (InvalidOperationException ex)
        {
            await transaccion.RollbackAsync(ct);
            return Results.Conflict(new { title = ex.Message });
        }
        catch (DbUpdateException)
        {
            await transaccion.RollbackAsync(ct);
            return Results.Conflict(new { title = "Otra operación registró primero la respuesta." });
        }
    }

    private static async Task<IResult> DescargarCotizacion(
        Guid id,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        ServicioDocumentosCotizacion documentos,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        var cuenta = await ResolverCuentaAsync(principal, db, ct);
        if (cuenta is null) return Results.Unauthorized();
        var clienteIds = ClientesDeCuenta(db, cuenta.Id);
        var documentoId = await db.Cotizaciones.AsNoTracking()
            .Where(x => x.Id == id && db.Solicitudes.Any(s => s.Id == x.SolicitudId && clienteIds.Contains(s.ClienteId)))
            .Select(x => x.DocumentoId)
            .SingleOrDefaultAsync(ct);
        if (documentoId is null) return Results.NotFound();
        try
        {
            var resultado = await documentos.LeerVerificadoAsync(documentoId.Value, ct);
            if (resultado is null) return Results.NotFound();
            auditoria.Registrar(new EventoAuditoriaNegocio("Cotizacion", id.ToString(), "DOCUMENTO_COTIZACION_DESCARGADO_PORTAL", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.File(resultado.Value.Contenido, resultado.Value.Archivo.TipoContenido, resultado.Value.Archivo.Nombre, enableRangeProcessing: false);
        }
        catch (InvalidDataException)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("Cotizacion", id.ToString(), "INTEGRIDAD_DOCUMENTO_FALLIDA", "RECHAZADO"));
            await db.SaveChangesAsync(ct);
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "El documento no superó la verificación de integridad.");
        }
    }

    private static async Task<IResult> ListarInformes(
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var cuenta = await ResolverCuentaAsync(principal, db, ct);
        if (cuenta is null) return Results.Ok(Array.Empty<PortalInformeResumen>());
        var clienteIds = ClientesDeCuenta(db, cuenta.Id);
        var items = await db.InformesResultados.AsNoTracking()
            .Where(informe => informe.Estado == EstadoInformeResultados.Emitido
                && db.OrdenesTrabajo.Any(orden => orden.Id == informe.OrdenTrabajoId
                    && db.Solicitudes.Any(solicitud => solicitud.Id == orden.SolicitudId
                        && clienteIds.Contains(solicitud.ClienteId))))
            .OrderByDescending(x => x.EmitidoEn)
            .Select(informe => new PortalInformeResumen(
                informe.Id,
                db.OrdenesTrabajo.Where(x => x.Id == informe.OrdenTrabajoId).Select(x => x.NumeroOrden).Single(),
                informe.NumeroVersion,
                informe.EmitidoEn!.Value,
                informe.DocumentoFinalId != null))
            .ToListAsync(ct);
        return Results.Ok(items);
    }

    private static async Task<IResult> DescargarInforme(
        Guid id,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        ServicioInformesResultados informes,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        var cuenta = await ResolverCuentaAsync(principal, db, ct);
        if (cuenta is null) return Results.Unauthorized();
        var clienteIds = ClientesDeCuenta(db, cuenta.Id);
        var autorizado = await db.InformesResultados.AsNoTracking().AnyAsync(informe => informe.Id == id
            && informe.Estado == EstadoInformeResultados.Emitido
            && db.OrdenesTrabajo.Any(orden => orden.Id == informe.OrdenTrabajoId
                && db.Solicitudes.Any(solicitud => solicitud.Id == orden.SolicitudId
                    && clienteIds.Contains(solicitud.ClienteId))), ct);
        if (!autorizado) return Results.NotFound();
        try
        {
            var resultado = await informes.LeerDocumentoFinalVerificadoAsync(id, ct);
            if (resultado is null) return Results.NotFound();
            auditoria.Registrar(new EventoAuditoriaNegocio("InformeResultados", id.ToString(), "DOCUMENTO_INFORME_DESCARGADO_PORTAL", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.File(resultado.Value.Contenido, resultado.Value.Archivo.TipoContenido, resultado.Value.Archivo.Nombre, enableRangeProcessing: false);
        }
        catch (InvalidDataException)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("InformeResultados", id.ToString(), "INTEGRIDAD_DOCUMENTO_FALLIDA", "RECHAZADO"));
            await db.SaveChangesAsync(ct);
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "El documento no superó la verificación de integridad.");
        }
    }

    private static async Task<IResult> ResponderCotizacion(
        Guid id,
        ResponderCotizacionRequest? request,
        HttpRequest http,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        IAuditoria auditoria,
        ServicioNotificaciones notificaciones,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var clave = http.Headers["Idempotency-Key"].ToString().Trim();
        if (string.IsNullOrWhiteSpace(clave) || clave.Length > 128)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["Idempotency-Key"] = ["La cabecera es obligatoria y admite hasta 128 caracteres."] }, statusCode: 422);
        if (request is null || !TryDecision(request.Decision, out var decision))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["decision"] = ["Use APROBAR, RECHAZAR o RECOTIZAR."] }, statusCode: 422);
        if (decision == DecisionCotizacionCliente.Recotizar && string.IsNullOrWhiteSpace(request.Comentario))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["comentario"] = ["El comentario es obligatorio al solicitar una recotización."] }, statusCode: 422);

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var cuenta = await ResolverCuentaAsync(principal, db, ct, seguimiento: true);
        if (cuenta is null) return Results.Unauthorized();
        var clienteIds = ClientesDeCuenta(db, cuenta.Id);
        var cotizacion = await db.Cotizaciones
            .SingleOrDefaultAsync(x => x.Id == id && db.Solicitudes.Any(s => s.Id == x.SolicitudId && clienteIds.Contains(s.ClienteId)), ct);
        if (cotizacion is null) return Results.NotFound();

        var comentario = string.IsNullOrWhiteSpace(request.Comentario) ? null : request.Comentario.Trim();
        var repetida = await db.RespuestasCotizacionCliente.SingleOrDefaultAsync(x => x.ClaveIdempotencia == clave, ct);
        if (repetida is not null)
        {
            if (repetida.CuentaPortalId == cuenta.Id && repetida.CotizacionId == id && repetida.Decision == decision
                && string.Equals(repetida.Comentario, comentario, StringComparison.Ordinal))
                return Results.Ok(Respuesta(repetida));
            return Results.Conflict(new { title = "La clave de idempotencia ya se utilizó para otra respuesta." });
        }
        if (cotizacion.Estado == EstadoCotizacion.Reemplazada)
            return Results.Conflict(new { title = "La versión fue reemplazada; actualice el proceso antes de responder." });
        if (cotizacion.Estado != EstadoCotizacion.Emitida)
            return Results.Conflict(new { title = "La cotización todavía no está disponible para responder." });
        if (await db.RespuestasCotizacionCliente.AnyAsync(x => x.CotizacionId == id, ct))
            return Results.Conflict(new { title = "La cotización ya tiene una respuesta definitiva." });

        var solicitud = await db.Solicitudes.SingleAsync(x => x.Id == cotizacion.SolicitudId, ct);
        try
        {
            if (decision == DecisionCotizacionCliente.Aprobar) solicitud.AprobarCotizacion();
            else if (decision == DecisionCotizacionCliente.Rechazar) solicitud.RechazarCotizacion();
            else if (solicitud.Estado != EstadoSolicitud.Cotizada)
                throw new InvalidOperationException("Solo una solicitud cotizada puede solicitar recotización.");
            var respuesta = new RespuestaCotizacionCliente(cuenta.Id, id, decision, comentario, clave, reloj.GetUtcNow().UtcDateTime);
            db.RespuestasCotizacionCliente.Add(respuesta);
            await notificaciones.PublicarParaRolesAsync(
                ["ADMIN", "SECRETARIA", "DIRECCION_TECNICA"],
                $"COTIZACION_{Decision(decision)}",
                TituloDecision(decision),
                $"El cliente respondió la cotización {cotizacion.NumeroOrden} V{cotizacion.NumeroVersion}.",
                "Cotizacion",
                id.ToString(),
                ct);
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "Cotizacion", id.ToString(), "COTIZACION_RESPONDIDA_CLIENTE", "OK",
                DespuesJson: JsonSerializer.Serialize(new { decision = decision.ToString(), comentarioPresente = comentario is not null })));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return Results.Ok(Respuesta(respuesta));
        }
        catch (ArgumentException ex)
        {
            await transaccion.RollbackAsync(ct);
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["respuesta"] = [ex.Message] }, statusCode: 422);
        }
        catch (InvalidOperationException ex)
        {
            await transaccion.RollbackAsync(ct);
            return Results.Conflict(new { title = ex.Message });
        }
        catch (DbUpdateException)
        {
            await transaccion.RollbackAsync(ct);
            return Results.Conflict(new { title = "Otra operación registró primero la respuesta." });
        }
    }

    private static IQueryable<Guid> ClientesDeCuenta(AssayLabDbContext db, Guid cuentaId) =>
        db.CuentasPortalClientes.Where(x => x.CuentaPortalId == cuentaId).Select(x => x.ClienteId);

    private static async Task<CuentaPortal?> ResolverCuentaAsync(
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        CancellationToken ct,
        bool seguimiento = false)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out var usuarioId))
            return null;
        var consulta = seguimiento ? db.CuentasPortal.AsQueryable() : db.CuentasPortal.AsNoTracking();
        return await consulta.SingleOrDefaultAsync(x => x.UsuarioId == usuarioId && x.ActivadaEn != null, ct);
    }

    private static bool TryDecision(string? valor, out DecisionCotizacionCliente decision)
    {
        decision = valor?.Trim().ToUpperInvariant() switch
        {
            "APROBAR" => DecisionCotizacionCliente.Aprobar,
            "RECHAZAR" => DecisionCotizacionCliente.Rechazar,
            "RECOTIZAR" => DecisionCotizacionCliente.Recotizar,
            _ => (DecisionCotizacionCliente)(-1),
        };
        return Enum.IsDefined(decision);
    }

    private static bool TryDecisionSolicitud(string? valor, out DecisionSolicitudCliente decision)
    {
        decision = valor?.Trim().ToUpperInvariant() switch
        {
            "APROBAR" => DecisionSolicitudCliente.Aprobar,
            "CORREGIR" => DecisionSolicitudCliente.Corregir,
            "RECHAZAR" => DecisionSolicitudCliente.Rechazar,
            _ => (DecisionSolicitudCliente)(-1),
        };
        return Enum.IsDefined(decision);
    }

    private static string Decision(DecisionCotizacionCliente decision) => decision.ToString().ToUpperInvariant();
    private static string DecisionSolicitud(DecisionSolicitudCliente decision) => decision.ToString().ToUpperInvariant();
    private static string TituloDecision(DecisionCotizacionCliente decision) => decision switch
    {
        DecisionCotizacionCliente.Aprobar => "Cotización aprobada",
        DecisionCotizacionCliente.Rechazar => "Cotización rechazada definitivamente",
        DecisionCotizacionCliente.Recotizar => "Recotización solicitada",
        _ => "Respuesta registrada",
    };

    private static string TituloDecisionSolicitud(EstadoRevisionSolicitudCliente estado) => estado switch
    {
        EstadoRevisionSolicitudCliente.Aprobada => "Solicitud aprobada",
        EstadoRevisionSolicitudCliente.CorreccionSolicitada => "Corrección de solicitud solicitada",
        EstadoRevisionSolicitudCliente.Rechazada => "Solicitud rechazada",
        _ => "Solicitud en revisión",
    };

    private static PortalCotizacionResumen CotizacionResumen(Cotizacion x, RespuestaCotizacionCliente? respuesta) =>
        new(x.Id, x.NumeroVersion, x.Estado.ToString(), x.Total, x.EmitidaEn, respuesta is null ? null : Decision(respuesta.Decision), respuesta?.RespondidaEn);

    private static PortalCotizacionDetalle CotizacionDetalle(Cotizacion x, RespuestaCotizacionCliente? respuesta) =>
        new(
            x.Id,
            x.NumeroVersion,
            x.Estado.ToString(),
            x.Subtotal,
            x.Descuento,
            x.PorcentajeImpuesto,
            x.Impuesto,
            x.Total,
            x.VigenteHasta,
            x.Observaciones,
            x.EmitidaEn,
            x.DocumentoId is not null,
            x.Lineas.OrderBy(l => l.Codigo).Select(l => new PortalLineaCotizacion(l.Codigo, l.Descripcion, l.MetodoNorma, l.Unidad, l.Cantidad, l.PrecioUnitario, l.Subtotal)).ToArray(),
            respuesta is null ? null : Decision(respuesta.Decision),
            respuesta?.Comentario,
            respuesta?.RespondidaEn,
            x.Estado == EstadoCotizacion.Emitida && respuesta is null);

    private static RespuestaCotizacionPortal Respuesta(RespuestaCotizacionCliente x) =>
        new(x.Id, x.CotizacionId, Decision(x.Decision), x.Comentario, x.RespondidaEn);

    private static RespuestaSolicitudPortal RespuestaSolicitud(RevisionSolicitudCliente x) =>
        new(x.Id, x.SolicitudId, x.NumeroRevision, x.Estado.ToString(), x.Comentario, x.RespondidaEn);
}

public sealed record ActivarCuentaPortalRequest(string Token, string NuevaClave);
public sealed record ResponderCotizacionRequest(string Decision, string? Comentario);
public sealed record ResponderSolicitudRequest(string Decision, string? Comentario);
public sealed record PortalProcesoResumen(string NumeroOrden, string Estado, DateTime CreadoEn, DateTime ActualizadoEn, PortalCotizacionResumen? CotizacionVigente);
public sealed record PortalCotizacionResumen(Guid Id, int NumeroVersion, string Estado, decimal Total, DateTime? EmitidaEn, string? Decision, DateTime? RespondidaEn);
public sealed record PortalProcesoDetalle(string NumeroOrden, string Estado, string? TipoServicio, DateTime CreadoEn, DateTime ActualizadoEn, PortalSolicitudDetalle Solicitud, IReadOnlyList<PortalCotizacionDetalle> Cotizaciones, IReadOnlyList<PortalHito> LineaTiempo);
public sealed record PortalSolicitudDetalle(
    Guid Id,
    string Estado,
    int NumeroRevision,
    string? EstadoRevision,
    string? Comentario,
    DateTime? EnviadaEn,
    DateTime? RespondidaEn,
    bool PuedeResponder,
    string? NumeroOfertaServicios,
    string? FormaEntrega,
    PortalContactoSolicitud Facturacion,
    PortalContactoSolicitud DatosInforme,
    IReadOnlyList<PortalMuestraSolicitud> Muestras,
    IReadOnlyList<PortalAnalisisSolicitud> Analisis);
public sealed record PortalContactoSolicitud(string? RazonSocial, string? Identificacion, string? Email, string? Telefono, string? Direccion, string? Destinatario = null);
public sealed record PortalMuestraSolicitud(
    string Nombre,
    string? Matriz,
    string? Cantidad,
    string? Observaciones,
    string? Marca,
    string? Lote,
    string? Conservacion,
    string? Descripcion,
    string? TipoEnvase,
    string? ContenidoDeclarado,
    string? MuestraTomadaPor,
    IReadOnlyList<PortalAnalisisSolicitud> Analisis);
public sealed record PortalAnalisisSolicitud(string Codigo, string Nombre);
public sealed record PortalHito(DateTime Fecha, string Titulo, string? Descripcion);
public sealed record PortalLineaCotizacion(string Codigo, string Descripcion, string? MetodoNorma, string? Unidad, decimal Cantidad, decimal PrecioUnitario, decimal Subtotal);
public sealed record PortalCotizacionDetalle(Guid Id, int NumeroVersion, string Estado, decimal Subtotal, decimal Descuento, decimal PorcentajeImpuesto, decimal Impuesto, decimal Total, DateOnly? VigenteHasta, string? Observaciones, DateTime? EmitidaEn, bool DocumentoDisponible, IReadOnlyList<PortalLineaCotizacion> Lineas, string? Decision, string? ComentarioRespuesta, DateTime? RespondidaEn, bool PuedeResponder);
public sealed record RespuestaCotizacionPortal(Guid Id, Guid CotizacionId, string Decision, string? Comentario, DateTime RespondidaEn);
public sealed record RespuestaSolicitudPortal(Guid Id, Guid SolicitudId, int NumeroRevision, string Estado, string? Comentario, DateTime? RespondidaEn);
public sealed record PortalInformeResumen(Guid Id, string NumeroOrden, int NumeroVersion, DateTime EmitidoEn, bool DocumentoDisponible);
