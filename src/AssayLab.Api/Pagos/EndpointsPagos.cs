using System.Security.Claims;
using System.Text.Json;
using AssayLab.Api.Documentos;
using AssayLab.Api.Notificaciones;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.OrdenesTrabajo;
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
        AssayLabDbContext db, IAuditoria auditoria, ServicioNotificaciones notificaciones,
        ServicioDocumentosOrdenTrabajo documentosOrdenTrabajo, TimeProvider reloj, CancellationToken ct)
    {
        var clave = request.Headers["Idempotency-Key"].ToString().Trim();
        if (string.IsNullOrWhiteSpace(clave) || clave.Length > 120)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["Idempotency-Key"] = ["La cabecera es obligatoria y admite hasta 120 caracteres."] }, statusCode: 422);
        if (entrada.Fecha > DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["fecha"] = ["La fecha no puede estar en el futuro."] }, statusCode: 422);
        var usuarioTexto = principal.FindFirstValue("sub") ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(usuarioTexto, out var usuarioId)) return Results.Unauthorized();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({numeroOrden}, 0))", ct);
        var solicitud = await db.Solicitudes
            .Include(x => x.AnalisisSolicitados)
            .SingleOrDefaultAsync(x => x.NumeroOrden == numeroOrden, ct);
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
        var ordenTrabajo = await db.OrdenesTrabajo.SingleOrDefaultAsync(x => x.SolicitudId == solicitud.Id, ct);
        if (!entrada.Pagado && ordenTrabajo is not null)
            return Results.Conflict(new { title = "El pago no puede rectificarse porque la orden de trabajo ya fue creada." });
        var antes = pago is null ? null : JsonSerializer.Serialize(Mapear(pago));
        var ordenCreada = false;
        ArchivoDocumento? documentoOrdenTrabajo = null;
        try
        {
            if (pago is null)
            {
                pago = new RegistroPago(solicitud.Id, entrada.Pagado, entrada.Fecha, usuarioId, clave, entrada.Referencia, entrada.Observacion);
                db.RegistrosPago.Add(pago);
            }
            else pago.Actualizar(entrada.Pagado, entrada.Fecha, usuarioId, clave, entrada.Referencia, entrada.Observacion);
            solicitud.RegistrarPago(entrada.Pagado);

            if (entrada.Pagado && ordenTrabajo is null)
            {
                var cotizacion = await db.Cotizaciones.Include(x => x.Lineas)
                    .SingleOrDefaultAsync(x => x.SolicitudId == solicitud.Id && x.Estado == EstadoCotizacion.Emitida, ct);
                var muestras = await db.Muestras.Where(x => x.SolicitudId == solicitud.Id).OrderBy(x => x.Id).ToListAsync(ct);
                if (cotizacion is null || cotizacion.Lineas.Count == 0 || muestras.Count == 0)
                    return Results.Conflict(new { title = "No existe una cotización aprobada con muestras y análisis para crear la orden de trabajo." });

                var idsAnalisis = cotizacion.Lineas.Where(x =>
                    !AssayLab.Domain.Catalogo.ProductoTablaNutricional.EsSoloCotizacion(x.Codigo, x.SoloCotizacion))
                    .Select(x => x.AnalisisId).Distinct().ToArray();
                var nombresFormula = await db.FormulasVersion.AsNoTracking()
                    .Where(x => idsAnalisis.Contains(x.AnalisisId)
                        && x.Estado == EstadoFormula.Activa
                        && x.Nombre != null)
                    .OrderByDescending(x => x.VigenteDesde)
                    .ThenByDescending(x => x.NumeroVersion)
                    .Select(x => new { x.AnalisisId, x.Nombre })
                    .ToListAsync(ct);
                var descripcionesFormula = nombresFormula
                    .GroupBy(x => x.AnalisisId)
                    .ToDictionary(g => g.Key, g => g.First().Nombre!);

                ordenTrabajo = new OrdenTrabajo(
                    solicitud.Id,
                    cotizacion.Id,
                    solicitud.NumeroOrden,
                    from muestra in muestras
                    from linea in cotizacion.Lineas
                    where !AssayLab.Domain.Catalogo.ProductoTablaNutricional.EsSoloCotizacion(linea.Codigo, linea.SoloCotizacion)
                        && solicitud.AnalisisSolicitados.Any(x => x.AnalisisId == linea.AnalisisId
                        && (x.MuestraId == null || x.MuestraId == muestra.Id))
                    select new AnalisisOrdenTrabajoEntrada(
                        muestra.Id, muestra.Nombre, linea.AnalisisId, linea.Codigo,
                        linea.FormulaVersionId.HasValue ? linea.Descripcion : descripcionesFormula.GetValueOrDefault(linea.AnalisisId, linea.Descripcion),
                        linea.MetodoNorma, linea.Unidad));
                db.OrdenesTrabajo.Add(ordenTrabajo);
                foreach (var muestra in muestras) muestra.RegistrarLlegadaLaboratorio(reloj.GetUtcNow().UtcDateTime);
                db.Entry(solicitud).Property(x => x.ActualizadoEn).IsModified = true;
                ordenCreada = true;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["pago"] = [ex.Message] }, statusCode: 422);
        }

        auditoria.Registrar(new EventoAuditoriaNegocio("RegistroPago", pago.Id.ToString(), "PAGO_ADMINISTRATIVO_REGISTRADO", "OK", antes, JsonSerializer.Serialize(Mapear(pago))));
        await notificaciones.PublicarParaRolesAsync(["ADMIN", "SECRETARIA", "DIRECCION_TECNICA"],
            entrada.Pagado ? "PAGO_CONFIRMADO" : "PAGO_RECTIFICADO", entrada.Pagado ? "Pago confirmado" : "Pago rectificado",
            $"El proceso {solicitud.NumeroOrden} quedó marcado como {(entrada.Pagado ? "pagado" : "pendiente de pago")}.",
            "Solicitud", solicitud.Id.ToString(), ct);
        if (ordenCreada)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "OrdenTrabajo", ordenTrabajo!.Id.ToString(), "ORDEN_TRABAJO_CREADA", "OK", DespuesJson: JsonSerializer.Serialize(new
                {
                    ordenTrabajo.NumeroOrden,
                    Estado = ordenTrabajo.Estado.ToString(),
                    CantidadAnalisis = ordenTrabajo.Analisis.Count,
                })));
            await notificaciones.PublicarParaRolesAsync(["ANALISTA"],
                "OT_CREADA", "Nueva orden de trabajo",
                $"La orden {ordenTrabajo.NumeroOrden} está disponible para análisis.",
                "OrdenTrabajo", ordenTrabajo.Id.ToString(), ct);
        }
        try
        {
            await db.SaveChangesAsync(ct);
            if (ordenCreada)
            {
                documentoOrdenTrabajo = await documentosOrdenTrabajo.GenerarYGuardarAsync(ordenTrabajo!, usuarioId, ct);
                auditoria.Registrar(new EventoAuditoriaNegocio(
                    "OrdenTrabajo", ordenTrabajo!.Id.ToString(), "DOCUMENTO_OT_GENERADO", "OK",
                    DespuesJson: JsonSerializer.Serialize(new
                    {
                        DocumentoId = documentoOrdenTrabajo.Id,
                        documentoOrdenTrabajo.Sha256,
                        documentoOrdenTrabajo.PlantillaDocumentoId,
                    })));
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
            return Results.Ok(Mapear(pago));
        }
        catch
        {
            if (documentoOrdenTrabajo is not null)
                await documentosOrdenTrabajo.EliminarSiExisteAsync(documentoOrdenTrabajo, CancellationToken.None);
            throw;
        }
    }

    private static PagoRespuesta Mapear(RegistroPago x) => new(x.Id, x.SolicitudId, x.Pagado, x.Fecha, x.Referencia, x.Observacion, x.RegistradoPor, x.ActualizadoEn);
    public sealed record PagoRequest(bool Pagado, DateOnly Fecha, string? Referencia, string? Observacion);
    public sealed record PagoRespuesta(Guid Id, Guid SolicitudId, bool Pagado, DateOnly Fecha, string? Referencia, string? Observacion, Guid RegistradoPor, DateTime ActualizadoEn);
}
