using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Resultados;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Resultados;

public static partial class EndpointsResultados
{
    private static void MapearSeleccionDependencias(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/resultados/{id:guid}/dependencias", async (Guid id, ClaimsPrincipal principal, AssayLabDbContext db, CancellationToken ct) =>
        {
            if (!ObtenerUsuarioId(principal, out var usuario)) return Results.Unauthorized();
            var contexto = await CargarPorResultadoAsync(id, db, ct);
            if (contexto is null) return Results.NotFound();
            if (!EstaAsignado(contexto.AnalisisOt, usuario) && contexto.Resultado.Estado != EstadoResultadoAnalisis.Completado) return Results.Forbid();
            var seleccionadas = LeerMapeo(contexto.Resultado);
            var disponibles = contexto.Orden.Analisis.Where(a => a.Id != contexto.AnalisisOt.Id
                && a.MuestraId == contexto.AnalisisOt.MuestraId && a.Resultado.Estado == EstadoResultadoAnalisis.Completado)
                .Select(a => new { a.Id, Nombre = a.DescripcionAnalisis, Valor = a.Resultado.ValorCalculado ?? a.Resultado.Campos.FirstOrDefault(c => c.Clave == "valor" || c.Clave == "resultado")?.Valor })
                .Where(a => decimal.TryParse(a.Valor?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out _)).ToArray();
            return Results.Ok(new { disponibles, seleccionadas });
        }).RequireAuthorization(Permisos.ResultadoRegistrar).WithTags("Resultados");

        app.MapPut("/api/v1/resultados/{id:guid}/dependencias", async (Guid id, Dictionary<string, Guid> seleccionadas, ClaimsPrincipal principal, AssayLabDbContext db, CancellationToken ct) =>
        {
            if (!ObtenerUsuarioId(principal, out var usuario)) return Results.Unauthorized();
            var contexto = await CargarPorResultadoAsync(id, db, ct);
            if (contexto is null) return Results.NotFound();
            if (!EstaAsignado(contexto.AnalisisOt, usuario)) return Results.Forbid();
            if (contexto.Resultado.Estado == EstadoResultadoAnalisis.Completado) return Results.Conflict(new { title = "El resultado ya está completado." });
            var campos = contexto.Formula?.Dependencias.Where(d => d.AnalisisId == contexto.Formula.AnalisisId).ToArray() ?? [];
            if (campos.Length != seleccionadas.Count || campos.Any(d => !seleccionadas.ContainsKey(d.Nombre))
                || seleccionadas.Values.Distinct().Count() != seleccionadas.Count)
                return Results.BadRequest(new { title = "Selecciona un resultado distinto para cada campo." });
            foreach (var origen in seleccionadas.Values)
            {
                var analisis = contexto.Orden.Analisis.SingleOrDefault(a => a.Id == origen && a.Id != contexto.AnalisisOt.Id && a.MuestraId == contexto.AnalisisOt.MuestraId);
                var valor = analisis?.Resultado.ValorCalculado ?? analisis?.Resultado.Campos.FirstOrDefault(c => c.Clave == "valor" || c.Clave == "resultado")?.Valor;
                if (analisis?.Resultado.Estado != EstadoResultadoAnalisis.Completado || !decimal.TryParse(valor?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                    return Results.Conflict(new { title = "Solo puedes usar resultados numéricos completados de esta muestra." });
            }
            contexto.Resultado.MapearDependencias(seleccionadas);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequireAuthorization(Permisos.ResultadoRegistrar).WithTags("Resultados");
    }

    private static Dictionary<string, Guid> LeerMapeo(ResultadoAnalisis resultado) =>
        JsonSerializer.Deserialize<Dictionary<string, Guid>>(resultado.DependenciasSeleccionadasJson) ?? [];

    private static OrdenTrabajoAnalisis? OrigenDependencia(ContextoResultado contexto, FormulaVersion formula, FormulaDependencia dependencia)
    {
        if (dependencia.AnalisisId != formula.AnalisisId)
            return contexto.Orden.Analisis.FirstOrDefault(a => a.MuestraId == contexto.AnalisisOt.MuestraId && a.AnalisisId == dependencia.AnalisisId);
        var mapeo = LeerMapeo(contexto.Resultado);
        return mapeo.TryGetValue(dependencia.Nombre, out var id)
            ? contexto.Orden.Analisis.FirstOrDefault(a => a.Id == id && a.MuestraId == contexto.AnalisisOt.MuestraId && a.Id != contexto.AnalisisOt.Id) : null;
    }
}
