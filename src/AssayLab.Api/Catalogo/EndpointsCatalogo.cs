using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Formulas;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Catalogo;

public static class EndpointsCatalogo
{
    public static IEndpointRouteBuilder MapearCatalogo(this IEndpointRouteBuilder app)
    {
        var catalogo = app.MapGroup("/api/v1/catalogo").WithTags("Catalogo");
        catalogo.MapGet("/casos-estudio", async (AssayLabDbContext db, CancellationToken ct) => Results.Ok(await db.CasosEstudio.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.Codigo).Select(x => new CasoResumen(x.Id, x.Codigo, x.Nombre)).ToListAsync(ct))).RequireAuthorization()
            .Produces<IReadOnlyCollection<CasoResumen>>(StatusCodes.Status200OK);
        catalogo.MapGet("/casos-estudio/{id:guid}/analisis", async (Guid id, DateOnly? fecha, AssayLabDbContext db, CancellationToken ct) =>
        {
            var dia = fecha ?? DateOnly.FromDateTime(DateTime.UtcNow);
            return Results.Ok(await db.CasoEstudioAnalisis.AsNoTracking().Where(x => x.CasoEstudioId == id && x.Analisis.Activo).OrderBy(x => x.Analisis.Codigo).Select(x => new AnalisisRespuesta(x.Analisis.Id, x.Analisis.Codigo, x.Analisis.Nombre, x.Analisis.Tipo.ToString(), x.Analisis.MetodoNorma, x.Analisis.Unidad, x.Analisis.Referencia, x.Analisis.TieneFormula, x.Analisis.TieneFormula ? null : "valor directo al informe", x.Analisis.Precios.Where(p => p.ListaPrecio.Activa && p.ListaPrecio.VigenteDesde <= dia && (p.ListaPrecio.VigenteHasta == null || p.ListaPrecio.VigenteHasta >= dia)).Select(p => (decimal?)p.Precio).FirstOrDefault())).ToListAsync(ct));
        }).RequireAuthorization()
            .Produces<IReadOnlyCollection<AnalisisRespuesta>>(StatusCodes.Status200OK);
        var administrar = catalogo.MapGroup("").RequireAuthorization(Permisos.CatalogoGestionar);
        administrar.MapGet("/analisis", async (AssayLabDbContext db, CancellationToken ct) => Results.Ok(await db.Analisis.AsNoTracking().OrderBy(x => x.Codigo).Select(x => new AnalisisRespuesta(x.Id, x.Codigo, x.Nombre, x.Tipo.ToString(), x.MetodoNorma, x.Unidad, x.Referencia, x.TieneFormula, x.TieneFormula ? null : "valor directo al informe", null, x.Activo)).ToListAsync(ct)))
            .Produces<IReadOnlyCollection<AnalisisRespuesta>>(StatusCodes.Status200OK);
        administrar.MapPost("/analisis", async (CrearAnalisisRequest? req, AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct) => { if (req is null || new[] { req.Codigo, req.Nombre, req.MetodoNorma, req.Unidad, req.Referencia }.Any(string.IsNullOrWhiteSpace)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["analisis"] = ["Todos los campos de analisis son obligatorios."] }); if (await db.Analisis.AnyAsync(x => x.Codigo == req.Codigo.Trim(), ct)) return Results.Conflict(); var x = new Analisis(req.Codigo, req.Nombre, req.Tipo, req.MetodoNorma, req.Unidad, req.Referencia, req.TieneFormula); db.Analisis.Add(x); auditoria.Registrar(new EventoAuditoriaNegocio("Analisis", x.Id.ToString(), "ANALISIS_CREADO", "OK", DespuesJson: JsonSerializer.Serialize(new { x.Codigo, x.Nombre, tipo = x.Tipo.ToString(), x.TieneFormula }))); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/catalogo/analisis/{x.Id}", new RecursoCreadoRespuesta(x.Id)); })
            .Produces<RecursoCreadoRespuesta>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status409Conflict);
        administrar.MapPut("/analisis/{id:guid}", async (Guid id, CrearAnalisisRequest? req, AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct) => { if (req is null || new[] { req.Nombre, req.MetodoNorma, req.Unidad, req.Referencia }.Any(string.IsNullOrWhiteSpace)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["analisis"] = ["Todos los campos de analisis son obligatorios."] }); var x = await db.Analisis.FindAsync([id], ct); if (x is null) return Results.NotFound(); if (!req.TieneFormula && await db.FormulasVersion.AnyAsync(f => f.AnalisisId == id && f.Estado == EstadoFormula.Activa, ct)) return Results.UnprocessableEntity(new { title = "No se puede desactivar el uso de fórmula mientras exista una versión activa." }); var antes = JsonSerializer.Serialize(new { x.Nombre, tipo = x.Tipo.ToString(), x.TieneFormula }); x.Actualizar(req.Nombre, req.Tipo, req.MetodoNorma, req.Unidad, req.Referencia, req.TieneFormula); auditoria.Registrar(new EventoAuditoriaNegocio("Analisis", x.Id.ToString(), "ANALISIS_ACTUALIZADO", "OK", antes, JsonSerializer.Serialize(new { x.Nombre, tipo = x.Tipo.ToString(), x.TieneFormula }))); await db.SaveChangesAsync(ct); return Results.NoContent(); })
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status422UnprocessableEntity);
        var precios = catalogo.MapGroup("/listas-precio");
        precios.MapGet("", async (AssayLabDbContext db, CancellationToken ct) => Results.Ok(await db.ListasPrecio.AsNoTracking().OrderByDescending(x => x.VigenteDesde).Select(x => new ListaRespuesta(x.Id, x.Nombre, x.VigenteDesde, x.VigenteHasta, x.Activa, x.Precios.Count)).ToListAsync(ct))).RequireAuthorization()
            .Produces<IReadOnlyCollection<ListaRespuesta>>(StatusCodes.Status200OK);
        precios.MapPost("", async (CrearListaRequest? req, AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct) => { if (req is null || string.IsNullOrWhiteSpace(req.Nombre) || req.Precios is null || req.Precios.Count == 0) return Results.ValidationProblem(new Dictionary<string, string[]> { ["lista"] = ["Nombre y precios son obligatorios."] }); if (req.Precios.Any(p => p.AnalisisId == Guid.Empty || p.Precio <= 0) || req.Precios.Select(p => p.AnalisisId).Distinct().Count() != req.Precios.Count) return Results.ValidationProblem(new Dictionary<string, string[]> { ["precios"] = ["Los precios deben ser positivos, con analisis valido y sin duplicados."] }); var ids = await db.Analisis.Where(x => req.Precios.Select(p => p.AnalisisId).Contains(x.Id)).Select(x => x.Id).ToListAsync(ct); if (ids.Count != req.Precios.Select(p => p.AnalisisId).Distinct().Count()) return Results.ValidationProblem(new Dictionary<string, string[]> { ["precios"] = ["Existe un analisis inexistente."] }); var lista = new ListaPrecio(req.Nombre, req.VigenteDesde); foreach (var p in req.Precios) lista.Precios.Add(new PrecioAnalisis(lista.Id, p.AnalisisId, p.Precio)); db.ListasPrecio.Add(lista); auditoria.Registrar(new EventoAuditoriaNegocio("ListaPrecio", lista.Id.ToString(), "LISTA_PRECIO_CREADA", "OK", DespuesJson: JsonSerializer.Serialize(new { lista.Nombre, lista.VigenteDesde, cantidad = lista.Precios.Count }))); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/catalogo/listas-precio/{lista.Id}", new RecursoCreadoRespuesta(lista.Id)); }).RequireAuthorization(Permisos.PreciosGestionar)
            .Produces<RecursoCreadoRespuesta>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);
        precios.MapPost("/{id:guid}/activar", async (Guid id, AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct) => { await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct); var lista = await db.ListasPrecio.Include(x => x.Precios).FirstOrDefaultAsync(x => x.Id == id, ct); if (lista is null) return Results.NotFound(); var ids = await db.Analisis.Where(x => x.Activo).Select(x => x.Id).ToListAsync(ct); if (ids.Any(x => !lista.Precios.Any(p => p.AnalisisId == x))) return Results.UnprocessableEntity(new { title = "La lista debe contener precio para cada analisis activo." }); try { foreach (var actual in await db.ListasPrecio.Where(x => x.Activa && x.Id != id).ToListAsync(ct)) actual.Desactivar(lista.VigenteDesde.AddDays(-1)); await db.SaveChangesAsync(ct); lista.Activar(); auditoria.Registrar(new EventoAuditoriaNegocio("ListaPrecio", lista.Id.ToString(), "LISTA_PRECIO_ACTIVADA", "OK", DespuesJson: JsonSerializer.Serialize(new { lista.Nombre, lista.VigenteDesde, cantidad = lista.Precios.Count }))); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); } catch (DbUpdateException) { return Results.Conflict(new { title = "Otra lista fue activada simultaneamente." }); } return Results.NoContent(); }).RequireAuthorization(Permisos.PreciosGestionar)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status422UnprocessableEntity);
        return app;
    }
    public sealed record CasoResumen(Guid Id, string Codigo, string Nombre);
    public sealed record RecursoCreadoRespuesta(Guid Id);
    public sealed record AnalisisRespuesta(Guid Id, string Codigo, string Nombre, string Tipo, string MetodoNorma, string Unidad, string Referencia, bool TieneFormula, string? Nota, decimal? PrecioVigente = null, bool Activo = true);
    public sealed record CrearAnalisisRequest(string Codigo, string Nombre, TipoAnalisis Tipo, string MetodoNorma, string Unidad, string Referencia, bool TieneFormula);
    public sealed record CrearListaRequest(string Nombre, DateOnly VigenteDesde, IReadOnlyList<PrecioRequest> Precios);
    public sealed record PrecioRequest(Guid AnalisisId, decimal Precio);
    public sealed record ListaRespuesta(Guid Id, string Nombre, DateOnly VigenteDesde, DateOnly? VigenteHasta, bool Activa, int CantidadPrecios);
}
