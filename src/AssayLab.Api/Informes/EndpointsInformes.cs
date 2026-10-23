using System.Security.Claims;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Informes;

public static class EndpointsInformes
{
    public static IEndpointRouteBuilder MapearInformes(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/informes").WithTags("Informes de resultados");
        grupo.MapGet("", Listar).RequireAuthorization("INFORME_REVISAR");
        grupo.MapGet("/{ordenId:guid}/vista-previa", VistaPrevia).RequireAuthorization("INFORME_REVISAR");
        grupo.MapPost("/{ordenId:guid}/emitir", Emitir).RequireAuthorization("INFORME_FIRMAR");
        grupo.MapGet("/{ordenId:guid}/documento", Descargar).RequireAuthorization("INFORME_REVISAR");
        return app;
    }

    private static async Task<IResult> Listar(AssayLabDbContext db, CancellationToken ct)
    {
        var emitidos = db.ArchivosDocumento.AsNoTracking()
            .Where(x => x.Categoria == CategoriaDocumento.InformeResultados && x.EntidadTipo == nameof(OrdenTrabajo));
        var items = await db.OrdenesTrabajo.AsNoTracking()
            .Where(x => x.Estado == EstadoOrdenTrabajo.EnviadaAInforme)
            .GroupJoin(emitidos, orden => orden.Id, archivo => archivo.EntidadId,
                (orden, archivos) => new InformeBandejaRespuesta(
                    orden.Id, orden.NumeroOrden, orden.EnviadaAInformeEn, orden.Analisis.Count,
                    archivos.Select(x => (Guid?)x.Id).FirstOrDefault(),
                    archivos.Select(x => (DateTime?)x.CreadoEn).FirstOrDefault()))
            .OrderByDescending(x => x.EnviadaAInformeEn)
            .ToListAsync(ct);
        return Results.Ok(items);
    }

    private static async Task<IResult> VistaPrevia(Guid ordenId, ServicioInformesResultados servicio, CancellationToken ct)
    {
        try
        {
            var resultado = await servicio.GenerarVistaPreviaAsync(ordenId, ct);
            return Results.File(resultado.Contenido, "application/pdf", resultado.Nombre, enableRangeProcessing: false);
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (InvalidOperationException ex) { return Results.Conflict(new { title = ex.Message }); }
    }

    private static async Task<IResult> Emitir(
        Guid ordenId,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        AssayLabDbContext db,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out var usuarioId))
            return Results.Unauthorized();
        try
        {
            var archivo = await servicio.EmitirAsync(ordenId, usuarioId, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio("OrdenTrabajo", ordenId.ToString(), "INFORME_RESULTADOS_EMITIDO", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.Ok(new InformeEmitidoRespuesta(ordenId, archivo.Id, archivo.Nombre, archivo.Sha256, archivo.CreadoEn));
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (InvalidOperationException ex) { return Results.Conflict(new { title = ex.Message }); }
    }

    private static async Task<IResult> Descargar(
        Guid ordenId,
        AssayLabDbContext db,
        ServicioInformesResultados servicio,
        CancellationToken ct)
    {
        var archivoId = await db.ArchivosDocumento.AsNoTracking()
            .Where(x => x.Categoria == CategoriaDocumento.InformeResultados && x.EntidadTipo == nameof(OrdenTrabajo) && x.EntidadId == ordenId)
            .Select(x => (Guid?)x.Id).SingleOrDefaultAsync(ct);
        if (archivoId is null) return Results.NotFound();
        try
        {
            var resultado = await servicio.LeerVerificadoAsync(archivoId.Value, ct);
            return resultado is null ? Results.NotFound() : Results.File(
                resultado.Value.Contenido, resultado.Value.Archivo.TipoContenido, resultado.Value.Archivo.Nombre, enableRangeProcessing: false);
        }
        catch (InvalidDataException)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "El informe no superó la verificación de integridad.");
        }
    }

    public sealed record InformeBandejaRespuesta(
        Guid OrdenTrabajoId,
        string NumeroOrden,
        DateTime? EnviadaAInformeEn,
        int CantidadAnalisis,
        Guid? DocumentoId,
        DateTime? EmitidoEn);

    public sealed record InformeEmitidoRespuesta(Guid OrdenTrabajoId, Guid DocumentoId, string Nombre, string Sha256, DateTime EmitidoEn);
}
