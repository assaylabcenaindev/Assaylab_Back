using AssayLab.Api.Notificaciones;
using AssayLab.Api.Portal;
using AssayLab.Domain.Cotizaciones;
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
        int? page,
        int? pageSize,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var pagina = Math.Max(page ?? 1, 1);
        var tamanoPagina = Math.Clamp(pageSize ?? 20, 1, 50);
        var consulta = db.Solicitudes.AsNoTracking()
            .Where(s => db.Cotizaciones.Any(c => c.SolicitudId == s.Id));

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

        var items = solicitudes.Select(s =>
        {
            actuales.TryGetValue(s.Id, out var cotizacion);
            pagos.TryGetValue(s.Id, out var pago);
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
                pago?.Pagado,
                pago?.Fecha,
                pago?.Referencia,
                pago?.Observacion);
        }).ToArray();
        return Results.Ok(new PaginaProcesosRespuesta(items, pagina, tamanoPagina, total));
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
        bool? Pagado,
        DateOnly? FechaPago,
        string? ReferenciaPago,
        string? ObservacionPago);
    public sealed record ReenvioCotizacionRespuesta(Guid CorreoId, Guid CotizacionId);
}
