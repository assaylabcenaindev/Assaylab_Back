using AssayLab.Domain.Catalogo;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.Infrastructure.Catalogo;

public static class SemillaCatalogo
{
    public static async Task AplicarAsync(IServiceProvider servicios)
    {
        await using var alcance = servicios.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        if ((await db.Database.GetPendingMigrationsAsync()).Any()) return;
        if (await db.CasosEstudio.AnyAsync()) return;
        var caso = new CasoEstudio("CASO-DEMO-01", "Agua sintética de demostración");
        var ph = new Analisis("AN-PH", "pH", TipoAnalisis.Fisicoquimico, "NTE INEN 0973", "pH", "4-10", false);
        var coliformes = new Analisis("AN-COL", "Coliformes totales", TipoAnalisis.Microbiologico, "SM 9222", "UFC/100 mL", "0-1000", false);
        caso.Analisis.Add(new CasoEstudioAnalisis(caso.Id, ph.Id)); caso.Analisis.Add(new CasoEstudioAnalisis(caso.Id, coliformes.Id));
        var lista = new ListaPrecio("Lista demo 2026", new DateOnly(2026, 1, 1));
        lista.Precios.Add(new PrecioAnalisis(lista.Id, ph.Id, 12.50m)); lista.Precios.Add(new PrecioAnalisis(lista.Id, coliformes.Id, 25m)); lista.Activar();
        db.AddRange(caso, ph, coliformes, lista); await db.SaveChangesAsync();
    }
}
