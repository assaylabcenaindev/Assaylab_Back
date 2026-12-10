using System.Data;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Formulas;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Formulas;

public static class EndpointsFormulas
{
    private static readonly Regex DecimalCanonico = new(
        "^-?(?:0|[1-9][0-9]*)(?:\\.[0-9]+)?(?:[eE][+-]?[0-9]+)?$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public static IEndpointRouteBuilder MapearFormulas(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/formulas")
            .RequireAuthorization(Permisos.FormulasGestionar)
            .WithTags("Fórmulas");

        grupo.MapGet("", Listar)
            .WithName("ListarFormulas")
            .WithSummary("Lista las versiones de fórmula, opcionalmente por análisis.")
            .Produces<IReadOnlyList<FormulaRespuesta>>()
            .Produces(401).Produces(403);

        grupo.MapGet("/catalogo", CatalogoPaginado).WithName("CatalogoPaginadoFormulas");
        grupo.MapGet("/analisis/{analisisId:guid}/variantes", Variantes).WithName("VariantesResumenFormulas");
        grupo.MapGet("/variantes/{varianteId:guid}/usos", UsosVariante)
            .WithName("ConsultarUsosVarianteFormula")
            .WithSummary("Consulta órdenes e informes vinculados a todas las versiones de una variante, sin modificar el histórico.")
            .Produces(200).Produces(400).Produces(401).Produces(403).Produces(404);
        grupo.MapGet("/analisis/{analisisId:guid}/historial", Historial).WithName("HistorialPaginadoFormulas");
        grupo.MapGet("/{id:guid}", ObtenerVersion).WithName("ObtenerVersionFormula");

        grupo.MapPost("", Crear)
            .WithName("CrearFormula")
            .WithSummary("Crea una versión inmutable de fórmula en estado borrador.")
            .Produces<FormulaRespuesta>(201)
            .ProducesValidationProblem()
            .Produces(401).Produces(403).Produces(409).Produces(422);

        grupo.MapPost("/simular", SimularBorrador)
            .WithName("SimularFormulaBorrador")
            .WithSummary("Evalúa una definición y valores temporales sin crear una versión.")
            .Produces<SimulacionBorradorRespuesta>()
            .ProducesValidationProblem()
            .Produces(401).Produces(403).Produces(422);

        grupo.MapPost("/cargar-formatos-reales", CargarFormatosReales)
            .WithName("CargarFormulasFormatosReales")
            .WithSummary("Carga de forma idempotente las fórmulas verificadas y los resultados directos identificados en los formatos del laboratorio.")
            .Produces<CargaFormatosRespuesta>()
            .Produces(401).Produces(403).Produces(422);

        grupo.MapPost("/{id:guid}/probar", Probar)
            .WithName("ProbarFormula")
            .WithSummary("Evalúa una fórmula con valores temporales sin guardar el resultado.")
            .Produces<PruebaFormulaRespuesta>()
            .Produces(401).Produces(403).Produces(404).Produces(422);

        grupo.MapPost("/{id:guid}/validar", Validar)
            .WithName("ValidarFormula")
            .WithSummary("Ejecuta todos los casos esperados y valida la versión cuando pasan.")
            .Produces<ValidacionFormulaRespuesta>()
            .Produces(401).Produces(403).Produces(404).Produces(409).Produces(422);

        grupo.MapPost("/{id:guid}/aprobar", Aprobar)
            .WithName("AprobarFormula")
            .WithSummary("Aprueba una versión validada antes de publicarla.")
            .Produces(204).Produces(401).Produces(403).Produces(404).Produces(409);

        grupo.MapPost("/{id:guid}/activar", Activar)
            .WithName("ActivarFormula")
            .WithSummary("Activa una variante de cálculo sin retirar las demás variantes activas del análisis.")
            .Produces(204).Produces(401).Produces(403).Produces(404).Produces(409).Produces(422);

        grupo.MapPost("/{id:guid}/retirar", Retirar)
            .WithName("RetirarFormula")
            .WithSummary("Retira una fórmula activa sin afectar resultados históricos.")
            .Produces(204).Produces(401).Produces(403).Produces(404).Produces(409);

        return app;
    }

    private static async Task<IResult> Listar(Guid? analisisId, AssayLabDbContext db, CancellationToken ct)
    {
        var consulta = db.FormulasVersion.AsNoTracking()
            .Include(x => x.Variables)
            .Include(x => x.Constantes)
            .Include(x => x.Dependencias)
            .Include(x => x.CalculosDerivados)
            .Include(x => x.CasosPrueba)
            .AsQueryable();
        if (analisisId is not null) consulta = consulta.Where(x => x.AnalisisId == analisisId);
        var formulas = await consulta.OrderBy(x => x.AnalisisId).ThenByDescending(x => x.NumeroVersion).ToListAsync(ct);
        return Results.Ok(formulas.Select(Mapear).ToArray());
    }

    private static async Task<IResult> CatalogoPaginado(int pagina, string? filtro, bool? configuradas,
        decimal? minimo, decimal? maximo, AssayLabDbContext db, CancellationToken ct)
    {
        if (pagina is < 1 or > 1_000_000 || minimo > maximo) return Results.BadRequest();
        var vigentes = db.FormulasVersion.AsNoTracking().Where(x => x.Estado != EstadoFormula.Retirada);
        var consulta = db.Analisis.AsNoTracking().Where(x => x.Activo)
            .Select(x => new
            {
                x.Id,
                x.Codigo,
                x.Nombre,
                x.Unidad,
                x.Activo,
                TieneFormula = x.TieneFormula || db.FormulasVersion.Any(v => v.AnalisisId == x.Id),
                PrecioVigente = x.Precios.Where(p => p.ListaPrecio.Activa).Select(p => (decimal?)p.Precio).FirstOrDefault(),
                Variantes = db.FormulasVersion.Where(v => v.AnalisisId == x.Id).Select(v => v.VarianteId).Distinct().Count(),
                Versiones = db.FormulasVersion.Count(v => v.AnalisisId == x.Id),
                Activa = vigentes.Any(v => v.AnalisisId == x.Id && v.Estado == EstadoFormula.Activa),
                Estado = db.FormulasVersion.Where(v => v.AnalisisId == x.Id).OrderByDescending(v => v.Estado == EstadoFormula.Activa).ThenByDescending(v => v.NumeroVersion)
                    .Select(v => (EstadoFormula?)v.Estado).FirstOrDefault(),
            });
        if (configuradas == true) consulta = consulta.Where(x => x.Variantes > 0);
        if (!string.IsNullOrWhiteSpace(filtro))
        {
            var patron = $"%{filtro.Trim()}%";
            consulta = consulta.Where(x => EF.Functions.ILike(x.Codigo, patron) || EF.Functions.ILike(x.Nombre, patron));
        }
        if (minimo is decimal desde) consulta = consulta.Where(x => (x.PrecioVigente ?? 0) >= desde);
        if (maximo is decimal hasta) consulta = consulta.Where(x => (x.PrecioVigente ?? 0) <= hasta);
        var filas = await consulta.OrderBy(x => x.Codigo).ThenBy(x => x.Id)
            .Skip((pagina - 1) * 20).Take(21).ToListAsync(ct);
        return Results.Ok(new { items = filas.Take(20), pagina, haySiguiente = filas.Count > 20 });
    }

    private static async Task<IResult> Variantes(Guid analisisId, AssayLabDbContext db, CancellationToken ct)
    {
        var versiones = await db.FormulasVersion.AsNoTracking().Where(x => x.AnalisisId == analisisId)
            .Include(x => x.Variables).Include(x => x.Constantes).Include(x => x.Dependencias).Include(x => x.CalculosDerivados)
            .Include(x => x.CasosPrueba).AsSplitQuery().ToArrayAsync(ct);
        var items = versiones.GroupBy(x => x.VarianteId)

            .Select(g => new
            {
                Id = g.Key,
                Cantidad = g.Count(),
                NumeroVariante = g.Min(x => x.NumeroVariante),
                Activa = g.Any(x => x.Estado == EstadoFormula.Activa),
                Actual = g.OrderByDescending(x => x.NumeroVersion).Select(x => new
                {
                    x.Id,
                    x.NumeroVersion,
                    x.Nombre,
                    x.MetodoNorma,
                    x.LimiteCuantificacion,
                    x.Estado,
                    Expresion = ExpresionVisible(x),
                    x.UnidadResultado,
                    x.EscalaResultado,
                    CamposEntrada = x.Variables.Count,
                    CantidadConstantes = x.Constantes.Count,
                    CantidadDependencias = x.Dependencias.Count,
                    EsDirecta = x.Expresion == "resultado" && x.Variables.Any() && !x.Constantes.Any()
                        && !x.Dependencias.Any() && !x.CalculosDerivados.Any(),
                    SinEntradas = !x.Variables.Any() && !x.Constantes.Any() && !x.Dependencias.Any()
                        && !x.CalculosDerivados.Any() && !x.CasosPrueba.Any(),
                }).First(),
            }).OrderBy(x => x.NumeroVariante).ThenBy(x => x.Id).ToArray();
        return Results.Ok(items);
    }

    private static string ExpresionVisible(FormulaVersion formula)
    {
        var etiquetas = formula.Variables.Select(v => (v.Nombre, v.Etiqueta))
            .Concat(formula.Constantes.Select(v => (v.Nombre, v.Etiqueta)))
            .Concat(formula.Dependencias.Select(v => (v.Nombre, v.Etiqueta)))
            .Concat(formula.CalculosDerivados.Select(v => (v.Nombre, v.Etiqueta)))
            .ToDictionary(v => v.Nombre, v => v.Etiqueta);
        return System.Text.RegularExpressions.Regex.Replace(formula.Expresion, @"[A-Za-z_][A-Za-z0-9_]*", m => etiquetas.GetValueOrDefault(m.Value, m.Value));
    }

    private static async Task<IResult> UsosVariante(
        Guid varianteId, int? pagina, AssayLabDbContext db, CancellationToken ct)
    {
        var numeroPagina = pagina ?? 1;
        if (numeroPagina is < 1 or > 1_000_000) return Results.BadRequest();
        var versiones = db.FormulasVersion.AsNoTracking().Where(f => f.VarianteId == varianteId);
        if (!await versiones.AnyAsync(ct)) return Results.NotFound();
        var versionesIds = versiones.Select(f => f.Id);
        var ordenesIds = db.ResultadosAnalisis.AsNoTracking()
            .Where(r => r.FormulaVersionId.HasValue && versionesIds.Contains(r.FormulaVersionId.Value))
            .Select(r => r.OrdenTrabajoAnalisis.OrdenTrabajoId).Distinct();
        var consulta = from informe in db.InformesResultados.AsNoTracking()
                       join orden in db.OrdenesTrabajo.AsNoTracking() on informe.OrdenTrabajoId equals orden.Id
                       where ordenesIds.Contains(orden.Id)
                       select new
                       {
                           InformeId = informe.Id,
                           OrdenTrabajoId = orden.Id,
                           orden.NumeroOrden,
                           informe.NumeroVersion,
                           informe.Estado,
                           informe.CreadoEn,
                           Vigente = !db.InformesResultados.Any(n =>
                               n.OrdenTrabajoId == orden.Id && n.NumeroVersion > informe.NumeroVersion),
                       };
        var totalInformes = await consulta.CountAsync(ct);
        var totalOrdenes = await ordenesIds.CountAsync(ct);
        var filas = await consulta.OrderByDescending(i => i.CreadoEn).ThenBy(i => i.InformeId)
            .Skip((numeroPagina - 1) * 20).Take(20).ToListAsync(ct);
        var paginaOrdenes = await db.OrdenesTrabajo.AsNoTracking().Where(o => ordenesIds.Contains(o.Id))
            .OrderByDescending(o => o.CreadoEn).ThenBy(o => o.Id)
            .Skip((numeroPagina - 1) * 20).Take(20)
            .Select(o => new { OrdenTrabajoId = o.Id, o.NumeroOrden, o.Estado }).ToListAsync(ct);
        var idsPagina = filas.Select(i => i.OrdenTrabajoId)
            .Concat(paginaOrdenes.Select(o => o.OrdenTrabajoId)).Distinct().ToArray();
        var utilizadas = await (from resultado in db.ResultadosAnalisis.AsNoTracking()
                                join formula in versiones on resultado.FormulaVersionId equals (Guid?)formula.Id
                                where idsPagina.Contains(resultado.OrdenTrabajoAnalisis.OrdenTrabajoId)
                                select new
                                {
                                    resultado.OrdenTrabajoAnalisis.OrdenTrabajoId,
                                    formula.NumeroVersion,
                                }).Distinct().ToListAsync(ct);
        return Results.Ok(new
        {
            VarianteId = varianteId,
            TotalInformes = totalInformes,
            TotalOrdenes = totalOrdenes,
            Pagina = numeroPagina,
            HaySiguiente = numeroPagina * 20 < Math.Max(totalInformes, totalOrdenes),
            Ordenes = paginaOrdenes.Select(o => new
            {
                o.OrdenTrabajoId,
                o.NumeroOrden,
                Estado = o.Estado.ToString(),
                VersionesFormula = utilizadas.Where(v => v.OrdenTrabajoId == o.OrdenTrabajoId)
                    .Select(v => v.NumeroVersion).Order().ToArray(),
            }),
            Items = filas.Select(i => new
            {
                i.InformeId,
                i.OrdenTrabajoId,
                i.NumeroOrden,
                i.NumeroVersion,
                Estado = i.Estado.ToString(),
                i.CreadoEn,
                i.Vigente,
                VersionesFormula = utilizadas.Where(v => v.OrdenTrabajoId == i.OrdenTrabajoId)
                    .Select(v => v.NumeroVersion).Order().ToArray(),
            }),
        });
    }

    private static async Task<IResult> Historial(Guid analisisId, Guid? varianteId, int pagina, AssayLabDbContext db, CancellationToken ct)
    {
        if (pagina is < 1 or > 1_000_000) return Results.BadRequest();
        var consulta = db.FormulasVersion.AsNoTracking().Where(x => x.AnalisisId == analisisId);
        if (varianteId is Guid variante) consulta = consulta.Where(x => x.VarianteId == variante);
        var filas = await consulta.OrderByDescending(x => x.NumeroVersion).ThenByDescending(x => x.Id)
            .Skip((pagina - 1) * 20).Take(21)
            .Select(x => new
            {
                x.Id,
                x.AnalisisId,
                x.VarianteId,
                x.NumeroVersion,
                x.Nombre,
                x.Expresion,
                x.UnidadResultado,
                x.Estado,
                EsDirecta = x.Expresion == "resultado" && x.Variables.Any() && !x.Constantes.Any()
                    && !x.Dependencias.Any() && !x.CalculosDerivados.Any(),
                SinEntradas = !x.Variables.Any() && !x.Constantes.Any() && !x.Dependencias.Any()
                    && !x.CalculosDerivados.Any() && !x.CasosPrueba.Any(),
            }).ToListAsync(ct);
        var items = filas.Take(20).Select(x => new
        {
            x.Id,
            x.AnalisisId,
            x.VarianteId,
            x.NumeroVersion,
            x.Nombre,
            x.Expresion,
            x.UnidadResultado,
            x.Estado,
            TipoConfiguracion = x.EsDirecta ? TipoConfiguracionFormula.ResultadoDirecto
                : x.SinEntradas && decimal.TryParse(x.Expresion, NumberStyles.Number, CultureInfo.InvariantCulture, out _)
                    ? TipoConfiguracionFormula.ValorConstante : TipoConfiguracionFormula.Formula,
        });
        return Results.Ok(new { items, pagina, haySiguiente = filas.Count > 20 });
    }

    private static async Task<IResult> ObtenerVersion(Guid id, AssayLabDbContext db, CancellationToken ct)
    {
        var version = await db.FormulasVersion.AsNoTracking().AsSplitQuery()
            .Include(x => x.Variables).Include(x => x.Constantes).Include(x => x.Dependencias)
            .Include(x => x.CalculosDerivados).Include(x => x.CasosPrueba)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        return version is null ? Results.NotFound() : Results.Ok(Mapear(version));
    }

    private static async Task<IResult> Crear(
        CrearFormulaRequest? solicitud,
        AssayLabDbContext db,
        EvaluadorFormulaDecimal evaluador,
        TimeProvider reloj,
        CancellationToken ct)
    {
        if (solicitud is null)
            return Invalida("formula", "La definición de la fórmula es obligatoria.");
        if (solicitud.AnalisisId == Guid.Empty)
            return Invalida("analisisId", "El análisis es obligatorio.");
        if (string.IsNullOrWhiteSpace(solicitud.Nombre))
            return Invalida("nombre", "El nombre de la fórmula es obligatorio.");
        if (solicitud.Nombre.Trim().Length > 200)
            return Invalida("nombre", "El nombre de la fórmula admite hasta 200 caracteres.");
        if (string.IsNullOrWhiteSpace(solicitud.MetodoNorma) || solicitud.MetodoNorma.Length > 500)
            return Invalida("metodoNorma", "El método es obligatorio y admite hasta 500 caracteres.");
        if (solicitud.LimiteCuantificacion?.Length > 200)
            return Invalida("limiteCuantificacion", "El límite admite hasta 200 caracteres.");
        if (solicitud.SoloCotizacion && solicitud.TipoConfiguracion != TipoConfiguracionFormula.ResultadoDirecto)
            return Invalida("soloCotizacion", "Un servicio solo comercial debe usar resultado directo.");

        if (solicitud.MantenerVariante && (solicitud.VarianteId is null || solicitud.VarianteId == Guid.Empty))
            return Invalida("varianteId", "Selecciona la variante de la que crearás una nueva versión.");
        if (solicitud.VarianteId is Guid varianteOrigen)
        {
            var origen = await db.FormulasVersion.AsNoTracking().Where(f => f.AnalisisId == solicitud.AnalisisId && f.VarianteId == varianteOrigen)
                .OrderByDescending(f => f.NumeroVersion).FirstOrDefaultAsync(ct);
            if (origen is not null)
                solicitud = solicitud with { VarianteId = origen.ResolverVarianteDestino(solicitud.Nombre, solicitud.MetodoNorma, solicitud.MantenerVariante) };
        }
        if (solicitud.VarianteId is null && await db.FormulasVersion.AnyAsync(f => f.AnalisisId == solicitud.AnalisisId
            && f.Nombre == solicitud.Nombre.Trim() && f.MetodoNorma == solicitud.MetodoNorma.Trim()
            && f.UnidadResultado == solicitud.UnidadResultado
            && ((f.Expresion == "resultado") == (solicitud.TipoConfiguracion == TipoConfiguracionFormula.ResultadoDirecto)), ct))
            return Invalida("varianteId", "Ya existe una variante con ese nombre, método, unidad y tipo. Abre esa variante para crear otra versión.");

        var analisis = await db.Analisis.SingleOrDefaultAsync(x => x.Id == solicitud.AnalisisId, ct);
        if (analisis is null) return Results.UnprocessableEntity(new ErrorFormula("FORMULA_ANALISIS_INEXISTENTE", "El análisis indicado no existe."));
        if (!analisis.Activo)
            return Results.UnprocessableEntity(new ErrorFormula("FORMULA_ANALISIS_NO_HABILITADO", "El análisis debe estar activo."));
        if (AssayLab.Domain.Catalogo.ProductoTablaNutricional.EsCodigo(analisis.Codigo)
            && (solicitud.TipoConfiguracion != TipoConfiguracionFormula.ResultadoDirecto || !solicitud.SoloCotizacion))
            return Invalida("soloCotizacion", "TN es exclusivamente comercial: usa resultado directo y la opción Solo cotización. No genera OT ni resultado.");

        if (solicitud.TipoConfiguracion == TipoConfiguracionFormula.ResultadoDirecto)
            return await CrearResultadoDirecto(solicitud, analisis, db, reloj, ct);
        if (solicitud.TipoConfiguracion == TipoConfiguracionFormula.ValorConstante)
            return Results.UnprocessableEntity(new ErrorFormula(
                "FORMULA_VALOR_CONSTANTE_DESHABILITADO",
                "Los valores se registran por cada orden de trabajo. Crea una variante de resultado directo indicando únicamente la unidad."));
        if (solicitud.Variables is null
            || (solicitud.Variables.Count == 0 && solicitud.Dependencias is not { Count: > 0 }))
            return Invalida("variables", "La fórmula debe declarar al menos un campo o una dependencia.");

        var constantes = solicitud.Constantes ?? [];
        var dependencias = solicitud.Dependencias ?? [];
        var calculosDerivados = solicitud.CalculosDerivados ?? [];
        var casosPrueba = solicitud.CasosPrueba ?? [];
        var idsDependencias = dependencias.Select(x => x.AnalisisId).Distinct().ToArray();
        if (idsDependencias.Length > 0)
        {
            var existentes = await db.Analisis.AsNoTracking()
                .Where(x => idsDependencias.Contains(x.Id) && x.Activo)
                .Select(x => x.Id)
                .ToArrayAsync(ct);
            if (existentes.Length != idsDependencias.Length)
                return Results.UnprocessableEntity(new ErrorFormula(
                    "FORMULA_DEPENDENCIA_INEXISTENTE", "Una dependencia apunta a un análisis inexistente o inactivo."));
        }

        try
        {
            ValidarDefinicion(
                evaluador,
                solicitud.Expresion,
                solicitud.Variables.Where(x => x.Tipo != TipoVariableFormula.Texto).Select(x => x.Nombre)
                    .Concat(constantes.Select(x => x.Nombre))
                    .Concat(dependencias.Select(x => x.Nombre)),
                calculosDerivados);
        }
        catch (FormulaEvaluacionException ex)
        {
            return Results.UnprocessableEntity(new ErrorFormula(ex.Codigo, ex.Message));
        }

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var errorVariante = await ValidarTipoVarianteAsync(
            db, solicitud.AnalisisId, solicitud.VarianteId, solicitud.TipoConfiguracion, ct);
        if (errorVariante is not null)
            return Results.UnprocessableEntity(errorVariante);
        var numeroVersion = (await db.FormulasVersion
            .Where(x => x.AnalisisId == solicitud.AnalisisId && x.VarianteId == solicitud.VarianteId)
            .MaxAsync(x => (int?)x.NumeroVersion, ct) ?? 0) + 1;
        if (solicitud.NumeroVersionEsperado is { } esperada && esperada != numeroVersion)
            return Results.Conflict(new { title = "La variante tiene nuevas versiones. Recarga el historial antes de crear la siguiente." });
        FormulaVersion formula;
        try
        {
            formula = new FormulaVersion(
                solicitud.AnalisisId,
                numeroVersion,
                solicitud.Expresion,
                solicitud.UnidadResultado,
                solicitud.EscalaResultado,
                solicitud.Variables.Select(x => new VariableFormulaEntrada(x.Nombre, x.Etiqueta, x.Unidad, x.Tipo)),
                constantes.Select(x => new ConstanteFormulaEntrada(x.Nombre, x.Etiqueta, x.Unidad, x.Valor)),
                dependencias.Select(x => new DependenciaFormulaEntrada(
                    x.AnalisisId, x.Nombre, x.Etiqueta, x.Unidad)),
                calculosDerivados.Select(x => new CalculoDerivadoFormulaEntrada(
                    x.Nombre, x.Etiqueta, x.Unidad, x.Expresion, x.EsResultado)),
                solicitud.VarianteId,
                solicitud.Nombre);
            formula.Documentar(solicitud.MetodoNorma!, solicitud.LimiteCuantificacion);
            foreach (var caso in casosPrueba)
            {
                var valoresCaso = ParsearValoresPrueba(caso.Valores, formula, incluirConstantes: true);
                var resultadoCalculado = EvaluarFormula(evaluador, formula, valoresCaso);
                formula.CasosPrueba.Add(CasoPruebaFormula.DesdeSimulacion(
                    formula.Id,
                    caso.Nombre,
                    JsonSerializer.Serialize(NormalizarValoresPrueba(caso.Valores, formula)),
                    caso.ResultadoEsperado,
                    resultadoCalculado, caso.AceptarDiferencia));
            }
        }
        catch (ArgumentException ex)
        {
            return Invalida("formula", ex.Message);
        }
        catch (FormulaEvaluacionException ex)
        {
            return Results.UnprocessableEntity(new ErrorFormula(ex.Codigo, ex.Message));
        }

        db.FormulasVersion.Add(formula);
        if (!analisis.TieneFormula)
            analisis.Actualizar(analisis.Nombre, analisis.Tipo, analisis.MetodoNorma,
                analisis.Unidad, analisis.Referencia, true, AssayLab.Domain.Catalogo.TipoOrigenResultado.Formula);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { title = "Otra versión fue creada simultáneamente. Vuelva a intentar." });
        }

        return Results.Created($"/api/v1/formulas?analisisId={formula.AnalisisId}", Mapear(formula));
    }

    private static async Task<IResult> CrearResultadoDirecto(
        CrearFormulaRequest solicitud,
        AssayLab.Domain.Catalogo.Analisis analisis,
        AssayLabDbContext db,
        TimeProvider reloj,
        CancellationToken ct)
    {
        if (!solicitud.SoloCotizacion && string.IsNullOrWhiteSpace(solicitud.UnidadResultado))
            return Invalida("unidadResultado", "La unidad de medición es obligatoria.");

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var errorVariante = await ValidarTipoVarianteAsync(
            db, solicitud.AnalisisId, solicitud.VarianteId, solicitud.TipoConfiguracion, ct);
        if (errorVariante is not null)
            return Results.UnprocessableEntity(errorVariante);
        var numeroVersion = (await db.FormulasVersion
            .Where(x => x.AnalisisId == solicitud.AnalisisId && x.VarianteId == solicitud.VarianteId)
            .MaxAsync(x => (int?)x.NumeroVersion, ct) ?? 0) + 1;
        if (solicitud.NumeroVersionEsperado is { } esperada && esperada != numeroVersion)
            return Results.Conflict(new { title = "La variante tiene nuevas versiones. Recarga el historial antes de crear la siguiente." });
        FormulaVersion formula;
        try
        {
            formula = FormulaVersion.CrearResultadoDirecto(
                solicitud.AnalisisId,
                numeroVersion,
                solicitud.SoloCotizacion ? "N/A" : solicitud.UnidadResultado,
                reloj.GetUtcNow().UtcDateTime,
                solicitud.VarianteId,
                tipoResultado: solicitud.TipoResultadoDirecto,
                nombre: solicitud.Nombre,
                campos: solicitud.Variables is { Count: > 0 }
                    ? solicitud.Variables.Select(v => new VariableFormulaEntrada(v.Nombre, v.Etiqueta, v.Unidad, v.Tipo))
                    : null);
            formula.Documentar(solicitud.MetodoNorma!, solicitud.LimiteCuantificacion, solicitud.SoloCotizacion);
        }
        catch (ArgumentException ex)
        {
            return Invalida("resultadoDirecto", ex.Message);
        }

        db.FormulasVersion.Add(formula);
        if (solicitud.VarianteId is Guid varianteId)
        {
            var anteriorActiva = await db.FormulasVersion.SingleOrDefaultAsync(x =>
                x.AnalisisId == solicitud.AnalisisId
                && x.VarianteId == varianteId
                && x.Estado == EstadoFormula.Activa, ct);
            anteriorActiva?.Retirar(reloj.GetUtcNow().UtcDateTime);
        }
        if (!analisis.TieneFormula)
            analisis.Actualizar(analisis.Nombre, analisis.Tipo, analisis.MetodoNorma,
                analisis.Unidad, analisis.Referencia, true, AssayLab.Domain.Catalogo.TipoOrigenResultado.Formula);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { title = "Otra variante fue creada simultáneamente. Vuelva a intentar." });
        }

        return Results.Created($"/api/v1/formulas?analisisId={formula.AnalisisId}", Mapear(formula));
    }

    private static async Task<ErrorFormula?> ValidarTipoVarianteAsync(
        AssayLabDbContext db,
        Guid analisisId,
        Guid? varianteId,
        TipoConfiguracionFormula tipoSolicitado,
        CancellationToken ct)
    {
        if (varianteId is null || varianteId == Guid.Empty) return null;

        var versionExistente = await db.FormulasVersion
            .AsNoTracking()
            .Include(x => x.Variables)
            .Include(x => x.Constantes)
            .Include(x => x.Dependencias)
            .Include(x => x.CalculosDerivados)
            .Where(x => x.AnalisisId == analisisId && x.VarianteId == varianteId)
            .OrderByDescending(x => x.NumeroVersion)
            .FirstOrDefaultAsync(ct);
        if (versionExistente is null)
            return new ErrorFormula(
                "FORMULA_VARIANTE_INEXISTENTE", "La variante indicada no pertenece al análisis seleccionado.");

        var tipoExistente = versionExistente.EsResultadoDirecto()
            ? TipoConfiguracionFormula.ResultadoDirecto
            : versionExistente.EsValorConstante()
                ? TipoConfiguracionFormula.ValorConstante
                : TipoConfiguracionFormula.Formula;
        return tipoExistente == tipoSolicitado
            ? null
            : new ErrorFormula(
                "FORMULA_TIPO_VARIANTE_INMUTABLE",
                "Una variante conserva su tipo en todo el historial. Crea otra variante para cambiar entre fórmula calculada y resultado directo.");
    }

    private static async Task<IResult> Probar(
        Guid id,
        ProbarFormulaRequest? solicitud,
        AssayLabDbContext db,
        EvaluadorFormulaDecimal evaluador,
        CancellationToken ct)
    {
        var formula = await CargarFormulaAsync(db, id, seguimiento: false, ct);
        if (formula is null) return Results.NotFound();
        if (solicitud?.Valores is null)
            return Results.UnprocessableEntity(new ErrorFormula("FORMULA_VALORES_REQUERIDOS", "Los valores de prueba son obligatorios."));

        try
        {
            var valores = ParsearValoresPrueba(solicitud.Valores, formula, incluirConstantes: true);
            var resultado = EvaluarFormula(evaluador, formula, valores);
            return Results.Ok(new PruebaFormulaRespuesta(
                formula.Id,
                resultado.ToString(CultureInfo.InvariantCulture),
                formula.UnidadResultado,
                formula.EscalaResultado));
        }
        catch (FormulaEvaluacionException ex)
        {
            return Results.UnprocessableEntity(new ErrorFormula(ex.Codigo, ex.Message));
        }
    }

    private static IResult SimularBorrador(
        SimularFormulaRequest? solicitud,
        EvaluadorFormulaDecimal evaluador)
    {
        if (solicitud?.Formula is null || solicitud.Valores is null)
            return Invalida("formula", "La definición y los valores de simulación son obligatorios.");

        var definicion = solicitud.Formula;
        var constantes = definicion.Constantes ?? [];
        var dependencias = definicion.Dependencias ?? [];
        var calculosDerivados = definicion.CalculosDerivados ?? [];
        try
        {
            var formula = new FormulaVersion(
                definicion.AnalisisId,
                1,
                definicion.Expresion,
                definicion.UnidadResultado,
                definicion.EscalaResultado,
                definicion.Variables.Select(x => new VariableFormulaEntrada(x.Nombre, x.Etiqueta, x.Unidad, x.Tipo)),
                constantes.Select(x => new ConstanteFormulaEntrada(x.Nombre, x.Etiqueta, x.Unidad, x.Valor)),
                dependencias.Select(x => new DependenciaFormulaEntrada(x.AnalisisId, x.Nombre, x.Etiqueta, x.Unidad)),
                calculosDerivados.Select(x => new CalculoDerivadoFormulaEntrada(
                    x.Nombre, x.Etiqueta, x.Unidad, x.Expresion, x.EsResultado)),
                nombre: definicion.Nombre);
            ValidarDefinicion(evaluador, formula.Expresion, NombresEntradaFormula(formula),
                formula.CalculosDerivados.OrderBy(x => x.Orden)
                    .Select(x => new CalculoDerivadoFormulaRequest(x.Nombre, x.Etiqueta, x.Unidad, x.Expresion)));
            var valores = ParsearValoresPrueba(solicitud.Valores, formula, incluirConstantes: true);
            var resultado = EvaluarFormula(evaluador, formula, valores);
            return Results.Ok(new SimulacionBorradorRespuesta(
                resultado.ToString(CultureInfo.InvariantCulture),
                formula.UnidadResultado,
                formula.EscalaResultado,
                solicitud.ResultadoEsperado is { } esperado ? Math.Abs(resultado - esperado).ToString(CultureInfo.InvariantCulture) : null));
        }
        catch (ArgumentException ex)
        {
            return Invalida("formula", ex.Message);
        }
        catch (FormulaEvaluacionException ex)
        {
            return Results.UnprocessableEntity(new ErrorFormula(ex.Codigo, ex.Message));
        }
    }

    private static async Task<IResult> CargarFormatosReales(AssayLabDbContext db, CancellationToken ct)
        => Results.Ok(await CargarFormatosRealesEnBaseAsync(db, ct));

    public static async Task<CargaFormatosRespuesta> CargarFormatosRealesEnBaseAsync(
        AssayLabDbContext db,
        CancellationToken ct = default)
    {
        // La lista oficial conserva análisis retirados por trazabilidad. Las fórmulas nuevas
        // deben vincularse únicamente con el registro vigente que el usuario puede cotizar.
        var catalogo = await db.Analisis.Where(x => x.Activo).OrderBy(x => x.Codigo).ToListAsync(ct);
        var creadas = new List<string>();
        var omitidas = new List<string>();
        var faltantes = new List<string>();
        var siguienteVersionPorAnalisis = new Dictionary<Guid, int>();
        var aprobadorId = await db.Users.OrderBy(x => x.Id).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
        var ahora = DateTime.UtcNow;
        foreach (var plantilla in PlantillasReales())
        {
            var analisis = BuscarAnalisis(catalogo, plantilla.Codigos, plantilla.Nombres);
            if (analisis is null && plantilla.AnalisisNuevo is not null)
            {
                var nuevo = plantilla.AnalisisNuevo;
                analisis = new Analisis(
                    nuevo.Codigo,
                    nuevo.Nombre,
                    nuevo.Tipo,
                    nuevo.MetodoNorma,
                    nuevo.Unidad,
                    nuevo.Referencia,
                    true,
                    nuevo.TipoResultado);
                db.Analisis.Add(analisis);
                catalogo.Add(analisis);
            }
            if (analisis is null)
            {
                faltantes.Add(plantilla.Nombre);
                continue;
            }
            var versionesExistentes = await db.FormulasVersion
                .AsSplitQuery()
                .Include(x => x.Variables)
                .Include(x => x.Constantes)
                .Include(x => x.Dependencias)
                .Include(x => x.CalculosDerivados)
                .Include(x => x.CasosPrueba)
                .Where(x => x.AnalisisId == analisis.Id)
                .OrderByDescending(x => x.NumeroVersion)
                .ToListAsync(ct);
            var tipoResultado = plantilla.TipoResultado ?? TipoOrigenResultado.Formula;
            if (!analisis.TieneFormula || UnidadPendiente(analisis.Unidad)
                || plantilla.TipoResultado.HasValue && analisis.TipoResultado != tipoResultado)
                analisis.Actualizar(analisis.Nombre, analisis.Tipo, analisis.MetodoNorma,
                    UnidadPendiente(analisis.Unidad) ? plantilla.Unidad : analisis.Unidad,
                    analisis.Referencia, true, tipoResultado);
            var activaActualizada = versionesExistentes.FirstOrDefault(x =>
                x.Estado == EstadoFormula.Activa && CoincideConPlantilla(x, plantilla));
            if (activaActualizada is not null)
            {
                omitidas.Add($"{analisis.Codigo} — {analisis.Nombre}");
                continue;
            }
            var dependenciasPlantilla = new List<DependenciaFormulaEntrada>();
            foreach (var dependencia in plantilla.Dependencias ?? [])
            {
                var origen = BuscarAnalisis(catalogo, dependencia.Codigos, dependencia.Nombres);
                if (origen is null)
                {
                    faltantes.Add($"{plantilla.Nombre}: falta el análisis dependiente {dependencia.Etiqueta}");
                    dependenciasPlantilla.Clear();
                    break;
                }
                dependenciasPlantilla.Add(new DependenciaFormulaEntrada(
                    origen.Id, dependencia.Nombre, dependencia.Etiqueta, dependencia.Unidad));
            }
            if (dependenciasPlantilla.Count != (plantilla.Dependencias?.Length ?? 0)) continue;
            var versionAnterior = versionesExistentes.FirstOrDefault(x =>
                x.Estado == EstadoFormula.Activa
                && x.Constantes.OrderBy(c => c.Nombre).Select(c => (c.Nombre, c.Valor))
                    .SequenceEqual(plantilla.Constantes.OrderBy(c => c.Nombre).Select(c => (c.Nombre, c.Valor)))
                && (x.Variables.Select(v => v.Nombre).Intersect(
                    plantilla.Variables.Select(v => v.Nombre), StringComparer.Ordinal).Any()
                    || plantilla.Variables.Length == 0 && x.CasosPrueba.Any(c => c.Nombre == "Caso verificado del formato fuente")))
                ?? versionesExistentes.FirstOrDefault(x => x.Estado == EstadoFormula.Activa
                    && !x.EsResultadoDirecto() && !x.EsValorConstante()
                    && (x.Variables.Any(v => v.Nombre is "peso_caja" or "peso_crisol" or "meq_blanco" or "peso_balon" or "cloruro_sodio")
                        || plantilla.Nombre == "Proteína" && x.Expresion == "proteinaPromedio"
                            && x.Constantes.Any(c => c.Nombre == "factorProteina" && c.Valor == 6.25m)));
            var numeroVersion = versionAnterior is null ? 1
                : versionesExistentes.Where(v => v.VarianteId == versionAnterior.VarianteId).Max(v => v.NumeroVersion) + 1;
            var formula = new FormulaVersion(
                analisis.Id, numeroVersion, plantilla.Expresion, plantilla.Unidad, plantilla.Decimales,
                plantilla.Variables.Select(x => new VariableFormulaEntrada(x.Nombre, x.Etiqueta, x.Unidad, x.Tipo)),
                plantilla.Constantes.Select(x => new ConstanteFormulaEntrada(x.Nombre, x.Etiqueta, x.Unidad, x.Valor)),
                dependenciasPlantilla,
                plantilla.CalculosDerivados.Select(x => new CalculoDerivadoFormulaEntrada(
                    x.Nombre, x.Etiqueta, x.Unidad, x.Expresion, x.EsResultado)),
                versionAnterior?.VarianteId);
            if (plantilla.CalculosDerivados.Length > 0)
            {
                var valoresPrueba = plantilla.Valores
                    .Where(x => decimal.TryParse(x.Value, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out _))
                    .ToDictionary(x => x.Key,
                        x => decimal.Parse(x.Value, NumberStyles.Float, CultureInfo.InvariantCulture),
                        StringComparer.Ordinal);
                var obtenido = EvaluadorFormulaVersion.Evaluar(formula, valoresPrueba,
                    new EvaluadorFormulaDecimal());
                if (Math.Abs(obtenido - plantilla.Esperado) > plantilla.Tolerancia)
                    throw new InvalidOperationException(
                        $"El caso del formato {plantilla.Nombre} esperaba {plantilla.Esperado} y obtuvo {obtenido}.");
            }
            formula.CasosPrueba.Add(new CasoPruebaFormula(
                formula.Id, "Caso verificado del formato fuente",
                JsonSerializer.Serialize(plantilla.Valores, new JsonSerializerOptions()),
                plantilla.Esperado, plantilla.Tolerancia));
            if (aprobadorId.HasValue)
            {
                formula.Validar(ahora);
                formula.Aprobar(aprobadorId.Value, ahora);
                versionAnterior?.Retirar(ahora);
                formula.Activar(ahora);
            }
            db.FormulasVersion.Add(formula);
            creadas.Add($"{analisis.Codigo} — {analisis.Nombre}");
        }
        await db.SaveChangesAsync(ct);
        return new CargaFormatosRespuesta(creadas, omitidas, faltantes);
    }

    private static bool CoincideConPlantilla(FormulaVersion version, PlantillaReal plantilla) =>
        version.Expresion == plantilla.Expresion
        && version.UnidadResultado == plantilla.Unidad
        && version.EscalaResultado == plantilla.Decimales
        && version.Variables.OrderBy(x => x.Orden).Select(x => (x.Nombre, x.Etiqueta, x.Unidad, x.Tipo))
            .SequenceEqual(plantilla.Variables.Select(x => (x.Nombre, x.Etiqueta, x.Unidad, x.Tipo)))
        && version.Constantes.OrderBy(x => x.Nombre).Select(x => (x.Nombre, x.Etiqueta, x.Unidad, x.Valor))
            .SequenceEqual(plantilla.Constantes.OrderBy(x => x.Nombre).Select(x => (x.Nombre, x.Etiqueta, x.Unidad, x.Valor)))
        && version.Dependencias.OrderBy(x => x.Orden).Select(x => (x.Nombre, x.Etiqueta, x.Unidad))
            .SequenceEqual((plantilla.Dependencias ?? []).Select(x => (x.Nombre, x.Etiqueta, x.Unidad)))
        && version.CalculosDerivados.OrderBy(x => x.Orden)
            .Select(x => (x.Nombre, x.Etiqueta, x.Unidad, x.Expresion, x.EsResultado))
            .SequenceEqual(plantilla.CalculosDerivados.Select(x => (x.Nombre, x.Etiqueta, x.Unidad, x.Expresion, x.EsResultado)));

    private static Analisis? BuscarAnalisis(IReadOnlyList<Analisis> catalogo, string[] codigos, string[] nombres) =>
        codigos.Select(c => catalogo.FirstOrDefault(x => string.Equals(x.Codigo, c, StringComparison.OrdinalIgnoreCase))).FirstOrDefault(x => x is not null)
        ?? catalogo.FirstOrDefault(x => nombres.Any(n => x.Nombre.Contains(n, StringComparison.OrdinalIgnoreCase)));

    private static bool UnidadPendiente(string unidad) =>
        string.IsNullOrWhiteSpace(unidad)
        || unidad.Equals("Según método", StringComparison.OrdinalIgnoreCase)
        || unidad.Equals("Por definir", StringComparison.OrdinalIgnoreCase);

    private static IReadOnlyList<PlantillaReal> PlantillasReales()
    {
        var plantillas = new List<PlantillaReal>
        {
        new("Humedad", ["HUMEDAD","Hum"], ["Humedad"],
            "humedadPromedio", "%", 2,
            [T("numeroCaja1","Nº de caja — réplica 1","texto"),T("numeroCaja2","Nº de caja — réplica 2","texto"),V("pesoCaja1","Peso de caja — réplica 1","g"),V("pesoCaja2","Peso de caja — réplica 2","g"),V("pesoMuestra1","Peso de muestra — réplica 1","g"),V("pesoMuestra2","Peso de muestra — réplica 2","g"),V("pesoCajaResiduo1","Peso de caja + residuo — réplica 1","g"),V("pesoCajaResiduo2","Peso de caja + residuo — réplica 2","g")], [],
            [Z("pesoCajaMuestra1","Peso de caja + muestra — réplica 1","g","pesoCaja1 + pesoMuestra1"),Z("pesoCajaMuestra2","Peso de caja + muestra — réplica 2","g","pesoCaja2 + pesoMuestra2"),Z("pesoResiduo1","Peso de residuo — réplica 1","g","pesoCajaMuestra1 - pesoCajaResiduo1"),Z("pesoResiduo2","Peso de residuo — réplica 2","g","pesoCajaMuestra2 - pesoCajaResiduo2"),Z("humedad1","% Humedad — réplica 1","%","pesoResiduo1 / pesoMuestra1 * 100"),Z("humedad2","% Humedad — réplica 2","%","pesoResiduo2 / pesoMuestra2 * 100"),Z("humedadPromedio","Promedio de humedad","%","(humedad1 + humedad2) / 2")],
            D(("numeroCaja1","PD"),("numeroCaja2","H"),("pesoCaja1","52.4940"),("pesoCaja2","61.8987"),("pesoMuestra1","54.6257"),("pesoMuestra2","50.8886"),("pesoCajaResiduo1","52.6454"),("pesoCajaResiduo2","62.0390")),99.72m,.01m),
        new("Cenizas", ["PorCeni","CENIZAS","CEN"], ["Cenizas"],
            "cenizasPromedio", "%", 2,
            [T("numeroCrisol1","Nº de crisol — réplica 1","texto"),T("numeroCrisol2","Nº de crisol — réplica 2","texto"),V("pesoCrisol1","Peso de crisol — réplica 1","g"),V("pesoCrisol2","Peso de crisol — réplica 2","g"),V("pesoMuestra1","Peso de muestra — réplica 1","g"),V("pesoMuestra2","Peso de muestra — réplica 2","g"),V("pesoCrisolResiduo1","Peso de crisol + residuo — réplica 1","g"),V("pesoCrisolResiduo2","Peso de crisol + residuo — réplica 2","g")], [],
            [Z("pesoResiduo1","Peso de residuo — réplica 1","g","pesoCrisolResiduo1 - pesoCrisol1"),Z("pesoResiduo2","Peso de residuo — réplica 2","g","pesoCrisolResiduo2 - pesoCrisol2"),Z("cenizas1","% Cenizas — réplica 1","%","pesoResiduo1 / pesoMuestra1 * 100"),Z("cenizas2","% Cenizas — réplica 2","%","pesoResiduo2 / pesoMuestra2 * 100"),Z("cenizasPromedio","Promedio de cenizas","%","(cenizas1 + cenizas2) / 2")],
            D(("numeroCrisol1","D*"),("numeroCrisol2","D*"),("pesoCrisol1","17.7163"),("pesoCrisol2","17.7163"),("pesoMuestra1","3.5784"),("pesoMuestra2","3.5784"),("pesoCrisolResiduo1","17.7171"),("pesoCrisolResiduo2","17.7171")),.02m,.01m),
        new("Proteína", ["PROTEINA","Prot"], ["Proteina","Proteína"],
            "proteinaPromedio", "%", 2,
            [V("pesoMuestra1","Peso de muestra — réplica 1","g"),V("pesoMuestra2","Peso de muestra — réplica 2","g"),V("volAcido1","Volumen H2SO4 — réplica 1","mL"),V("volAcido2","Volumen H2SO4 — réplica 2","mL"),V("normalidadAcido1","Normalidad H2SO4 — réplica 1","N"),V("normalidadAcido2","Normalidad H2SO4 — réplica 2","N"),V("volBaseInicial1","Vinicial de NaOH — réplica 1","mL"),V("volBaseInicial2","Vinicial de NaOH — réplica 2","mL"),V("volBaseFinal1","Vfinal de NaOH — réplica 1","mL"),V("volBaseFinal2","Vfinal de NaOH — réplica 2","mL"),V("normalidadBase1","Normalidad NaOH — réplica 1","N"),V("normalidadBase2","Normalidad NaOH — réplica 2","N"),V("volAcidoBlanco","Volumen H2SO4 — blanco","mL"),V("normalidadAcidoBlanco","Normalidad H2SO4 — blanco","N"),V("volBaseInicialBlanco","Vinicial de NaOH — blanco","mL"),V("volBaseFinalBlanco","Vfinal de NaOH — blanco","mL"),V("normalidadBaseBlanco","Normalidad NaOH — blanco","N"),V("factorProteina1","Factor — réplica 1","factor"),V("factorProteina2","Factor — réplica 2","factor")],
            [],
            [Z("meqAcido1","V × N H2SO4 — réplica 1","meq","volAcido1 * normalidadAcido1"),Z("meqAcido2","V × N H2SO4 — réplica 2","meq","volAcido2 * normalidadAcido2"),Z("volBaseConsumido1","Vconsumido de NaOH — réplica 1","mL","volBaseFinal1 - volBaseInicial1"),Z("volBaseConsumido2","Vconsumido de NaOH — réplica 2","mL","volBaseFinal2 - volBaseInicial2"),Z("meqBase1","V × N NaOH — réplica 1","meq","volBaseConsumido1 * normalidadBase1"),Z("meqBase2","V × N NaOH — réplica 2","meq","volBaseConsumido2 * normalidadBase2"),Z("diferenciaMeq1","Meq ácido − Meq base — réplica 1","meq","meqAcido1 - meqBase1"),Z("diferenciaMeq2","Meq ácido − Meq base — réplica 2","meq","meqAcido2 - meqBase2"),Z("meqAcidoBlanco","V × N H2SO4 — blanco","meq","volAcidoBlanco * normalidadAcidoBlanco"),Z("volBaseConsumidoBlanco","Vconsumido de NaOH — blanco","mL","volBaseFinalBlanco - volBaseInicialBlanco"),Z("meqBaseBlanco","V × N NaOH — blanco","meq","volBaseConsumidoBlanco * normalidadBaseBlanco"),Z("meqBlanco","Meq blanco","meq","meqAcidoBlanco - meqBaseBlanco",true),Z("meqNeto1","Meq neto — réplica 1","meq","diferenciaMeq1 - meqBlanco"),Z("meqNeto2","Meq neto — réplica 2","meq","diferenciaMeq2 - meqBlanco"),Z("nitrogeno1","% N — réplica 1","%","1.4 * meqNeto1 / pesoMuestra1"),Z("nitrogeno2","% N — réplica 2","%","1.4 * meqNeto2 / pesoMuestra2"),Z("nitrogenoPromedio","x %N","%","(nitrogeno1 + nitrogeno2) / 2",true),Z("proteina1","% Proteína — réplica 1","%","nitrogeno1 * factorProteina1"),Z("proteina2","% Proteína — réplica 2","%","nitrogeno2 * factorProteina2"),Z("proteinaPromedio","x %P","%","(proteina1 + proteina2) / 2",true)],
            D(("pesoMuestra1","1.2765"),("pesoMuestra2","1.2765"),("volAcido1","50"),("volAcido2","50"),("normalidadAcido1","0.10508"),("normalidadAcido2","0.10508"),("volBaseInicial1","0"),("volBaseInicial2","0"),("volBaseFinal1","52.1"),("volBaseFinal2","52.1"),("normalidadBase1","0.098811"),("normalidadBase2","0.098811"),("volAcidoBlanco","25"),("normalidadAcidoBlanco","0.10508"),("volBaseInicialBlanco","0"),("volBaseFinalBlanco","26.5"),("normalidadBaseBlanco","0.098811"),("factorProteina1","6.25"),("factorProteina2","6.25")),.67m,.01m),
        new("Grasa total", ["GRASA-TOTAL","Gra","Grasa Tot"], ["Grasa Total"],
            "grasaPromedio", "%", 2,
            [V("pesoMuestraSeca1","Peso de muestra seca — réplica 1","g"),V("pesoMuestraSeca2","Peso de muestra seca — réplica 2","g"),V("pesoBalon1","Peso de balón — réplica 1","g"),V("pesoBalon2","Peso de balón — réplica 2","g"),V("pesoBalonResiduo1","Peso de balón+residuo — réplica 1","g"),V("pesoBalonResiduo2","Peso de balón+residuo — réplica 2","g")], [],
            [Z("pesoResiduo1","Peso del residuo — réplica 1","g","pesoBalonResiduo1 - pesoBalon1"),Z("pesoResiduo2","Peso del residuo — réplica 2","g","pesoBalonResiduo2 - pesoBalon2"),Z("correccion1","x — réplica 1","g","pesoMuestraSeca1 * humedad / (100 - humedad)"),Z("correccion2","x — réplica 2","g","pesoMuestraSeca2 * humedad / (100 - humedad)"),Z("pesoMuestraDirecta1","Peso de muestra directa — réplica 1","g","pesoMuestraSeca1 + correccion1"),Z("pesoMuestraDirecta2","Peso de muestra directa — réplica 2","g","pesoMuestraSeca2 + correccion2"),Z("grasa1","% Grasa — réplica 1","%","pesoResiduo1 / pesoMuestraDirecta1 * 100",true),Z("grasa2","% Grasa — réplica 2","%","pesoResiduo2 / pesoMuestraDirecta2 * 100",true),Z("grasaPromedio","Promedio de grasa","%","(grasa1 + grasa2) / 2",true)],
            D(("pesoMuestraSeca1","5"),("pesoMuestraSeca2","5"),("pesoBalon1","10"),("pesoBalon2","10"),("pesoBalonResiduo1","11"),("pesoBalonResiduo2","11"),("humedad","20")),16m,.01m,
            Dependencias: [B("humedad","% Humedad","%",["HUMEDAD","Hum"],["Humedad"])]),
        new("Fibra cruda", ["FibC","FiC"], ["Fibra Cruda"],
            "fibra", "%", 2,
            [V("pesoMuestraSeca","Peso de muestra seca y desengrasada","g"),V("pesoPapelCeniza","Peso del papel o peso del residuo de cenizas","g"),V("pesoPapelResiduo","Peso del papel+residuo o peso del residuo de fibra","g")], [],
            [Z("pesoResiduo","Peso del residuo","g","pesoPapelResiduo - pesoPapelCeniza"),Z("humedadGrasa","% Humedad + % Grasa","%","humedad + grasa1"),Z("materiaSeca","100 − (% Humedad + % Grasa)","%","100 - humedadGrasa"),Z("x","x","g","pesoMuestraSeca * humedadGrasa / materiaSeca"),Z("pesoMuestraDirecta","Peso de muestra directa","g","pesoMuestraSeca + x"),Z("fibra","% Fibra","%","pesoResiduo / pesoMuestraDirecta * 100",true)],
            D(("pesoMuestraSeca","1.509"),("pesoPapelCeniza","1.2958"),("pesoPapelResiduo","1.2958"),("humedad","1.874337793363"),("grasa1","0.103471700042")),0m,.01m,
            Dependencias: [B("humedad","% Humedad","%",["HUMEDAD","Hum"],["Humedad"]), B("grasa1","% Grasa — réplica 1","%",["GRASA-TOTAL","Gra"],["Grasa Total"])]),
        new("Carbohidratos totales", ["CarTot","CaNoFi"], ["Carbohidratos Totales","Carbohidratos No Fibrosos"],
            "carbohidratos", "%", 2,
            [], [],
            [Z("totalComponentes","Total de componentes medidos","%","humedad + cenizas + proteina + grasa + fibra"),Z("carbohidratos","% Carbohidratos totales","%","100 - totalComponentes",true)],
            D(("humedad","1.874337793363"),("cenizas","1.078395094360"),("proteina","0.667909126518"),("grasa","0.103471700042"),("fibra","0")),96.28m,.01m,
            Dependencias: [B("humedad","% Humedad","%",["HUMEDAD","Hum"],["Humedad"]),B("cenizas","% Cenizas","%",["PorCeni","CEN"],["Cenizas"]),B("proteina","% Proteína","%",["PROTEINA","Prot"],["Proteína","Proteina"]),B("grasa","% Grasa","%",["GRASA-TOTAL","Gra"],["Grasa Total"]),B("fibra","% Fibra","%",["FiC","FibC"],["Fibra Cruda"])]),
        new("Energía", ["ENERGIA","ENER","Energia"], ["Energia Total","Energía Total"],
            "energiaPorGramo", "cal/g", 2,
            [], [],
            [Z("energiaCarbohidratos","Energía de carbohidratos","cal/100 g","carbohidratos * 4"),Z("energiaProteina","Energía de proteína","cal/100 g","proteina * 4"),Z("energiaGrasa","Energía de grasa","cal/100 g","grasa * 9"),Z("energiaTotal","Total (cal/100g)","cal/100 g","energiaCarbohidratos + energiaProteina + energiaGrasa",true),Z("energiaPorGramo","Total (cal/g)","cal/g","energiaTotal / 100",true)],
            D(("carbohidratos","96.275886285717"),("proteina","0.667909126518"),("grasa","0.103471700042")),3.89m,.01m,
            Dependencias: [B("carbohidratos","% Carbohidratos totales","%",["CaNoFi","CarTot"],["Carbohidratos No Fibrosos","Carbohidratos Totales"]),B("proteina","% Proteína","%",["PROTEINA","Prot"],["Proteína","Proteina"]),B("grasa","% Grasa","%",["GRASA-TOTAL","Gra"],["Grasa Total"])]),
        new("Sodio desde cloruro de sodio", ["SODIO","ClSo-Vol","ClSo-So(Vol)"], ["Cloruro de Sodio/Sodio por Volumetria"],
            "sodioMg", "mg Na/100 g", 2,
            [V("cloruroSodio","Cantidad de cloruro de sodio en 100 g de muestra","g NaCl/100 g")],
            [C("pesoAtomicoNa","Peso atómico Sodio (Na)","g/mol",22.990m),C("pesoAtomicoCl","Peso atómico Cloro (Cl)","g/mol",35.453m)],
            [Z("pesoMolecularNaCl","Peso molecular Cloruro de Sodio (NaCl)","g/mol","pesoAtomicoNa + pesoAtomicoCl"),Z("sodioGramos","Cantidad de sodio en la muestra (g)","g Na/100 g","pesoAtomicoNa * cloruroSodio / pesoMolecularNaCl"),Z("sodioMg","Na (mg/100g)","mg Na/100 g","sodioGramos * 1000",true)],
            D(("cloruroSodio","1.14")),448.45m,.01m),
        new("Extracto seco", ["Extsele"], ["Extracto Seco"],
            "extractoSeco", "%", 2,
            [V("humedad","Humedad","%")], [],
            [Z("extractoSeco","Extracto seco","%","100 - humedad")],
            D(("humedad","12.5")),87.5m,.01m),
        new("Grasa en extracto seco", ["Porcentaje Gr ExSEc"], ["Grasa en Extracto Seco"],
            "grasaExtractoSeco", "%", 2,
            [V("grasaTotal","Grasa total","%"),V("extractoSeco","Extracto seco","%")], [],
            [Z("grasaExtractoSeco","Grasa en extracto seco","%","grasaTotal / extractoSeco * 100")],
            D(("grasaTotal","20"),("extractoSeco","80")),25m,.01m),
        new("Sólidos totales", ["SoTot"], ["Solidos Totales","Sólidos Totales"],
            "solidosTotales", "%", 2,
            [V("humedad","Humedad","%")], [],
            [Z("solidosTotales","Sólidos totales","%","100 - humedad")],
            D(("humedad","8.5")),91.5m,.01m),
        Directa("Azúcares totales", ["AZUCARES-TOTALES","AzT"], ["Azucares Totales","Azúcares Totales"], "g/100 g", 2),
        Directa("Colesterol cuantitativo", ["CoCuant Instr"], ["Colesterol Cuantitativo"], "mg/100 g", 2),
        Directa("Ácidos grasos saturados", ["AGBib"], ["Acidos Grasos Saturados","Ácidos Grasos Saturados"], "g/100 g", 2),
        Directa("Arsénico cuantitativo", ["ArCuant"], ["Arsenico Cuantitativo","Arsénico Cuantitativo"], "mg/kg", 3),
        Directa("Plomo cuantitativo", ["PlCuan"], ["Plomo (Cuantitativo)"], "mg/kg", 3),
        Directa("Cadmio cuantitativo", ["CadCuan"], ["Cadmio Cuantitativo"], "mg/kg", 3),
        Directa("Porcentaje de acidez", ["Poraci"], ["Porcentaje de Acidez"], "%", 2),
        Directa("Azúcares reductores", ["AzReduc"], ["Azucares Reductores","Azúcares Reductores"], "%", 2),
        Directa("Sacarosa", ["PSC"], ["Porcentaje de Sacarosa"], "%", 2),
        Directa("Gluten húmedo", ["Gluhum"], ["Gluten Humedo","Gluten Húmedo"], "%", 2),
        Directa("Densidad", ["Den"], ["Densidad"], "g/mL", 3),
        Directa("Recuento de mohos", ["RM"], ["Recuento de Mohos"], "UFC/g", 0),
        Directa("Recuento de mohos y levaduras", ["RML"], ["Recuento de Mohos y Levaduras"], "UFC/g", 0),
        Directa("Recuento total de aerobios mesófilos", ["RTA"], ["Recuento Total de Aerobios Mesofilos"], "UFC/g", 0),
        Directa("Recuento de enterobacterias", ["Renterob"], ["Recuento de Enterobacterias"], "UFC/g", 0),
        Directa("Recuento de Escherichia coli", ["Ec Rec"], ["Recuento Escherichia Coli"], "UFC/g", 0),
        Directa("Ocratoxina", ["Ocratox"], ["Ocratoxinas","Ocratoxina"], "µg/kg", 2),
        Directa("Sodio cuantitativo — mg/100 g", ["SODIO","SoCuant"], ["SODIO-","Sodio Cuantitativo"], "mg/100 g", 2),
        Directa("Sodio cuantitativo — mg/kg", ["SODIO","SoCuant"], ["SODIO-","Sodio Cuantitativo"], "mg/kg", 2),
        Directa("Acidez como ácido láctico", ["Poraci"], ["Porcentaje de Acidez"], "g/100 g", 2,
            etiqueta: "% Acidez como ácido láctico"),
        Directa("Acidez como ácido sulfúrico", ["Poraci"], ["Porcentaje de Acidez"], "g/100 g", 2,
            etiqueta: "% Acidez como ácido sulfúrico"),
        Directa("Pérdida por secado a 103 °C", ["PePerdida"], ["Perdida de masa por secado"], "g/100 g", 2,
            etiqueta: "% Humedad o pérdida por secado 103 °C"),
        Directa("Recuento de mohos — upm/g", ["RM"], ["Recuento de Mohos"], "upm/g", 0),
        Directa("Recuento de mohos y levaduras — upml/g", ["RML"], ["Recuento de Mohos y Levaduras"], "upml/g", 0),
        Directa("Ocratoxina — ppb", ["Ocratox"], ["Ocratoxinas","Ocratoxina"], "ppb", 2),
        Directa("Detección de Salmonella spp.", ["DetSalmo","SALM"], ["Deteccion de Salmonella spp"],
            "Ausencia o presencia /25g", 0, TipoVariableFormula.Texto, "Resultado cualitativo",
            tipoResultado: TipoOrigenResultado.PresenciaAusencia),
        Directa("Detección de Escherichia coli", ["DetEC","DECol"], ["Deteccion de Escherichia Coli"],
            "Ausencia o presencia /25g", 0, TipoVariableFormula.Texto, "Resultado cualitativo",
            tipoResultado: TipoOrigenResultado.PresenciaAusencia),
        Directa("Detección de Staphylococcus aureus", ["DetSA"], ["Deteccion de Staphylococcus aureus"],
            "Ausencia o presencia /25g", 0, TipoVariableFormula.Texto, "Resultado cualitativo",
            new AnalisisNuevo(
                "DetSA",
                "Detección de Staphylococcus aureus",
                TipoAnalisis.Microbiologico,
                "USP 2022",
                "Ausencia o presencia /25g",
                "INF RES 4722-00-FQ1M1",
                TipoOrigenResultado.PresenciaAusencia),
            tipoResultado: TipoOrigenResultado.PresenciaAusencia),
        DirectaMultiple("Perfil lipídico", ["PL"], ["Perfil Lipidico"],
        [
            V("acidosGrasosSaturados", "Total Ácidos Grasos Saturados", "g/100 g"),
            V("acidosGrasosMonoinsaturados", "Total Ácidos Grasos Monoinsaturados", "g/100 g"),
            V("acidosGrasosPoliinsaturados", "Total Ácidos Grasos Poliinsaturados", "g/100 g"),
            V("acidosGrasosTrans", "Total Ácidos Grasos TRANS", "g/100 g"),
        ]),
        };

        return plantillas;
    }

    private static PlantillaReal Directa(
        string nombre,
        string[] codigos,
        string[] nombres,
        string unidad,
        int decimales,
        TipoVariableFormula tipo = TipoVariableFormula.Decimal,
        string etiqueta = "Resultado informado por el método",
        AnalisisNuevo? analisisNuevo = null,
        TipoOrigenResultado? tipoResultado = null)
    {
        const decimal valorPrueba = 12m;
        var textoPrueba = tipo == TipoVariableFormula.Texto
            ? "Ausencia"
            : valorPrueba.ToString(CultureInfo.InvariantCulture);
        return new PlantillaReal(
            nombre,
            codigos,
            nombres,
            "resultado",
            unidad,
            decimales,
            [new CampoPlantilla("resultado", etiqueta, unidad, tipo)],
            [],
            [],
            D(("resultado", textoPrueba)),
            valorPrueba,
            0m,
            analisisNuevo,
            tipoResultado);
    }

    private static PlantillaReal DirectaMultiple(
        string nombre,
        string[] codigos,
        string[] nombres,
        CampoPlantilla[] campos)
    {
        var valores = campos.ToDictionary(
            x => x.Nombre,
            _ => "12",
            StringComparer.Ordinal);
        return new PlantillaReal(
            nombre,
            codigos,
            nombres,
            "resultado",
            "Según parámetro",
            2,
            campos,
            [],
            [],
            valores,
            0m,
            0m);
    }

    private static CampoPlantilla V(string nombre, string etiqueta, string unidad) => new(nombre, etiqueta, unidad, TipoVariableFormula.Decimal);
    private static CampoPlantilla T(string nombre, string etiqueta, string unidad) => new(nombre, etiqueta, unidad, TipoVariableFormula.Texto);
    private static ConstantePlantilla C(string nombre, string etiqueta, string unidad, decimal valor) => new(nombre, etiqueta, unidad, valor);
    private static CalculoPlantilla Z(string nombre, string etiqueta, string unidad, string expresion, bool esResultado = false) => new(nombre, etiqueta, unidad, expresion, esResultado);
    private static DependenciaPlantilla B(string nombre, string etiqueta, string unidad, string[] codigos, string[] nombres) =>
        new(nombre, etiqueta, unidad, codigos, nombres);
    private static Dictionary<string, string> D(params (string Nombre, string Valor)[] valores) =>
        valores.ToDictionary(x => x.Nombre, x => x.Valor, StringComparer.Ordinal);

    private static async Task<IResult> Validar(
        Guid id,
        AssayLabDbContext db,
        EvaluadorFormulaDecimal evaluador,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var formula = await CargarFormulaAsync(db, id, seguimiento: true, ct);
        if (formula is null) return Results.NotFound();
        if (formula.Estado != EstadoFormula.Borrador)
            return Results.Conflict(new { title = "Solo una versión en borrador se puede validar." });
        if (formula.CasosPrueba.Count == 0)
            return Results.UnprocessableEntity(new ErrorFormula(
                "FORMULA_CASOS_REQUERIDOS", "Agregue al menos un caso con resultado esperado."));

        var detalles = new List<CasoPruebaFormulaRespuesta>();
        try
        {
            ValidarDefinicion(evaluador, formula.Expresion, NombresEntradaFormula(formula),
                formula.CalculosDerivados.OrderBy(x => x.Orden)
                    .Select(x => new CalculoDerivadoFormulaRequest(x.Nombre, x.Etiqueta, x.Unidad, x.Expresion)));
            foreach (var caso in formula.CasosPrueba.OrderBy(x => x.Nombre))
            {
                var textos = JsonSerializer.Deserialize<Dictionary<string, string>>(caso.ValoresJson)
                    ?? new Dictionary<string, string>(StringComparer.Ordinal);
                var valores = ParsearValoresPrueba(textos, formula, incluirConstantes: true);
                var resultado = EvaluarFormula(evaluador, formula, valores);
                var diferencia = Math.Abs(resultado - caso.ResultadoEsperado);
                var aprobado = caso.Verificar(resultado);
                detalles.Add(new CasoPruebaFormulaRespuesta(
                    caso.Id,
                    caso.Nombre,
                    resultado.ToString(CultureInfo.InvariantCulture),
                    caso.ResultadoEsperado.ToString(CultureInfo.InvariantCulture),
                    caso.Tolerancia.ToString(CultureInfo.InvariantCulture),
                    aprobado));
            }
        }
        catch (FormulaEvaluacionException ex)
        {
            return Results.UnprocessableEntity(new ErrorFormula(ex.Codigo, ex.Message));
        }

        if (detalles.Any(x => !x.Aprobado))
            return Results.UnprocessableEntity(new ValidacionFormulaRespuesta(false, detalles));

        formula.Validar(reloj.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new ValidacionFormulaRespuesta(true, detalles));
    }

    private static async Task<IResult> Aprobar(
        Guid id,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        TimeProvider reloj,
        CancellationToken ct)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out var usuarioId))
            return Results.Unauthorized();
        var formula = await db.FormulasVersion.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (formula is null) return Results.NotFound();
        if (formula.Estado != EstadoFormula.Validada)
            return Results.Conflict(new { title = "Solo una versión validada se puede aprobar." });
        formula.Aprobar(usuarioId, reloj.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> Activar(
        Guid id,
        AssayLabDbContext db,
        EvaluadorFormulaDecimal evaluador,
        TimeProvider reloj,
        CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var formula = await CargarFormulaAsync(db, id, seguimiento: true, ct);
        if (formula is null) return Results.NotFound();
        if (formula.Estado == EstadoFormula.Activa) return Results.NoContent();
        if (formula.Estado is not (EstadoFormula.Aprobada or EstadoFormula.Retirada))
            return Results.Conflict(new { title = "La versión debe estar aprobada antes de publicarla." });
        try
        {
            if (!formula.EsResultadoDirecto() && !formula.EsValorConstante())
                ValidarDefinicion(evaluador, formula.Expresion, NombresEntradaFormula(formula),
                formula.CalculosDerivados.OrderBy(x => x.Orden)
                    .Select(x => new CalculoDerivadoFormulaRequest(x.Nombre, x.Etiqueta, x.Unidad, x.Expresion)));
        }
        catch (FormulaEvaluacionException ex)
        {
            return Results.UnprocessableEntity(new ErrorFormula(ex.Codigo, ex.Message));
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        try
        {
            var anteriorActiva = await db.FormulasVersion.SingleOrDefaultAsync(x =>
                x.AnalisisId == formula.AnalisisId
                && x.VarianteId == formula.VarianteId
                && x.Estado == EstadoFormula.Activa
                && x.Id != formula.Id, ct);
            anteriorActiva?.Retirar(ahora);
            formula.Activar(ahora);
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { title = "Otra fórmula fue activada simultáneamente." });
        }
        return Results.NoContent();
    }

    private static async Task<IResult> Retirar(
        Guid id,
        AssayLabDbContext db,
        IAuditoria auditoria,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var formula = await db.FormulasVersion.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (formula is null) return Results.NotFound();
        if (formula.Estado != EstadoFormula.Activa)
            return Results.Conflict(new { title = "Solo una fórmula activa se puede retirar." });
        formula.Retirar(reloj.GetUtcNow().UtcDateTime);
        auditoria.Registrar(new EventoAuditoriaNegocio("FormulaVersion", formula.Id.ToString(),
            "FORMULA_RETIRADA", "OK", DespuesJson: JsonSerializer.Serialize(new
            {
                formula.AnalisisId,
                formula.NumeroVersion,
                estado = formula.Estado.ToString(),
                historicosConservados = true,
            })));
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static FormulaRespuesta Mapear(FormulaVersion formula) => new(
        formula.Id, formula.AnalisisId, formula.VarianteId, formula.NumeroVersion, formula.Nombre,
        formula.Expresion, formula.UnidadResultado, formula.EscalaResultado, formula.Estado,
        formula.Estado == EstadoFormula.Activa, formula.VigenteDesde, formula.VigenteHasta,
        formula.ValidadaEn, formula.AprobadaEn, formula.AprobadaPorId,
        formula.EsResultadoDirecto()
            ? TipoConfiguracionFormula.ResultadoDirecto
            : formula.EsValorConstante()
                ? TipoConfiguracionFormula.ValorConstante
                : TipoConfiguracionFormula.Formula,
        formula.EsValorConstante() ? formula.Expresion : null,
        formula.Variables.OrderBy(x => x.Orden)
            .Select(x => new VariableFormulaRespuesta(x.Nombre, x.Etiqueta, x.Unidad, x.Tipo)).ToArray(),
        formula.Constantes.OrderBy(x => x.Orden)
            .Select(x => new ConstanteFormulaRespuesta(x.Nombre, x.Etiqueta, x.Unidad, x.Valor)).ToArray(),
        formula.Dependencias.OrderBy(x => x.Orden)
            .Select(x => new DependenciaFormulaRespuesta(x.AnalisisId, x.Nombre, x.Etiqueta, x.Unidad)).ToArray(),
        formula.CalculosDerivados.OrderBy(x => x.Orden)
            .Select(x => new CalculoDerivadoFormulaRespuesta(x.Nombre, x.Etiqueta, x.Unidad, x.Expresion, x.EsResultado)).ToArray(),
        formula.CasosPrueba.OrderBy(x => x.Nombre)
            .Select(x => new CasoPruebaFormulaDefinicionRespuesta(
                x.Id, x.Nombre, JsonSerializer.Deserialize<Dictionary<string, string>>(x.ValoresJson)
                    ?? new Dictionary<string, string>(StringComparer.Ordinal),
                x.ResultadoEsperado.ToString(CultureInfo.InvariantCulture),
                x.Tolerancia.ToString(CultureInfo.InvariantCulture), x.ResultadoCalculado?.ToString(CultureInfo.InvariantCulture), x.DiferenciaAceptada)).ToArray(),
        formula.MetodoNorma, formula.LimiteCuantificacion, formula.SoloCotizacion, formula.NumeroVariante);

    private static string[] NombresEntradaFormula(FormulaVersion formula) => formula.Variables
        .Where(x => x.Tipo != TipoVariableFormula.Texto).Select(x => x.Nombre)
        .Concat(formula.Constantes.Select(x => x.Nombre))
        .Concat(formula.Dependencias.Select(x => x.Nombre))
        .ToArray();

    private static void ValidarDefinicion(
        EvaluadorFormulaDecimal evaluador,
        string expresionFinal,
        IEnumerable<string> nombresEntrada,
        IEnumerable<CalculoDerivadoFormulaRequest> calculos)
    {
        var permitidos = nombresEntrada.ToList();
        foreach (var calculo in calculos)
        {
            evaluador.Validar(calculo.Expresion, permitidos);
            permitidos.Add(calculo.Nombre);
        }
        evaluador.Validar(expresionFinal, permitidos);
    }

    private static decimal EvaluarFormula(
        EvaluadorFormulaDecimal evaluador,
        FormulaVersion formula,
        Dictionary<string, decimal> valores) =>
        EvaluadorFormulaVersion.Evaluar(formula, valores, evaluador);

    private static Dictionary<string, decimal> ParsearValoresPrueba(
        IReadOnlyDictionary<string, string> textos,
        FormulaVersion formula,
        bool incluirConstantes)
    {
        var requeridas = formula.Variables.Select(x => x.Nombre)
            .Concat(formula.Dependencias.Select(x => x.Nombre))
            .ToHashSet(StringComparer.Ordinal);
        var extras = textos.Keys.Where(x => !requeridas.Contains(x)).Order().ToArray();
        if (extras.Length > 0)
            throw new FormulaEvaluacionException(
                "FORMULA_VARIABLE_NO_DECLARADA", $"Variables no declaradas: {string.Join(", ", extras)}.");
        var faltantes = requeridas.Where(x => !textos.TryGetValue(x, out var valor) || string.IsNullOrWhiteSpace(valor)).Order().ToArray();
        if (faltantes.Length > 0)
            throw new FormulaEvaluacionException(
                "FORMULA_VARIABLE_FALTANTE", $"Variables sin valor: {string.Join(", ", faltantes)}.");
        var valores = new Dictionary<string, decimal>(StringComparer.Ordinal);
        var numericas = formula.Variables.Where(x => x.Tipo != TipoVariableFormula.Texto)
            .Select(x => x.Nombre).Concat(formula.Dependencias.Select(x => x.Nombre))
            .ToHashSet(StringComparer.Ordinal);
        foreach (var (nombre, texto) in textos.Where(x => numericas.Contains(x.Key)))
        {
            var decimalNormalizado = texto.Trim().Replace(',', '.');
            if (!DecimalCanonico.IsMatch(decimalNormalizado)
                || !decimal.TryParse(decimalNormalizado, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                    CultureInfo.InvariantCulture, out var valor))
                throw new FormulaEvaluacionException(
                    "FORMULA_DECIMAL_INVALIDO", $"La variable '{nombre}' debe ser un número válido; puedes usar coma o punto decimal.");
            valores[nombre] = valor;
        }
        foreach (var variable in formula.Variables.Where(x => x.Tipo == TipoVariableFormula.Entero))
            if (valores.TryGetValue(variable.Nombre, out var valor) && valor != decimal.Truncate(valor))
                throw new FormulaEvaluacionException(
                    "FORMULA_ENTERO_INVALIDO", $"La variable '{variable.Nombre}' requiere un número entero.");
        if (incluirConstantes)
            foreach (var constante in formula.Constantes) valores[constante.Nombre] = constante.Valor;
        return valores;
    }

    private static Dictionary<string, string> NormalizarValoresPrueba(
        IReadOnlyDictionary<string, string> textos,
        FormulaVersion formula)
    {
        var camposTexto = formula.Variables.Where(x => x.Tipo == TipoVariableFormula.Texto)
            .Select(x => x.Nombre).ToHashSet(StringComparer.Ordinal);
        return textos.ToDictionary(
            x => x.Key,
            x => camposTexto.Contains(x.Key) ? x.Value.Trim() : x.Value.Trim().Replace(',', '.'),
            StringComparer.Ordinal);
    }

    private static async Task<FormulaVersion?> CargarFormulaAsync(
        AssayLabDbContext db,
        Guid id,
        bool seguimiento,
        CancellationToken ct)
    {
        var consulta = seguimiento ? db.FormulasVersion.AsQueryable() : db.FormulasVersion.AsNoTracking();
        return await consulta
            .Include(x => x.Variables)
            .Include(x => x.Constantes)
            .Include(x => x.Dependencias)
            .Include(x => x.CalculosDerivados)
            .Include(x => x.CasosPrueba)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    private static IResult Invalida(string campo, string mensaje) => Results.ValidationProblem(
        new Dictionary<string, string[]> { [campo] = [mensaje] });

    public sealed record CrearFormulaRequest(
        Guid AnalisisId,
        string Expresion,
        string UnidadResultado,
        int EscalaResultado,
        IReadOnlyList<VariableFormulaRequest> Variables,
        IReadOnlyList<ConstanteFormulaRequest>? Constantes = null,
        IReadOnlyList<DependenciaFormulaRequest>? Dependencias = null,
        IReadOnlyList<CasoPruebaFormulaRequest>? CasosPrueba = null,
        IReadOnlyList<CalculoDerivadoFormulaRequest>? CalculosDerivados = null,
        TipoConfiguracionFormula TipoConfiguracion = TipoConfiguracionFormula.Formula,
        decimal? ValorConstante = null,
        Guid? VarianteId = null,
        string? Nombre = null,
        TipoVariableFormula TipoResultadoDirecto = TipoVariableFormula.Decimal,
        string? MetodoNorma = null,
        string? LimiteCuantificacion = null,
        bool SoloCotizacion = false,
        bool MantenerVariante = false,
        int? NumeroVersionEsperado = null);
    public sealed record VariableFormulaRequest(string Nombre, string Etiqueta, string Unidad, TipoVariableFormula Tipo);
    public sealed record ConstanteFormulaRequest(string Nombre, string Etiqueta, string Unidad, decimal Valor);
    public sealed record DependenciaFormulaRequest(Guid AnalisisId, string Nombre, string Etiqueta, string Unidad);
    public sealed record CalculoDerivadoFormulaRequest(string Nombre, string Etiqueta, string Unidad, string Expresion, bool EsResultado = false);
    public sealed record CasoPruebaFormulaRequest(
        string Nombre,
        IReadOnlyDictionary<string, string> Valores,
        decimal ResultadoEsperado,
        decimal Tolerancia = 0,
        bool AceptarDiferencia = false);
    public sealed record ProbarFormulaRequest(IReadOnlyDictionary<string, string> Valores);
    public sealed record SimularFormulaRequest(CrearFormulaRequest Formula, IReadOnlyDictionary<string, string> Valores, decimal? ResultadoEsperado = null);
    public sealed record SimulacionBorradorRespuesta(string Resultado, string Unidad, int Escala, string? Diferencia = null);
    public sealed record CargaFormatosRespuesta(IReadOnlyList<string> Creadas, IReadOnlyList<string> Omitidas, IReadOnlyList<string> Faltantes);
    private sealed record CampoPlantilla(string Nombre, string Etiqueta, string Unidad, TipoVariableFormula Tipo);
    private sealed record ConstantePlantilla(string Nombre, string Etiqueta, string Unidad, decimal Valor);
    private sealed record CalculoPlantilla(string Nombre, string Etiqueta, string Unidad, string Expresion, bool EsResultado = false);
    private sealed record DependenciaPlantilla(string Nombre, string Etiqueta, string Unidad, string[] Codigos, string[] Nombres);
    private sealed record AnalisisNuevo(
        string Codigo,
        string Nombre,
        TipoAnalisis Tipo,
        string MetodoNorma,
        string Unidad,
        string Referencia,
        TipoOrigenResultado TipoResultado);
    private sealed record PlantillaReal(string Nombre, string[] Codigos, string[] Nombres, string Expresion,
        string Unidad, int Decimales, CampoPlantilla[] Variables, ConstantePlantilla[] Constantes,
        CalculoPlantilla[] CalculosDerivados,
        Dictionary<string, string> Valores, decimal Esperado, decimal Tolerancia,
        AnalisisNuevo? AnalisisNuevo = null,
        TipoOrigenResultado? TipoResultado = null,
        DependenciaPlantilla[]? Dependencias = null);
    public sealed record FormulaRespuesta(
        Guid Id, Guid AnalisisId, Guid VarianteId, int NumeroVersion, string? Nombre, string Expresion,
        string UnidadResultado,
        int EscalaResultado, EstadoFormula Estado, bool Activa, DateTime? VigenteDesde,
        DateTime? VigenteHasta, DateTime? ValidadaEn, DateTime? AprobadaEn, Guid? AprobadaPorId,
        TipoConfiguracionFormula TipoConfiguracion, string? ValorConstante,
        IReadOnlyList<VariableFormulaRespuesta> Variables,
        IReadOnlyList<ConstanteFormulaRespuesta> Constantes,
        IReadOnlyList<DependenciaFormulaRespuesta> Dependencias,
        IReadOnlyList<CalculoDerivadoFormulaRespuesta> CalculosDerivados,
        IReadOnlyList<CasoPruebaFormulaDefinicionRespuesta> CasosPrueba,
        string? MetodoNorma = null, string? LimiteCuantificacion = null, bool SoloCotizacion = false, int NumeroVariante = 0);
    public sealed record VariableFormulaRespuesta(string Nombre, string Etiqueta, string Unidad, TipoVariableFormula Tipo);
    public sealed record ConstanteFormulaRespuesta(string Nombre, string Etiqueta, string Unidad, decimal Valor);
    public sealed record DependenciaFormulaRespuesta(Guid AnalisisId, string Nombre, string Etiqueta, string Unidad);
    public sealed record CalculoDerivadoFormulaRespuesta(string Nombre, string Etiqueta, string Unidad, string Expresion, bool EsResultado);
    public sealed record CasoPruebaFormulaDefinicionRespuesta(
        Guid Id, string Nombre, IReadOnlyDictionary<string, string> Valores, string ResultadoEsperado, string Tolerancia,
        string? ResultadoCalculado = null, bool DiferenciaAceptada = false);
    public sealed record PruebaFormulaRespuesta(Guid FormulaVersionId, string Resultado, string Unidad, int Escala);
    public sealed record CasoPruebaFormulaRespuesta(
        Guid Id, string Nombre, string Resultado, string Esperado, string Tolerancia, bool Aprobado);
    public sealed record ValidacionFormulaRespuesta(bool Aprobada, IReadOnlyList<CasoPruebaFormulaRespuesta> Casos);
    public sealed record ErrorFormula(string Codigo, string Mensaje);
}
