using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Resultados;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Resultados;

public static partial class EndpointsResultados
{
    public static IEndpointRouteBuilder MapearResultados(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/ot/{ordenId:guid}/analisis/{otAnalisisId:guid}/formulario", ObtenerFormulario)
            .RequireAuthorization(Permisos.OtBandeja)
            .WithTags("Resultados")
            .WithName("ObtenerFormularioResultado")
            .WithSummary("Obtiene un análisis asignado o permite consultar un resultado completado sin información comercial.")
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
            .RequireAuthorization(Permisos.ResultadoRegistrar)
            .WithTags("Resultados")
            .WithName("CorregirResultado")
            .WithSummary("Corrige un resultado completado, conserva el antes/después y exige un motivo.")
            .Accepts<CorregirResultadoRequest>("application/json")
            .Produces<FormularioResultadoRespuesta>()
            .Produces(401).Produces(403).Produces(404).ProducesProblem(409)
            .ProducesProblem(412).ProducesValidationProblem(422);
        app.MapPost("/api/v1/resultados/{id:guid}/correcciones/previsualizar", PrevisualizarCorreccion)
            .RequireAuthorization(Permisos.ResultadoRegistrar)
            .WithTags("Resultados")
            .WithName("PrevisualizarCorreccionResultado")
            .WithSummary("Calcula una corrección sin modificar el resultado ni su historial.")
            .Accepts<PrevisualizarCorreccionRequest>("application/json")
            .Produces<PrevisualizacionCorreccionRespuesta>()
            .Produces(401).Produces(403).Produces(404).ProducesProblem(409)
            .ProducesProblem(412).ProducesValidationProblem(422);
        MapearSeleccionDependencias(app);
        return app;
    }

    private static async Task<IResult> PrevisualizarCorreccion(
        Guid id,
        PrevisualizarCorreccionRequest? solicitud,
        ClaimsPrincipal principal,
        HttpRequest request,
        HttpResponse response,
        AssayLabDbContext db,
        IAuthorizationService autorizacion,
        EvaluadorFormulaDecimal evaluador,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var contexto = await CargarPorResultadoAsync(id, db, ct);
        if (contexto is null) return Results.NotFound();
        var permisoSuperior = (await autorizacion.AuthorizeAsync(principal, Permisos.ResultadoCorregir)).Succeeded;
        if (!permisoSuperior && contexto.AnalisisOt.AnalistaAsignadoId != usuarioId) return Results.Forbid();
        if (!CoincideIfMatch(request, contexto.Resultado.Version)) return Conflicto(contexto, response);
        if (solicitud?.Valores is null) return Invalido("valores", "Los valores corregidos son obligatorios.");
        if (contexto.Orden.Estado == EstadoOrdenTrabajo.EnviadaAInforme)
            return Results.Conflict(new { title = "La orden ya fue enviada a informe y sus resultados no admiten correcciones." });
        if (contexto.Resultado.Estado != EstadoResultadoAnalisis.Completado)
            return Results.Conflict(new { title = "Solo se puede corregir un análisis completado." });
        try
        {
            var (valor, _) = await PrepararCorreccion(contexto, solicitud.Valores, evaluador, db, ct);
            response.Headers.ETag = Etag(contexto.Resultado.Version);
            return Results.Ok(new PrevisualizacionCorreccionRespuesta(valor, contexto.Resultado.UnidadResultado ?? string.Empty));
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
    }

    private static async Task<IResult> ObtenerFormulario(
        Guid ordenId,
        Guid otAnalisisId,
        ClaimsPrincipal principal,
        HttpResponse response,
        AssayLabDbContext db,
        IAuthorizationService autorizacion,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var contexto = await CargarPorAnalisisAsync(ordenId, otAnalisisId, db, ct);
        if (contexto is null) return Results.NotFound();
        if (!EstaAsignado(contexto.AnalisisOt, usuarioId)
            && contexto.Resultado.Estado != EstadoResultadoAnalisis.Completado)
            return AnalisisNoAsignado(contexto.AnalisisOt);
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
        var permisoSuperior = (await autorizacion.AuthorizeAsync(principal, Permisos.ResultadoCorregir)).Succeeded;
        return Results.Ok(Mapear(contexto, permisoSuperior || contexto.AnalisisOt.AnalistaAsignadoId == usuarioId));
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
        if (!EstaAsignado(contexto.AnalisisOt, usuarioId)) return AnalisisNoAsignado(contexto.AnalisisOt);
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
                    var dependenciasPendientes = formula.Dependencias.Where(dependencia =>
                        OrigenDependencia(contexto, formula, dependencia)?.Resultado.Estado
                            != EstadoResultadoAnalisis.Completado).ToArray();
                    if (dependenciasPendientes.Length == 0)
                    {
                        var dependencias = await ResolverDependenciasAsync(contexto, formula, db, evaluador, ct);
                        foreach (var (nombre, valor) in dependencias) combinados[nombre] = valor;
                    }
                    else
                    {
                        // Una dependencia antigua guardada no debe sustituir al resultado vigente.
                        foreach (var dependencia in formula.Dependencias) combinados[dependencia.Nombre] = null;
                    }
                    valoresParaGuardar = combinados;
                    if (formula.EsResultadoDirecto())
                    {
                        if (formula.Variables.All(x => combinados.TryGetValue(x.Nombre, out var valor)
                            && !string.IsNullOrWhiteSpace(valor)))
                            calculado = ResumirResultadoDirecto(formula, combinados);
                    }
                    else if (formula.Variables.All(x => combinados.TryGetValue(x.Nombre, out var valor) && !string.IsNullOrWhiteSpace(valor))
                        && dependenciasPendientes.Length > 0
                        && EsFibraConResiduoNulo(formula, combinados))
                    {
                        // D105 = D104 hace que el numerador de D111 sea cero. Las
                        // dependencias pendientes conservan su valor nulo, sin inventar mediciones.
                        calculado = 0m.ToString($"F{formula.EscalaResultado}", CultureInfo.InvariantCulture);
                    }
                    else if (formula.Variables.All(x => combinados.TryGetValue(x.Nombre, out var valor) && !string.IsNullOrWhiteSpace(valor))
                        && formula.Dependencias.All(x => combinados.TryGetValue(x.Nombre, out var valor) && !string.IsNullOrWhiteSpace(valor)))
                    {
                        var decimales = ValoresCalculo(formula, combinados);
                        calculado = EvaluadorFormulaVersion.Evaluar(formula, decimales, evaluador)
                            .ToString($"F{formula.EscalaResultado}", CultureInfo.InvariantCulture);
                    }
                    else if (dependenciasPendientes.Length > 0)
                    {
                        return Results.Conflict(new { title = $"Completa primero {string.Join(" y ", dependenciasPendientes.Select(x => x.Etiqueta))} para calcular este análisis." });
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
            var solicitudProceso = await db.Solicitudes.SingleAsync(x => x.Id == contexto.Orden.SolicitudId, ct);
            solicitudProceso.IniciarAnalisis();
            var muestra = await db.Muestras.SingleAsync(x => x.Id == contexto.AnalisisOt.MuestraId, ct);
            if (muestra.PeriodoEnsayoInicio is null && string.IsNullOrWhiteSpace(muestra.DatosDocumentales.PeriodoEnsayo))
                muestra.ActualizarTrazabilidad(new MuestraTrazabilidadEntrada(
                    muestra.Id, PeriodoEnsayoInicio: DateOnly.FromDateTime(ahora)));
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
        if (!EstaAsignado(contexto.AnalisisOt, usuarioId)) return AnalisisNoAsignado(contexto.AnalisisOt);
        if (!CoincideIfMatch(request, contexto.Resultado.Version))
            return Conflicto(contexto, response);
        IReadOnlySet<string>? dependenciasNoRequeridasParaCero = null;
        if (contexto.Formula is { Dependencias.Count: > 0 } formula)
        {
            var valores = contexto.Resultado.Campos.ToDictionary(x => x.Clave, x => x.Valor, StringComparer.Ordinal);
            var ceroPorResiduoNulo = decimal.TryParse(contexto.Resultado.ValorCalculado,
                    NumberStyles.Number, CultureInfo.InvariantCulture, out var resultadoCalculado)
                && resultadoCalculado == 0m
                && EsFibraConResiduoNulo(formula, valores);
            var pendientes = formula.Dependencias.Where(dependencia =>
                OrigenDependencia(contexto, formula, dependencia)?.Resultado.Estado
                    != EstadoResultadoAnalisis.Completado).ToArray();
            if (pendientes.Length > 0 && !ceroPorResiduoNulo)
                return Results.Conflict(new { title = $"El resultado preliminar no se puede completar hasta registrar {string.Join(" y ", pendientes.Select(x => x.Etiqueta))}." });
            if (ceroPorResiduoNulo)
                dependenciasNoRequeridasParaCero = formula.Dependencias
                    .Select(x => x.Nombre).ToHashSet(StringComparer.Ordinal);
        }
        try
        {
            var ahora = reloj.GetUtcNow().UtcDateTime;
            contexto.Resultado.Completar(usuarioId, ahora, dependenciasNoRequeridasParaCero);
            contexto.Orden.CompletarAnalisis(contexto.AnalisisOt.Id);
            if (contexto.Orden.Estado == EstadoOrdenTrabajo.Completada)
            {
                var muestraIds = contexto.Orden.Analisis.Select(x => x.MuestraId).Distinct().ToArray();
                var muestras = await db.Muestras.Where(x => muestraIds.Contains(x.Id)).ToListAsync(ct);
                foreach (var muestra in muestras)
                    if (muestra.PeriodoEnsayoFin is null && (string.IsNullOrWhiteSpace(muestra.DatosDocumentales.PeriodoEnsayo)
                        || muestra.PeriodoEnsayoInicio is not null && muestra.DatosDocumentales.PeriodoEnsayo?.StartsWith("Desde ", StringComparison.Ordinal) == true))
                        muestra.ActualizarTrazabilidad(new MuestraTrazabilidadEntrada(
                            muestra.Id, PeriodoEnsayoFin: DateOnly.FromDateTime(ahora)));
            }
            await db.SaveChangesAsync(ct);
            contexto.NombreEditor = await ObtenerNombreUsuarioAsync(usuarioId, db, ct);
            response.Headers.ETag = Etag(contexto.Resultado.Version);
            return Results.Ok(Mapear(contexto, puedeCorregir: true));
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
        IAuthorizationService autorizacion,
        EvaluadorFormulaDecimal evaluador,
        TimeProvider reloj,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var contexto = await CargarPorResultadoAsync(id, db, ct);
        if (contexto is null) return Results.NotFound();
        // Solo el analista que completó este análisis o un rol con permiso superior.
        var permisoSuperior = (await autorizacion.AuthorizeAsync(principal, Permisos.ResultadoCorregir)).Succeeded;
        if (!permisoSuperior && contexto.AnalisisOt.AnalistaAsignadoId != usuarioId)
            return Results.Forbid();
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
            var (calculado, valoresParaCorregir) = await PrepararCorreccion(contexto, solicitud.Valores, evaluador, db, ct);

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
            return Results.Ok(Mapear(contexto, puedeCorregir: true));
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

    private static async Task<(string? Valor, IReadOnlyDictionary<string, string?> Valores)> PrepararCorreccion(
        ContextoResultado contexto,
        IReadOnlyDictionary<string, string?> valores,
        EvaluadorFormulaDecimal evaluador,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (contexto.Resultado.FormulaVersionId is null)
        {
            ValidarClaves(valores, contexto.Resultado.Campos.OrderBy(x => x.Orden)
                .Select(x => new DefinicionCampoResultado(x.Clave, x.Etiqueta, x.Unidad, x.Tipo, x.Orden)).ToArray());
            foreach (var campo in contexto.Resultado.Campos)
                if (!valores.TryGetValue(campo.Clave, out var texto) || string.IsNullOrWhiteSpace(texto))
                    throw new ArgumentException($"El campo '{campo.Etiqueta}' es obligatorio.");
            var primerCampo = contexto.Resultado.Campos.OrderBy(x => x.Orden).FirstOrDefault();
            return (primerCampo is null ? null : valores[primerCampo.Clave]?.Trim(), valores);
        }
        var formula = contexto.Formula
            ?? throw new InvalidOperationException("No se encontró la versión de fórmula congelada en el resultado.");
        ValidarClaves(valores, DefinicionesVariables(formula));
        ValidarValoresFormula(valores, formula);
        if (formula.Variables.Any(x => !valores.TryGetValue(x.Nombre, out var texto) || string.IsNullOrWhiteSpace(texto)))
            throw new ArgumentException("Todos los valores de la fórmula son obligatorios para registrar una corrección.");
        var combinados = valores.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
        foreach (var (nombre, valor) in await ResolverDependenciasAsync(contexto, formula, db, evaluador, ct))
            combinados[nombre] = valor;
        if (formula.EsResultadoDirecto()) return (ResumirResultadoDirecto(formula, combinados), combinados);
        if (formula.EsValorConstante()) return (formula.Expresion, combinados);
        var decimales = ValoresCalculo(formula, combinados);
        var calculado = EvaluadorFormulaVersion.Evaluar(formula, decimales, evaluador)
            .ToString($"F{formula.EscalaResultado}", CultureInfo.InvariantCulture);
        return (calculado, combinados);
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
        var formulaCotizada = await db.CotizacionesLineas.AsNoTracking()
            .Where(l => l.CotizacionId == analisisOt.OrdenTrabajo.CotizacionId && l.AnalisisId == analisisOt.AnalisisId)
            .Select(l => l.FormulaVersionId).SingleOrDefaultAsync(ct);
        FormulaVersion? formula = null;
        if (analisisCatalogo.TieneFormula)
        {
            if (resultado.FormulaVersionId is not null || formulaCotizada is not null)
            {
                formula = await ConsultaFormulaCompleta(db)
                    .SingleOrDefaultAsync(x => x.Id == (resultado.FormulaVersionId ?? formulaCotizada), ct);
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
        var nombreResponsable = analisisOt.AnalistaAsignadoId is Guid responsableId
            ? await ObtenerNombreUsuarioAsync(responsableId, db, ct)
            : null;
        var nombreMuestra = await db.Muestras.AsNoTracking().Where(x => x.Id == analisisOt.MuestraId)
            .Select(x => x.Descripcion ?? x.Nombre).SingleAsync(ct);
        return new ContextoResultado(
            resultado, analisisOt, analisisOt.OrdenTrabajo, analisisCatalogo, formula, nombreEditor,
            nombreResponsable, nombresCorrectores, nombreMuestra);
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
        if (solicitada is null || contexto.Formula?.Id != solicitada || contexto.Formula.SoloCotizacion)
            return null;
        var congelada = await db.CotizacionesLineas.AsNoTracking().AnyAsync(l =>
            l.CotizacionId == contexto.AnalisisOt.OrdenTrabajo.CotizacionId
            && l.AnalisisId == contexto.AnalisisOt.AnalisisId && l.FormulaVersionId == solicitada, ct);
        if (!congelada && contexto.Formula.Estado != EstadoFormula.Activa) return null;
        return await db.FormulasVersion.AsNoTracking().Include(x => x.Variables)
            .Include(x => x.Constantes).Include(x => x.Dependencias)
            .Include(x => x.CalculosDerivados)
            .SingleOrDefaultAsync(x => x.Id == solicitada && x.AnalisisId == contexto.AnalisisOt.AnalisisId
                && (x.Estado == EstadoFormula.Activa || congelada) && !x.SoloCotizacion, ct);
    }

    private static FormularioResultadoRespuesta Mapear(ContextoResultado contexto, bool puedeCorregir = false)
    {
        var formula = contexto.Formula;
        var existentes = contexto.Resultado.Campos.ToDictionary(x => x.Clave, StringComparer.Ordinal);
        IReadOnlyList<CampoResultadoRespuesta> campos;
        FormulaFormularioRespuesta? formulaRespuesta = null;
        if (contexto.AnalisisCatalogo.TieneFormula && formula is not null)
        {
            IReadOnlyDictionary<string, decimal> pasosGuardados = new Dictionary<string, decimal>();
            if (contexto.Resultado.ValorCalculado is not null && formula.CalculosDerivados.Count > 0
                && formula.Variables.All(x => existentes.GetValueOrDefault(x.Nombre)?.Valor is not null)
                && formula.Dependencias.All(x => existentes.GetValueOrDefault(x.Nombre)?.Valor is not null))
            {
                try
                {
                    var valoresGuardados = existentes.ToDictionary(x => x.Key, x => x.Value.Valor, StringComparer.Ordinal);
                    pasosGuardados = EvaluadorFormulaVersion.EvaluarConPasos(
                        formula, ValoresCalculo(formula, valoresGuardados), new EvaluadorFormulaDecimal()).Pasos;
                }
                catch (FormulaEvaluacionException)
                {
                    // Una versión histórica inválida sigue siendo consultable; solo se omite su desglose numérico.
                }
            }
            campos = formula.Variables.OrderBy(x => x.Orden).Select(x => new CampoResultadoRespuesta(
                x.Nombre, x.Etiqueta, x.Unidad, MapearTipo(x.Tipo),
                true, existentes.GetValueOrDefault(x.Nombre)?.Valor)).ToArray();
            formulaRespuesta = new FormulaFormularioRespuesta(
                formula.Id, formula.NumeroVersion, formula.UnidadResultado,
                formula.EscalaResultado,
                formula.EsResultadoDirecto()
                    ? "resultadoDirecto"
                    : formula.EsValorConstante() ? "valorConstante" : "formula",
                formula.EsValorConstante() ? formula.Expresion : null,
                formula.Expresion,
                formula.Variables.OrderBy(x => x.Orden).Select(x => new VariableFormulaFormularioRespuesta(
                    x.Nombre, x.Etiqueta, x.Unidad, x.Tipo)).ToArray(),
                formula.Constantes.OrderBy(x => x.Orden).Select(x => new ConstanteFormulaFormularioRespuesta(
                    x.Nombre, x.Etiqueta, x.Unidad, x.Valor.ToString(CultureInfo.InvariantCulture))).ToArray(),
                formula.Dependencias.OrderBy(x => x.Orden).Select(x => new DependenciaFormulaFormularioRespuesta(
                    x.AnalisisId, x.Nombre,
                    x.AnalisisId == formula.AnalisisId && OrigenDependencia(contexto, formula, x) is { } origen
                        ? $"{x.Etiqueta} (Nombre Fórmula: {origen.DescripcionAnalisis} / Resultado: {origen.Resultado.ValorCalculado})" : x.Etiqueta,
                    x.Unidad, OrigenDependencia(contexto, formula, x)?.Resultado.Estado == EstadoResultadoAnalisis.Completado
                        ? OrigenDependencia(contexto, formula, x)?.Resultado.ValorCalculado : null)).ToArray(),
                formula.CalculosDerivados.OrderBy(x => x.Orden).Select(x => new CalculoDerivadoFormularioRespuesta(
                    x.Nombre, x.Etiqueta, x.Unidad, x.Expresion, x.EsResultado,
                    pasosGuardados.TryGetValue(x.Nombre, out var valorPaso)
                        ? valorPaso.ToString(CultureInfo.InvariantCulture) : null)).ToArray());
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
            new MuestraFormularioRespuesta(contexto.AnalisisOt.MuestraId, contexto.NombreMuestra),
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
            contexto.Resultado.Estado == EstadoResultadoAnalisis.Completado
                && contexto.AnalisisOt.AnalistaAsignadoId is Guid responsableId
                ? new EditorResultadoRespuesta(responsableId, contexto.NombreResponsable ?? "Usuario no disponible")
                : null,
            puedeCorregir && contexto.Orden.Estado != EstadoOrdenTrabajo.EnviadaAInforme,
            new PresentacionResultadoRespuesta(
                contexto.Resultado.Origen.ToString(),
                contexto.Resultado.Operador,
                contexto.Resultado.Incertidumbre,
                contexto.Resultado.Simbolo,
                contexto.Resultado.Observacion,
                contexto.Formula?.MetodoNorma ?? contexto.Resultado.Metodo ?? contexto.AnalisisOt.MetodoNorma ?? contexto.AnalisisCatalogo.MetodoNorma,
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
            despues.ValorCalculado,
            antes.Presentacion,
            despues.Presentacion);
    }

    private static PresentacionResultado CrearPresentacion(
        PresentacionResultadoRequest? solicitud,
        ContextoResultado contexto) => new(
        contexto.AnalisisCatalogo.TipoResultado,
        solicitud?.Operador,
        solicitud?.Incertidumbre,
        solicitud?.Simbolo,
        solicitud?.Observacion,
        contexto.Formula?.MetodoNorma ?? contexto.Resultado.Metodo ?? contexto.AnalisisOt.MetodoNorma ?? contexto.AnalisisCatalogo.MetodoNorma,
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
        PresentacionResultadoRespuesta? presentacion = null;
        if (raiz.TryGetProperty("presentacion", out var datos) && datos.ValueKind == JsonValueKind.Object)
        {
            string? Leer(string clave) => datos.TryGetProperty(clave, out var valor)
                && valor.ValueKind == JsonValueKind.String ? valor.GetString() : null;
            presentacion = new PresentacionResultadoRespuesta(
                datos.TryGetProperty("Origen", out var origen) ? origen.ToString() : "Manual",
                Leer("Operador"), Leer("Incertidumbre"), Leer("Simbolo"),
                Leer("Observacion"), Leer("Metodo"), Leer("Referencia"));
        }
        return new InstantaneaResultado(valores, calculado, presentacion);
    }

    private static IReadOnlyList<DefinicionCampoResultado> DefinicionesVariables(FormulaVersion formula) =>
        formula.Variables.OrderBy(x => x.Orden).Select(x => new DefinicionCampoResultado(
            x.Nombre, x.Etiqueta, x.Unidad, MapearTipo(x.Tipo), x.Orden)).ToArray();

    private static IReadOnlyList<DefinicionCampoResultado> DefinicionesFormula(FormulaVersion formula) =>
        DefinicionesVariables(formula).Concat(formula.Dependencias.OrderBy(x => x.Orden).Select(x =>
            new DefinicionCampoResultado(
                x.Nombre, $"Dependencia: {x.Etiqueta}", x.Unidad, TipoCampoResultado.Decimal,
                formula.Variables.Count + x.Orden))).ToArray();

    private static async Task<Dictionary<string, string?>> ResolverDependenciasAsync(
        ContextoResultado contexto, FormulaVersion formula, AssayLabDbContext db,
        EvaluadorFormulaDecimal evaluador, CancellationToken ct)
    {
        var valores = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var dependencia in formula.Dependencias)
        {
            var analisis = OrigenDependencia(contexto, formula, dependencia);
            if (analisis?.Resultado.Estado != EstadoResultadoAnalisis.Completado)
                throw new InvalidOperationException(
                    $"El resultado dependiente '{dependencia.Etiqueta}' debe completarse primero para calcular esta fórmula.");
            var valor = analisis.Resultado.ValorCalculado
                ?? analisis.Resultado.Campos.SingleOrDefault(x => x.Clave == "valor")?.Valor;
            if (analisis.Resultado.FormulaVersionId is Guid idFormulaOrigen)
            {
                var formulaOrigen = await ConsultaFormulaCompleta(db)
                    .SingleOrDefaultAsync(x => x.Id == idFormulaOrigen, ct);
                if (formulaOrigen is not null && !formulaOrigen.EsResultadoDirecto() && !formulaOrigen.EsValorConstante())
                {
                    var valoresOrigen = analisis.Resultado.Campos.ToDictionary(x => x.Clave, x => x.Valor, StringComparer.Ordinal);
                    if (formulaOrigen.Variables.Where(x => x.Tipo != TipoVariableFormula.Texto).Select(x => x.Nombre)
                            .Concat(formulaOrigen.Dependencias.Select(x => x.Nombre))
                            .All(nombre => valoresOrigen.TryGetValue(nombre, out var texto) && !string.IsNullOrWhiteSpace(texto)))
                    {
                        var evaluado = EvaluadorFormulaVersion.EvaluarConPasos(
                            formulaOrigen, ValoresCalculo(formulaOrigen, valoresOrigen), evaluador);
                        var valorPreciso = evaluado.Pasos.TryGetValue(dependencia.Nombre, out var paso)
                            ? paso : evaluado.ValorPrecisionTrabajo;
                        valor = valorPreciso.ToString(CultureInfo.InvariantCulture);
                    }
                }
            }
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
        var decimales = formula.Variables.Where(x => x.Tipo != TipoVariableFormula.Texto).Select(x => x.Nombre)
            .Concat(formula.Dependencias.Select(x => x.Nombre))
            .ToDictionary(x => x, x => ParsearDecimal(valores[x]!, x), StringComparer.Ordinal);
        foreach (var constante in formula.Constantes) decimales[constante.Nombre] = constante.Valor;
        return decimales;
    }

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
        TipoVariableFormula.Texto => TipoCampoResultado.Texto,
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
            if (tipos[clave] == TipoVariableFormula.Texto) continue;
            if (formula.EsResultadoDirecto() && EsMarcadorResultado(texto)) continue;
            var valor = ParsearDecimal(texto, clave);
            if (tipos[clave] == TipoVariableFormula.Entero && valor != decimal.Truncate(valor))
                throw new FormulaEvaluacionException("FORMULA_ENTERO_INVALIDO", $"La variable '{clave}' requiere un número entero.");
        }
    }

    private static string ResumirResultadoDirecto(
        FormulaVersion formula,
        IReadOnlyDictionary<string, string?> valores)
    {
        var normalizados = formula.Variables.OrderBy(x => x.Orden).Select(variable =>
        {
            var texto = valores[variable.Nombre]!.Trim();
            return variable.Tipo == TipoVariableFormula.Texto || EsMarcadorResultado(texto)
                ? texto
                : FormatearResultadoNumerico(texto, variable.Nombre);
        }).ToArray();
        return normalizados.Length == 1
            ? normalizados[0]
            : string.Join(" · ", normalizados);
    }

    private static decimal ParsearDecimal(string texto, string clave)
    {
        var normalizado = NormalizarDecimalParaCalculo(texto);
        if (!DecimalCanonico().IsMatch(normalizado)
            || !decimal.TryParse(normalizado,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                CultureInfo.InvariantCulture,
                out var valor))
            throw new FormulaEvaluacionException(
                "FORMULA_DECIMAL_INVALIDO",
                $"La variable '{clave}' debe ser un número válido; puedes usar coma o punto y notación científica.");
        return valor;
    }

    private static string FormatearResultadoNumerico(string texto, string clave)
    {
        _ = ParsearDecimal(texto, clave);
        var normalizado = NormalizarDecimalParaCalculo(texto);
        var cientifico = Regex.Match(normalizado,
            "^(?<mantisa>-?(?:0|[1-9][0-9]*)(?:\\.[0-9]+)?)[eE](?<exponente>[+-]?[0-9]+)$",
            RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
        if (!cientifico.Success) return texto.Trim();
        var mantisa = cientifico.Groups["mantisa"].Value;
        if (texto.Contains(',', StringComparison.Ordinal)) mantisa = mantisa.Replace('.', ',');
        return $"{mantisa}×10{ASuperindice(cientifico.Groups["exponente"].Value)}";
    }

    private static string NormalizarDecimalParaCalculo(string texto)
    {
        if (texto.Contains(',')) texto = texto.Replace(".", string.Empty);
        var compacto = Regex.Replace(texto.Trim(), "\\s+", string.Empty)
            .Replace('−', '-')
            .Replace(',', '.');
        var cientifico = Regex.Match(compacto,
            "^(?<mantisa>-?(?:0|[1-9][0-9]*)(?:\\.[0-9]+)?)[xX×·*]10(?:\\^)?(?<exponente>[+\\-⁺⁻⁰¹²³⁴⁵⁶⁷⁸⁹]+)$",
            RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
        if (!cientifico.Success) return compacto;
        return $"{cientifico.Groups["mantisa"].Value}e{DeSuperindice(cientifico.Groups["exponente"].Value)}";
    }

    private static bool EsMarcadorResultado(string texto) =>
        Regex.IsMatch(texto.Trim(), "^N\\s*/?\\s*D$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static string DeSuperindice(string texto) => string.Concat(texto.Select(caracter => caracter switch
    {
        '⁺' => '+',
        '⁻' => '-',
        '⁰' => '0',
        '¹' => '1',
        '²' => '2',
        '³' => '3',
        '⁴' => '4',
        '⁵' => '5',
        '⁶' => '6',
        '⁷' => '7',
        '⁸' => '8',
        '⁹' => '9',
        _ => caracter,
    }));

    private static string ASuperindice(string texto) => string.Concat(texto.Select(caracter => caracter switch
    {
        '+' => '⁺',
        '-' => '⁻',
        '0' => '⁰',
        '1' => '¹',
        '2' => '²',
        '3' => '³',
        '4' => '⁴',
        '5' => '⁵',
        '6' => '⁶',
        '7' => '⁷',
        '8' => '⁸',
        '9' => '⁹',
        _ => caracter,
    }));

    private static Dictionary<string, string?> CombinarValores(
        ResultadoAnalisis resultado,
        IReadOnlyDictionary<string, string?> nuevos)
    {
        var combinados = resultado.Campos.ToDictionary(x => x.Clave, x => x.Valor, StringComparer.Ordinal);
        foreach (var (clave, valor) in nuevos) combinados[clave] = string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
        return combinados;
    }

    private static bool EsFibraConResiduoNulo(FormulaVersion formula,
        IReadOnlyDictionary<string, string?> valores) =>
        valores.TryGetValue("pesoMuestraSeca", out var muestra)
        && !string.IsNullOrWhiteSpace(muestra)
        && valores.TryGetValue("pesoPapelResiduo", out var conResiduo)
        && !string.IsNullOrWhiteSpace(conResiduo)
        && valores.TryGetValue("pesoPapelCeniza", out var sinResiduo)
        && !string.IsNullOrWhiteSpace(sinResiduo)
        && EvaluadorFormulaVersion.FibraConResiduoNulo(
            formula,
            ParsearDecimal(muestra, "pesoMuestraSeca"),
            ParsearDecimal(conResiduo, "pesoPapelResiduo"),
            ParsearDecimal(sinResiduo, "pesoPapelCeniza"));

    private static bool EstaAsignado(OrdenTrabajoAnalisis analisis, Guid usuarioId) =>
        analisis.AnalistaAsignadoId == usuarioId;

    private static IResult AnalisisNoAsignado(OrdenTrabajoAnalisis analisis) => Results.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: analisis.AnalistaAsignadoId is null
            ? "Toma este análisis desde la orden de trabajo antes de registrar resultados."
            : "Otro analista está trabajando en este análisis.",
        extensions: new Dictionary<string, object?> { ["codigo"] = "ANALISIS_NO_ASIGNADO" });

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
        string? nombreResponsable,
        Dictionary<Guid, string> nombresCorrectores, string nombreMuestra)
    {
        public ResultadoAnalisis Resultado { get; } = resultado;
        public OrdenTrabajoAnalisis AnalisisOt { get; } = analisisOt;
        public OrdenTrabajo Orden { get; } = orden;
        public Analisis AnalisisCatalogo { get; } = analisisCatalogo;
        public FormulaVersion? Formula { get; set; } = formula;
        public string? NombreEditor { get; set; } = nombreEditor;
        public string? NombreResponsable { get; } = nombreResponsable;
        public Dictionary<Guid, string> NombresCorrectores { get; } = nombresCorrectores;
        public string NombreMuestra { get; } = nombreMuestra;
    }

    public sealed record GuardarResultadoRequest(
        Guid? FormulaVersionId,
        IReadOnlyDictionary<string, string?> Valores,
        PresentacionResultadoRequest? Presentacion = null);

    public sealed record CorregirResultadoRequest(
        string Motivo,
        IReadOnlyDictionary<string, string?> Valores,
        PresentacionResultadoRequest? Presentacion = null);

    public sealed record PrevisualizarCorreccionRequest(IReadOnlyDictionary<string, string?> Valores);
    public sealed record PrevisualizacionCorreccionRespuesta(string? Valor, string Unidad);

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
        EditorResultadoRespuesta? CompletadoPor,
        bool CorreccionPermitida,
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
        string Expresion,
        IReadOnlyList<VariableFormulaFormularioRespuesta> Variables,
        IReadOnlyList<ConstanteFormulaFormularioRespuesta> Constantes,
        IReadOnlyList<DependenciaFormulaFormularioRespuesta> Dependencias,
        IReadOnlyList<CalculoDerivadoFormularioRespuesta> CalculosDerivados);
    public sealed record VariableFormulaFormularioRespuesta(
        string Nombre, string Etiqueta, string Unidad, TipoVariableFormula Tipo);
    public sealed record ConstanteFormulaFormularioRespuesta(
        string Nombre, string Etiqueta, string Unidad, string Valor);
    public sealed record DependenciaFormulaFormularioRespuesta(
        Guid AnalisisId, string Nombre, string Etiqueta, string Unidad, string? Valor);
    public sealed record CalculoDerivadoFormularioRespuesta(
        string Nombre, string Etiqueta, string Unidad, string Expresion, bool EsResultado, string? Valor);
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
        string? ValorCalculadoNuevo,
        PresentacionResultadoRespuesta? PresentacionAnterior,
        PresentacionResultadoRespuesta? PresentacionNueva);
    public sealed record ErrorResultado(string Codigo, string Mensaje);

    private sealed record InstantaneaResultado(
        IReadOnlyDictionary<string, string?> Valores,
        string? ValorCalculado,
        PresentacionResultadoRespuesta? Presentacion);
}
