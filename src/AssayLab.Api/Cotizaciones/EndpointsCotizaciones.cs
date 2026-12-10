using System.Data;
using System.Security.Claims;
using System.Text.Json;
using AssayLab.Api.Documentos;
using AssayLab.Api.Notificaciones;
using AssayLab.Api.Portal;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Documentos;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AssayLab.Api.Cotizaciones;

public static partial class EndpointsCotizaciones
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
        cotizaciones.MapGet("/preparacion-oficial", PlanPreparacionOficial)
            .RequireAuthorization(Permisos.CotizacionEmitir, Permisos.FormulasGestionar, Permisos.PlantillasGestionar)
            .WithName("PlanPreparacionCotizacionesOficiales").Produces<IReadOnlyList<PreparacionOficialEntrada>>();
        cotizaciones.MapPost("/preparacion-oficial", PrepararCotizacionesOficiales)
            .RequireAuthorization(Permisos.CotizacionEmitir, Permisos.FormulasGestionar, Permisos.PlantillasGestionar)
            .WithName("PrepararCotizacionesOficiales").Produces<PreparacionOficialRespuesta>();
        cotizaciones.MapPost("/servicios/tabla-nutricional", PrepararTablaNutricional)
            .RequireAuthorization(Permisos.FormulasGestionar, Permisos.CatalogoGestionar, Permisos.PreciosGestionar)
            .WithName("PrepararServicioTablaNutricional")
            .WithSummary("Prepara de forma idempotente TN, USD 5 sin IVA y fórmula comercial sin ensayo.");
        cotizaciones.MapGet("/formulas/{analisisId:guid}", FormulasDisponibles)
            .RequireAuthorization(Permisos.CotizacionEmitir).WithName("FormulasParaCotizacion")
            .Produces<IReadOnlyList<FormulaCotizacionRespuesta>>();
        cotizaciones.MapGet("/{id:guid}/datos-documento", ObtenerDatosDocumento)
            .RequireAuthorization(Permisos.CotizacionEmitir).WithName("DatosDocumentoCotizacion")
            .Produces<DatosCotizacionRespuesta>().Produces(404);
        cotizaciones.MapPut("/{id:guid}/datos-documento", GuardarDatosDocumento)
            .RequireAuthorization(Permisos.CotizacionEmitir).WithName("CompletarDatosCotizacion")
            .Produces<DatosCotizacionRespuesta>().Produces(412).Produces(409).ProducesValidationProblem(422);
        cotizaciones.MapGet("/{id:guid}/vista-previa", VistaPrevia)
            .RequireAuthorization(Permisos.CotizacionEmitir).WithName("VistaPreviaInternaCotizacion")
            .Produces(200, contentType: "application/pdf");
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
            cotizacion.CompletarDatos(DatosDesdeSolicitud(solicitud),
                await NumeroDocumental(solicitud.Id, solicitud.NumeroOrden, db, ct), DateTime.UtcNow);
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
        return Results.Ok(Respuesta(cotizacion) with
        {
            NumeroDocumento = cotizacion.NumeroDocumento
            ?? await NumeroDocumental(cotizacion.SolicitudId, cotizacion.NumeroOrden, db, ct)
        });
    }

    private static async Task<IResult> ListarPorNumero(string numeroOrden, AssayLabDbContext db, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(numeroOrden)) return Results.Ok(Array.Empty<CotizacionRespuesta>());
        var cotizaciones = await ConsultaCompleta(db).AsNoTracking()
            .Where(x => x.NumeroOrden == numeroOrden.Trim())
            .OrderByDescending(x => x.NumeroVersion)
            .ToListAsync(ct);
        var solicitudId = cotizaciones.FirstOrDefault()?.SolicitudId;
        var visible = solicitudId is Guid sid ? await NumeroDocumental(sid, numeroOrden, db, ct) : numeroOrden;
        return Results.Ok(cotizaciones.Select(c => Respuesta(c) with { NumeroDocumento = c.NumeroDocumento ?? visible }).ToList());
    }

    private static async Task<IResult> Actualizar(
        Guid id,
        ActualizarCotizacionRequest? request,
        HttpRequest http,
        AssayLabDbContext db,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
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

        var entradas = await CrearLineasConPrecioVigente(request.Lineas, cotizacion.Lineas, db, ct, request.ActualizarPrecios);
        if (entradas.Error is not null) return entradas.Error;
        var antes = JsonSerializer.Serialize(new { cotizacion.Subtotal, cotizacion.Descuento, cotizacion.PorcentajeImpuesto, cotizacion.Impuesto, cotizacion.Total });
        try
        {
            cotizacion.Actualizar(entradas.Lineas!, request.Descuento, request.PorcentajeImpuesto, request.VigenteHasta, request.Observaciones);
            if (request.ActualizarPrecios && cotizacion.DatosDocumento is { } datos)
                cotizacion.CompletarDatos(datos with { PreciosPendientes = null },
                    cotizacion.NumeroDocumento ?? cotizacion.NumeroOrden, DateTime.UtcNow);
            var solicitud = await db.Solicitudes.Include(s => s.AnalisisSolicitados).Include(s => s.Muestras)
                .SingleAsync(s => s.Id == cotizacion.SolicitudId, ct);
            if (solicitud.Estado is EstadoSolicitud.SolicitudAprobada or EstadoSolicitud.Cotizada)
                solicitud.VerificarAnalisisDesdeCotizacion(entradas.Lineas!.Where(l =>
                    !ProductoTablaNutricional.EsSoloCotizacion(l.Codigo, l.SoloCotizacion)).Select(l => l.AnalisisId).ToArray());
            db.Entry(cotizacion).State = EntityState.Modified;
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "Cotizacion",
                cotizacion.Id.ToString(),
                "COTIZACION_BORRADOR_ACTUALIZADA",
                "OK",
                antes,
                JsonSerializer.Serialize(new { cotizacion.Subtotal, cotizacion.Descuento, cotizacion.PorcentajeImpuesto, cotizacion.Impuesto, cotizacion.Total })));
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (ArgumentException ex)
        {
            return ProblemaValidacion(ex.Message);
        }
        catch (InvalidOperationException ex) { return Results.Conflict(new { title = ex.Message }); }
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
            if (solicitud.Estado == EstadoSolicitud.CerradaRechazada)
                return Results.Conflict(new { title = "Un proceso rechazado no admite nueva cotización." });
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
            nueva.CompletarDatos(origen.DatosDocumento ?? DatosDesdeSolicitud(solicitud),
                await NumeroDocumental(solicitud.Id, solicitud.NumeroOrden, db, ct), DateTime.UtcNow);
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
        var correccionDocumental = cotizacion.CotizacionOrigenId is not null
            && solicitud.Estado is EstadoSolicitud.Aprobada or EstadoSolicitud.Pagada or EstadoSolicitud.EnAnalisis
                or EstadoSolicitud.EnInforme or EstadoSolicitud.Finalizada;
        if (cotizacion.Estado == EstadoCotizacion.Borrador)
        {
            if (solicitud.Estado is not (EstadoSolicitud.SolicitudAprobada or EstadoSolicitud.Cotizada) && !correccionDocumental)
                return Results.Conflict(new { title = "El estado del proceso no admite emitir esta cotización." });
            if (cotizacion.DatosDocumento is null || cotizacion.Lineas.Any(l => l.FormulaVersionId is null || string.IsNullOrWhiteSpace(l.MetodoNorma)))
                return Results.UnprocessableEntity(new { title = "Completa los datos y selecciona una fórmula documentada para cada producto antes de emitir." });
            if (cotizacion.DatosDocumento.PreciosPendientes is { Count: > 0 })
                return Results.UnprocessableEntity(new { title = "Hay productos sin precio verificado. Configúralos en Catálogo y precios y guarda el borrador tomando los precios vigentes." });
        }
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
            // Una corrección documental de un expediente avanzado no reabre
            // decisiones comerciales, pagos, OT ni informes ya conservados.
            if (!correccionDocumental) solicitud.MarcarCotizada();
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
                DespuesJson: JsonSerializer.Serialize(new { cotizacion.NumeroOrden, cotizacion.NumeroVersion, cotizacion.Total, CorreccionDocumental = correccionDocumental })));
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
        CancellationToken ct,
        bool actualizarPrecios = false)
    {
        if (solicitudes.Count is 0 or > 200 || solicitudes.Any(x => x.AnalisisId == Guid.Empty || x.Cantidad <= 0m) || solicitudes.Select(x => x.AnalisisId).Distinct().Count() != solicitudes.Count)
            return (null, Results.ValidationProblem(new Dictionary<string, string[]> { ["lineas"] = ["Los análisis deben ser únicos y las cantidades mayores que cero."] }, statusCode: 422));

        var ids = solicitudes.Select(x => x.AnalisisId).ToArray();
        var congeladas = existentes.ToDictionary(x => x.AnalisisId);
        var idsCongelados = congeladas.Keys.ToArray();
        var dia = DateOnly.FromDateTime(DateTime.UtcNow);
        var catalogo = await db.Analisis.AsNoTracking()
            .Where(x => ids.Contains(x.Id) && (x.Activo || (!actualizarPrecios && idsCongelados.Contains(x.Id))))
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

        var formulas = await db.FormulasVersion.AsNoTracking()
            .Where(x => ids.Contains(x.AnalisisId) && x.Estado == EstadoFormula.Activa)
            .ToListAsync(ct);
        var lineas = new List<LineaCotizacionEntrada>(solicitudes.Count);
        foreach (var solicitud in solicitudes)
        {
            var analisis = catalogo[solicitud.AnalisisId];
            congeladas.TryGetValue(solicitud.AnalisisId, out var congelada);
            var formula = solicitud.FormulaVersionId is Guid fid
                ? formulas.SingleOrDefault(f => f.Id == fid && f.AnalisisId == solicitud.AnalisisId)
                : null;
            if (formula is not null && string.IsNullOrWhiteSpace(formula.MetodoNorma))
                return (null, Results.UnprocessableEntity(new { title = "La fórmula seleccionada no tiene método documentado. Crea una nueva versión en Fórmulas." }));
            if (solicitud.FormulaVersionId is not null && formula is null
                && congelada?.FormulaVersionId != solicitud.FormulaVersionId)
                return (null, Results.UnprocessableEntity(new { title = "La fórmula seleccionada no pertenece al producto o no está activa." }));
            if (congelada is not null && (solicitud.FormulaVersionId is null || congelada.FormulaVersionId == solicitud.FormulaVersionId))
            {
                if (actualizarPrecios && analisis.Precio is null)
                    return (null, Results.UnprocessableEntity(new { title = $"El producto {analisis.Codigo} no tiene precio vigente." }));
                lineas.Add(new LineaCotizacionEntrada(
                    congelada.AnalisisId,
                    congelada.Codigo,
                    congelada.Descripcion,
                    congelada.MetodoNorma,
                    congelada.Unidad,
                    solicitud.Cantidad,
                    actualizarPrecios ? analisis.Precio!.Value : congelada.PrecioUnitario, congelada.FormulaVersionId, congelada.LimiteCuantificacion,
                    congelada.SoloCotizacion, congelada.Grupo));
                continue;
            }
            if (analisis.Precio is null && (congelada is null || actualizarPrecios))
                return (null, Results.UnprocessableEntity(new { title = $"El análisis {analisis.Codigo} no tiene precio vigente." }));
            lineas.Add(new LineaCotizacionEntrada(
                analisis.Id,
                analisis.Codigo,
                formula?.Nombre ?? analisis.Descripcion,
                formula?.MetodoNorma ?? analisis.MetodoNorma,
                formula?.UnidadResultado ?? analisis.Unidad,
                solicitud.Cantidad,
                actualizarPrecios ? analisis.Precio!.Value : congelada?.PrecioUnitario ?? analisis.Precio!.Value, formula?.Id,
                formula?.LimiteCuantificacion, formula?.SoloCotizacion ?? false,
                GeneradorPdfCotizacionQuest.EsMetal(analisis.Codigo, analisis.Descripcion)
                    ? "METALES PESADOS" : "ANÁLISIS PARA TABLA NUTRICIONAL"));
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
        x.Lineas.OrderBy(l => l.Orden).ThenBy(l => l.Codigo).Select(l => new LineaCotizacionRespuesta(l.Id, l.AnalisisId, l.Codigo, l.Descripcion, l.MetodoNorma, l.Unidad, l.Cantidad, l.PrecioUnitario, l.Subtotal, l.FormulaVersionId, l.LimiteCuantificacion, l.SoloCotizacion, l.Grupo)).ToList(),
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
        x.Version, x.NumeroDocumento ?? x.NumeroOrden, x.DatosModificadosEn, x.DatosDocumento?.PreciosPendientes);

    private static bool EsConflictoPersistencia(Exception ex)
    {
        if (ex is PostgresException postgres && postgres.SqlState is PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.SerializationFailure)
            return true;
        return ex.InnerException is not null && EsConflictoPersistencia(ex.InnerException);
    }

    public sealed record CrearCotizacionRequest(decimal Descuento = 0m, decimal PorcentajeImpuesto = 0m, DateOnly? VigenteHasta = null, string? Observaciones = null);
    public sealed record LineaRequest(Guid AnalisisId, decimal Cantidad, Guid? FormulaVersionId = null);
    public sealed record ActualizarCotizacionRequest(IReadOnlyList<LineaRequest> Lineas, decimal Descuento = 0m, decimal PorcentajeImpuesto = 0m, DateOnly? VigenteHasta = null, string? Observaciones = null, bool ActualizarPrecios = false);
    public sealed record NuevaVersionRequest(string Motivo);
    public sealed record ClienteCotizacionRespuesta(string Identificacion, string RazonSocial, string? Direccion, string? Telefono, string? Celular, string? Email);
    public sealed record LineaCotizacionRespuesta(Guid Id, Guid AnalisisId, string Codigo, string Descripcion, string? MetodoNorma, string? Unidad, decimal Cantidad, decimal PrecioUnitario, decimal Subtotal, Guid? FormulaVersionId = null, string? LimiteCuantificacion = null, bool SoloCotizacion = false, string? Grupo = null);
    public sealed record CotizacionRespuesta(Guid Id, Guid SolicitudId, string NumeroOrden, int NumeroVersion, EstadoCotizacion Estado, ClienteCotizacionRespuesta Cliente, IReadOnlyList<LineaCotizacionRespuesta> Lineas, decimal Subtotal, decimal Descuento, decimal PorcentajeImpuesto, decimal Impuesto, decimal Total, DateOnly? VigenteHasta, string? Observaciones, DateTime? EmitidaEn, Guid? EmitidaPor, Guid? CotizacionOrigenId, string? MotivoVersion, Guid? DocumentoId, uint Version, string? NumeroDocumento = null, DateTime? DatosModificadosEn = null, IReadOnlyList<Guid>? PreciosPendientes = null);
}
