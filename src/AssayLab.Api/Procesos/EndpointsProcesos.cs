using AssayLab.Api.Notificaciones;
using AssayLab.Api.Portal;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Portal;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Procesos;

public static class EndpointsProcesos
{
    public static IEndpointRouteBuilder MapearProcesos(this IEndpointRouteBuilder app)
    {
        var procesos = app.MapGroup("/api/v1/procesos").WithTags("Procesos");
        procesos.MapPost("/{numeroOrden}/reenviar-acceso", ReenviarAcceso)
            .RequireAuthorization(Permisos.CotizacionReenviar)
            .WithName("ReenviarAccesoPortal")
            .WithSummary("Reenvía la activación pendiente sin modificar cotizaciones, contraseñas ni cuentas activas.")
            .Produces<ResultadoReenvioAcceso>().Produces<ResultadoReenvioAcceso>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);
        procesos.MapGet("/conteos", ContarBandejas).RequireAuthorization(Permisos.ProcesosConsultar);
        procesos.MapGet("", Listar)
            .RequireAuthorization(Permisos.ProcesosConsultar)
            .WithName("ListarProcesosInternos")
            .WithSummary("Busca procesos comerciales por cliente, identificación o número de orden.")
            .Produces<PaginaProcesosRespuesta>().ProducesValidationProblem(422);

        app.MapPost("/api/v1/cotizaciones/{id:guid}/reenviar", Reenviar)
            .RequireAuthorization(Permisos.CotizacionReenviar)
            .WithTags("Procesos")
            .WithName("ReenviarCotizacion")
            .WithSummary("Encola nuevamente la cotización vigente y el manual, sin contraseña ni activación.")
            .Produces<ReenvioCotizacionRespuesta>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status404NotFound);
        return app;
    }

    private static IQueryable<Solicitud> ConsultaSeguimiento(AssayLabDbContext db, IQueryable<Guid> finalizadas) =>
        db.Solicitudes.AsNoTracking().Where(s => !finalizadas.Contains(s.Id)
            && db.Cotizaciones.Any(c => c.SolicitudId == s.Id && c.Estado != EstadoCotizacion.Borrador));

    private static async Task<IResult> ContarBandejas(AssayLabDbContext db, CancellationToken ct)
    {
        var finalizadas = ConsultaFinalizadas(db).Select(s => s.Id);
        return Results.Ok(new
        {
            seguimiento = await ConsultaSeguimiento(db, finalizadas).CountAsync(ct),
            finalizadas = await finalizadas.CountAsync(ct),
        });
    }

    private static async Task<IResult> Listar(
        string? nombre,
        string? identificacion,
        string? numeroOrden,
        string? estado,
        string? bandeja,
        int? page,
        int? pageSize,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var pagina = Math.Max(page ?? 1, 1);
        var tamanoPagina = Math.Clamp(pageSize ?? 20, 1, 50);
        var bandejaNormalizada = bandeja?.Trim().ToLowerInvariant() ?? "todas";
        if (bandejaNormalizada is not ("todas" or "seguimiento" or "finalizadas"))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            { ["bandeja"] = ["Use seguimiento, finalizadas o todas."] }, statusCode: 422);
        var finalizadas = ConsultaFinalizadas(db).Select(s => s.Id);
        var consulta = db.Solicitudes.AsNoTracking()
            .Where(s => db.Cotizaciones.Any(c => c.SolicitudId == s.Id && c.Estado != EstadoCotizacion.Borrador)
                || finalizadas.Contains(s.Id));
        consulta = bandejaNormalizada switch
        {
            "seguimiento" => ConsultaSeguimiento(db, finalizadas),
            "finalizadas" => consulta.Where(s => finalizadas.Contains(s.Id)),
            _ => consulta,
        };

        if (!string.IsNullOrWhiteSpace(nombre))
        {
            var patron = $"%{nombre.Trim()}%";
            consulta = consulta.Where(s => EF.Functions.ILike(s.Cliente.RazonSocial, patron));
        }
        if (!string.IsNullOrWhiteSpace(identificacion))
        {
            var exacta = identificacion.Trim().Replace("-", "", StringComparison.Ordinal);
            consulta = consulta.Where(s => s.Cliente.Identificacion == exacta);
        }
        if (!string.IsNullOrWhiteSpace(numeroOrden))
        {
            var exacto = numeroOrden.Trim();
            var numeroJson = System.Text.Json.JsonSerializer.Serialize(new { numeroInforme = exacto });
            consulta = consulta.Where(s => s.NumeroOrden == exacto
                || db.Cotizaciones.Any(c => c.SolicitudId == s.Id && c.NumeroDocumento == exacto)
                || db.InformesResultados.Any(i => db.OrdenesTrabajo.Any(o => o.Id == i.OrdenTrabajoId && o.SolicitudId == s.Id)
                    && EF.Functions.JsonContains(i.DatosSnapshotJson, numeroJson)));
        }
        var estadoNormalizado = estado?.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(estadoNormalizado) && estadoNormalizado != "TODOS")
        {
            consulta = estadoNormalizado switch
            {
                "EN_ESPERA_RESPUESTA" => consulta.Where(s => s.Estado == EstadoSolicitud.Cotizada
                    && db.Cotizaciones.Any(c => c.SolicitudId == s.Id
                        && c.NumeroVersion == db.Cotizaciones.Where(v => v.SolicitudId == s.Id).Max(v => v.NumeroVersion)
                        && c.Estado == EstadoCotizacion.Emitida
                        && !db.RespuestasCotizacionCliente.Any(r => r.CotizacionId == c.Id))),
                "CORRECCION_SOLICITADA" => consulta.Where(s => s.Estado == EstadoSolicitud.Cotizada
                    && (db.RespuestasCotizacionCliente.Any(r => r.Decision == DecisionCotizacionCliente.Recotizar
                            && db.Cotizaciones.Any(c => c.Id == r.CotizacionId
                                && c.SolicitudId == s.Id
                                && c.NumeroVersion == db.Cotizaciones.Where(v => v.SolicitudId == s.Id).Max(v => v.NumeroVersion)))
                        || (db.Cotizaciones.Any(c => c.SolicitudId == s.Id
                                && c.NumeroVersion == db.Cotizaciones.Where(v => v.SolicitudId == s.Id).Max(v => v.NumeroVersion)
                                && c.Estado == EstadoCotizacion.Borrador)
                            && db.RespuestasCotizacionCliente.Any(r => r.Decision == DecisionCotizacionCliente.Recotizar
                                && db.Cotizaciones.Any(c => c.Id == r.CotizacionId && c.SolicitudId == s.Id))))),
                "EN_ESPERA_PAGO" => consulta.Where(s => s.Estado == EstadoSolicitud.Aprobada),
                "PAGADO" => consulta.Where(s => finalizadas.Contains(s.Id)),
                "RECHAZADO" => consulta.Where(s => s.Estado == EstadoSolicitud.CerradaRechazada),
                _ => consulta.Where(_ => false),
            };
        }

        var total = await consulta.CountAsync(ct);
        var solicitudes = await consulta
            .OrderByDescending(s => s.AnioOrden)
            .ThenByDescending(s => s.SecuenciaOrden)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .Select(s => new
            {
                s.Id,
                s.NumeroOrden,
                s.Estado,
                s.TipoServicio,
                ClienteId = s.Cliente.Id,
                s.Cliente.RazonSocial,
                s.Cliente.Identificacion,
            })
            .ToListAsync(ct);
        var ids = solicitudes.Select(s => s.Id).ToArray();
        var cotizaciones = await db.Cotizaciones.AsNoTracking()
            .Where(c => ids.Contains(c.SolicitudId))
            .OrderByDescending(c => c.NumeroVersion)
            .Select(c => new
            {
                c.Id,
                c.SolicitudId,
                c.NumeroVersion,
                c.Estado,
                c.Total,
                c.EmitidaEn,
                c.Version,
                c.NumeroDocumento,
                c.DocumentoId,
                c.DatosDocumentoJson,
            })
            .ToListAsync(ct);
        var actuales = cotizaciones.GroupBy(c => c.SolicitudId).ToDictionary(g => g.Key, g => g.First());
        var preciosPendientes = cotizaciones.ToDictionary(c => c.Id, c => c.DatosDocumentoJson is not null
            && System.Text.Json.JsonSerializer.Deserialize<DatosDocumentoCotizacion>(c.DatosDocumentoJson)?.PreciosPendientes is { Count: > 0 });
        var ordenes = await db.OrdenesTrabajo.AsNoTracking().Where(o => ids.Contains(o.SolicitudId))
            .Select(o => new { o.SolicitudId, o.CotizacionId }).ToDictionaryAsync(o => o.SolicitudId, ct);
        var snapshots = await (from i in db.InformesResultados.AsNoTracking()
                               join o in db.OrdenesTrabajo on i.OrdenTrabajoId equals o.Id
                               where ids.Contains(o.SolicitudId)
                               orderby i.NumeroVersion descending
                               select new { o.SolicitudId, i.DatosSnapshotJson }).ToListAsync(ct);
        var numerosDocumentales = snapshots.GroupBy(i => i.SolicitudId).ToDictionary(g => g.Key, g =>
        {
            using var json = System.Text.Json.JsonDocument.Parse(g.First().DatosSnapshotJson);
            return json.RootElement.TryGetProperty("numeroInforme", out var n) ? n.GetString() : null;
        });
        var pagos = await db.RegistrosPago.AsNoTracking()
            .Where(p => ids.Contains(p.SolicitudId))
            .ToDictionaryAsync(p => p.SolicitudId, ct);
        var cotizacionIds = cotizaciones.Select(c => c.Id).ToArray();
        var respuestas = await db.RespuestasCotizacionCliente.AsNoTracking()
            .Where(r => cotizacionIds.Contains(r.CotizacionId))
            .ToDictionaryAsync(r => r.CotizacionId, ct);

        var items = solicitudes.Select(s =>
        {
            actuales.TryGetValue(s.Id, out var cotizacion);
            pagos.TryGetValue(s.Id, out var pago);
            ordenes.TryGetValue(s.Id, out var orden);
            var finalizada = EsFinalizada(s.Estado, pago?.Pagado, orden is not null);
            if (finalizada)
            {
                var candidatas = cotizaciones.Where(c => c.SolicitudId == s.Id).ToArray();
                var idDocumental = ElegirVersionDocumental(candidatas.Select(c =>
                    new VersionDocumental(c.Id, c.NumeroVersion, c.EmitidaEn.HasValue, c.DocumentoId.HasValue)), orden?.CotizacionId);
                cotizacion = candidatas.FirstOrDefault(c => c.Id == idDocumental);
                // Un precio sin confirmar nunca se presenta como un total de cero.
                // Su borrador solo habilita una vista previa, no un PDF final.
                var pendiente = candidatas.FirstOrDefault(c => c.Estado == EstadoCotizacion.Borrador && preciosPendientes[c.Id]);
                if (cotizacion?.DocumentoId is null && pendiente is not null) cotizacion = pendiente;
            }
            RespuestaCotizacionCliente? respuesta = null;
            if (cotizacion is not null)
            {
                respuestas.TryGetValue(cotizacion.Id, out respuesta);
                if (respuesta is null && cotizacion.Estado == EstadoCotizacion.Borrador)
                {
                    respuesta = cotizaciones
                        .Where(c => c.SolicitudId == s.Id && c.NumeroVersion < cotizacion.NumeroVersion)
                        .Select(c => respuestas.GetValueOrDefault(c.Id))
                        .FirstOrDefault(r => r is not null);
                }
            }
            return new ProcesoInternoRespuesta(
                s.Id,
                s.NumeroOrden,
                s.RazonSocial,
                s.Identificacion,
                s.TipoServicio,
                s.Estado.ToString(),
                cotizacion?.Id,
                cotizacion?.NumeroVersion,
                cotizacion?.Estado.ToString(),
                cotizacion is not null && !preciosPendientes[cotizacion.Id] ? cotizacion.Total : null,
                cotizacion?.EmitidaEn,
                cotizacion?.Version,
                EstadoSeguimiento(s.Estado, cotizacion?.Estado, respuesta?.Decision, finalizada),
                respuesta?.Decision.ToString().ToUpperInvariant(),
                respuesta?.Comentario,
                respuesta?.RespondidaEn,
                finalizada || pago?.Pagado == true,
                pago?.Fecha,
                pago?.Referencia,
                pago?.Observacion,
                cotizacion?.NumeroDocumento ?? numerosDocumentales.GetValueOrDefault(s.Id) ?? s.NumeroOrden,
                cotizacion?.DocumentoId,
                cotizacion is not null && preciosPendientes[cotizacion.Id]);
        }).ToArray();
        return Results.Ok(new PaginaProcesosRespuesta(items, pagina, tamanoPagina, total));
    }

    internal static IQueryable<Solicitud> ConsultaFinalizadas(AssayLabDbContext db) =>
        db.Solicitudes.Where(s => db.RegistrosPago.Any(p => p.SolicitudId == s.Id && p.Pagado)
            || s.Estado == EstadoSolicitud.Pagada || s.Estado == EstadoSolicitud.EnAnalisis
            || s.Estado == EstadoSolicitud.EnInforme || s.Estado == EstadoSolicitud.Finalizada
            || db.OrdenesTrabajo.Any(o => o.SolicitudId == s.Id));

    internal sealed record VersionDocumental(Guid Id, int Version, bool Emitida, bool TienePdf);
    internal static Guid? ElegirVersionDocumental(IEnumerable<VersionDocumental> versiones, Guid? vinculadaOt)
    {
        var ordenadas = versiones.OrderByDescending(c => c.Version).ToArray();
        // Una actualización documental confirmada prevalece; un borrador jamás
        // sustituye el archivo anterior. El vínculo de OT sigue inalterado.
        return ordenadas.FirstOrDefault(c => c.Emitida && c.TienePdf)?.Id
            ?? ordenadas.FirstOrDefault(c => c.Id == vinculadaOt)?.Id
            ?? ordenadas.FirstOrDefault(c => c.Emitida)?.Id;
    }

    internal static bool EsFinalizada(EstadoSolicitud estado, bool? pagado, bool tieneOrden) =>
        pagado == true || tieneOrden || estado is EstadoSolicitud.Pagada or EstadoSolicitud.EnAnalisis
            or EstadoSolicitud.EnInforme or EstadoSolicitud.Finalizada;

    internal static string EstadoSeguimiento(
        EstadoSolicitud estado,
        EstadoCotizacion? estadoCotizacion,
        DecisionCotizacionCliente? decision,
        bool? pagado) =>
        pagado == true ? "PAGADO" : estado switch
        {
            EstadoSolicitud.CerradaRechazada => "RECHAZADO",
            EstadoSolicitud.Aprobada => "EN_ESPERA_PAGO",
            EstadoSolicitud.Cotizada when decision == DecisionCotizacionCliente.Recotizar
                && estadoCotizacion is EstadoCotizacion.Emitida or EstadoCotizacion.Borrador => "CORRECCION_SOLICITADA",
            EstadoSolicitud.Cotizada => "EN_ESPERA_RESPUESTA",
            _ => estado.ToString().ToUpperInvariant(),
        };

    private static async Task<IResult> ReenviarAcceso(
        string numeroOrden, HttpRequest request, ServicioPortalCliente portal, CancellationToken ct)
    {
        var clave = request.Headers["Idempotency-Key"].ToString().Trim();
        if (string.IsNullOrWhiteSpace(clave) || clave.Length > 120)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["Idempotency-Key"] = ["La cabecera es obligatoria y admite hasta 120 caracteres."],
            }, statusCode: 422);
        try
        {
            var resultado = await portal.ReenviarAccesoAsync(numeroOrden, clave, ct);
            return resultado.CuentaActivada ? Results.Ok(resultado)
                : Results.Accepted($"/api/v1/correos/{resultado.CorreoId}", resultado);
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (ConflictoCuentaPortalException ex) { return Results.Conflict(new { title = ex.Message }); }
    }

    private static async Task<IResult> Reenviar(
        Guid id,
        HttpRequest request,
        AssayLabDbContext db,
        ServicioPortalCliente portal,
        ServicioNotificaciones notificaciones,
        CancellationToken ct)
    {
        var clave = request.Headers["Idempotency-Key"].ToString().Trim();
        if (string.IsNullOrWhiteSpace(clave) || clave.Length > 120)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["Idempotency-Key"] = ["La cabecera es obligatoria y admite hasta 120 caracteres."],
            }, statusCode: 422);
        var cotizacion = await db.Cotizaciones.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (cotizacion is null) return Results.NotFound();
        if (cotizacion.Estado != EstadoCotizacion.Emitida)
            return Results.Conflict(new { title = "Solo la cotización emitida vigente puede reenviarse." });
        if (cotizacion.DatosDocumentoJson is not null)
            return Results.Conflict(new { title = "El formato oficial requiere una nueva revisión comercial para reenviar. Crea la nueva versión, verifica sus datos y confirma su emisión." });

        try
        {
            var resultado = await portal.ReenviarCotizacionAsync(cotizacion, clave, ct);
            if (resultado.Creado)
                await notificaciones.PublicarParaRolesAsync(
                    ["ADMIN", "SECRETARIA", "DIRECCION_TECNICA"],
                    "COTIZACION_REENVIADA",
                    "Cotización reenviada",
                    $"Se solicitó el reenvío de {cotizacion.NumeroOrden} V{cotizacion.NumeroVersion}.",
                    "Cotizacion",
                    cotizacion.Id.ToString(),
                    ct);
            await db.SaveChangesAsync(ct);
            return Results.Accepted($"/api/v1/correos/{resultado.Correo.Id}", new ReenvioCotizacionRespuesta(resultado.Correo.Id, cotizacion.Id));
        }
        catch (ConflictoCuentaPortalException ex)
        {
            return Results.Conflict(new { title = ex.Message });
        }
    }

    public sealed record PaginaProcesosRespuesta(IReadOnlyList<ProcesoInternoRespuesta> Items, int Page, int PageSize, int Total);
    public sealed record ProcesoInternoRespuesta(
        Guid SolicitudId,
        string NumeroOrden,
        string ClienteNombre,
        string ClienteIdentificacion,
        string? TipoServicio,
        string EstadoProceso,
        Guid? CotizacionId,
        int? CotizacionVersion,
        string? EstadoCotizacion,
        decimal? Total,
        DateTime? EmitidaEn,
        uint? Version,
        string EstadoSeguimiento,
        string? DecisionCliente,
        string? ComentarioCliente,
        DateTime? RespondidaEn,
        bool? Pagado,
        DateOnly? FechaPago,
        string? ReferenciaPago,
        string? ObservacionPago,
        string? NumeroDocumento = null,
        Guid? DocumentoId = null,
        bool PreciosPendientes = false);
    public sealed record ReenvioCotizacionRespuesta(Guid CorreoId, Guid CotizacionId);
}
