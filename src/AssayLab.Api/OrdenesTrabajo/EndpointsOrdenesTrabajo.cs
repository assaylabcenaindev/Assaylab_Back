using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.OrdenesTrabajo;

public static class EndpointsOrdenesTrabajo
{
    public static IEndpointRouteBuilder MapearOrdenesTrabajo(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/ot/{id:guid}", Obtener)
            .RequireAuthorization(Permisos.OtBandeja)
            .WithTags("Órdenes de trabajo")
            .WithName("ObtenerOrdenTrabajo")
            .WithSummary("Consulta una orden de trabajo y sus análisis sin información comercial.")
            .Produces<OrdenTrabajoRespuesta>()
            .Produces(404);
        return app;
    }

    private static async Task<IResult> Obtener(Guid id, AssayLabDbContext db, CancellationToken ct)
    {
        var orden = await db.OrdenesTrabajo.AsNoTracking()
            .Include(x => x.Analisis)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        return orden is null ? Results.NotFound() : Results.Ok(new OrdenTrabajoRespuesta(
            orden.Id,
            orden.SolicitudId,
            orden.CotizacionId,
            orden.NumeroOrden,
            orden.Estado.ToString(),
            orden.Prioridad.ToString(),
            orden.DocumentoId,
            orden.CreadoEn,
            orden.Analisis.OrderBy(x => x.MuestraNombre).ThenBy(x => x.CodigoAnalisis)
                .Select(x => new OrdenTrabajoAnalisisRespuesta(
                    x.Id, x.MuestraId, x.MuestraNombre, x.AnalisisId, x.CodigoAnalisis,
                    x.DescripcionAnalisis, x.MetodoNorma, x.Unidad, x.Estado.ToString()))
                .ToArray()));
    }

    public sealed record OrdenTrabajoRespuesta(
        Guid Id, Guid SolicitudId, Guid CotizacionId, string NumeroOrden, string Estado,
        string Prioridad, Guid? DocumentoId, DateTime CreadaEn, IReadOnlyList<OrdenTrabajoAnalisisRespuesta> Analisis);

    public sealed record OrdenTrabajoAnalisisRespuesta(
        Guid Id, Guid MuestraId, string MuestraNombre, Guid AnalisisId, string CodigoAnalisis,
        string DescripcionAnalisis, string? MetodoNorma, string? Unidad, string Estado);
}
