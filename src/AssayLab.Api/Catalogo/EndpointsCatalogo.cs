using AssayLab.Domain.Catalogo;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Catalogo;

public static class EndpointsCatalogo
{
    public static IEndpointRouteBuilder MapearCatalogo(this IEndpointRouteBuilder app)
    {
        var catalogo = app.MapGroup("/api/v1/catalogo").WithTags("Catálogo");
        catalogo.MapGet("/casos-estudio", async (AssayLabDbContext db, CancellationToken ct) => Results.Ok(await db.CasosEstudio.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.Codigo).Select(x => new CasoResumen(x.Id, x.Codigo, x.Nombre)).ToListAsync(ct))).RequireAuthorization();
        catalogo.MapGet("/casos-estudio/{id:guid}/analisis", async (Guid id, AssayLabDbContext db, CancellationToken ct) => Results.Ok(await db.CasoEstudioAnalisis.AsNoTracking().Where(x => x.CasoEstudioId == id && x.Analisis.Activo).OrderBy(x => x.Analisis.Codigo).Select(x => new AnalisisRespuesta(x.Analisis.Id, x.Analisis.Codigo, x.Analisis.Nombre, x.Analisis.Tipo.ToString(), x.Analisis.MetodoNorma, x.Analisis.Unidad, x.Analisis.Referencia, x.Analisis.TieneFormula, x.Analisis.TieneFormula ? null : "valor directo al informe")).ToListAsync(ct))).RequireAuthorization();
        var administrar = catalogo.MapGroup("").RequireAuthorization("CATALOGO_GESTIONAR");
        administrar.MapGet("/analisis", async (AssayLabDbContext db, CancellationToken ct) => Results.Ok(await db.Analisis.AsNoTracking().OrderBy(x => x.Codigo).Select(x => new AnalisisRespuesta(x.Id, x.Codigo, x.Nombre, x.Tipo.ToString(), x.MetodoNorma, x.Unidad, x.Referencia, x.TieneFormula, x.TieneFormula ? null : "valor directo al informe")).ToListAsync(ct)));
        administrar.MapPost("/analisis", async (CrearAnalisisRequest req, AssayLabDbContext db, CancellationToken ct) => { if (await db.Analisis.AnyAsync(x => x.Codigo == req.Codigo, ct)) return Results.Conflict(); var x = new Analisis(req.Codigo.Trim(), req.Nombre.Trim(), req.Tipo, req.MetodoNorma.Trim(), req.Unidad.Trim(), req.Referencia.Trim(), req.TieneFormula); db.Analisis.Add(x); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/catalogo/analisis/{x.Id}", new { x.Id }); });
        administrar.MapPut("/analisis/{id:guid}", async (Guid id, CrearAnalisisRequest req, AssayLabDbContext db, CancellationToken ct) => { var x = await db.Analisis.FindAsync([id], ct); if (x is null) return Results.NotFound(); x.Actualizar(req.Nombre.Trim(), req.Tipo, req.MetodoNorma.Trim(), req.Unidad.Trim(), req.Referencia.Trim(), req.TieneFormula); await db.SaveChangesAsync(ct); return Results.NoContent(); });
        var precios = catalogo.MapGroup("/listas-precio");
        precios.MapGet("", async (AssayLabDbContext db, CancellationToken ct) => Results.Ok(await db.ListasPrecio.AsNoTracking().OrderByDescending(x => x.VigenteDesde).Select(x => new ListaRespuesta(x.Id, x.Nombre, x.VigenteDesde, x.VigenteHasta, x.Activa, x.Precios.Count)).ToListAsync(ct))).RequireAuthorization();
        precios.MapPost("", async (CrearListaRequest req, AssayLabDbContext db, CancellationToken ct) => { var lista = new ListaPrecio(req.Nombre.Trim(), req.VigenteDesde); foreach (var p in req.Precios) lista.Precios.Add(new PrecioAnalisis(lista.Id, p.AnalisisId, p.Precio)); db.ListasPrecio.Add(lista); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/catalogo/listas-precio/{lista.Id}", new { lista.Id }); }).RequireAuthorization("PRECIOS_GESTIONAR");
        precios.MapPost("/{id:guid}/activar", async (Guid id, AssayLabDbContext db, CancellationToken ct) => { var lista = await db.ListasPrecio.Include(x => x.Precios).FirstOrDefaultAsync(x => x.Id == id, ct); if (lista is null) return Results.NotFound(); var ids = await db.Analisis.Where(x => x.Activo).Select(x => x.Id).ToListAsync(ct); if (ids.Any(x => !lista.Precios.Any(p => p.AnalisisId == x))) return Results.UnprocessableEntity(new { title = "La lista debe contener precio para cada análisis activo." }); foreach (var actual in await db.ListasPrecio.Where(x => x.Activa && x.Id != id).ToListAsync(ct)) actual.Desactivar(lista.VigenteDesde.AddDays(-1)); lista.Activar(); await db.SaveChangesAsync(ct); return Results.NoContent(); }).RequireAuthorization("PRECIOS_GESTIONAR");
        return app;
    }
    public sealed record CasoResumen(Guid Id, string Codigo, string Nombre);
    public sealed record AnalisisRespuesta(Guid Id, string Codigo, string Nombre, string Tipo, string MetodoNorma, string Unidad, string Referencia, bool TieneFormula, string? Nota);
    public sealed record CrearAnalisisRequest(string Codigo, string Nombre, TipoAnalisis Tipo, string MetodoNorma, string Unidad, string Referencia, bool TieneFormula);
    public sealed record CrearListaRequest(string Nombre, DateOnly VigenteDesde, IReadOnlyList<PrecioRequest> Precios);
    public sealed record PrecioRequest(Guid AnalisisId, decimal Precio);
    public sealed record ListaRespuesta(Guid Id, string Nombre, DateOnly VigenteDesde, DateOnly? VigenteHasta, bool Activa, int CantidadPrecios);
}
