using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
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

        grupo.MapPost("", Crear)
            .WithName("CrearFormula")
            .WithSummary("Crea una versión inmutable de fórmula marcada como prototipo.")
            .Produces<FormulaRespuesta>(201)
            .ProducesValidationProblem()
            .Produces(401).Produces(403).Produces(409).Produces(422);

        grupo.MapPost("/{id:guid}/probar", Probar)
            .WithName("ProbarFormula")
            .WithSummary("Evalúa una fórmula con valores temporales sin guardar el resultado.")
            .Produces<PruebaFormulaRespuesta>()
            .Produces(401).Produces(403).Produces(404).Produces(422);

        grupo.MapPost("/{id:guid}/activar", Activar)
            .WithName("ActivarFormula")
            .WithSummary("Activa una versión y retira atómicamente la versión anterior del análisis.")
            .Produces(204).Produces(401).Produces(403).Produces(404).Produces(409).Produces(422);

        return app;
    }

    private static async Task<IResult> Listar(Guid? analisisId, AssayLabDbContext db, CancellationToken ct)
    {
        var consulta = db.FormulasVersion.AsNoTracking().Include(x => x.Variables).AsQueryable();
        if (analisisId is not null) consulta = consulta.Where(x => x.AnalisisId == analisisId);
        var formulas = await consulta.OrderBy(x => x.AnalisisId).ThenByDescending(x => x.NumeroVersion).ToListAsync(ct);
        return Results.Ok(formulas.Select(Mapear).ToArray());
    }

    private static async Task<IResult> Crear(
        CrearFormulaRequest? solicitud,
        AssayLabDbContext db,
        EvaluadorFormulaDecimal evaluador,
        CancellationToken ct)
    {
        if (solicitud is null)
            return Invalida("formula", "La definición de la fórmula es obligatoria.");
        if (solicitud.AnalisisId == Guid.Empty || solicitud.Variables is null)
            return Invalida("formula", "El análisis y las variables son obligatorios.");

        var analisis = await db.Analisis.AsNoTracking().SingleOrDefaultAsync(x => x.Id == solicitud.AnalisisId, ct);
        if (analisis is null) return Results.UnprocessableEntity(new ErrorFormula("FORMULA_ANALISIS_INEXISTENTE", "El análisis indicado no existe."));
        if (!analisis.Activo || !analisis.TieneFormula)
            return Results.UnprocessableEntity(new ErrorFormula("FORMULA_ANALISIS_NO_HABILITADO", "El análisis debe estar activo y marcado con fórmula."));

        try
        {
            evaluador.Validar(solicitud.Expresion, solicitud.Variables.Select(x => x.Nombre));
        }
        catch (FormulaEvaluacionException ex)
        {
            return Results.UnprocessableEntity(new ErrorFormula(ex.Codigo, ex.Message));
        }

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var numeroVersion = (await db.FormulasVersion
            .Where(x => x.AnalisisId == solicitud.AnalisisId)
            .MaxAsync(x => (int?)x.NumeroVersion, ct) ?? 0) + 1;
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
                esPrototipo: true);
        }
        catch (ArgumentException ex)
        {
            return Invalida("formula", ex.Message);
        }

        db.FormulasVersion.Add(formula);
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

    private static async Task<IResult> Probar(
        Guid id,
        ProbarFormulaRequest? solicitud,
        AssayLabDbContext db,
        EvaluadorFormulaDecimal evaluador,
        CancellationToken ct)
    {
        var formula = await db.FormulasVersion.AsNoTracking().Include(x => x.Variables)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (formula is null) return Results.NotFound();
        if (solicitud?.Valores is null)
            return Results.UnprocessableEntity(new ErrorFormula("FORMULA_VALORES_REQUERIDOS", "Los valores de prueba son obligatorios."));

        var declaradas = formula.Variables.Select(x => x.Nombre).ToHashSet(StringComparer.Ordinal);
        var extras = solicitud.Valores.Keys.Where(x => !declaradas.Contains(x)).Order().ToArray();
        if (extras.Length > 0)
            return Results.UnprocessableEntity(new ErrorFormula("FORMULA_VARIABLE_NO_DECLARADA", $"Variables no declaradas: {string.Join(", ", extras)}."));
        var valores = new Dictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var (nombre, texto) in solicitud.Valores)
        {
            if (texto is null || !DecimalCanonico.IsMatch(texto)
                || !decimal.TryParse(texto, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                    CultureInfo.InvariantCulture, out var valor))
                return Results.UnprocessableEntity(new ErrorFormula(
                    "FORMULA_DECIMAL_INVALIDO",
                    $"La variable '{nombre}' debe usar un decimal canónico con punto como separador."));
            valores[nombre] = valor;
        }
        foreach (var variable in formula.Variables.Where(x => x.Tipo == TipoVariableFormula.Entero))
        {
            if (valores.TryGetValue(variable.Nombre, out var valor) && valor != decimal.Truncate(valor))
                return Results.UnprocessableEntity(new ErrorFormula("FORMULA_ENTERO_INVALIDO", $"La variable '{variable.Nombre}' requiere un número entero."));
        }

        try
        {
            var resultado = evaluador.Evaluar(
                formula.Expresion,
                valores,
                formula.EscalaResultado,
                formula.Variables.Select(x => x.Nombre));
            return Results.Ok(new PruebaFormulaRespuesta(
                formula.Id,
                resultado.ToString(CultureInfo.InvariantCulture),
                formula.UnidadResultado,
                formula.EscalaResultado,
                formula.EsPrototipo));
        }
        catch (FormulaEvaluacionException ex)
        {
            return Results.UnprocessableEntity(new ErrorFormula(ex.Codigo, ex.Message));
        }
    }

    private static async Task<IResult> Activar(
        Guid id,
        AssayLabDbContext db,
        EvaluadorFormulaDecimal evaluador,
        TimeProvider reloj,
        CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var formula = await db.FormulasVersion.Include(x => x.Variables).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (formula is null) return Results.NotFound();
        if (formula.Estado != EstadoFormula.Borrador)
            return Results.Conflict(new { title = "La versión ya no está en borrador." });
        try
        {
            evaluador.Validar(formula.Expresion, formula.Variables.Select(x => x.Nombre));
        }
        catch (FormulaEvaluacionException ex)
        {
            return Results.UnprocessableEntity(new ErrorFormula(ex.Codigo, ex.Message));
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var anterior = await db.FormulasVersion.SingleOrDefaultAsync(
            x => x.AnalisisId == formula.AnalisisId && x.Estado == EstadoFormula.Activa, ct);
        try
        {
            if (anterior is not null)
            {
                anterior.Retirar(ahora);
                await db.SaveChangesAsync(ct);
            }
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

    private static FormulaRespuesta Mapear(FormulaVersion formula) => new(
        formula.Id, formula.AnalisisId, formula.NumeroVersion, formula.Expresion,
        formula.UnidadResultado, formula.EscalaResultado, formula.Estado,
        formula.Estado == EstadoFormula.Activa, formula.VigenteDesde, formula.VigenteHasta,
        formula.EsPrototipo,
        formula.Variables.OrderBy(x => x.Orden)
            .Select(x => new VariableFormulaRespuesta(x.Nombre, x.Etiqueta, x.Unidad, x.Tipo)).ToArray());

    private static IResult Invalida(string campo, string mensaje) => Results.ValidationProblem(
        new Dictionary<string, string[]> { [campo] = [mensaje] });

    public sealed record CrearFormulaRequest(
        Guid AnalisisId,
        string Expresion,
        string UnidadResultado,
        int EscalaResultado,
        IReadOnlyList<VariableFormulaRequest> Variables);
    public sealed record VariableFormulaRequest(string Nombre, string Etiqueta, string Unidad, TipoVariableFormula Tipo);
    public sealed record ProbarFormulaRequest(IReadOnlyDictionary<string, string> Valores);
    public sealed record FormulaRespuesta(
        Guid Id, Guid AnalisisId, int NumeroVersion, string Expresion, string UnidadResultado,
        int EscalaResultado, EstadoFormula Estado, bool Activa, DateTime? VigenteDesde,
        DateTime? VigenteHasta, bool EsPrototipo, IReadOnlyList<VariableFormulaRespuesta> Variables);
    public sealed record VariableFormulaRespuesta(string Nombre, string Etiqueta, string Unidad, TipoVariableFormula Tipo);
    public sealed record PruebaFormulaRespuesta(Guid FormulaVersionId, string Resultado, string Unidad, int Escala, bool EsPrototipo);
    public sealed record ErrorFormula(string Codigo, string Mensaje);
}
