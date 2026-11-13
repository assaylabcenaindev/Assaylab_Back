using System.Data;
using System.Security.Claims;
using System.Text.Json;
using AssayLab.Api.Documentos;
using AssayLab.Api.Notificaciones;
using AssayLab.Api.Portal;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AssayLab.Api.Cotizaciones;

public static class EndpointsCotizaciones
{
    public static IEndpointRouteBuilder MapearCotizaciones(this IEndpointRouteBuilder app)
    {
        var solicitudes = app.MapGroup("/api/v1/solicitudes").WithTags("Cotizaciones");
        solicitudes.MapPost("/{id:guid}/cotizaciones", Crear)
            .RequireAuthorization(Permisos.CotizacionEmitir)
            .WithName("CrearCotizacion")
            .WithSummary("Crea el borrador V1 desde una solicitud aprobada por el cliente y congela sus precios vigentes.")
            .Accepts<CrearCotizacionRequest>("application/json")
            .Produces<CotizacionRespuesta>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var cotizaciones = app.MapGroup("/api/v1/cotizaciones").WithTags("Cotizaciones");
        cotizaciones.MapGet("/{id:guid}", Obtener)
            .RequireAuthorization(Permisos.CotizacionEmitir)
            .WithName("ObtenerCotizacion")
            .Produces<CotizacionRespuesta>()
            .Produces(StatusCodes.Status404NotFound);
        cotizaciones.MapPut("/{id:guid}", Actualizar)
            .RequireAuthorization(Permisos.CotizacionEmitir)
            .WithName("ActualizarCotizacion")
            .Accepts<ActualizarCotizacionRequest>("application/json")
            .Produces<CotizacionRespuesta>()
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status412PreconditionFailed);
        cotizaciones.MapPost("/{id:guid}/emitir", Emitir)
            .RequireAuthorization(Permisos.CotizacionEmitir)
            .WithName("EmitirCotizacion")
            .WithSummary("Emite una cotización una sola vez por Idempotency-Key y congela su versión.")
            .Produces<CotizacionRespuesta>()
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status412PreconditionFailed);
        cotizaciones.MapPost("/{id:guid}/nueva-version", CrearNuevaVersion)
            .RequireAuthorization(Permisos.CotizacionEmitir)
            .WithName("CrearNuevaVersionCotizacion")
            .WithSummary("Crea un borrador Vn+1 desde una cotización emitida sin modificar su snapshot.")
            .Accepts<NuevaVersionRequest>("application/json")
            .Produces<CotizacionRespuesta>(StatusCodes.Status200OK)
            .Produces<CotizacionRespuesta>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status412PreconditionFailed);

        app.MapGet("/api/v1/procesos/{numeroOrden}/cotizaciones", ListarPorNumero)
            .RequireAuthorization(Permisos.CotizacionEmitir)
            .WithTags("Cotizaciones")
            .WithName("ListarCotizacionesPorNumeroOrden")
            .Produces<IReadOnlyList<CotizacionRespuesta>>();
        return app;
    }

    private static async Task<IResult> Crear(
        Guid id,
        CrearCotizacionRequest? request,
        HttpResponse response,
        AssayLabDbContext db,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        var solicitud = await db.Solicitudes
            .Include(x => x.Cliente)
            .Include(x => x.Muestras)
            .Include(x => x.AnalisisSolicitados)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (solicitud is null) return Results.NotFound();
        if (solicitud.Estado != EstadoSolicitud.SolicitudAprobada)
            return Results.UnprocessableEntity(new { title = "La solicitud debe estar aprobada por el cliente antes de cotizar." });
        if (await db.Cotizaciones.AnyAsync(x => x.SolicitudId == id && x.NumeroVersion == 1, ct))
            return Results.Conflict(new { title = "La solicitud ya tiene una cotización V1." });

        var ids = solicitud.AnalisisSolicitados.Select(x => x.AnalisisId).Distinct().ToArray();
        if (ids.Length == 0)
            return Results.UnprocessableEntity(new { title = "La solicitud no contiene análisis para cotizar." });

        var lineasSolicitadas = ids.Select(analisisId =>
        {
            var relaciones = solicitud.AnalisisSolicitados.Where(x => x.AnalisisId == analisisId).ToArray();
            var cantidad = relaciones.Any(x => x.MuestraId is null)
                ? solicitud.Muestras.Count
                : relaciones.Where(x => x.MuestraId.HasValue).Select(x => x.MuestraId).Distinct().Count();
            return new LineaRequest(analisisId, Math.Max(1, cantidad));
        }).ToArray();
        var lineas = await CrearLineasConPrecioVigente(lineasSolicitadas, [], db, ct);
        if (lineas.Error is not null) return lineas.Error;

        request ??= new CrearCotizacionRequest();
        Cotizacion cotizacion;
        try
        {
            cotizacion = new Cotizacion(
                solicitud.Id,
                solicitud.NumeroOrden,
                1,
                new DatosClienteCotizacion(
                    solicitud.FacturacionIdentificacion ?? solicitud.Cliente.Identificacion,
                    solicitud.FacturacionRazonSocial ?? solicitud.Cliente.RazonSocial,
                    solicitud.FacturacionDireccion ?? solicitud.Cliente.Direccion,
                    solicitud.FacturacionTelefono ?? solicitud.Cliente.Telefono,
                    solicitud.FacturacionCelular ?? solicitud.Cliente.Celular,
                    solicitud.FacturacionEmail ?? solicitud.Cliente.Email),
                lineas.Lineas!,
                request.Descuento,
                request.PorcentajeImpuesto,
                request.VigenteHasta,
                request.Observaciones);
        }
        catch (ArgumentException ex)
        {
            return ProblemaValidacion(ex.Message);
        }

        db.Cotizaciones.Add(cotizacion);
        auditoria.Registrar(new EventoAuditoriaNegocio(
            "Cotizacion",
            cotizacion.Id.ToString(),
            "COTIZACION_BORRADOR_CREADA",
            "OK",
            DespuesJson: JsonSerializer.Serialize(new { cotizacion.NumeroOrden, cotizacion.NumeroVersion, cotizacion.Total })));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { title = "No fue posible crear otra cotización V1 para la solicitud." });
        }

        response.Headers.ETag = Etag(cotizacion.Version);
        return Results.Created($"/api/v1/cotizaciones/{cotizacion.Id}", Respuesta(cotizacion));
    }

    private static async Task<IResult> Obtener(Guid id, HttpResponse response, AssayLabDbContext db, CancellationToken ct)
    {
        var cotizacion = await ConsultaCompleta(db).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (cotizacion is null) return Results.NotFound();
        response.Headers.ETag = Etag(cotizacion.Version);
        return Results.Ok(Respuesta(cotizacion));
    }

    private static async Task<IResult> ListarPorNumero(string numeroOrden, AssayLabDbContext db, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(numeroOrden)) return Results.Ok(Array.Empty<CotizacionRespuesta>());
        var cotizaciones = await ConsultaCompleta(db).AsNoTracking()
            .Where(x => x.NumeroOrden == numeroOrden.Trim())
            .OrderByDescending(x => x.NumeroVersion)
            .ToListAsync(ct);
        return Results.Ok(cotizaciones.Select(Respuesta).ToList());
    }

    private static async Task<IResult> Actualizar(
        Guid id,
        ActualizarCotizacionRequest? request,
        HttpRequest http,
        AssayLabDbContext db,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        var cotizacion = await ConsultaCompleta(db).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (cotizacion is null) return Results.NotFound();
        if (cotizacion.Estado != EstadoCotizacion.Borrador)
            return Results.Conflict(new { title = "Una cotización emitida es inmutable." });
        if (!TryIfMatch(http, cotizacion.Version, out var error))
        {
            http.HttpContext.Response.Headers.ETag = Etag(cotizacion.Version);
            return error!;
        }
        if (request is null || request.Lineas is null || request.Lineas.Count == 0)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["lineas"] = ["La cotización debe contener al menos una línea."] }, statusCode: 422);

        var entradas = await CrearLineasConPrecioVigente(request.Lineas, cotizacion.Lineas, db, ct);
        if (entradas.Error is not null) return entradas.Error;
        var antes = JsonSerializer.Serialize(new { cotizacion.Subtotal, cotizacion.Descuento, cotizacion.PorcentajeImpuesto, cotizacion.Impuesto, cotizacion.Total });
        try
        {
            cotizacion.Actualizar(entradas.Lineas!, request.Descuento, request.PorcentajeImpuesto, request.VigenteHasta, request.Observaciones);
            db.Entry(cotizacion).State = EntityState.Modified;
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "Cotizacion",
                cotizacion.Id.ToString(),
                "COTIZACION_BORRADOR_ACTUALIZADA",
                "OK",
                antes,
                JsonSerializer.Serialize(new { cotizacion.Subtotal, cotizacion.Descuento, cotizacion.PorcentajeImpuesto, cotizacion.Impuesto, cotizacion.Total })));
            await db.SaveChangesAsync(ct);
        }
        catch (ArgumentException ex)
        {
            return ProblemaValidacion(ex.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.StatusCode(StatusCodes.Status412PreconditionFailed);
        }

        http.HttpContext.Response.Headers.ETag = Etag(cotizacion.Version);
        return Results.Ok(Respuesta(cotizacion));
    }

    private static async Task<IResult> CrearNuevaVersion(
        Guid id,
        NuevaVersionRequest? request,
        HttpRequest http,
        HttpResponse response,
        AssayLabDbContext db,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Motivo))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["motivo"] = ["El motivo es obligatorio."] }, statusCode: 422);
        var motivo = request.Motivo.Trim();
        if (motivo.Length > 1000)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["motivo"] = ["El motivo admite hasta 1000 caracteres."] }, statusCode: 422);

        var clave = http.Headers["Idempotency-Key"].ToString().Trim();
        if (string.IsNullOrWhiteSpace(clave) || clave.Length > 128)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["Idempotency-Key"] = ["La cabecera es obligatoria y admite hasta 128 caracteres."] }, statusCode: 422);

        var existente = await ConsultaCompleta(db).AsNoTracking()
            .FirstOrDefaultAsync(x => x.CotizacionOrigenId == id && x.ClaveIdempotenciaNuevaVersion == clave, ct);
        if (existente is not null)
        {
            if (!string.Equals(existente.MotivoVersion, motivo, StringComparison.Ordinal))
                return Results.Conflict(new { title = "La clave de idempotencia ya fue utilizada con otra solicitud de versión." });
            response.Headers.ETag = Etag(existente.Version);
            return Results.Ok(Respuesta(existente));
        }

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            var origen = await ConsultaCompleta(db).FirstOrDefaultAsync(x => x.Id == id, ct);
            if (origen is null) return Results.NotFound();
            if (origen.Estado != EstadoCotizacion.Emitida)
                return Results.Conflict(new { title = "Solo una cotización emitida vigente puede originar una nueva versión." });
            var solicitud = await db.Solicitudes.AsNoTracking().SingleAsync(x => x.Id == origen.SolicitudId, ct);
            if (solicitud.Estado != EstadoSolicitud.Cotizada)
                return Results.Conflict(new { title = "El proceso ya fue aprobado o rechazado y no admite una nueva versión." });
            if (!TryIfMatch(http, origen.Version, out var error))
            {
                response.Headers.ETag = Etag(origen.Version);
                return error!;
            }
            if (await db.Cotizaciones.AnyAsync(x => x.SolicitudId == origen.SolicitudId && x.Estado == EstadoCotizacion.Borrador, ct))
                return Results.Conflict(new { title = "Ya existe una nueva versión en borrador para este proceso." });

            var numeroVersion = await db.Cotizaciones
                .Where(x => x.SolicitudId == origen.SolicitudId)
                .MaxAsync(x => x.NumeroVersion, ct) + 1;
            var nueva = Cotizacion.CrearNuevaVersion(origen, numeroVersion, motivo, clave);
            db.Cotizaciones.Add(nueva);
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "Cotizacion",
                nueva.Id.ToString(),
                "COTIZACION_NUEVA_VERSION_CREADA",
                "OK",
                DespuesJson: JsonSerializer.Serialize(new { nueva.NumeroOrden, nueva.NumeroVersion, nueva.CotizacionOrigenId, nueva.MotivoVersion })));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            response.Headers.ETag = Etag(nueva.Version);
            return Results.Created($"/api/v1/cotizaciones/{nueva.Id}", Respuesta(nueva));
        }
        catch (Exception ex) when (EsConflictoPersistencia(ex))
        {
            await transaccion.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            var repetida = await ConsultaCompleta(db).AsNoTracking()
                .FirstOrDefaultAsync(x => x.CotizacionOrigenId == id && x.ClaveIdempotenciaNuevaVersion == clave, ct);
            if (repetida is not null && string.Equals(repetida.MotivoVersion, motivo, StringComparison.Ordinal))
            {
                response.Headers.ETag = Etag(repetida.Version);
                return Results.Ok(Respuesta(repetida));
            }
            return Results.Conflict(new { title = "Otra operación creó primero la nueva versión de esta cotización." });
        }
    }

    private static async Task<IResult> Emitir(
        Guid id,
        HttpRequest http,
        HttpResponse response,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        IAuditoria auditoria,
        ServicioDocumentosCotizacion documentos,
        ServicioPortalCliente portal,
        ServicioNotificaciones notificaciones,
        CancellationToken ct)
    {
        var clave = http.Headers["Idempotency-Key"].ToString().Trim();
        if (string.IsNullOrWhiteSpace(clave) || clave.Length > 128)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["Idempotency-Key"] = ["La cabecera es obligatoria y admite hasta 128 caracteres."] }, statusCode: 422);
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            return Results.Unauthorized();

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var cotizacion = await ConsultaCompleta(db).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (cotizacion is null) return Results.NotFound();
        var solicitud = await db.Solicitudes.FirstAsync(x => x.Id == cotizacion.SolicitudId, ct);
        var recuperarDocumentoFaltante = false;
        if (cotizacion.Estado == EstadoCotizacion.Emitida)
        {
            if (!string.Equals(cotizacion.ClaveIdempotenciaEmision, clave, StringComparison.Ordinal))
                return Results.Conflict(new { title = "La cotización ya fue emitida con otra clave de idempotencia." });
            if (cotizacion.DocumentoId is not null)
            {
                try
                {
                    await portal.PrepararEmisionAsync(cotizacion, solicitud.ClienteId, ct);
                    await db.SaveChangesAsync(ct);
                    await transaccion.CommitAsync(ct);
                    response.Headers.ETag = Etag(cotizacion.Version);
                    return Results.Ok(Respuesta(cotizacion));
                }
                catch (ConflictoCuentaPortalException ex)
                {
                    await transaccion.RollbackAsync(ct);
                    await RegistrarConflictoPortalAsync(db, auditoria, cotizacion.Id, ct);
                    return Results.Conflict(new { title = ex.Message });
                }
            }
            recuperarDocumentoFaltante = true;
        }
        if (cotizacion.Estado == EstadoCotizacion.Reemplazada)
            return Results.Conflict(new { title = "Una cotización reemplazada es inmutable y no puede volver a emitirse." });
        if (!recuperarDocumentoFaltante && !TryIfMatch(http, cotizacion.Version, out var error))
        {
            response.Headers.ETag = Etag(cotizacion.Version);
            return error!;
        }
        ArchivoDocumento? documentoGuardado = null;
        var confirmado = false;
        try
        {
            await portal.PrepararEmisionAsync(cotizacion, solicitud.ClienteId, ct);
            if (recuperarDocumentoFaltante)
            {
                documentoGuardado = await documentos.GenerarYGuardarAsync(cotizacion, ct);
                auditoria.Registrar(new EventoAuditoriaNegocio(
                    "Cotizacion",
                    cotizacion.Id.ToString(),
                    "DOCUMENTO_COTIZACION_RECUPERADO",
                    "OK"));
                await db.SaveChangesAsync(ct);
                await transaccion.CommitAsync(ct);
                confirmado = true;
                response.Headers.ETag = Etag(cotizacion.Version);
                return Results.Ok(Respuesta(cotizacion));
            }

            var anteriorVigente = await db.Cotizaciones
                .FirstOrDefaultAsync(x => x.SolicitudId == cotizacion.SolicitudId && x.Id != cotizacion.Id && x.Estado == EstadoCotizacion.Emitida, ct);
            if (anteriorVigente is not null)
            {
                anteriorVigente.MarcarReemplazada();
                auditoria.Registrar(new EventoAuditoriaNegocio(
                    "Cotizacion",
                    anteriorVigente.Id.ToString(),
                    "COTIZACION_REEMPLAZADA",
                    "OK",
                    DespuesJson: JsonSerializer.Serialize(new { anteriorVigente.NumeroOrden, anteriorVigente.NumeroVersion, ReemplazadaPorId = cotizacion.Id })));
                await db.SaveChangesAsync(ct);
            }
            cotizacion.Emitir(clave, usuarioId, DateTime.UtcNow);
            documentoGuardado = await documentos.GenerarYGuardarAsync(cotizacion, ct);
            solicitud.MarcarCotizada();
            await notificaciones.PublicarParaRolesAsync(
                ["ADMIN", "SECRETARIA", "DIRECCION_TECNICA"],
                "COTIZACION_ENVIADA",
                "Cotización enviada",
                $"La cotización {cotizacion.NumeroOrden} V{cotizacion.NumeroVersion} fue emitida al cliente.",
                "Cotizacion",
                cotizacion.Id.ToString(),
                ct);
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "Cotizacion",
                cotizacion.Id.ToString(),
                "COTIZACION_EMITIDA",
                "OK",
                DespuesJson: JsonSerializer.Serialize(new { cotizacion.NumeroOrden, cotizacion.NumeroVersion, cotizacion.Total })));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            confirmado = true;
        }
        catch (ConflictoCuentaPortalException ex)
        {
            await transaccion.RollbackAsync(ct);
            await RegistrarConflictoPortalAsync(db, auditoria, cotizacion.Id, ct);
            return Results.Conflict(new { title = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            await transaccion.RollbackAsync(ct);
            return Results.Conflict(new { title = ex.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaccion.RollbackAsync(ct);
            return Results.StatusCode(StatusCodes.Status412PreconditionFailed);
        }
        catch (Exception ex) when (EsConflictoPersistencia(ex))
        {
            await transaccion.RollbackAsync(ct);
            return Results.Conflict(new { title = "Otra operación modificó la versión vigente de esta cotización." });
        }
        finally
        {
            if (!confirmado && documentoGuardado is not null)
                await documentos.EliminarSiExisteAsync(documentoGuardado, CancellationToken.None);
        }

        response.Headers.ETag = Etag(cotizacion.Version);
        return Results.Ok(Respuesta(cotizacion));
    }

    private static async Task RegistrarConflictoPortalAsync(
        AssayLabDbContext db,
        IAuditoria auditoria,
        Guid cotizacionId,
        CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        auditoria.Registrar(new EventoAuditoriaNegocio(
            "Cotizacion",
            cotizacionId.ToString(),
            "CUENTA_PORTAL_PREPARADA",
            "RECHAZADO",
            DespuesJson: "{\"motivo\":\"conflicto_cuenta\"}"));
        await db.SaveChangesAsync(ct);
    }

    private static async Task<(IReadOnlyList<LineaCotizacionEntrada>? Lineas, IResult? Error)> CrearLineasConPrecioVigente(
        IReadOnlyCollection<LineaRequest> solicitudes,
        IEnumerable<CotizacionLinea> existentes,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (solicitudes.Count == 0 || solicitudes.Any(x => x.AnalisisId == Guid.Empty || x.Cantidad <= 0m) || solicitudes.Select(x => x.AnalisisId).Distinct().Count() != solicitudes.Count)
            return (null, Results.ValidationProblem(new Dictionary<string, string[]> { ["lineas"] = ["Los análisis deben ser únicos y las cantidades mayores que cero."] }, statusCode: 422));

        var ids = solicitudes.Select(x => x.AnalisisId).ToArray();
        var dia = DateOnly.FromDateTime(DateTime.UtcNow);
        var catalogo = await db.Analisis.AsNoTracking()
            .Where(x => ids.Contains(x.Id) && x.Activo)
            .Select(x => new
            {
                x.Id,
                x.Codigo,
                Descripcion = x.Nombre,
                x.MetodoNorma,
                x.Unidad,
                Precio = x.Precios
                    .Where(p => p.ListaPrecio.Activa && p.ListaPrecio.VigenteDesde <= dia && (p.ListaPrecio.VigenteHasta == null || p.ListaPrecio.VigenteHasta >= dia))
                    .Select(p => (decimal?)p.Precio)
                    .FirstOrDefault(),
            })
            .ToDictionaryAsync(x => x.Id, ct);
        if (catalogo.Count != ids.Length)
            return (null, Results.UnprocessableEntity(new { title = "Existe un análisis inexistente o inactivo." }));

        var congeladas = existentes.ToDictionary(x => x.AnalisisId);
        var lineas = new List<LineaCotizacionEntrada>(solicitudes.Count);
        foreach (var solicitud in solicitudes)
        {
            var analisis = catalogo[solicitud.AnalisisId];
            if (congeladas.TryGetValue(solicitud.AnalisisId, out var congelada))
            {
                lineas.Add(new LineaCotizacionEntrada(
                    congelada.AnalisisId,
                    congelada.Codigo,
                    congelada.Descripcion,
                    congelada.MetodoNorma,
                    congelada.Unidad,
                    solicitud.Cantidad,
                    congelada.PrecioUnitario));
                continue;
            }
            if (analisis.Precio is null)
                return (null, Results.UnprocessableEntity(new { title = $"El análisis {analisis.Codigo} no tiene precio vigente." }));
            lineas.Add(new LineaCotizacionEntrada(
                analisis.Id,
                analisis.Codigo,
                analisis.Descripcion,
                analisis.MetodoNorma,
                analisis.Unidad,
                solicitud.Cantidad,
                analisis.Precio.Value));
        }
        return (lineas, null);
    }

    private static IQueryable<Cotizacion> ConsultaCompleta(AssayLabDbContext db) =>
        db.Cotizaciones.Include(x => x.Lineas).AsSplitQuery();

    private static IResult ProblemaValidacion(string mensaje) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["cotizacion"] = [mensaje] }, statusCode: 422);

    private static bool TryIfMatch(HttpRequest request, uint version, out IResult? error)
    {
        error = null;
        var raw = request.Headers.IfMatch.ToString().Trim();
        raw = raw.StartsWith("W/", StringComparison.OrdinalIgnoreCase) ? raw[2..] : raw;
        raw = raw.Trim('"');
        if (!uint.TryParse(raw, out var recibido) || recibido != version)
        {
            error = Results.StatusCode(StatusCodes.Status412PreconditionFailed);
            return false;
        }
        return true;
    }

    private static string Etag(uint version) => $"\"{version}\"";

    private static CotizacionRespuesta Respuesta(Cotizacion x) => new(
        x.Id,
        x.SolicitudId,
        x.NumeroOrden,
        x.NumeroVersion,
        x.Estado,
        new ClienteCotizacionRespuesta(x.ClienteIdentificacion, x.ClienteRazonSocial, x.ClienteDireccion, x.ClienteTelefono, x.ClienteCelular, x.ClienteEmail),
        x.Lineas.OrderBy(l => l.Codigo).Select(l => new LineaCotizacionRespuesta(l.Id, l.AnalisisId, l.Codigo, l.Descripcion, l.MetodoNorma, l.Unidad, l.Cantidad, l.PrecioUnitario, l.Subtotal)).ToList(),
        x.Subtotal,
        x.Descuento,
        x.PorcentajeImpuesto,
        x.Impuesto,
        x.Total,
        x.VigenteHasta,
        x.Observaciones,
        x.EmitidaEn,
        x.EmitidaPor,
        x.CotizacionOrigenId,
        x.MotivoVersion,
        x.DocumentoId,
        x.Version);

    private static bool EsConflictoPersistencia(Exception ex)
    {
        if (ex is PostgresException postgres && postgres.SqlState is PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.SerializationFailure)
            return true;
        return ex.InnerException is not null && EsConflictoPersistencia(ex.InnerException);
    }

    public sealed record CrearCotizacionRequest(decimal Descuento = 0m, decimal PorcentajeImpuesto = 0m, DateOnly? VigenteHasta = null, string? Observaciones = null);
    public sealed record LineaRequest(Guid AnalisisId, decimal Cantidad);
    public sealed record ActualizarCotizacionRequest(IReadOnlyList<LineaRequest> Lineas, decimal Descuento = 0m, decimal PorcentajeImpuesto = 0m, DateOnly? VigenteHasta = null, string? Observaciones = null);
    public sealed record NuevaVersionRequest(string Motivo);
    public sealed record ClienteCotizacionRespuesta(string Identificacion, string RazonSocial, string? Direccion, string? Telefono, string? Celular, string? Email);
    public sealed record LineaCotizacionRespuesta(Guid Id, Guid AnalisisId, string Codigo, string Descripcion, string? MetodoNorma, string? Unidad, decimal Cantidad, decimal PrecioUnitario, decimal Subtotal);
    public sealed record CotizacionRespuesta(Guid Id, Guid SolicitudId, string NumeroOrden, int NumeroVersion, EstadoCotizacion Estado, ClienteCotizacionRespuesta Cliente, IReadOnlyList<LineaCotizacionRespuesta> Lineas, decimal Subtotal, decimal Descuento, decimal PorcentajeImpuesto, decimal Impuesto, decimal Total, DateOnly? VigenteHasta, string? Observaciones, DateTime? EmitidaEn, Guid? EmitidaPor, Guid? CotizacionOrigenId, string? MotivoVersion, Guid? DocumentoId, uint Version);
}
