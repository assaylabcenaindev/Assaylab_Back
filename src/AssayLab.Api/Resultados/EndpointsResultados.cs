using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Resultados;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Resultados;

public static partial class EndpointsResultados
{
    public static IEndpointRouteBuilder MapearResultados(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/ot/{ordenId:guid}/analisis/{otAnalisisId:guid}/formulario", ObtenerFormulario)
            .RequireAuthorization(Permisos.ResultadoRegistrar)
            .WithTags("Resultados")
            .WithName("ObtenerFormularioResultado")
            .WithSummary("Obtiene el formulario técnico de un análisis asignado sin información comercial.")
            .Produces<FormularioResultadoRespuesta>()
            .Produces(401).Produces(403).Produces(404).ProducesProblem(409);

        app.MapPut("/api/v1/resultados/{id:guid}", Guardar)
            .RequireAuthorization(Permisos.ResultadoRegistrar)
            .WithTags("Resultados")
            .WithName("GuardarResultado")
            .WithSummary("Guarda un avance usando concurrencia optimista y calcula la fórmula en el servidor.")
            .Accepts<GuardarResultadoRequest>("application/json")
            .Produces<FormularioResultadoRespuesta>()
            .Produces(401).Produces(403).Produces(404).ProducesProblem(409)
            .ProducesProblem(412).ProducesValidationProblem(422);

        app.MapPost("/api/v1/ot/{ordenId:guid}/analisis/{otAnalisisId:guid}/completar", Completar)
            .RequireAuthorization(Permisos.ResultadoRegistrar)
            .WithTags("Resultados")
            .WithName("CompletarResultado")
            .WithSummary("Completa un análisis con todos sus campos y actualiza el avance de la orden.")
            .Produces<FormularioResultadoRespuesta>()
            .Produces(401).Produces(403).Produces(404).ProducesProblem(409)
            .ProducesProblem(412).ProducesValidationProblem(422);

        app.MapPost("/api/v1/resultados/{id:guid}/correcciones", Corregir)
            .RequireAuthorization(Permisos.ResultadoCorregir)
            .WithTags("Resultados")
            .WithName("CorregirResultado")
            .WithSummary("Corrige un resultado completado, conserva el antes/después y exige un motivo.")
            .Accepts<CorregirResultadoRequest>("application/json")
            .Produces<FormularioResultadoRespuesta>()
            .Produces(401).Produces(403).Produces(404).ProducesProblem(409)
            .ProducesProblem(412).ProducesValidationProblem(422);
        return app;
    }

    private static async Task<IResult> ObtenerFormulario(
        Guid ordenId,
        Guid otAnalisisId,
        ClaimsPrincipal principal,
        HttpResponse response,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var contexto = await CargarPorAnalisisAsync(ordenId, otAnalisisId, db, ct);
        if (contexto is null) return Results.NotFound();
        if (!EstaAsignado(contexto.Orden, usuarioId)) return Results.Forbid();
        if (contexto.AnalisisCatalogo.TieneFormula && contexto.Formula is null)
            return Results.Conflict(new { title = "Selecciona una variante en la orden de trabajo antes de capturar resultados." });
        if (contexto.Formula?.EsValorConstante() == true && contexto.Resultado.FormulaVersionId is null)
        {
            contexto.Resultado.ConfigurarValorConstante(
                contexto.Formula.Id,
                contexto.Formula.Expresion,
                contexto.Formula.UnidadResultado);
            await db.SaveChangesAsync(ct);
        }
        response.Headers.ETag = Etag(contexto.Resultado.Version);
        return Results.Ok(Mapear(contexto));
    }

    private static async Task<IResult> Guardar(
        Guid id,
        GuardarResultadoRequest? solicitud,
        ClaimsPrincipal principal,
        HttpRequest request,
        HttpResponse response,
        AssayLabDbContext db,
        EvaluadorFormulaDecimal evaluador,
        TimeProvider reloj,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var contexto = await CargarPorResultadoAsync(id, db, ct);
        if (contexto is null) return Results.NotFound();
        if (!EstaAsignado(contexto.Orden, usuarioId)) return Results.Forbid();
        if (!CoincideIfMatch(request, contexto.Resultado.Version))
            return Conflicto(contexto, response);
        if (solicitud?.Valores is null)
            return Invalido("valores", "Los valores del formulario son obligatorios.");
        if (contexto.Resultado.Estado == EstadoResultadoAnalisis.Completado)
            return Results.Conflict(new { title = "El análisis ya está completado; una corrección requiere el flujo correspondiente." });

        try
        {
            string? calculado = null;
            IReadOnlyDictionary<string, string?> valoresParaGuardar = solicitud.Valores;
            if (contexto.AnalisisCatalogo.TieneFormula)
            {
                if (solicitud.FormulaVersionId is null)
                    return Invalido("formulaVersionId", "La versión de fórmula devuelta por el formulario es obligatoria.");
                var formula = await ResolverFormulaParaGuardadoAsync(contexto, solicitud.FormulaVersionId, db, ct);
                if (formula is null)
                    return Results.Conflict(new { title = "La versión de fórmula cambió o ya no está activa. Recargue el formulario." });
                contexto.Formula = formula;
                if (formula.EsValorConstante())
                {
                    if (contexto.Resultado.FormulaVersionId is null)
                        contexto.Resultado.ConfigurarValorConstante(
                            formula.Id, formula.Expresion, formula.UnidadResultado);
                    calculado = formula.Expresion;
                    valoresParaGuardar = new Dictionary<string, string?>();
                }
                else
                {
                    var definiciones = DefinicionesFormula(formula);
                    contexto.Resultado.ConfigurarFormula(formula.Id, formula.UnidadResultado, definiciones);
                    ValidarClaves(solicitud.Valores, DefinicionesVariables(formula));
                    ValidarValoresFormula(solicitud.Valores, formula);
                    var combinados = CombinarValores(contexto.Resultado, solicitud.Valores);
                    var dependencias = ResolverDependencias(contexto, formula);
                    foreach (var (nombre, valor) in dependencias) combinados[nombre] = valor;
                    valoresParaGuardar = combinados;
                    if (formula.Variables.All(x => combinados.TryGetValue(x.Nombre, out var valor) && !string.IsNullOrWhiteSpace(valor))
                        && formula.Dependencias.All(x => combinados.TryGetValue(x.Nombre, out var valor) && !string.IsNullOrWhiteSpace(valor)))
                    {
                        var decimales = ValoresCalculo(formula, combinados);
                        calculado = evaluador.Evaluar(
                                formula.Expresion,
                                decimales,
                                formula.EscalaResultado,
                                NombresFormula(formula))
                            .ToString($"F{formula.EscalaResultado}", CultureInfo.InvariantCulture);
                    }
                }
            }
            else
            {
                if (solicitud.FormulaVersionId is not null)
                    return Invalido("formulaVersionId", "Un resultado directo no admite una versión de fórmula.");
                contexto.Resultado.ConfigurarDirecto(contexto.AnalisisOt.Unidad ?? contexto.AnalisisCatalogo.Unidad);
                ValidarClaves(solicitud.Valores,
                    [new DefinicionCampoResultado("valor", "Resultado", contexto.Resultado.UnidadResultado ?? string.Empty, TipoCampoResultado.Texto, 0)]);
            }

            var ahora = reloj.GetUtcNow().UtcDateTime;
            contexto.Resultado.Guardar(
                valoresParaGuardar,
                calculado,
                usuarioId,
                ahora,
                CrearPresentacion(solicitud.Presentacion, contexto));
            contexto.Orden.IniciarAnalisis(contexto.AnalisisOt.Id);
            await db.SaveChangesAsync(ct);
            contexto.NombreEditor = await ObtenerNombreUsuarioAsync(usuarioId, db, ct);
            response.Headers.ETag = Etag(contexto.Resultado.Version);
            return Results.Ok(Mapear(contexto));
        }
        catch (FormulaEvaluacionException ex)
        {
            return Results.UnprocessableEntity(new ErrorResultado(ex.Codigo, ex.Message));
        }
        catch (ArgumentException ex)
        {
            return Invalido("resultado", ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { title = ex.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var actual = await CargarPorResultadoAsync(id, db, ct);
            return actual is null ? Results.NotFound() : Conflicto(actual, response);
        }
    }

    private static async Task<IResult> Completar(
        Guid ordenId,
        Guid otAnalisisId,
        ClaimsPrincipal principal,
        HttpRequest request,
        HttpResponse response,
        AssayLabDbContext db,
        TimeProvider reloj,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var contexto = await CargarPorAnalisisAsync(ordenId, otAnalisisId, db, ct);
        if (contexto is null) return Results.NotFound();
        if (!EstaAsignado(contexto.Orden, usuarioId)) return Results.Forbid();
        if (!CoincideIfMatch(request, contexto.Resultado.Version))
            return Conflicto(contexto, response);
        try
        {
            var ahora = reloj.GetUtcNow().UtcDateTime;
            contexto.Resultado.Completar(usuarioId, ahora);
            contexto.Orden.CompletarAnalisis(contexto.AnalisisOt.Id);
            await db.SaveChangesAsync(ct);
            contexto.NombreEditor = await ObtenerNombreUsuarioAsync(usuarioId, db, ct);
            response.Headers.ETag = Etag(contexto.Resultado.Version);
            return Results.Ok(Mapear(contexto));
        }
        catch (InvalidOperationException ex)
        {
            return Invalido("resultado", ex.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var actual = await CargarPorAnalisisAsync(ordenId, otAnalisisId, db, ct);
            return actual is null ? Results.NotFound() : Conflicto(actual, response);
        }
    }

    private static async Task<IResult> Corregir(
        Guid id,
        CorregirResultadoRequest? solicitud,
        ClaimsPrincipal principal,
        HttpRequest request,
        HttpResponse response,
        AssayLabDbContext db,
        EvaluadorFormulaDecimal evaluador,
        TimeProvider reloj,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var contexto = await CargarPorResultadoAsync(id, db, ct);
        if (contexto is null) return Results.NotFound();
        if (!EstaAsignado(contexto.Orden, usuarioId)) return Results.Forbid();
        if (!CoincideIfMatch(request, contexto.Resultado.Version))
            return Conflicto(contexto, response);
        if (solicitud?.Valores is null)
            return Invalido("valores", "Los valores corregidos son obligatorios.");
        if (string.IsNullOrWhiteSpace(solicitud.Motivo))
            return Invalido("motivo", "El motivo de la corrección es obligatorio.");
        if (contexto.Orden.Estado == EstadoOrdenTrabajo.EnviadaAInforme)
            return Results.Conflict(new { title = "La orden ya fue enviada a informe y sus resultados no admiten correcciones." });
        if (contexto.Resultado.Estado != EstadoResultadoAnalisis.Completado)
            return Results.Conflict(new { title = "Solo se puede corregir un análisis completado." });

        try
        {
            string? calculado = null;
            IReadOnlyDictionary<string, string?> valoresParaCorregir = solicitud.Valores;
            if (contexto.Resultado.FormulaVersionId is not null)
            {
                var formula = contexto.Formula
                    ?? throw new InvalidOperationException("No se encontró la versión de fórmula congelada en el resultado.");
                var definiciones = DefinicionesFormula(formula);
                ValidarClaves(solicitud.Valores, DefinicionesVariables(formula));
                ValidarValoresFormula(solicitud.Valores, formula);
                if (formula.Variables.Any(x => !solicitud.Valores.TryGetValue(x.Nombre, out var valor)
                    || string.IsNullOrWhiteSpace(valor)))
                    return Invalido("valores", "Todos los valores de la fórmula son obligatorios para registrar una corrección.");
                var combinados = solicitud.Valores.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
                foreach (var (nombre, valor) in ResolverDependencias(contexto, formula)) combinados[nombre] = valor;
                valoresParaCorregir = combinados;
                var decimales = ValoresCalculo(formula, combinados);
                calculado = evaluador.Evaluar(
                        formula.Expresion,
                        decimales,
                        formula.EscalaResultado,
                        NombresFormula(formula))
                    .ToString($"F{formula.EscalaResultado}", CultureInfo.InvariantCulture);
            }
            else
            {
                ValidarClaves(solicitud.Valores, contexto.Resultado.Campos
                    .OrderBy(x => x.Orden)
                    .Select(x => new DefinicionCampoResultado(x.Clave, x.Etiqueta, x.Unidad, x.Tipo, x.Orden))
                    .ToArray());
            }

            var ahora = reloj.GetUtcNow().UtcDateTime;
            contexto.Resultado.Corregir(
                valoresParaCorregir,
                calculado,
                solicitud.Motivo,
                usuarioId,
                ahora,
                CrearPresentacion(solicitud.Presentacion, contexto));
            await db.SaveChangesAsync(ct);
            contexto.NombreEditor = await ObtenerNombreUsuarioAsync(usuarioId, db, ct);
            contexto.NombresCorrectores[usuarioId] = contexto.NombreEditor ?? "Usuario no disponible";
            response.Headers.ETag = Etag(contexto.Resultado.Version);
            return Results.Ok(Mapear(contexto));
        }
        catch (FormulaEvaluacionException ex)
        {
            return Results.UnprocessableEntity(new ErrorResultado(ex.Codigo, ex.Message));
        }
        catch (ArgumentException ex)
        {
            return Invalido("correccion", ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { title = ex.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var actual = await CargarPorResultadoAsync(id, db, ct);
            return actual is null ? Results.NotFound() : Conflicto(actual, response);
        }
    }

    private static async Task<ContextoResultado?> CargarPorAnalisisAsync(
        Guid ordenId,
        Guid otAnalisisId,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var resultadoId = await db.ResultadosAnalisis.AsNoTracking()
            .Where(x => x.OrdenTrabajoAnalisisId == otAnalisisId
                && x.OrdenTrabajoAnalisis.OrdenTrabajoId == ordenId)
            .Select(x => (Guid?)x.Id)
            .SingleOrDefaultAsync(ct);
        return resultadoId is null ? null : await CargarPorResultadoAsync(resultadoId.Value, db, ct);
    }

    private static async Task<ContextoResultado?> CargarPorResultadoAsync(
        Guid resultadoId,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var resultado = await db.ResultadosAnalisis
            .Include(x => x.Campos)
            .Include(x => x.Correcciones)
            .Include(x => x.OrdenTrabajoAnalisis)
                .ThenInclude(x => x.OrdenTrabajo)
                    .ThenInclude(x => x.Asignaciones)
            .Include(x => x.OrdenTrabajoAnalisis)
                .ThenInclude(x => x.OrdenTrabajo)
                    .ThenInclude(x => x.Analisis)
                        .ThenInclude(x => x.Resultado)
                            .ThenInclude(x => x.Campos)
            .SingleOrDefaultAsync(x => x.Id == resultadoId, ct);
        if (resultado is null) return null;
        var analisisOt = resultado.OrdenTrabajoAnalisis;
        var analisisCatalogo = await db.Analisis.AsNoTracking().SingleAsync(x => x.Id == analisisOt.AnalisisId, ct);
        FormulaVersion? formula = null;
        if (analisisCatalogo.TieneFormula)
        {
            if (resultado.FormulaVersionId is not null)
            {
                formula = await ConsultaFormulaCompleta(db)
                    .SingleOrDefaultAsync(x => x.Id == resultado.FormulaVersionId, ct);
            }
            else
            {
                var activas = await ConsultaFormulaCompleta(db)
                    .Where(x => x.AnalisisId == analisisOt.AnalisisId && x.Estado == EstadoFormula.Activa)
                    .Take(2)
                    .ToListAsync(ct);
                formula = activas.Count == 1 ? activas[0] : null;
            }
        }
        string? nombreEditor = null;
        if (resultado.EditadoPorId is not null)
        {
            nombreEditor = await db.Users.AsNoTracking()
                .Where(x => x.Id == resultado.EditadoPorId)
                .Select(x => x.Nombre)
                .SingleOrDefaultAsync(ct);
        }
        var idsCorrectores = resultado.Correcciones.Select(x => x.CorregidoPorId).Distinct().ToArray();
        var nombresCorrectores = idsCorrectores.Length == 0
            ? []
            : await db.Users.AsNoTracking().Where(x => idsCorrectores.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Nombre, ct);
        return new ContextoResultado(
            resultado, analisisOt, analisisOt.OrdenTrabajo, analisisCatalogo, formula, nombreEditor, nombresCorrectores);
    }

    private static Task<string?> ObtenerNombreUsuarioAsync(
        Guid usuarioId,
        AssayLabDbContext db,
        CancellationToken ct) =>
        db.Users.AsNoTracking()
            .Where(x => x.Id == usuarioId)
            .Select(x => x.Nombre)
            .SingleOrDefaultAsync(ct);

    private static async Task<FormulaVersion?> ResolverFormulaParaGuardadoAsync(
        ContextoResultado contexto,
        Guid? solicitada,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (contexto.Resultado.FormulaVersionId is not null)
        {
            if (solicitada != contexto.Resultado.FormulaVersionId) return null;
            return contexto.Formula;
        }
        if (solicitada is null || contexto.Formula?.Id != solicitada || contexto.Formula.Estado != EstadoFormula.Activa)
            return null;
        return await db.FormulasVersion.AsNoTracking().Include(x => x.Variables)
            .Include(x => x.Constantes).Include(x => x.Dependencias)
            .SingleOrDefaultAsync(x => x.Id == solicitada && x.AnalisisId == contexto.AnalisisOt.AnalisisId
                && x.Estado == EstadoFormula.Activa, ct);
    }

    private static FormularioResultadoRespuesta Mapear(ContextoResultado contexto)
    {
        var formula = contexto.Formula;
        var existentes = contexto.Resultado.Campos.ToDictionary(x => x.Clave, StringComparer.Ordinal);
        IReadOnlyList<CampoResultadoRespuesta> campos;
        FormulaFormularioRespuesta? formulaRespuesta = null;
        if (contexto.AnalisisCatalogo.TieneFormula && formula is not null)
        {
            campos = formula.Variables.OrderBy(x => x.Orden).Select(x => new CampoResultadoRespuesta(
                x.Nombre, x.Etiqueta, x.Unidad, MapearTipo(x.Tipo),
                true, existentes.GetValueOrDefault(x.Nombre)?.Valor)).ToArray();
            formulaRespuesta = new FormulaFormularioRespuesta(
                formula.Id, formula.NumeroVersion, formula.UnidadResultado,
                formula.EscalaResultado,
                formula.EsValorConstante() ? "valorConstante" : "formula",
                formula.EsValorConstante() ? formula.Expresion : null,
                formula.Variables.OrderBy(x => x.Orden).Select(x => new VariableFormulaFormularioRespuesta(
                    x.Nombre, x.Etiqueta, x.Unidad, x.Tipo)).ToArray(),
                formula.Constantes.OrderBy(x => x.Orden).Select(x => new ConstanteFormulaFormularioRespuesta(
                    x.Nombre, x.Etiqueta, x.Unidad, x.Valor.ToString(CultureInfo.InvariantCulture))).ToArray(),
                formula.Dependencias.OrderBy(x => x.Orden).Select(x => new DependenciaFormulaFormularioRespuesta(
                    x.AnalisisId, x.Nombre, x.Etiqueta, x.Unidad,
                    existentes.GetValueOrDefault(x.Nombre)?.Valor)).ToArray());
        }
        else
        {
            var campo = existentes.GetValueOrDefault("valor");
            campos = [new CampoResultadoRespuesta(
                "valor", campo?.Etiqueta ?? "Resultado",
                campo?.Unidad ?? contexto.AnalisisOt.Unidad ?? contexto.AnalisisCatalogo.Unidad,
                TipoCampoResultado.Texto, true, campo?.Valor)];
        }

        var valorResultado = contexto.Resultado.ValorCalculado
            ?? (formula?.EsValorConstante() == true ? formula.Expresion : null)
            ?? (!contexto.AnalisisCatalogo.TieneFormula
                ? existentes.GetValueOrDefault("valor")?.Valor
                : null);
        return new FormularioResultadoRespuesta(
            contexto.Resultado.Id,
            contexto.Orden.Id,
            contexto.AnalisisOt.Id,
            contexto.Orden.NumeroOrden,
            new MuestraFormularioRespuesta(contexto.AnalisisOt.MuestraId, contexto.AnalisisOt.MuestraNombre),
            new AnalisisFormularioRespuesta(
                contexto.AnalisisOt.AnalisisId,
                contexto.AnalisisOt.CodigoAnalisis,
                contexto.AnalisisOt.DescripcionAnalisis,
                contexto.AnalisisOt.MetodoNorma),
            contexto.Resultado.Estado,
            contexto.AnalisisCatalogo.TieneFormula ? "formula" : "directa",
            formulaRespuesta,
            campos,
            valorResultado is null
                ? null
                : new ResultadoCalculadoRespuesta(valorResultado, contexto.Resultado.UnidadResultado ?? string.Empty),
            contexto.Resultado.EditadoPorId is null
                ? null
                : new EditorResultadoRespuesta(contexto.Resultado.EditadoPorId.Value, contexto.NombreEditor ?? "Usuario no disponible"),
            contexto.Resultado.EditadoEn,
            new PresentacionResultadoRespuesta(
                contexto.Resultado.Origen.ToString(),
                contexto.Resultado.Operador,
                contexto.Resultado.Incertidumbre,
                contexto.Resultado.Simbolo,
                contexto.Resultado.Observacion,
                contexto.Resultado.Metodo ?? contexto.AnalisisOt.MetodoNorma ?? contexto.AnalisisCatalogo.MetodoNorma,
                contexto.Resultado.Referencia ?? contexto.AnalisisCatalogo.Referencia),
            contexto.Resultado.Correcciones.OrderByDescending(x => x.CorregidoEn)
                .Select(x => MapearCorreccion(x, contexto.NombresCorrectores.GetValueOrDefault(
                    x.CorregidoPorId, "Usuario no disponible")))
                .ToArray());
    }

    private static CorreccionResultadoRespuesta MapearCorreccion(CorreccionResultado correccion, string nombre)
    {
        var antes = LeerInstantanea(correccion.AntesJson);
        var despues = LeerInstantanea(correccion.DespuesJson);
        return new CorreccionResultadoRespuesta(
            correccion.Id,
            correccion.Motivo,
            new EditorResultadoRespuesta(correccion.CorregidoPorId, nombre),
            correccion.CorregidoEn,
            antes.Valores,
            despues.Valores,
            antes.ValorCalculado,
            despues.ValorCalculado);
    }

    private static PresentacionResultado CrearPresentacion(
        PresentacionResultadoRequest? solicitud,
        ContextoResultado contexto) => new(
        contexto.AnalisisCatalogo.TipoResultado,
        solicitud?.Operador,
        solicitud?.Incertidumbre,
        solicitud?.Simbolo,
        solicitud?.Observacion,
        solicitud?.Metodo ?? contexto.Resultado.Metodo ?? contexto.AnalisisOt.MetodoNorma ?? contexto.AnalisisCatalogo.MetodoNorma,
        solicitud?.Referencia ?? contexto.Resultado.Referencia ?? contexto.AnalisisCatalogo.Referencia);

    private static InstantaneaResultado LeerInstantanea(string json)
    {
        using var documento = JsonDocument.Parse(json);
        var raiz = documento.RootElement;
        var valores = raiz.GetProperty("valores").EnumerateObject()
            .ToDictionary(
                x => x.Name,
                x => x.Value.ValueKind == JsonValueKind.Null ? null : x.Value.GetString(),
                StringComparer.Ordinal);
        var calculado = raiz.TryGetProperty("valorCalculado", out var propiedad)
            && propiedad.ValueKind != JsonValueKind.Null
            ? propiedad.GetString()
            : null;
        return new InstantaneaResultado(valores, calculado);
    }

    private static IReadOnlyList<DefinicionCampoResultado> DefinicionesVariables(FormulaVersion formula) =>
        formula.Variables.OrderBy(x => x.Orden).Select(x => new DefinicionCampoResultado(
            x.Nombre, x.Etiqueta, x.Unidad, MapearTipo(x.Tipo), x.Orden)).ToArray();

    private static IReadOnlyList<DefinicionCampoResultado> DefinicionesFormula(FormulaVersion formula) =>
        DefinicionesVariables(formula).Concat(formula.Dependencias.OrderBy(x => x.Orden).Select(x =>
            new DefinicionCampoResultado(
                x.Nombre, $"Dependencia: {x.Etiqueta}", x.Unidad, TipoCampoResultado.Decimal,
                formula.Variables.Count + x.Orden))).ToArray();

    private static Dictionary<string, string?> ResolverDependencias(ContextoResultado contexto, FormulaVersion formula)
    {
        var valores = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var dependencia in formula.Dependencias)
        {
            var analisis = contexto.Orden.Analisis.SingleOrDefault(x =>
                x.MuestraId == contexto.AnalisisOt.MuestraId && x.AnalisisId == dependencia.AnalisisId);
            if (analisis?.Resultado.Estado != EstadoResultadoAnalisis.Completado)
                throw new InvalidOperationException(
                    $"El resultado dependiente '{dependencia.Etiqueta}' debe completarse primero para calcular esta fórmula.");
            var valor = analisis.Resultado.ValorCalculado
                ?? analisis.Resultado.Campos.SingleOrDefault(x => x.Clave == "valor")?.Valor;
            if (string.IsNullOrWhiteSpace(valor))
                throw new InvalidOperationException(
                    $"El resultado dependiente '{dependencia.Etiqueta}' no contiene un valor numérico.");
            ParsearDecimal(valor, dependencia.Nombre);
            valores[dependencia.Nombre] = valor;
        }
        return valores;
    }

    private static Dictionary<string, decimal> ValoresCalculo(
        FormulaVersion formula,
        IReadOnlyDictionary<string, string?> valores)
    {
        var decimales = formula.Variables.Select(x => x.Nombre)
            .Concat(formula.Dependencias.Select(x => x.Nombre))
            .ToDictionary(x => x, x => ParsearDecimal(valores[x]!, x), StringComparer.Ordinal);
        foreach (var constante in formula.Constantes) decimales[constante.Nombre] = constante.Valor;
        return decimales;
    }

    private static string[] NombresFormula(FormulaVersion formula) => formula.Variables.Select(x => x.Nombre)
        .Concat(formula.Constantes.Select(x => x.Nombre))
        .Concat(formula.Dependencias.Select(x => x.Nombre))
        .ToArray();

    private static IQueryable<FormulaVersion> ConsultaFormulaCompleta(AssayLabDbContext db) =>
        db.FormulasVersion.AsNoTracking()
            .Include(x => x.Variables)
            .Include(x => x.Constantes)
            .Include(x => x.Dependencias)
            .Include(x => x.CalculosDerivados)
            .Include(x => x.CasosPrueba);

    private static TipoCampoResultado MapearTipo(TipoVariableFormula tipo) => tipo switch
    {
        TipoVariableFormula.Decimal => TipoCampoResultado.Decimal,
        TipoVariableFormula.Entero => TipoCampoResultado.Entero,
        _ => throw new ArgumentOutOfRangeException(nameof(tipo)),
    };

    private static void ValidarClaves(
        IReadOnlyDictionary<string, string?> valores,
        IReadOnlyList<DefinicionCampoResultado> definiciones)
    {
        var permitidas = definiciones.Select(x => x.Clave).ToHashSet(StringComparer.Ordinal);
        var extras = valores.Keys.Where(x => !permitidas.Contains(x)).Order().ToArray();
        if (extras.Length > 0)
            throw new ArgumentException($"Campos no declarados: {string.Join(", ", extras)}.", nameof(valores));
    }

    private static void ValidarValoresFormula(
        IReadOnlyDictionary<string, string?> valores,
        FormulaVersion formula)
    {
        var tipos = formula.Variables.ToDictionary(x => x.Nombre, x => x.Tipo, StringComparer.Ordinal);
        foreach (var (clave, texto) in valores)
        {
            if (string.IsNullOrWhiteSpace(texto)) continue;
            var valor = ParsearDecimal(texto, clave);
            if (tipos[clave] == TipoVariableFormula.Entero && valor != decimal.Truncate(valor))
                throw new FormulaEvaluacionException("FORMULA_ENTERO_INVALIDO", $"La variable '{clave}' requiere un número entero.");
        }
    }

    private static decimal ParsearDecimal(string texto, string clave)
    {
        if (!DecimalCanonico().IsMatch(texto)
            || !decimal.TryParse(texto,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                CultureInfo.InvariantCulture,
                out var valor))
            throw new FormulaEvaluacionException(
                "FORMULA_DECIMAL_INVALIDO",
                $"La variable '{clave}' debe usar un decimal canónico con punto como separador.");
        return valor;
    }

    private static Dictionary<string, string?> CombinarValores(
        ResultadoAnalisis resultado,
        IReadOnlyDictionary<string, string?> nuevos)
    {
        var combinados = resultado.Campos.ToDictionary(x => x.Clave, x => x.Valor, StringComparer.Ordinal);
        foreach (var (clave, valor) in nuevos) combinados[clave] = string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
        return combinados;
    }

    private static bool EstaAsignado(OrdenTrabajo orden, Guid usuarioId) =>
        orden.Asignaciones.Any(x => x.UsuarioId == usuarioId);

    private static bool ObtenerUsuarioId(ClaimsPrincipal principal, out Guid usuarioId) => Guid.TryParse(
        principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out usuarioId);

    private static bool CoincideIfMatch(HttpRequest request, uint version)
    {
        var raw = request.Headers.IfMatch.ToString().Trim();
        raw = raw.StartsWith("W/", StringComparison.OrdinalIgnoreCase) ? raw[2..] : raw;
        return uint.TryParse(raw.Trim('"'), out var recibida) && recibida == version;
    }

    private static IResult Conflicto(ContextoResultado contexto, HttpResponse response)
    {
        response.Headers.ETag = Etag(contexto.Resultado.Version);
        return Results.Problem(
            statusCode: StatusCodes.Status412PreconditionFailed,
            title: "El resultado fue modificado por otro usuario.",
            extensions: new Dictionary<string, object?>
            {
                ["codigo"] = "RESULTADO_CONFLICTO",
                ["actual"] = Mapear(contexto),
            });
    }

    private static IResult Invalido(string campo, string mensaje) => Results.ValidationProblem(
        new Dictionary<string, string[]> { [campo] = [mensaje] }, statusCode: StatusCodes.Status422UnprocessableEntity);

    private static string Etag(uint version) => $"\"{version}\"";

    [GeneratedRegex("^-?(?:0|[1-9][0-9]*)(?:\\.[0-9]+)?(?:[eE][+-]?[0-9]+)?$", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex DecimalCanonico();

    private sealed class ContextoResultado(
        ResultadoAnalisis resultado,
        OrdenTrabajoAnalisis analisisOt,
        OrdenTrabajo orden,
        Analisis analisisCatalogo,
        FormulaVersion? formula,
        string? nombreEditor,
        Dictionary<Guid, string> nombresCorrectores)
    {
        public ResultadoAnalisis Resultado { get; } = resultado;
        public OrdenTrabajoAnalisis AnalisisOt { get; } = analisisOt;
        public OrdenTrabajo Orden { get; } = orden;
        public Analisis AnalisisCatalogo { get; } = analisisCatalogo;
        public FormulaVersion? Formula { get; set; } = formula;
        public string? NombreEditor { get; set; } = nombreEditor;
        public Dictionary<Guid, string> NombresCorrectores { get; } = nombresCorrectores;
    }

    public sealed record GuardarResultadoRequest(
        Guid? FormulaVersionId,
        IReadOnlyDictionary<string, string?> Valores,
        PresentacionResultadoRequest? Presentacion = null);

    public sealed record CorregirResultadoRequest(
        string Motivo,
        IReadOnlyDictionary<string, string?> Valores,
        PresentacionResultadoRequest? Presentacion = null);

    public sealed record PresentacionResultadoRequest(
        string? Operador,
        string? Incertidumbre,
        string? Simbolo,
        string? Observacion,
        string? Metodo,
        string? Referencia);

    public sealed record FormularioResultadoRespuesta(
        Guid ResultadoId,
        Guid OrdenTrabajoId,
        Guid OtAnalisisId,
        string NumeroOrden,
        MuestraFormularioRespuesta Muestra,
        AnalisisFormularioRespuesta Analisis,
        EstadoResultadoAnalisis Estado,
        string TipoCaptura,
        FormulaFormularioRespuesta? Formula,
        IReadOnlyList<CampoResultadoRespuesta> Campos,
        ResultadoCalculadoRespuesta? ResultadoCalculado,
        EditorResultadoRespuesta? EditadoPor,
        DateTime? EditadoEn,
        PresentacionResultadoRespuesta Presentacion,
        IReadOnlyList<CorreccionResultadoRespuesta> Correcciones);

    public sealed record MuestraFormularioRespuesta(Guid Id, string Nombre);
    public sealed record AnalisisFormularioRespuesta(Guid Id, string Codigo, string Descripcion, string? MetodoNorma);
    public sealed record FormulaFormularioRespuesta(
        Guid Id,
        int NumeroVersion,
        string UnidadResultado,
        int EscalaResultado,
        string TipoConfiguracion,
        string? ValorConstante,
        IReadOnlyList<VariableFormulaFormularioRespuesta> Variables,
        IReadOnlyList<ConstanteFormulaFormularioRespuesta> Constantes,
        IReadOnlyList<DependenciaFormulaFormularioRespuesta> Dependencias);
    public sealed record VariableFormulaFormularioRespuesta(
        string Nombre, string Etiqueta, string Unidad, TipoVariableFormula Tipo);
    public sealed record ConstanteFormulaFormularioRespuesta(
        string Nombre, string Etiqueta, string Unidad, string Valor);
    public sealed record DependenciaFormulaFormularioRespuesta(
        Guid AnalisisId, string Nombre, string Etiqueta, string Unidad, string? Valor);
    public sealed record CampoResultadoRespuesta(
        string Clave, string Etiqueta, string Unidad, TipoCampoResultado Tipo, bool Requerido, string? Valor);
    public sealed record EditorResultadoRespuesta(Guid Id, string Nombre);
    public sealed record ResultadoCalculadoRespuesta(string Valor, string Unidad);
    public sealed record PresentacionResultadoRespuesta(
        string Origen,
        string? Operador,
        string? Incertidumbre,
        string? Simbolo,
        string? Observacion,
        string? Metodo,
        string? Referencia);
    public sealed record CorreccionResultadoRespuesta(
        Guid Id,
        string Motivo,
        EditorResultadoRespuesta CorregidoPor,
        DateTime CorregidoEn,
        IReadOnlyDictionary<string, string?> ValoresAnteriores,
        IReadOnlyDictionary<string, string?> ValoresNuevos,
        string? ValorCalculadoAnterior,
        string? ValorCalculadoNuevo);
    public sealed record ErrorResultado(string Codigo, string Mensaje);

    private sealed record InstantaneaResultado(
        IReadOnlyDictionary<string, string?> Valores,
        string? ValorCalculado);
}
