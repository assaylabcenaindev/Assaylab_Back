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
        catalogo.MapGet("/casos-estudio", async (AssayLabDbContext db, CancellationToken ct) => Results.Ok(await db.CasosEstudio.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.Codigo).Select(x => new CasoResumen(x.Id, x.Codigo, x.Nombre)).ToListAsync(ct))).RequireAuthorization(Permisos.SolicitudConsultar)
            .Produces<IReadOnlyCollection<CasoResumen>>(StatusCodes.Status200OK);
        catalogo.MapGet("/casos-estudio/{id:guid}/analisis", async (Guid id, DateOnly? fecha, AssayLabDbContext db, CancellationToken ct) =>
        {
            var dia = fecha ?? DateOnly.FromDateTime(DateTime.UtcNow);
            return Results.Ok(await db.CasoEstudioAnalisis.AsNoTracking()
                .Where(x => x.CasoEstudioId == id && x.Analisis.Activo
                    && db.FormulasVersion.Any(f => f.AnalisisId == x.AnalisisId && f.Estado == EstadoFormula.Activa))
                .OrderBy(x => x.Analisis.Codigo)
                .Select(x => new AnalisisRespuesta(x.Analisis.Id, x.Analisis.Codigo, x.Analisis.Nombre, x.Analisis.Tipo.ToString(), x.Analisis.MetodoNorma, x.Analisis.Unidad, x.Analisis.Referencia, true, x.Analisis.TipoResultado.ToString(), null, x.Analisis.Precios.Where(p => p.ListaPrecio.Activa && p.ListaPrecio.VigenteDesde <= dia && (p.ListaPrecio.VigenteHasta == null || p.ListaPrecio.VigenteHasta >= dia)).Select(p => (decimal?)p.Precio).FirstOrDefault())).ToListAsync(ct));
        }).RequireAuthorization(Permisos.SolicitudConsultar)
            .Produces<IReadOnlyCollection<AnalisisRespuesta>>(StatusCodes.Status200OK);
        catalogo.MapGet("/analisis-disponibles", async (DateOnly? fecha, AssayLabDbContext db, CancellationToken ct) =>
        {
            var dia = fecha ?? DateOnly.FromDateTime(DateTime.UtcNow);
            return Results.Ok(await db.Analisis.AsNoTracking()
                .Where(x => x.Activo
                    && db.FormulasVersion.Any(f => f.AnalisisId == x.Id && f.Estado == EstadoFormula.Activa))
                .OrderBy(x => x.Codigo)
                .Select(x => new AnalisisRespuesta(
                    x.Id, x.Codigo, x.Nombre, x.Tipo.ToString(), x.MetodoNorma, x.Unidad, x.Referencia,
                    true, x.TipoResultado.ToString(), null,
                    x.Precios.Where(p => p.ListaPrecio.Activa && p.ListaPrecio.VigenteDesde <= dia
                        && (p.ListaPrecio.VigenteHasta == null || p.ListaPrecio.VigenteHasta >= dia))
                        .Select(p => (decimal?)p.Precio).FirstOrDefault()))
                .ToListAsync(ct));
        }).RequireAuthorization(Permisos.SolicitudConsultar)
            .WithSummary("Lista todos los análisis activos que tienen una variante activa, calculada o de captura directa.")
            .Produces<IReadOnlyCollection<AnalisisRespuesta>>(StatusCodes.Status200OK);
        catalogo.MapGet("/analisis-disponibles/pagina", async (int? pagina, int? tamano, string? buscar, DateOnly? fecha, AssayLabDbContext db, CancellationToken ct) =>
        {
            var numeroPagina = pagina ?? 1;
            var tamanoPagina = tamano ?? 20;
            if (numeroPagina < 1 || tamanoPagina is < 1 or > 100)
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["paginacion"] = ["La página debe ser positiva y el tamaño debe estar entre 1 y 100."]
                }, statusCode: StatusCodes.Status422UnprocessableEntity);

            var dia = fecha ?? DateOnly.FromDateTime(DateTime.UtcNow);
            var consulta = db.Analisis.AsNoTracking()
                .Where(x => x.Activo
                    && db.FormulasVersion.Any(f => f.AnalisisId == x.Id && f.Estado == EstadoFormula.Activa));
            var termino = buscar?.Trim();
            if (!string.IsNullOrWhiteSpace(termino))
            {
                var patron = $"%{termino.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
                consulta = consulta.Where(x => EF.Functions.ILike(x.Codigo, patron)
                    || EF.Functions.ILike(x.Nombre, patron));
            }

            var total = await consulta.CountAsync(ct);
            var paginaBase = await consulta.OrderBy(x => x.Codigo).ThenBy(x => x.Id)
                .Skip((numeroPagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .Select(x => new
                {
                    x.Id,
                    x.Codigo,
                    x.Nombre,
                    x.Tipo,
                    x.MetodoNorma,
                    x.Unidad,
                    x.Referencia,
                    x.TipoResultado,
                })
                .ToListAsync(ct);
            var idsPagina = paginaBase.Select(x => x.Id).ToArray();
            var preciosPagina = await db.PreciosAnalisis.AsNoTracking()
                .Where(p => idsPagina.Contains(p.AnalisisId)
                    && p.ListaPrecio.Activa
                    && p.ListaPrecio.VigenteDesde <= dia
                    && (p.ListaPrecio.VigenteHasta == null || p.ListaPrecio.VigenteHasta >= dia))
                .OrderByDescending(p => p.ListaPrecio.VigenteDesde)
                .Select(p => new { p.AnalisisId, p.Precio })
                .ToListAsync(ct);
            var preciosPorAnalisis = preciosPagina
                .GroupBy(x => x.AnalisisId)
                .ToDictionary(x => x.Key, x => (decimal?)x.First().Precio);
            var items = paginaBase.Select(x => new AnalisisRespuesta(
                x.Id, x.Codigo, x.Nombre, x.Tipo.ToString(), x.MetodoNorma, x.Unidad, x.Referencia,
                true, x.TipoResultado.ToString(), null,
                preciosPorAnalisis.GetValueOrDefault(x.Id))).ToList();
            return Results.Ok(new PaginaAnalisisRespuesta(items, numeroPagina, tamanoPagina, total));
        }).RequireAuthorization(Permisos.SolicitudConsultar)
            .WithSummary("Busca análisis disponibles y devuelve una página de resultados para la solicitud.")
            .Produces<PaginaAnalisisRespuesta>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);
        catalogo.MapPost("/analisis/seleccionados", async (Guid[] ids, AssayLabDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Analisis.AsNoTracking().Where(x => ids.Contains(x.Id))
                .OrderBy(x => x.Codigo).ThenBy(x => x.Id)
                .Select(x => new AnalisisRespuesta(
                    x.Id, x.Codigo, x.Nombre, x.Tipo.ToString(), x.MetodoNorma, x.Unidad, x.Referencia,
                    x.Activo && db.FormulasVersion.Any(f => f.AnalisisId == x.Id && f.Estado == EstadoFormula.Activa),
                    x.TipoResultado.ToString(), null, null))
                .ToListAsync(ct)))
            .RequireAuthorization(Permisos.SolicitudConsultar)
            .WithName("ConsultarAnalisisSeleccionados")
            .WithSummary("Recupera los nombres de los análisis ya seleccionados, incluidos los históricos.")
            .Produces<IReadOnlyList<AnalisisRespuesta>>();
        var administrar = catalogo.MapGroup("").RequireAuthorization(Permisos.CatalogoGestionar);
        administrar.MapGet("/analisis/pagina", ListarPaginaCatalogo).WithName("ListarPaginaCatalogo");
        administrar.MapGet("/analisis", async (bool? incluirRetirados, AssayLabDbContext db, CancellationToken ct) => Results.Ok(await db.Analisis.AsNoTracking().Where(x => incluirRetirados == true || x.Activo).OrderBy(x => x.Codigo).Select(x => new AnalisisRespuesta(x.Id, x.Codigo, x.Nombre, x.Tipo.ToString(), x.MetodoNorma, x.Unidad, x.Referencia, x.TieneFormula, x.TipoResultado.ToString(), x.TieneFormula ? null : "valor directo al informe", x.Precios.Where(p => p.ListaPrecio.Activa).Select(p => (decimal?)p.Precio).FirstOrDefault(), x.Activo)).ToListAsync(ct)))
            .Produces<IReadOnlyCollection<AnalisisRespuesta>>(StatusCodes.Status200OK);
        administrar.MapPost("/analisis-basico", CrearAnalisisBasico)
            .RequireAuthorization(Permisos.PreciosGestionar)
            .Produces<RecursoCreadoRespuesta>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)
            .Produces(StatusCodes.Status409Conflict);
        administrar.MapPut("/analisis-basico/{id:guid}", ActualizarAnalisisBasico)
            .RequireAuthorization(Permisos.PreciosGestionar)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);
        administrar.MapDelete("/analisis-basico/{id:guid}", RetirarAnalisisBasico)
            .RequireAuthorization(Permisos.PreciosGestionar)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
        administrar.MapPost("/analisis", async (CrearAnalisisRequest? req, AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct) => { if (req is null || new[] { req.Codigo, req.Nombre, req.MetodoNorma, req.Unidad, req.Referencia }.Any(string.IsNullOrWhiteSpace)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["analisis"] = ["Todos los campos de analisis son obligatorios."] }); if (await db.Analisis.AnyAsync(x => x.Codigo == req.Codigo.Trim(), ct)) return Results.Conflict(); var tipoResultado = req.TipoResultado ?? (req.TieneFormula ? TipoOrigenResultado.Formula : TipoOrigenResultado.Manual); var x = new Analisis(req.Codigo, req.Nombre, req.Tipo, req.MetodoNorma, req.Unidad, req.Referencia, req.TieneFormula, tipoResultado); db.Analisis.Add(x); auditoria.Registrar(new EventoAuditoriaNegocio("Analisis", x.Id.ToString(), "ANALISIS_CREADO", "OK", DespuesJson: JsonSerializer.Serialize(new { x.Codigo, x.Nombre, tipo = x.Tipo.ToString(), tipoResultado = x.TipoResultado.ToString(), x.TieneFormula }))); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/catalogo/analisis/{x.Id}", new RecursoCreadoRespuesta(x.Id)); })
            .Produces<RecursoCreadoRespuesta>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status409Conflict);
        administrar.MapPut("/analisis/{id:guid}", async (Guid id, CrearAnalisisRequest? req, AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct) => { if (req is null || new[] { req.Nombre, req.MetodoNorma, req.Unidad, req.Referencia }.Any(string.IsNullOrWhiteSpace)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["analisis"] = ["Todos los campos de analisis son obligatorios."] }); var x = await db.Analisis.FindAsync([id], ct); if (x is null) return Results.NotFound(); if (!req.TieneFormula && await db.FormulasVersion.AnyAsync(f => f.AnalisisId == id && f.Estado == EstadoFormula.Activa, ct)) return Results.UnprocessableEntity(new { title = "No se puede desactivar el uso de fórmula mientras exista una versión activa." }); var antes = JsonSerializer.Serialize(new { x.Nombre, tipo = x.Tipo.ToString(), tipoResultado = x.TipoResultado.ToString(), x.TieneFormula }); var tipoResultado = req.TipoResultado ?? (req.TieneFormula ? TipoOrigenResultado.Formula : TipoOrigenResultado.Manual); x.Actualizar(req.Nombre, req.Tipo, req.MetodoNorma, req.Unidad, req.Referencia, req.TieneFormula, tipoResultado); auditoria.Registrar(new EventoAuditoriaNegocio("Analisis", x.Id.ToString(), "ANALISIS_ACTUALIZADO", "OK", antes, JsonSerializer.Serialize(new { x.Nombre, tipo = x.Tipo.ToString(), tipoResultado = x.TipoResultado.ToString(), x.TieneFormula }))); await db.SaveChangesAsync(ct); return Results.NoContent(); })
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status422UnprocessableEntity);
        var precios = catalogo.MapGroup("/listas-precio");
        precios.MapGet("/activa", async (AssayLabDbContext db, CancellationToken ct) => Results.Ok(await db.ListasPrecio.AsNoTracking()
            .Where(x => x.Activa).OrderByDescending(x => x.VigenteDesde).ThenBy(x => x.Id)
            .Select(x => new ListaRespuesta(x.Id, x.Nombre, x.VigenteDesde, x.VigenteHasta, x.Activa, x.Precios.Count))
            .FirstOrDefaultAsync(ct))).RequireAuthorization(Permisos.CatalogoGestionar);
        precios.MapGet("", async (AssayLabDbContext db, CancellationToken ct) => Results.Ok(await db.ListasPrecio.AsNoTracking().OrderByDescending(x => x.VigenteDesde).Select(x => new ListaRespuesta(x.Id, x.Nombre, x.VigenteDesde, x.VigenteHasta, x.Activa, x.Precios.Count)).ToListAsync(ct))).RequireAuthorization(Permisos.CatalogoGestionar)
            .Produces<IReadOnlyCollection<ListaRespuesta>>(StatusCodes.Status200OK);
        precios.MapPost("", async (CrearListaRequest? req, AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct) => { if (req is null || string.IsNullOrWhiteSpace(req.Nombre) || req.Precios is null || req.Precios.Count == 0) return Results.ValidationProblem(new Dictionary<string, string[]> { ["lista"] = ["Nombre y precios son obligatorios."] }); if (req.Precios.Any(p => p.AnalisisId == Guid.Empty || p.Precio < 0) || req.Precios.Select(p => p.AnalisisId).Distinct().Count() != req.Precios.Count) return Results.ValidationProblem(new Dictionary<string, string[]> { ["precios"] = ["Los precios deben ser no negativos, con analisis valido y sin duplicados."] }); var ids = await db.Analisis.Where(x => req.Precios.Select(p => p.AnalisisId).Contains(x.Id)).Select(x => x.Id).ToListAsync(ct); if (ids.Count != req.Precios.Select(p => p.AnalisisId).Distinct().Count()) return Results.ValidationProblem(new Dictionary<string, string[]> { ["precios"] = ["Existe un analisis inexistente."] }); var lista = new ListaPrecio(req.Nombre, req.VigenteDesde); foreach (var p in req.Precios) lista.Precios.Add(new PrecioAnalisis(lista.Id, p.AnalisisId, p.Precio)); db.ListasPrecio.Add(lista); auditoria.Registrar(new EventoAuditoriaNegocio("ListaPrecio", lista.Id.ToString(), "LISTA_PRECIO_CREADA", "OK", DespuesJson: JsonSerializer.Serialize(new { lista.Nombre, lista.VigenteDesde, cantidad = lista.Precios.Count }))); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/catalogo/listas-precio/{lista.Id}", new RecursoCreadoRespuesta(lista.Id)); }).RequireAuthorization(Permisos.PreciosGestionar)
            .Produces<RecursoCreadoRespuesta>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);
        precios.MapPost("/{id:guid}/activar", async (Guid id, AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct) => { await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct); var lista = await db.ListasPrecio.Include(x => x.Precios).FirstOrDefaultAsync(x => x.Id == id, ct); if (lista is null) return Results.NotFound(); var ids = await db.Analisis.Where(x => x.Activo).Select(x => x.Id).ToListAsync(ct); if (ids.Any(x => !lista.Precios.Any(p => p.AnalisisId == x))) return Results.UnprocessableEntity(new { title = "La lista debe contener precio para cada analisis activo." }); try { foreach (var actual in await db.ListasPrecio.Where(x => x.Activa && x.Id != id).ToListAsync(ct)) actual.Desactivar(lista.VigenteDesde.AddDays(-1)); await db.SaveChangesAsync(ct); lista.Activar(); auditoria.Registrar(new EventoAuditoriaNegocio("ListaPrecio", lista.Id.ToString(), "LISTA_PRECIO_ACTIVADA", "OK", DespuesJson: JsonSerializer.Serialize(new { lista.Nombre, lista.VigenteDesde, cantidad = lista.Precios.Count }))); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); } catch (DbUpdateException) { return Results.Conflict(new { title = "Otra lista fue activada simultaneamente." }); } return Results.NoContent(); }).RequireAuthorization(Permisos.PreciosGestionar)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status422UnprocessableEntity);
        return app;
    }

    private static async Task<IResult> ListarPaginaCatalogo(int pagina, string? filtro, string? nombre,
        decimal? minimo, decimal? maximo, AssayLabDbContext db, CancellationToken ct)
    {
        if (pagina is < 1 or > 1_000_000 || minimo > maximo) return Results.BadRequest();
        var consulta = db.Analisis.AsNoTracking().Where(x => x.Activo)
            .Select(x => new
            {
                x.Id,
                x.Codigo,
                x.Nombre,
                x.Activo,
                PrecioVigente = x.Precios.Where(p => p.ListaPrecio.Activa)
                    .OrderByDescending(p => p.ListaPrecio.VigenteDesde).ThenBy(p => p.ListaPrecio.Id)
                    .Select(p => (decimal?)p.Precio).FirstOrDefault(),
            });
        if (!string.IsNullOrWhiteSpace(filtro))
        {
            var patron = $"%{filtro.Trim()}%";
            consulta = consulta.Where(x => EF.Functions.ILike(x.Codigo, patron) || EF.Functions.ILike(x.Nombre, patron));
        }
        if (!string.IsNullOrWhiteSpace(nombre))
        {
            var patron = $"%{nombre.Trim()}%";
            consulta = consulta.Where(x => EF.Functions.ILike(x.Nombre, patron));
        }
        if (minimo is decimal desde) consulta = consulta.Where(x => x.PrecioVigente >= desde);
        if (maximo is decimal hasta) consulta = consulta.Where(x => x.PrecioVigente <= hasta);
        var items = await consulta.OrderBy(x => x.Codigo).ThenBy(x => x.Id)
            .Skip((pagina - 1) * 20).Take(20).ToListAsync(ct);
        var resumen = await consulta.GroupBy(_ => 1)
            .Select(x => new { Total = x.Count(), Valor = x.Sum(a => a.PrecioVigente ?? 0) })
            .SingleOrDefaultAsync(ct);
        return Results.Ok(new { items, pagina, total = resumen?.Total ?? 0, valorTotal = resumen?.Valor ?? 0 });
    }

    private static async Task<IResult> CrearAnalisisBasico(AnalisisBasicoRequest? req,
        AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct)
    {
        var error = ValidarBasico(req);
        if (error is not null) return error;
        var codigo = req!.Codigo.Trim();
        if (await db.Analisis.AnyAsync(x => x.Codigo.ToUpper() == codigo.ToUpper(), ct))
            return Results.Conflict(new { title = "Ya existe un análisis con ese código." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var analisis = Analisis.CrearBasico(codigo, req.Descripcion);
        db.Analisis.Add(analisis);
        await VersionarListaActiva(db, analisis.Id, req.ValorUnitarioSinIva, agregar: true, ct);
        auditoria.Registrar(new EventoAuditoriaNegocio("Analisis", analisis.Id.ToString(),
            "ANALISIS_BASICO_CREADO", "OK", DespuesJson: JsonSerializer.Serialize(new
            { analisis.Codigo, analisis.Nombre, req.ValorUnitarioSinIva })));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Results.Created($"/api/v1/catalogo/analisis/{analisis.Id}", new RecursoCreadoRespuesta(analisis.Id));
    }

    private static async Task<IResult> ActualizarAnalisisBasico(Guid id, AnalisisBasicoRequest? req,
        AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct)
    {
        var error = ValidarBasico(req);
        if (error is not null) return error;
        var analisis = await db.Analisis.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (analisis is null) return Results.NotFound();
        var codigo = req!.Codigo.Trim();
        if (await db.Analisis.AnyAsync(x => x.Id != id && x.Codigo.ToUpper() == codigo.ToUpper(), ct))
            return Results.Conflict(new { title = "Ya existe un análisis con ese código." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var antes = JsonSerializer.Serialize(new
        {
            analisis.Codigo,
            analisis.Nombre,
            Precio = await db.PreciosAnalisis.Where(x => x.AnalisisId == id && x.ListaPrecio.Activa)
                .Select(x => (decimal?)x.Precio).FirstOrDefaultAsync(ct)
        });
        analisis.ActualizarDatosBasicos(codigo, req.Descripcion);
        await VersionarListaActiva(db, id, req.ValorUnitarioSinIva, agregar: false, ct);
        auditoria.Registrar(new EventoAuditoriaNegocio("Analisis", analisis.Id.ToString(),
            "ANALISIS_BASICO_ACTUALIZADO", "OK", antes, JsonSerializer.Serialize(new
            { analisis.Codigo, analisis.Nombre, req.ValorUnitarioSinIva })));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> RetirarAnalisisBasico(Guid id, AssayLabDbContext db,
        IAuditoria auditoria, CancellationToken ct)
    {
        var analisis = await db.Analisis.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (analisis is null) return Results.NotFound();
        if (!analisis.Activo) return Results.NoContent();

        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var listaAnterior = await db.ListasPrecio.Include(x => x.Precios)
            .SingleOrDefaultAsync(x => x.Activa, ct);
        ListaPrecio? listaNueva = null;
        if (listaAnterior is not null)
        {
            var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
            listaNueva = new ListaPrecio($"Lista AssayLab · {DateTime.UtcNow:yyyyMMdd-HHmmssfff}", hoy);
            foreach (var precio in listaAnterior.Precios.Where(x => x.AnalisisId != id))
                listaNueva.Precios.Add(new PrecioAnalisis(listaNueva.Id, precio.AnalisisId, precio.Precio));
            listaAnterior.Desactivar(hoy.AddDays(-1));
            await db.SaveChangesAsync(ct);
            listaNueva.Activar();
            db.ListasPrecio.Add(listaNueva);
        }

        analisis.Desactivar();
        auditoria.Registrar(new EventoAuditoriaNegocio("Analisis", analisis.Id.ToString(),
            "ANALISIS_RETIRADO", "OK",
            AntesJson: JsonSerializer.Serialize(new
            {
                analisis.Codigo,
                analisis.Nombre,
                activo = true,
                listaPrecioId = listaAnterior?.Id
            }),
            DespuesJson: JsonSerializer.Serialize(new
            {
                analisis.Codigo,
                analisis.Nombre,
                activo = false,
                listaPrecioId = listaNueva?.Id,
                historicosConservados = true
            })));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Results.NoContent();
    }

    private static IResult? ValidarBasico(AnalisisBasicoRequest? req)
    {
        if (req is null || string.IsNullOrWhiteSpace(req.Codigo) || string.IsNullOrWhiteSpace(req.Descripcion)
            || req.ValorUnitarioSinIva < 0)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            { ["analisis"] = ["Código, descripción y valor unitario sin IVA no negativo son obligatorios."] }, statusCode: 422);
        return null;
    }

    private static async Task VersionarListaActiva(AssayLabDbContext db, Guid analisisId,
        decimal precio, bool agregar, CancellationToken ct)
    {
        var actual = await db.ListasPrecio.Include(x => x.Precios).SingleOrDefaultAsync(x => x.Activa, ct);
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var nueva = new ListaPrecio($"Lista AssayLab · {DateTime.UtcNow:yyyyMMdd-HHmmssfff}", hoy);
        if (actual is not null)
        {
            foreach (var item in actual.Precios.Where(x => x.AnalisisId != analisisId))
                nueva.Precios.Add(new PrecioAnalisis(nueva.Id, item.AnalisisId, item.Precio));
            actual.Desactivar(hoy.AddDays(-1));
            await db.SaveChangesAsync(ct);
        }
        if (!agregar && actual is null)
            throw new InvalidOperationException("No existe una lista de precios activa para actualizar.");
        nueva.Precios.Add(new PrecioAnalisis(nueva.Id, analisisId, precio));
        nueva.Activar();
        db.ListasPrecio.Add(nueva);
    }
    public sealed record CasoResumen(Guid Id, string Codigo, string Nombre);
    public sealed record RecursoCreadoRespuesta(Guid Id);
    public sealed record AnalisisRespuesta(Guid Id, string Codigo, string Nombre, string Tipo, string MetodoNorma, string Unidad, string Referencia, bool TieneFormula, string TipoResultado, string? Nota, decimal? PrecioVigente = null, bool Activo = true);
    public sealed record PaginaAnalisisRespuesta(IReadOnlyList<AnalisisRespuesta> Items, int Pagina, int Tamano, int Total);
    public sealed record CrearAnalisisRequest(string Codigo, string Nombre, TipoAnalisis Tipo, string MetodoNorma, string Unidad, string Referencia, bool TieneFormula, TipoOrigenResultado? TipoResultado = null);
    public sealed record AnalisisBasicoRequest(string Codigo, string Descripcion, decimal ValorUnitarioSinIva);
    public sealed record CrearListaRequest(string Nombre, DateOnly VigenteDesde, IReadOnlyList<PrecioRequest> Precios);
    public sealed record PrecioRequest(Guid AnalisisId, decimal Precio);
    public sealed record ListaRespuesta(Guid Id, string Nombre, DateOnly VigenteDesde, DateOnly? VigenteHasta, bool Activa, int CantidadPrecios);
}
