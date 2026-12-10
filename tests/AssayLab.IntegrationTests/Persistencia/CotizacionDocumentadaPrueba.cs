using System.Net.Http.Json;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Formulas;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Persistencia;

/// <summary>Precondiciones documentales sintéticas para pruebas de emisión, precios y portal.</summary>
internal static class CotizacionDocumentadaPrueba
{
    public static async Task<T> PrepararAsync<T>(HttpClient http, IServiceProvider servicios, Guid id)
    {
        using var scope = servicios.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        var cotizacion = await db.Cotizaciones.Include(c => c.Lineas).SingleAsync(c => c.Id == id);
        foreach (var linea in cotizacion.Lineas)
        {
            var formula = await db.FormulasVersion.Where(f => f.AnalisisId == linea.AnalisisId && f.Estado == EstadoFormula.Activa
                    && f.MetodoNorma != null && f.MetodoNorma != "")
                .OrderByDescending(f => f.NumeroVersion).FirstOrDefaultAsync();
            if (formula is null)
            {
                formula = FormulaVersion.CrearResultadoDirecto(linea.AnalisisId, 1, linea.Unidad ?? "u", DateTime.UtcNow,
                    nombre: linea.Descripcion);
                formula.Documentar("Método sintético para pruebas", null);
                db.FormulasVersion.Add(formula);
            }
            db.Entry(linea).Property(l => l.FormulaVersionId).CurrentValue = formula.Id;
            db.Entry(linea).Property(l => l.MetodoNorma).CurrentValue = formula.MetodoNorma;
        }
        cotizacion.CompletarDatos(new DatosDocumentoCotizacion("PROTOTIPO — NO VÁLIDO PARA EMISIÓN",
            "Destinatario sintético", cotizacion.ClienteEmail, null), cotizacion.NumeroOrden, DateTime.UtcNow);
        await db.SaveChangesAsync();
        return (await http.GetFromJsonAsync<T>($"/api/v1/cotizaciones/{id}"))!;
    }
}
