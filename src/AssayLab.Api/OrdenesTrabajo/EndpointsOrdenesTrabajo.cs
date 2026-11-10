using System.Security.Claims;
using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Resultados;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.OrdenesTrabajo;

public static class EndpointsOrdenesTrabajo
{
    public static IEndpointRouteBuilder MapearOrdenesTrabajo(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/ot")
            .RequireAuthorization(Permisos.OtBandeja)
            .WithTags("Órdenes de trabajo");

        grupo.MapGet("/bandeja-general", BandejaGeneral)
            .WithName("ListarBandejaGeneralOrdenesTrabajo")
            .WithSummary("Lista las órdenes que aún no fueron enviadas a informe y su avance.")
            .Produces<IReadOnlyList<OrdenTrabajoBandejaRespuesta>>()
            .Produces(401)
            .Produces(403);

        grupo.MapGet("/bandeja-personal", BandejaPersonal)
            .WithName("ListarBandejaPersonalOrdenesTrabajo")
            .WithSummary("Lista las órdenes tomadas por el analista actual, separadas por estado.")
            .Produces<IReadOnlyList<OrdenTrabajoBandejaRespuesta>>()
            .ProducesValidationProblem()
            .Produces(401)
            .Produces(403);

        grupo.MapPost("/{id:guid}/tomar", Tomar)
            .WithName("TomarOrdenTrabajo")
            .WithSummary("Agrega una orden a la bandeja personal sin retirarla de la bandeja general.")
            .Produces<AsignacionOrdenTrabajoRespuesta>(200)
            .Produces<AsignacionOrdenTrabajoRespuesta>(201)
            .Produces(401)
            .Produces(403)
            .Produces(404)
            .Produces(409);

        app.MapPost("/api/v1/ot/{id:guid}/enviar-a-informe", EnviarAInforme)
            .RequireAuthorization(Permisos.OtCerrar)
            .WithTags("Órdenes de trabajo")
            .WithName("EnviarOrdenTrabajoAInforme")
            .WithSummary("Cierra técnicamente una orden solo cuando todos sus análisis están completados.")
            .Produces<OrdenTrabajoRespuesta>()
            .Produces(401)
            .Produces(403)
            .Produces(404)
            .ProducesProblem(409)
            .ProducesProblem(412);

        app.MapGet("/api/v1/ot/{id:guid}", Obtener)
            .RequireAuthorization(Permisos.OtBandeja)
            .WithTags("Órdenes de trabajo")
            .WithName("ObtenerOrdenTrabajo")
            .WithSummary("Consulta una orden de trabajo y sus análisis sin información comercial.")
            .Produces<OrdenTrabajoRespuesta>()
            .Produces(404);

        app.MapPost("/api/v1/ot/{id:guid}/analisis/{otAnalisisId:guid}/seleccionar-variante", SeleccionarVariante)
            .RequireAuthorization(Permisos.ResultadoRegistrar)
            .WithTags("Órdenes de trabajo")
            .WithName("SeleccionarVarianteFormulaOrdenTrabajo")
            .WithSummary("Fija la variante activa que utilizará un análisis antes de iniciar su resultado.")
            .Produces<OrdenTrabajoRespuesta>()
            .ProducesValidationProblem(422)
            .Produces(401).Produces(403).Produces(404).ProducesProblem(409);
        return app;
    }

    private static async Task<IResult> BandejaGeneral(AssayLabDbContext db, CancellationToken ct)
    {
        var ordenes = await ConsultaBandeja(db)
            .Where(x => x.Estado != EstadoOrdenTrabajo.EnviadaAInforme)
            .OrderByDescending(x => x.Prioridad == PrioridadOrdenTrabajo.Urgente)
            .ThenBy(x => x.CreadoEn)
            .ToListAsync(ct);
        return Results.Ok(await MapearBandejaAsync(ordenes, db, ct));
    }

    private static async Task<IResult> BandejaPersonal(
        string? estado,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var filtro = string.IsNullOrWhiteSpace(estado) ? "editables" : estado.Trim().ToLowerInvariant();
        if (filtro is not ("editables" or "completadas"))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["estado"] = ["El estado debe ser 'editables' o 'completadas'."],
            });

        var consulta = ConsultaBandeja(db).Where(x => x.Asignaciones.Any(a => a.UsuarioId == usuarioId));
        consulta = filtro == "editables"
            ? consulta.Where(x => x.Estado != EstadoOrdenTrabajo.Completada && x.Estado != EstadoOrdenTrabajo.EnviadaAInforme)
            : consulta.Where(x => x.Estado == EstadoOrdenTrabajo.Completada || x.Estado == EstadoOrdenTrabajo.EnviadaAInforme);
        var ordenes = await consulta.OrderByDescending(x => x.ActualizadoEn).ToListAsync(ct);
        return Results.Ok(await MapearBandejaAsync(ordenes, db, ct));
    }

    private static async Task<IResult> Tomar(
        Guid id,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var orden = await db.OrdenesTrabajo.Include(x => x.Asignaciones).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (orden is null) return Results.NotFound();
        if (orden.Estado == EstadoOrdenTrabajo.EnviadaAInforme)
            return Results.Conflict(new { title = "La orden ya fue enviada a informe y no se puede tomar." });

        var existente = orden.Asignaciones.SingleOrDefault(x => x.UsuarioId == usuarioId);
        if (existente is not null)
            return Results.Ok(await MapearAsignacionAsync(existente, db, ct));

        orden.AsignarAnalista(usuarioId);
        var asignacion = orden.Asignaciones.Single(x => x.UsuarioId == usuarioId);
        auditoria.Registrar(new EventoAuditoriaNegocio(
            "OrdenTrabajo",
            orden.Id.ToString(),
            "ORDEN_TRABAJO_TOMADA",
            "OK",
            DespuesJson: JsonSerializer.Serialize(new { usuarioId })));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            var creadaConcurrentemente = await db.AsignacionesOrdenTrabajo.AsNoTracking()
                .SingleOrDefaultAsync(x => x.OrdenTrabajoId == id && x.UsuarioId == usuarioId, ct);
            if (creadaConcurrentemente is null) throw;
            return Results.Ok(await MapearAsignacionAsync(creadaConcurrentemente, db, ct));
        }

        return Results.Created($"/api/v1/ot/{id}", await MapearAsignacionAsync(asignacion, db, ct));
    }

    private static async Task<IResult> Obtener(Guid id, AssayLabDbContext db, CancellationToken ct)
    {
        var orden = await db.OrdenesTrabajo.AsNoTracking()
            .Include(x => x.Analisis).ThenInclude(x => x.Resultado).ThenInclude(x => x.Campos)
            .Include(x => x.Asignaciones)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (orden is null) return Results.NotFound();
        return Results.Ok(await MapearDetalleAsync(orden, db, ct));
    }

    private static async Task<IResult> SeleccionarVariante(
        Guid id,
        Guid otAnalisisId,
        SeleccionarVarianteRequest? solicitud,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        if (solicitud is null || solicitud.FormulaVersionId == Guid.Empty)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["formulaVersionId"] = ["Selecciona una variante válida."],
            }, statusCode: 422);

        var orden = await db.OrdenesTrabajo
            .Include(x => x.Analisis).ThenInclude(x => x.Resultado).ThenInclude(x => x.Campos)
            .Include(x => x.Asignaciones)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (orden is null) return Results.NotFound();
        if (!orden.Asignaciones.Any(x => x.UsuarioId == usuarioId)) return Results.Forbid();
        var detalle = orden.Analisis.SingleOrDefault(x => x.Id == otAnalisisId);
        if (detalle is null) return Results.NotFound();
        if (detalle.Estado != EstadoOrdenTrabajoAnalisis.Pendiente
            || detalle.Resultado.Estado != EstadoResultadoAnalisis.Pendiente)
            return Results.Conflict(new { title = "La variante solo puede elegirse antes de iniciar el análisis." });

        var formula = await db.FormulasVersion.AsNoTracking()
            .Include(x => x.Variables)
            .Include(x => x.Constantes)
            .Include(x => x.Dependencias)
            .Include(x => x.CalculosDerivados)
            .Include(x => x.CasosPrueba)
            .SingleOrDefaultAsync(x => x.Id == solicitud.FormulaVersionId
                && x.AnalisisId == detalle.AnalisisId
                && x.Estado == EstadoFormula.Activa, ct);
        if (formula is null)
            return Results.Conflict(new { title = "La variante seleccionada ya no está activa para este análisis." });

        try
        {
            if (formula.EsValorConstante())
            {
                detalle.Resultado.ConfigurarValorConstante(
                    formula.Id, formula.Expresion, formula.UnidadResultado);
            }
            else
            {
                detalle.Resultado.ConfigurarFormula(
                    formula.Id,
                    formula.UnidadResultado,
                    formula.Variables.OrderBy(x => x.Orden).Select(x => new DefinicionCampoResultado(
                        x.Nombre,
                        x.Etiqueta,
                        x.Unidad,
                        x.Tipo switch
                        {
                            TipoVariableFormula.Decimal => TipoCampoResultado.Decimal,
                            TipoVariableFormula.Entero => TipoCampoResultado.Entero,
                            _ => TipoCampoResultado.Texto,
                        },
                        x.Orden)));
            }
            await db.SaveChangesAsync(ct);
            return Results.Ok(await MapearDetalleAsync(orden, db, ct));
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { title = ex.Message });
        }
    }

    private static async Task<IResult> EnviarAInforme(
        Guid id,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        IAuditoria auditoria,
        TimeProvider reloj,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var orden = await db.OrdenesTrabajo
            .Include(x => x.Analisis).ThenInclude(x => x.Resultado).ThenInclude(x => x.Campos)
            .Include(x => x.Asignaciones)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (orden is null) return Results.NotFound();
        if (!orden.Asignaciones.Any(x => x.UsuarioId == usuarioId)) return Results.Forbid();
        if (orden.Estado == EstadoOrdenTrabajo.EnviadaAInforme)
            return Results.Ok(await MapearDetalleAsync(orden, db, ct));

        try
        {
            var ahora = reloj.GetUtcNow().UtcDateTime;
            orden.EnviarAInforme(usuarioId, ahora);
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "OrdenTrabajo",
                orden.Id.ToString(),
                "ORDEN_TRABAJO_ENVIADA_A_INFORME",
                "OK",
                DespuesJson: JsonSerializer.Serialize(new
                {
                    orden.Estado,
                    orden.EnviadaAInformePorId,
                    orden.EnviadaAInformeEn,
                })));
            await db.SaveChangesAsync(ct);
            return Results.Ok(await MapearDetalleAsync(orden, db, ct));
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { title = ex.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var actual = await db.OrdenesTrabajo.AsNoTracking()
                .Include(x => x.Analisis).ThenInclude(x => x.Resultado).ThenInclude(x => x.Campos)
                .Include(x => x.Asignaciones)
                .SingleOrDefaultAsync(x => x.Id == id, ct);
            if (actual is null) return Results.NotFound();
            if (actual.Estado == EstadoOrdenTrabajo.EnviadaAInforme)
                return Results.Ok(await MapearDetalleAsync(actual, db, ct));
            return Results.Problem(
                statusCode: StatusCodes.Status412PreconditionFailed,
                title: "La orden fue modificada por otro usuario. Recargue antes de continuar.",
                extensions: new Dictionary<string, object?> { ["codigo"] = "ORDEN_CONFLICTO" });
        }
    }

    private static async Task<OrdenTrabajoRespuesta> MapearDetalleAsync(
        OrdenTrabajo orden,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var nombres = await ObtenerNombresAnalistasAsync(orden.Asignaciones.Select(x => x.UsuarioId), db, ct);
        var tiposCaptura = await db.Analisis.AsNoTracking()
            .Where(x => orden.Analisis.Select(a => a.AnalisisId).Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.TieneFormula, ct);
        var formulasCongeladas = orden.Analisis
            .Where(x => x.Resultado.FormulaVersionId is not null)
            .Select(x => x.Resultado.FormulaVersionId!.Value)
            .ToArray();
        var idsAnalisis = orden.Analisis.Select(x => x.AnalisisId).Distinct().ToArray();
        var formulasDisponibles = await db.FormulasVersion.AsNoTracking()
            .Include(x => x.Variables)
            .Include(x => x.Constantes)
            .Include(x => x.Dependencias)
            .Include(x => x.CalculosDerivados)
            .Include(x => x.CasosPrueba)
            .Where(x => idsAnalisis.Contains(x.AnalisisId) && x.Estado == EstadoFormula.Activa)
            .OrderBy(x => x.NumeroVersion)
            .ToListAsync(ct);
        var versionesFormula = formulasDisponibles
            .Where(x => formulasCongeladas.Contains(x.Id))
            .ToDictionary(x => x.Id, x => x.NumeroVersion);
        var variantesPorAnalisis = formulasDisponibles
            .GroupBy(x => x.AnalisisId)
            .ToDictionary(
                x => x.Key,
                x => (IReadOnlyList<VarianteFormulaRespuesta>)x.Select(formula =>
                    new VarianteFormulaRespuesta(
                        formula.Id,
                        formula.NumeroVersion,
                        formula.EsValorConstante() ? "valorConstante" : "formula",
                        formula.EsValorConstante()
                            ? $"Valor fijo: {formula.Expresion} {formula.UnidadResultado}".Trim()
                            : $"Fórmula V{formula.NumeroVersion}",
                        formula.UnidadResultado)).ToArray());
        return new OrdenTrabajoRespuesta(
            orden.Id,
            orden.SolicitudId,
            orden.CotizacionId,
            orden.NumeroOrden,
            orden.Estado.ToString(),
            orden.Prioridad.ToString(),
            orden.DocumentoId,
            orden.CreadoEn,
            orden.EnviadaAInformePorId,
            orden.EnviadaAInformeEn,
            CalcularAvance(orden),
            orden.Asignaciones.OrderBy(x => x.CreadoEn)
                .Select(x => new AnalistaAsignadoRespuesta(x.UsuarioId, nombres.GetValueOrDefault(x.UsuarioId, "Analista"), x.CreadoEn))
                .ToArray(),
            orden.Analisis.OrderBy(x => x.MuestraNombre).ThenBy(x => x.CodigoAnalisis)
                .Select(x =>
                {
                    var esFormula = tiposCaptura.GetValueOrDefault(x.AnalisisId);
                    var valor = esFormula
                        ? x.Resultado.ValorCalculado
                        : x.Resultado.Campos.SingleOrDefault(c => c.Clave == "valor")?.Valor;
                    return new OrdenTrabajoAnalisisRespuesta(
                        x.Id, x.MuestraId, x.MuestraNombre, x.AnalisisId, x.CodigoAnalisis,
                        x.DescripcionAnalisis, x.MetodoNorma, x.Unidad, x.Estado.ToString(),
                        esFormula ? "formula" : "directa",
                        x.Resultado.FormulaVersionId,
                        x.Resultado.FormulaVersionId is Guid formulaId
                            ? versionesFormula.GetValueOrDefault(formulaId)
                            : null,
                        variantesPorAnalisis.GetValueOrDefault(x.AnalisisId, []),
                        valor,
                        x.Resultado.UnidadResultado ?? x.Unidad,
                        x.Resultado.EditadoEn);
                })
                .ToArray());
    }

    private static IQueryable<OrdenTrabajo> ConsultaBandeja(AssayLabDbContext db) =>
        db.OrdenesTrabajo.AsNoTracking().Include(x => x.Analisis).Include(x => x.Asignaciones);

    private static async Task<IReadOnlyList<OrdenTrabajoBandejaRespuesta>> MapearBandejaAsync(
        IReadOnlyList<OrdenTrabajo> ordenes,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var nombres = await ObtenerNombresAnalistasAsync(
            ordenes.SelectMany(x => x.Asignaciones).Select(x => x.UsuarioId), db, ct);
        return ordenes.Select(orden => new OrdenTrabajoBandejaRespuesta(
            orden.Id,
            orden.NumeroOrden,
            orden.Estado.ToString(),
            orden.Prioridad.ToString(),
            orden.CreadoEn,
            CalcularAvance(orden),
            orden.Analisis.Count,
            orden.Analisis.Count(x => x.Estado == EstadoOrdenTrabajoAnalisis.Completado),
            orden.Analisis.Select(x => x.MuestraNombre).Distinct().Order().ToArray(),
            orden.Asignaciones.OrderBy(x => x.CreadoEn)
                .Select(x => new AnalistaAsignadoRespuesta(x.UsuarioId, nombres.GetValueOrDefault(x.UsuarioId, "Analista"), x.CreadoEn))
                .ToArray())).ToArray();
    }

    private static async Task<Dictionary<Guid, string>> ObtenerNombresAnalistasAsync(
        IEnumerable<Guid> ids,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var unicos = ids.Distinct().ToArray();
        return unicos.Length == 0
            ? []
            : await db.Users.AsNoTracking().Where(x => unicos.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Nombre, ct);
    }

    private static int CalcularAvance(OrdenTrabajo orden)
    {
        if (orden.Analisis.Count == 0) return 0;
        var completados = orden.Analisis.Count(x => x.Estado == EstadoOrdenTrabajoAnalisis.Completado);
        return (int)Math.Round(completados * 100m / orden.Analisis.Count, MidpointRounding.AwayFromZero);
    }

    private static async Task<AsignacionOrdenTrabajoRespuesta> MapearAsignacionAsync(
        AsignacionOrdenTrabajo asignacion,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var nombre = await db.Users.AsNoTracking().Where(x => x.Id == asignacion.UsuarioId)
            .Select(x => x.Nombre).SingleAsync(ct);
        return new AsignacionOrdenTrabajoRespuesta(asignacion.Id, asignacion.OrdenTrabajoId, asignacion.UsuarioId, nombre, asignacion.CreadoEn);
    }

    private static bool ObtenerUsuarioId(ClaimsPrincipal principal, out Guid usuarioId) => Guid.TryParse(
        principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out usuarioId);

    public sealed record OrdenTrabajoRespuesta(
        Guid Id, Guid SolicitudId, Guid CotizacionId, string NumeroOrden, string Estado,
        string Prioridad, Guid? DocumentoId, DateTime CreadaEn,
        Guid? EnviadaAInformePorId, DateTime? EnviadaAInformeEn, int AvancePorcentaje,
        IReadOnlyList<AnalistaAsignadoRespuesta> AnalistasAsignados,
        IReadOnlyList<OrdenTrabajoAnalisisRespuesta> Analisis);

    public sealed record OrdenTrabajoAnalisisRespuesta(
        Guid Id, Guid MuestraId, string MuestraNombre, Guid AnalisisId, string CodigoAnalisis,
        string DescripcionAnalisis, string? MetodoNorma, string? Unidad, string Estado,
        string TipoCaptura, Guid? FormulaVersionId, int? FormulaVersion,
        IReadOnlyList<VarianteFormulaRespuesta> VariantesFormula, string? ValorResultado,
        string? UnidadResultado, DateTime? ResultadoRegistradoEn);

    public sealed record VarianteFormulaRespuesta(
        Guid Id, int NumeroVersion, string Tipo, string Resumen, string UnidadResultado);

    public sealed record SeleccionarVarianteRequest(Guid FormulaVersionId);

    public sealed record AnalistaAsignadoRespuesta(Guid UsuarioId, string Nombre, DateTime TomadaEn);

    public sealed record OrdenTrabajoBandejaRespuesta(
        Guid Id, string NumeroOrden, string Estado, string Prioridad, DateTime CreadaEn,
        int AvancePorcentaje, int TotalAnalisis, int AnalisisCompletados,
        IReadOnlyList<string> Muestras, IReadOnlyList<AnalistaAsignadoRespuesta> AnalistasAsignados);

    public sealed record AsignacionOrdenTrabajoRespuesta(
        Guid Id, Guid OrdenTrabajoId, Guid UsuarioId, string NombreAnalista, DateTime TomadaEn);
}
