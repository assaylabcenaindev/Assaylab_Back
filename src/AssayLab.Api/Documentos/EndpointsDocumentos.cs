using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Infrastructure.Documentos;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Documentos;

public static class EndpointsDocumentos
{
    public static IEndpointRouteBuilder MapearDocumentos(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/solicitudes/{id:guid}/documento", async (Guid id, ClaimsPrincipal principal,
            ServicioDocumentosSolicitud servicio, IAuditoria auditoria, AssayLabDbContext db, CancellationToken ct) =>
        {
            if (!ObtenerUsuarioId(principal, out var usuario)) return Results.Unauthorized();
            try
            {
                var resultado = await servicio.ObtenerAsync(id, usuario, ct);
                if (resultado is null) return Results.NotFound();
                auditoria.Registrar(new EventoAuditoriaNegocio("Solicitud", id.ToString(), "DOCUMENTO_SOLICITUD_CONSULTADO", "OK"));
                await db.SaveChangesAsync(ct);
                return Results.File(resultado.Value.Contenido, "application/pdf", resultado.Value.Archivo.Nombre);
            }
            catch (InvalidOperationException ex) { return Results.Conflict(new { title = ex.Message }); }
            catch (InvalidDataException) { return Results.Conflict(new { title = "El documento no superó la verificación de integridad." }); }
        }).RequireAuthorization(Permisos.SolicitudConsultar).WithTags("Documentos").WithName("DescargarDocumentoSolicitud")
          .Produces(StatusCodes.Status200OK, contentType: "application/pdf").Produces(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);

        app.MapGet("/api/v1/cotizaciones/{id:guid}/documento", DescargarCotizacion)
            .RequireAuthorization(Permisos.CotizacionEmitir)
            .WithTags("Documentos")
            .WithName("DescargarDocumentoCotizacion")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        app.MapGet("/api/v1/ot/{id:guid}/documento", DescargarOrdenTrabajo)
            .RequireAuthorization(Permisos.OtBandeja)
            .WithTags("Documentos")
            .WithName("DescargarDocumentoOrdenTrabajo")
            .WithSummary("Descarga el documento inmutable de una orden de trabajo sin información comercial.")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var plantillas = app.MapGroup("/api/v1/plantillas-documento")
            .RequireAuthorization(Permisos.PlantillasGestionar)
            .WithTags("Documentos");
        plantillas.MapGet("", ListarPlantillas)
            .WithName("ListarPlantillasDocumento")
            .Produces<IReadOnlyList<PlantillaDocumentoRespuesta>>();
        plantillas.MapGet("/modelo-cotizacion-oficial", () => Results.Ok(new { configuracionJson = ModeloCotizacionOficial.Json() }))
            .WithName("ModeloCotizacionOficial")
            .WithSummary("Carga los textos base del PDF aportado, sin guardar ni activar una plantilla.");
        plantillas.MapPost("", CrearPlantilla)
            .WithName("CrearPlantillaDocumento")
            .Accepts<CrearPlantillaDocumentoRequest>("application/json")
            .Produces<PlantillaDocumentoRespuesta>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status409Conflict);
        plantillas.MapPost("/vista-previa", VistaPreviaPlantilla)
            .WithName("VistaPreviaPlantillaDocumento")
            .Accepts<CrearPlantillaDocumentoRequest>("application/json")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status409Conflict);
        plantillas.MapPost("/{id:guid}/activar", ActivarPlantilla)
            .WithName("ActivarPlantillaDocumento")
            .Produces<PlantillaDocumentoRespuesta>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> ListarReferencias(AssayLabDbContext db, CancellationToken ct)
    {
        var documentos = await db.DocumentosReferencia.AsNoTracking()
            .Join(db.ArchivosDocumento.AsNoTracking(), documento => documento.ArchivoId, archivo => archivo.Id,
                (documento, archivo) => new DocumentoReferenciaRespuesta(
                    documento.Id, documento.Titulo, documento.Tipo, documento.Observaciones, documento.OrdenTrabajoId,
                    archivo.Nombre, archivo.TipoContenido, archivo.TamanoBytes, documento.CreadoEn, documento.ActualizadoEn))
            .OrderByDescending(x => x.CreadoEn)
            .ToListAsync(ct);
        return Results.Ok(documentos);
    }

    private static async Task<IResult> CargarReferencias(
        IFormFileCollection archivos,
        TipoDocumentoReferencia tipo,
        string? observaciones,
        Guid? ordenTrabajoId,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        ServicioArchivosDocumento almacenamiento,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        if (archivos.Count == 0) return Results.ValidationProblem(new Dictionary<string, string[]> { ["archivos"] = ["Selecciona al menos un archivo."] }, statusCode: 422);
        if (ordenTrabajoId is not null && !await db.OrdenesTrabajo.AnyAsync(x => x.Id == ordenTrabajoId, ct))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["ordenTrabajoId"] = ["La orden de trabajo indicada no existe."] }, statusCode: 422);

        const long maximoBytes = 25L * 1024 * 1024;
        foreach (var archivoSubido in archivos)
        {
            if (archivoSubido.Length is <= 0 or > maximoBytes)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["archivos"] = ["Cada archivo debe tener entre 1 byte y 25 MB."] }, statusCode: 422);
            if (TipoContenidoPermitido(Path.GetExtension(archivoSubido.FileName).ToLowerInvariant()) is null)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["archivos"] = ["Solo se aceptan PDF, XLS y XLSX."] }, statusCode: 422);
        }
        var creados = new List<(DocumentoReferencia Documento, ArchivoDocumento Archivo)>();
        try
        {
            foreach (var archivoSubido in archivos)
            {
                var extension = Path.GetExtension(archivoSubido.FileName).ToLowerInvariant();
                var tipoContenido = TipoContenidoPermitido(extension)!;

                await using var origen = archivoSubido.OpenReadStream();
                await using var buffer = new MemoryStream();
                await origen.CopyToAsync(buffer, ct);
                var contenido = buffer.ToArray();
                var documento = new DocumentoReferencia(usuarioId, TituloDesdeNombre(archivoSubido.FileName), tipo, observaciones, ordenTrabajoId);
                var archivo = new ArchivoDocumento(
                    CategoriaDocumento.Referencia, nameof(DocumentoReferencia), documento.Id, usuarioId, null,
                    NombreSeguro(archivoSubido.FileName, extension), tipoContenido,
                    $"referencias/{documento.Id:N}/{Guid.CreateVersion7():N}{extension}",
                    Convert.ToHexStringLower(SHA256.HashData(contenido)), contenido.LongLength);
                documento.AsociarArchivo(archivo.Id);
                await almacenamiento.GuardarAsync(archivo.RutaRelativa, contenido, ct);
                db.DocumentosReferencia.Add(documento);
                db.ArchivosDocumento.Add(archivo);
                creados.Add((documento, archivo));
                auditoria.Registrar(new EventoAuditoriaNegocio("DocumentoReferencia", documento.Id.ToString(), "DOCUMENTO_REFERENCIA_CARGADO", "OK"));
            }
            await db.SaveChangesAsync(ct);
            return Results.Created("/api/v1/documentos-referencia", creados.Select(x => Respuesta(x.Documento, x.Archivo)).ToArray());
        }
        catch (ArgumentException ex)
        {
            foreach (var (_, archivo) in creados) await almacenamiento.EliminarSiExisteAsync(archivo, ct);
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["documento"] = [ex.Message] }, statusCode: 422);
        }
        catch
        {
            foreach (var (_, archivo) in creados) await almacenamiento.EliminarSiExisteAsync(archivo, ct);
            throw;
        }
    }

    private static async Task<IResult> ActualizarReferencia(
        Guid id,
        ActualizarDocumentoReferenciaRequest request,
        AssayLabDbContext db,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        var documento = await db.DocumentosReferencia.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (documento is null) return Results.NotFound();
        if (request.OrdenTrabajoId is not null && !await db.OrdenesTrabajo.AnyAsync(x => x.Id == request.OrdenTrabajoId, ct))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["ordenTrabajoId"] = ["La orden de trabajo indicada no existe."] }, statusCode: 422);
        try
        {
            documento.ActualizarInformacion(request.Titulo, request.Tipo, request.Observaciones, request.OrdenTrabajoId);
            auditoria.Registrar(new EventoAuditoriaNegocio("DocumentoReferencia", id.ToString(), "DOCUMENTO_REFERENCIA_EDITADO", "OK"));
            await db.SaveChangesAsync(ct);
            var archivo = await db.ArchivosDocumento.AsNoTracking().SingleAsync(x => x.Id == documento.ArchivoId, ct);
            return Results.Ok(Respuesta(documento, archivo));
        }
        catch (ArgumentException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["documento"] = [ex.Message] }, statusCode: 422);
        }
    }

    private static async Task<IResult> DescargarReferencia(Guid id, AssayLabDbContext db, ServicioArchivosDocumento documentos, CancellationToken ct)
    {
        var archivoId = await db.DocumentosReferencia.AsNoTracking().Where(x => x.Id == id).Select(x => x.ArchivoId).SingleOrDefaultAsync(ct);
        if (archivoId is null) return Results.NotFound();
        try
        {
            var resultado = await documentos.LeerVerificadoAsync(archivoId.Value, ct);
            return resultado is null ? Results.NotFound() : Results.File(resultado.Value.Contenido, resultado.Value.Archivo.TipoContenido, resultado.Value.Archivo.Nombre, enableRangeProcessing: false);
        }
        catch (InvalidDataException)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "El documento no superó la verificación de integridad.");
        }
    }

    private static DocumentoReferenciaRespuesta Respuesta(DocumentoReferencia documento, ArchivoDocumento archivo) =>
        new(documento.Id, documento.Titulo, documento.Tipo, documento.Observaciones, documento.OrdenTrabajoId,
            archivo.Nombre, archivo.TipoContenido, archivo.TamanoBytes, documento.CreadoEn, documento.ActualizadoEn);

    private static bool ObtenerUsuarioId(ClaimsPrincipal principal, out Guid usuarioId) => Guid.TryParse(
        principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out usuarioId);

    private static string? TipoContenidoPermitido(string extension) => extension switch
    {
        ".pdf" => "application/pdf",
        ".xls" => "application/vnd.ms-excel",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        _ => null,
    };

    private static string TituloDesdeNombre(string nombre) => Path.GetFileNameWithoutExtension(nombre).Replace('_', ' ').Trim();
    private static string NombreSeguro(string nombre, string extension) => string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(nombre)) ? $"documento{extension}" : Path.GetFileName(nombre);

    private static async Task<IResult> VistaPreviaPlantilla(
        CrearPlantillaDocumentoRequest? request,
        IGeneradorPdfCotizacion generadorCotizacion,
        IGeneradorPdfOrdenTrabajo generadorOrdenTrabajo,
        IGeneradorPdfInformeResultados generadorInforme,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.ConfiguracionJson))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["plantilla"] = ["La configuración es obligatoria."] }, statusCode: 422);
        try
        {
            var identidad = IdentidadPlantillaInstitucional.Normalizar(request.Tipo, request.Nombre, request.ConfiguracionJson);
            ValidarConfiguracion(request.Tipo, identidad.ConfiguracionJson, generadorCotizacion, generadorOrdenTrabajo, generadorInforme);
            var plantilla = new PlantillaDocumento(
                request.Tipo,
                1,
                string.IsNullOrWhiteSpace(identidad.Nombre) ? "Vista previa" : identidad.Nombre,
                identidad.ConfiguracionJson);

            byte[] contenido;
            string nombre;
            switch (request.Tipo)
            {
                case TipoPlantillaDocumento.Solicitud:
                    {
                        var solicitud = await db.Solicitudes.AsNoTracking().Include(s => s.Muestras).Include(s => s.AnalisisSolicitados)
                            .AsSplitQuery().OrderByDescending(s => s.CreadoEn).FirstOrDefaultAsync(ct);
                        if (solicitud is null) return Results.Conflict(new { title = "No existe una solicitud para generar la vista previa." });
                        var datos = await ServicioDocumentosSolicitud.CapturarAsync(db, solicitud, 1, ct);
                        contenido = new GeneradorPdfSolicitudQuest().Generar(datos, plantilla);
                        nombre = $"vista-previa-solicitud-{solicitud.NumeroOrden}.pdf"; break;
                    }
                case TipoPlantillaDocumento.Cotizacion:
                    {
                        var cotizacion = await db.Cotizaciones.AsNoTracking()
                            .Include(x => x.Lineas)
                            .Where(x => x.Estado == EstadoCotizacion.Emitida)
                            .OrderByDescending(x => x.EmitidaEn)
                            .FirstOrDefaultAsync(ct);
                        if (cotizacion is null)
                            return Results.Conflict(new { title = "No existe una cotización emitida para generar la vista previa." });
                        contenido = generadorCotizacion.Generar(cotizacion, plantilla);
                        nombre = $"vista-previa-{cotizacion.NumeroOrden}-v{cotizacion.NumeroVersion}.pdf";
                        break;
                    }
                case TipoPlantillaDocumento.OrdenTrabajo:
                    {
                        var orden = await db.OrdenesTrabajo.AsNoTracking()
                            .Include(x => x.Analisis)
                            .OrderByDescending(x => x.CreadoEn)
                            .FirstOrDefaultAsync(ct);
                        if (orden is null)
                            return Results.Conflict(new { title = "No existe una orden de trabajo para generar la vista previa." });
                        contenido = generadorOrdenTrabajo.Generar(orden, plantilla);
                        nombre = $"vista-previa-{orden.NumeroOrden}.pdf";
                        break;
                    }
                case TipoPlantillaDocumento.InformeResultados:
                    return Results.Conflict(new { title = "La vista previa del informe se genera desde la bandeja de informes con datos completos de una orden." });
                default:
                    throw new InvalidOperationException("El tipo de plantilla no es compatible.");
            }
            return Results.File(contenido, "application/pdf", nombre, enableRangeProcessing: false);
        }
        catch (InvalidOperationException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["configuracionJson"] = [ex.Message] }, statusCode: 422);
        }
    }

    private static async Task<IResult> DescargarCotizacion(
        Guid id,
        AssayLabDbContext db,
        ServicioArchivosDocumento documentos,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        var documentoId = await db.Cotizaciones.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => x.DocumentoId)
            .SingleOrDefaultAsync(ct);
        if (documentoId is null) return Results.NotFound();
        try
        {
            var resultado = await documentos.LeerVerificadoAsync(documentoId.Value, ct);
            return resultado is null
                ? Results.NotFound()
                : Results.File(resultado.Value.Contenido, resultado.Value.Archivo.TipoContenido, resultado.Value.Archivo.Nombre, enableRangeProcessing: false);
        }
        catch (InvalidDataException)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("Cotizacion", id.ToString(), "INTEGRIDAD_DOCUMENTO_FALLIDA", "RECHAZADO"));
            await db.SaveChangesAsync(ct);
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "El documento no superó la verificación de integridad.");
        }
    }

    private static async Task<IResult> DescargarOrdenTrabajo(
        Guid id,
        AssayLabDbContext db,
        ServicioArchivosDocumento documentos,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        var documentoId = await db.OrdenesTrabajo.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => x.DocumentoId)
            .SingleOrDefaultAsync(ct);
        if (documentoId is null) return Results.NotFound();
        try
        {
            var resultado = await documentos.LeerVerificadoAsync(documentoId.Value, ct);
            return resultado is null
                ? Results.NotFound()
                : Results.File(resultado.Value.Contenido, resultado.Value.Archivo.TipoContenido, resultado.Value.Archivo.Nombre, enableRangeProcessing: false);
        }
        catch (InvalidDataException)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("OrdenTrabajo", id.ToString(), "INTEGRIDAD_DOCUMENTO_FALLIDA", "RECHAZADO"));
            await db.SaveChangesAsync(ct);
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "El documento no superó la verificación de integridad.");
        }
    }

    private static async Task<IResult> ListarPlantillas(AssayLabDbContext db, CancellationToken ct)
    {
        var plantillas = await db.PlantillasDocumento.AsNoTracking()
            .OrderBy(x => x.Tipo).ThenByDescending(x => x.NumeroVersion)
            .Select(x => new PlantillaDocumentoRespuesta(x.Id, x.Tipo, x.NumeroVersion, x.Nombre, x.Activa, x.Version, x.ConfiguracionJson))
            .ToListAsync(ct);
        return Results.Ok(plantillas);
    }

    private static async Task<IResult> CrearPlantilla(
        CrearPlantillaDocumentoRequest? request,
        AssayLabDbContext db,
        IGeneradorPdfCotizacion generadorCotizacion,
        IGeneradorPdfOrdenTrabajo generadorOrdenTrabajo,
        IGeneradorPdfInformeResultados generadorInforme,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Nombre) || string.IsNullOrWhiteSpace(request.ConfiguracionJson))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["plantilla"] = ["Nombre y configuración son obligatorios."] }, statusCode: 422);
        try
        {
            var identidad = IdentidadPlantillaInstitucional.Normalizar(request.Tipo, request.Nombre, request.ConfiguracionJson);
            ValidarConfiguracion(request.Tipo, identidad.ConfiguracionJson, generadorCotizacion, generadorOrdenTrabajo, generadorInforme);
            var vigente = await db.PlantillasDocumento.AsNoTracking().Where(x => x.Tipo == request.Tipo && x.Activa)
                .Select(x => x.ConfiguracionJson).SingleOrDefaultAsync(ct);
            IdentidadPlantillaInstitucional.ValidarReemplazoImagenes(request.Tipo, identidad.ConfiguracionJson, vigente);
            var ultimo = await db.PlantillasDocumento
                .Where(x => x.Tipo == request.Tipo)
                .Select(x => (int?)x.NumeroVersion)
                .MaxAsync(ct) ?? 0;
            var plantilla = new PlantillaDocumento(request.Tipo, ultimo + 1, identidad.Nombre, identidad.ConfiguracionJson);
            db.PlantillasDocumento.Add(plantilla);
            auditoria.Registrar(new EventoAuditoriaNegocio("PlantillaDocumento", plantilla.Id.ToString(), "PLANTILLA_DOCUMENTO_CREADA", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/plantillas-documento/{plantilla.Id}", Respuesta(plantilla));
        }
        catch (InvalidOperationException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["configuracionJson"] = [ex.Message] }, statusCode: 422);
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { title = "Otra operación creó primero esta versión de plantilla." });
        }
        catch (ArgumentException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["plantilla"] = [ex.Message] }, statusCode: 422);
        }
    }

    private static async Task<IResult> ActivarPlantilla(
        Guid id,
        AssayLabDbContext db,
        IGeneradorPdfCotizacion generadorCotizacion,
        IGeneradorPdfOrdenTrabajo generadorOrdenTrabajo,
        IGeneradorPdfInformeResultados generadorInforme,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var objetivo = await db.PlantillasDocumento.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (objetivo is null) return Results.NotFound();
        try
        {
            ValidarConfiguracion(objetivo.Tipo, objetivo.ConfiguracionJson, generadorCotizacion, generadorOrdenTrabajo, generadorInforme);
            var vigente = await db.PlantillasDocumento.AsNoTracking().Where(x => x.Tipo == objetivo.Tipo && x.Activa && x.Id != id)
                .Select(x => x.ConfiguracionJson).SingleOrDefaultAsync(ct);
            IdentidadPlantillaInstitucional.ValidarReemplazoImagenes(objetivo.Tipo, objetivo.ConfiguracionJson, vigente);
        }
        catch (InvalidOperationException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["configuracionJson"] = [ex.Message] }, statusCode: 422);
        }
        var activas = await db.PlantillasDocumento.Where(x => x.Tipo == objetivo.Tipo && x.Activa && x.Id != id).ToListAsync(ct);
        foreach (var activa in activas) activa.Desactivar();
        try
        {
            if (activas.Count > 0) await db.SaveChangesAsync(ct);
            objetivo.Activar();
            auditoria.Registrar(new EventoAuditoriaNegocio("PlantillaDocumento", objetivo.Id.ToString(), "PLANTILLA_DOCUMENTO_ACTIVADA", "OK"));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return Results.Ok(Respuesta(objetivo));
        }
        catch (DbUpdateException)
        {
            await transaccion.RollbackAsync(ct);
            return Results.Conflict(new { title = "Otra operación activó una plantilla simultáneamente." });
        }
    }

    private static PlantillaDocumentoRespuesta Respuesta(PlantillaDocumento x) =>
        new(x.Id, x.Tipo, x.NumeroVersion, x.Nombre, x.Activa, x.Version, x.ConfiguracionJson);

    private static void ValidarConfiguracion(
        TipoPlantillaDocumento tipo,
        string configuracionJson,
        IGeneradorPdfCotizacion generadorCotizacion,
        IGeneradorPdfOrdenTrabajo generadorOrdenTrabajo,
        IGeneradorPdfInformeResultados generadorInforme)
    {
        switch (tipo)
        {
            case TipoPlantillaDocumento.Solicitud:
                new GeneradorPdfSolicitudQuest().ValidarConfiguracion(configuracionJson);
                break;
            case TipoPlantillaDocumento.Cotizacion:
                generadorCotizacion.ValidarConfiguracion(configuracionJson);
                break;
            case TipoPlantillaDocumento.OrdenTrabajo:
                generadorOrdenTrabajo.ValidarConfiguracion(configuracionJson);
                break;
            case TipoPlantillaDocumento.InformeResultados:
                generadorInforme.ValidarConfiguracion(configuracionJson);
                break;
            default:
                throw new InvalidOperationException("El tipo de plantilla no es compatible.");
        }
    }
}

public sealed record CrearPlantillaDocumentoRequest(
    string Nombre,
    string ConfiguracionJson,
    TipoPlantillaDocumento Tipo = TipoPlantillaDocumento.Cotizacion);
public sealed record PlantillaDocumentoRespuesta(Guid Id, TipoPlantillaDocumento Tipo, int NumeroVersion, string Nombre, bool Activa, uint Version, string? ConfiguracionJson = null);
public sealed record ActualizarDocumentoReferenciaRequest(string Titulo, TipoDocumentoReferencia Tipo, string? Observaciones, Guid? OrdenTrabajoId);
public sealed record DocumentoReferenciaRespuesta(
    Guid Id,
    string Titulo,
    TipoDocumentoReferencia Tipo,
    string? Observaciones,
    Guid? OrdenTrabajoId,
    string NombreArchivo,
    string TipoContenido,
    long TamanoBytes,
    DateTime CreadoEn,
    DateTime ActualizadoEn);
