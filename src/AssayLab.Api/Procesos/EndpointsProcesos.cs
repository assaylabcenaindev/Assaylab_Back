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
        procesos.MapGet("", Listar)
            .RequireAuthorization(Permisos.ProcesosConsultar)
            .WithName("ListarProcesosInternos")
            .WithSummary("Busca procesos comerciales por cliente, identificación o número de orden.")
            .Produces<PaginaProcesosRespuesta>();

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

    private static async Task<IResult> Listar(
        string? nombre,
        string? identificacion,
        string? numeroOrden,
        string? estado,
        int? page,
        int? pageSize,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var pagina = Math.Max(page ?? 1, 1);
        var tamanoPagina = Math.Clamp(pageSize ?? 20, 1, 50);
        var consulta = db.Solicitudes.AsNoTracking()
            .Where(s => db.Cotizaciones.Any(c => c.SolicitudId == s.Id && c.Estado != EstadoCotizacion.Borrador));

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
            consulta = consulta.Where(s => s.NumeroOrden == exacto);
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
                "PAGADO" => consulta.Where(s => s.Estado == EstadoSolicitud.Pagada),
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
            })
            .ToListAsync(ct);
        var actuales = cotizaciones.GroupBy(c => c.SolicitudId).ToDictionary(g => g.Key, g => g.First());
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
                cotizacion?.Total,
                cotizacion?.EmitidaEn,
                cotizacion?.Version,
                EstadoSeguimiento(s.Estado, cotizacion?.Estado, respuesta?.Decision, pago?.Pagado),
                respuesta?.Decision.ToString().ToUpperInvariant(),
                respuesta?.Comentario,
                respuesta?.RespondidaEn,
                pago?.Pagado,
                pago?.Fecha,
                pago?.Referencia,
                pago?.Observacion);
        }).ToArray();
        return Results.Ok(new PaginaProcesosRespuesta(items, pagina, tamanoPagina, total));
    }

    private static string EstadoSeguimiento(
        EstadoSolicitud estado,
        EstadoCotizacion? estadoCotizacion,
        DecisionCotizacionCliente? decision,
        bool? pagado) =>
        estado switch
        {
            EstadoSolicitud.CerradaRechazada => "RECHAZADO",
            EstadoSolicitud.Pagada when pagado == true => "PAGADO",
            EstadoSolicitud.Aprobada => "EN_ESPERA_PAGO",
            EstadoSolicitud.Cotizada when decision == DecisionCotizacionCliente.Recotizar
                && estadoCotizacion is EstadoCotizacion.Emitida or EstadoCotizacion.Borrador => "CORRECCION_SOLICITADA",
            EstadoSolicitud.Cotizada => "EN_ESPERA_RESPUESTA",
            _ => estado.ToString().ToUpperInvariant(),
        };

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
        string? ObservacionPago);
    public sealed record ReenvioCotizacionRespuesta(Guid CorreoId, Guid CotizacionId);
}
