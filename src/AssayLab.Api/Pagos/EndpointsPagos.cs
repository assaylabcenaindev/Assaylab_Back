using System.Security.Claims;
using System.Text.Json;
using AssayLab.Api.Notificaciones;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Pagos;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Pagos;

public static class EndpointsPagos
{
    public static IEndpointRouteBuilder MapearPagos(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/procesos/{numeroOrden}/pago", Registrar)
            .RequireAuthorization(Permisos.PagoRegistrar)
            .WithTags("Pagos")
            .WithName("RegistrarPagoAdministrativo")
            .WithSummary("Registra o corrige la confirmación administrativa del pago de una cotización aprobada.")
            .Produces<PagoRespuesta>()
            .ProducesValidationProblem(422)
            .ProducesProblem(409)
            .Produces(404);
        return app;
    }

    private static async Task<IResult> Registrar(
        string numeroOrden, PagoRequest entrada, ClaimsPrincipal principal, HttpRequest request,
        AssayLabDbContext db, IAuditoria auditoria, ServicioNotificaciones notificaciones, CancellationToken ct)
    {
        var clave = request.Headers["Idempotency-Key"].ToString().Trim();
        if (string.IsNullOrWhiteSpace(clave) || clave.Length > 120)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["Idempotency-Key"] = ["La cabecera es obligatoria y admite hasta 120 caracteres."] }, statusCode: 422);
        if (entrada.Fecha > DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["fecha"] = ["La fecha no puede estar en el futuro."] }, statusCode: 422);
        var usuarioTexto = principal.FindFirstValue("sub") ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(usuarioTexto, out var usuarioId)) return Results.Unauthorized();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var solicitud = await db.Solicitudes.SingleOrDefaultAsync(x => x.NumeroOrden == numeroOrden, ct);
        if (solicitud is null) return Results.NotFound();
        if (solicitud.Estado is not (EstadoSolicitud.Aprobada or EstadoSolicitud.Pagada))
            return Results.Conflict(new { title = "La cotización vigente debe estar aprobada antes de registrar el pago." });

        var repetido = await db.RegistrosPago.AsNoTracking().SingleOrDefaultAsync(x => x.ClaveIdempotencia == clave, ct);
        if (repetido is not null)
        {
            return repetido.SolicitudId == solicitud.Id
                ? Results.Ok(Mapear(repetido))
                : Results.Conflict(new { title = "La clave de idempotencia ya fue utilizada para otro proceso." });
        }

        var pago = await db.RegistrosPago.SingleOrDefaultAsync(x => x.SolicitudId == solicitud.Id, ct);
        var antes = pago is null ? null : JsonSerializer.Serialize(Mapear(pago));
        try
        {
            if (pago is null)
            {
                pago = new RegistroPago(solicitud.Id, entrada.Pagado, entrada.Fecha, usuarioId, clave, entrada.Referencia, entrada.Observacion);
                db.RegistrosPago.Add(pago);
            }
            else pago.Actualizar(entrada.Pagado, entrada.Fecha, usuarioId, clave, entrada.Referencia, entrada.Observacion);
            solicitud.RegistrarPago(entrada.Pagado);
        }
        catch (ArgumentException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["pago"] = [ex.Message] }, statusCode: 422);
        }

        auditoria.Registrar(new EventoAuditoriaNegocio("RegistroPago", pago.Id.ToString(), "PAGO_ADMINISTRATIVO_REGISTRADO", "OK", antes, JsonSerializer.Serialize(Mapear(pago))));
        await notificaciones.PublicarParaRolesAsync(["ADMIN", "SECRETARIA", "DIRECCION_TECNICA"],
            entrada.Pagado ? "PAGO_CONFIRMADO" : "PAGO_RECTIFICADO", entrada.Pagado ? "Pago confirmado" : "Pago rectificado",
            $"El proceso {solicitud.NumeroOrden} quedó marcado como {(entrada.Pagado ? "pagado" : "pendiente de pago")}.",
            "Solicitud", solicitud.Id.ToString(), ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Results.Ok(Mapear(pago));
    }

    private static PagoRespuesta Mapear(RegistroPago x) => new(x.Id, x.SolicitudId, x.Pagado, x.Fecha, x.Referencia, x.Observacion, x.RegistradoPor, x.ActualizadoEn);
    public sealed record PagoRequest(bool Pagado, DateOnly Fecha, string? Referencia, string? Observacion);
    public sealed record PagoRespuesta(Guid Id, Guid SolicitudId, bool Pagado, DateOnly Fecha, string? Referencia, string? Observacion, Guid RegistradoPor, DateTime ActualizadoEn);
}
