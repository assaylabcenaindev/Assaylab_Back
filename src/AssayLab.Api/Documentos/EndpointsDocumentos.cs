using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Documentos;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Documentos;

public static class EndpointsDocumentos
{
    public static IEndpointRouteBuilder MapearDocumentos(this IEndpointRouteBuilder app)
    {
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
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);
        plantillas.MapPost("/{id:guid}/activar", ActivarPlantilla)
            .WithName("ActivarPlantillaDocumento")
            .Produces<PlantillaDocumentoRespuesta>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return app;
    }

    private static IResult VistaPreviaPlantilla(
        CrearPlantillaDocumentoRequest? request,
        IGeneradorPdfCotizacion generadorCotizacion,
        IGeneradorPdfOrdenTrabajo generadorOrdenTrabajo)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.ConfiguracionJson))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["plantilla"] = ["La configuración es obligatoria."] }, statusCode: 422);
        try
        {
            var contenido = request.Tipo switch
            {
                TipoPlantillaDocumento.Cotizacion => generadorCotizacion.GenerarVistaPrevia(request.ConfiguracionJson),
                TipoPlantillaDocumento.OrdenTrabajo => generadorOrdenTrabajo.GenerarVistaPrevia(request.ConfiguracionJson),
                _ => throw new InvalidOperationException("El tipo de plantilla no es compatible."),
            };
            var nombre = request.Tipo == TipoPlantillaDocumento.Cotizacion
                ? "vista-previa-cotizacion.pdf"
                : "vista-previa-orden-trabajo.pdf";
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
            .Select(x => new PlantillaDocumentoRespuesta(x.Id, x.Tipo, x.NumeroVersion, x.Nombre, x.Activa, x.Version))
            .ToListAsync(ct);
        return Results.Ok(plantillas);
    }

    private static async Task<IResult> CrearPlantilla(
        CrearPlantillaDocumentoRequest? request,
        AssayLabDbContext db,
        IGeneradorPdfCotizacion generadorCotizacion,
        IGeneradorPdfOrdenTrabajo generadorOrdenTrabajo,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Nombre) || string.IsNullOrWhiteSpace(request.ConfiguracionJson))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["plantilla"] = ["Nombre y configuración son obligatorios."] }, statusCode: 422);
        try
        {
            ValidarConfiguracion(request.Tipo, request.ConfiguracionJson, generadorCotizacion, generadorOrdenTrabajo);
            var ultimo = await db.PlantillasDocumento
                .Where(x => x.Tipo == request.Tipo)
                .Select(x => (int?)x.NumeroVersion)
                .MaxAsync(ct) ?? 0;
            var plantilla = new PlantillaDocumento(request.Tipo, ultimo + 1, request.Nombre, request.ConfiguracionJson);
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
        IAuditoria auditoria,
        CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var objetivo = await db.PlantillasDocumento.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (objetivo is null) return Results.NotFound();
        try
        {
            ValidarConfiguracion(objetivo.Tipo, objetivo.ConfiguracionJson, generadorCotizacion, generadorOrdenTrabajo);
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
        new(x.Id, x.Tipo, x.NumeroVersion, x.Nombre, x.Activa, x.Version);

    private static void ValidarConfiguracion(
        TipoPlantillaDocumento tipo,
        string configuracionJson,
        IGeneradorPdfCotizacion generadorCotizacion,
        IGeneradorPdfOrdenTrabajo generadorOrdenTrabajo)
    {
        switch (tipo)
        {
            case TipoPlantillaDocumento.Cotizacion:
                generadorCotizacion.ValidarConfiguracion(configuracionJson);
                break;
            case TipoPlantillaDocumento.OrdenTrabajo:
                generadorOrdenTrabajo.ValidarConfiguracion(configuracionJson);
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
public sealed record PlantillaDocumentoRespuesta(Guid Id, TipoPlantillaDocumento Tipo, int NumeroVersion, string Nombre, bool Activa, uint Version);
