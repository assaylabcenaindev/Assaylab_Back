using System.Text.Json;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.Formulas;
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

        var casoAnterior = await db.CasosEstudio.SingleOrDefaultAsync(x => x.Codigo == "CASO-DEMO-01");
        casoAnterior?.Desactivar();
        foreach (var analisisAnterior in await db.Analisis.Where(x => x.Codigo == "AN-PH" || x.Codigo == "AN-COL").ToListAsync())
            analisisAnterior.Desactivar();

        var caso = await db.CasosEstudio
            .Include(x => x.Analisis)
            .SingleOrDefaultAsync(x => x.Codigo == "ALIMENTOS");
        if (caso is null)
        {
            caso = new CasoEstudio("ALIMENTOS", "Alimentos y productos alimenticios");
            db.CasosEstudio.Add(caso);
        }

        var definiciones = new[]
        {
            new DefinicionAnalisis("HUMEDAD", "Humedad", TipoAnalisis.Fisicoquimico, "Gravimetría · NTE INEN 265", "g/100 g", "Según especificación del producto", false),
            new DefinicionAnalisis("CENIZAS", "Cenizas", TipoAnalisis.Fisicoquimico, "Gravimetría · NTE INEN 520", "g/100 g", "Según especificación del producto", false),
            new DefinicionAnalisis("GRASA-TOTAL", "Grasa total", TipoAnalisis.Fisicoquimico, "Extracción Soxhlet · NTE INEN 523", "g/100 g", "Según especificación del producto", false),
            new DefinicionAnalisis("PROTEINA", "Proteína", TipoAnalisis.Fisicoquimico, "Kjeldahl · NTE INEN 519", "g/100 g", "Según especificación del producto", false),
            new DefinicionAnalisis("FIBRA", "Fibra", TipoAnalisis.Fisicoquimico, "Gravimetría · NTE INEN 522", "g/100 g", "Según especificación del producto", false),
            new DefinicionAnalisis("CARBOHIDRATOS", "Carbohidratos totales", TipoAnalisis.Fisicoquimico, "Cálculo por diferencia a 100", "g/100 g", "Según especificación del producto", false),
            new DefinicionAnalisis("SODIO", "Sodio", TipoAnalisis.Fisicoquimico, "Volumetría · NTE INEN 163 y cálculo", "mg/100 g", "Según especificación del producto", true),
            new DefinicionAnalisis("AZUCARES-TOTALES", "Azúcares totales", TipoAnalisis.Fisicoquimico, "Método de Lane y Eynon · AOAC", "g/100 g", "Según especificación del producto", false),
            new DefinicionAnalisis("COLESTEROL", "Colesterol", TipoAnalisis.Fisicoquimico, "Espectrofotometría · NTE INEN 729", "mg/100 g", "Según especificación del producto", false),
            new DefinicionAnalisis("ACIDEZ", "Acidez", TipoAnalisis.Fisicoquimico, "Volumetría · NTE INEN 521", "g/100 g", "Según especificación del producto", false),
            new DefinicionAnalisis("ARSENICO", "Arsénico", TipoAnalisis.Fisicoquimico, "Absorción atómica · AOAC 999.11", "mg/kg", "Según especificación del producto", false),
            new DefinicionAnalisis("PLOMO", "Plomo", TipoAnalisis.Fisicoquimico, "Absorción atómica · AOAC 999.11", "mg/kg", "Según especificación del producto", false),
            new DefinicionAnalisis("MOHOS-LEVADURAS", "Mohos y levaduras", TipoAnalisis.Microbiologico, "Recuento en placa · NTE INEN 1529-10", "UFC/g", "Según especificación del producto", false),
            new DefinicionAnalisis("AEROBIOS-MESOFILOS", "Aerobios mesófilos", TipoAnalisis.Microbiologico, "Recuento en placa · NTE INEN 1529-5", "UFC/g", "Según especificación del producto", false),
            new DefinicionAnalisis("ENTEROBACTERIAS", "Enterobacterias", TipoAnalisis.Microbiologico, "Recuento en placa · NTE INEN 1529-13", "UFC/g", "Según especificación del producto", false),
            new DefinicionAnalisis("E-COLI", "Escherichia coli", TipoAnalisis.Microbiologico, "Recuento en placa · NTE INEN 1529-8", "UFC/g", "Según especificación del producto", false),
            new DefinicionAnalisis("OCRATOXINA-A", "Ocratoxina A", TipoAnalisis.Fisicoquimico, "Fluorescencia · método interno", "µg/kg", "Según especificación del producto", false),
        };

        var codigos = definiciones.Select(x => x.Codigo).ToArray();
        var existentes = await db.Analisis.Where(x => codigos.Contains(x.Codigo)).ToDictionaryAsync(x => x.Codigo);
        foreach (var definicion in definiciones)
        {
            if (!existentes.TryGetValue(definicion.Codigo, out var analisis))
            {
                analisis = new Analisis(definicion.Codigo, definicion.Nombre, definicion.Tipo, definicion.Metodo, definicion.Unidad, definicion.Referencia, definicion.TieneFormula);
                db.Analisis.Add(analisis);
                existentes[definicion.Codigo] = analisis;
            }

            if (caso.Analisis.All(x => x.AnalisisId != analisis.Id))
                caso.Analisis.Add(new CasoEstudioAnalisis(caso.Id, analisis.Id));
        }

        await db.SaveChangesAsync();

        var activos = existentes.Values.Select(x => x.Id).ToHashSet();
        var listasActivas = await db.ListasPrecio.Include(x => x.Precios).Where(x => x.Activa).ToListAsync();
        var listaCompleta = listasActivas.Any(x => activos.All(id => x.Precios.Any(p => p.AnalisisId == id)));
        if (!listaCompleta)
        {
            var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
            foreach (var actual in await db.ListasPrecio.Where(x => x.Activa).ToListAsync())
                actual.Desactivar(hoy.AddDays(-1));
            var lista = new ListaPrecio("Valores referenciales de ejemplo — reemplazar antes de uso comercial", hoy);
            foreach (var definicion in definiciones)
                lista.Precios.Add(new PrecioAnalisis(lista.Id, existentes[definicion.Codigo].Id, 10m));
            lista.Activar();
            db.ListasPrecio.Add(lista);
        }

        var configuracionCotizacion = JsonSerializer.Serialize(new
        {
            organizacion = "Laboratorio CENAIN AssayLab Cía. Ltda.",
            titulo = "COTIZACIÓN",
            aviso = "Documento generado por AssayLab.",
            colorPrimario = "#718700",
            piePagina = "Laboratorio CENAIN AssayLab Cía. Ltda. · Quito, Ecuador",
        });
        var configuracionOrden = JsonSerializer.Serialize(new
        {
            organizacion = "Laboratorio CENAIN AssayLab Cía. Ltda.",
            titulo = "ORDEN DE TRABAJO",
            aviso = "Documento interno de ejecución del laboratorio.",
            colorPrimario = "#718700",
            piePagina = "Laboratorio CENAIN AssayLab Cía. Ltda. · Quito, Ecuador",
        });
        await AsegurarPlantillaAsync(db, TipoPlantillaDocumento.Cotizacion, "Cotización institucional", configuracionCotizacion);
        await AsegurarPlantillaAsync(db, TipoPlantillaDocumento.OrdenTrabajo, "Orden de trabajo institucional", configuracionOrden);
        await db.SaveChangesAsync();

        var sodio = existentes["SODIO"];
        if (!await db.FormulasVersion.AnyAsync(x => x.AnalisisId == sodio.Id))
        {
            var formula = new FormulaVersion(
                sodio.Id,
                1,
                "(cloruro_sodio*22.99/58.443)*1000",
                "mg/100 g",
                2,
                [new VariableFormulaEntrada("cloruro_sodio", "Cloruro de sodio en 100 g de muestra", "g NaCl/100 g", TipoVariableFormula.Decimal)]);
            formula.Activar(DateTime.UtcNow);
            db.FormulasVersion.Add(formula);
            await db.SaveChangesAsync();
        }
    }

    private static async Task AsegurarPlantillaAsync(
        AssayLabDbContext db,
        TipoPlantillaDocumento tipo,
        string nombre,
        string configuracion)
    {
        var activas = await db.PlantillasDocumento.Where(x => x.Tipo == tipo && x.Activa).ToListAsync();
        if (activas.Any(x => !x.Nombre.Contains("prototipo", StringComparison.OrdinalIgnoreCase)
                             && !x.ConfiguracionJson.Contains("prototipo", StringComparison.OrdinalIgnoreCase)))
            return;
        foreach (var activa in activas) activa.Desactivar();
        var siguiente = (await db.PlantillasDocumento.Where(x => x.Tipo == tipo)
            .Select(x => (int?)x.NumeroVersion).MaxAsync() ?? 0) + 1;
        var plantilla = new PlantillaDocumento(tipo, siguiente, nombre, configuracion);
        plantilla.Activar();
        db.PlantillasDocumento.Add(plantilla);
    }

    private sealed record DefinicionAnalisis(
        string Codigo,
        string Nombre,
        TipoAnalisis Tipo,
        string Metodo,
        string Unidad,
        string Referencia,
        bool TieneFormula);
}
