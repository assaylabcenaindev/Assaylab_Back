using System.Text.Json;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.Formulas;
using AssayLab.Infrastructure.Documentos;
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
            new DefinicionAnalisis("HUMEDAD", "Humedad", TipoAnalisis.Fisicoquimico, "Gravimetría · NTE INEN 265", "g/100 g", "Según especificación del producto", true),
            new DefinicionAnalisis("CENIZAS", "Cenizas", TipoAnalisis.Fisicoquimico, "Gravimetría · NTE INEN 520", "g/100 g", "Según especificación del producto", true),
            new DefinicionAnalisis("GRASA-TOTAL", "Grasa total", TipoAnalisis.Fisicoquimico, "Extracción Soxhlet · NTE INEN 523", "g/100 g", "Según especificación del producto", true),
            new DefinicionAnalisis("PROTEINA", "Proteína", TipoAnalisis.Fisicoquimico, "Kjeldahl · NTE INEN 519", "g/100 g", "Según especificación del producto", true),
            new DefinicionAnalisis("FIBRA", "Fibra", TipoAnalisis.Fisicoquimico, "Gravimetría · NTE INEN 522", "g/100 g", "Según especificación del producto", true),
            new DefinicionAnalisis("CARBOHIDRATOS", "Carbohidratos totales", TipoAnalisis.Fisicoquimico, "Cálculo por diferencia a 100", "g/100 g", "Según especificación del producto", true),
            new DefinicionAnalisis("ENERGIA", "Energía", TipoAnalisis.Fisicoquimico, "Cálculo a partir de macronutrientes", "kcal/100 g", "Según especificación del producto", true),
            new DefinicionAnalisis("SODIO", "Sodio", TipoAnalisis.Fisicoquimico, "Volumetría · NTE INEN 163 y cálculo", "mg/100 g", "Según especificación del producto", true),
            new DefinicionAnalisis("AZUCARES-TOTALES", "Azúcares totales", TipoAnalisis.Fisicoquimico, "Método de Lane y Eynon · AOAC", "g/100 g", "Según especificación del producto", true),
            new DefinicionAnalisis("COLESTEROL", "Colesterol", TipoAnalisis.Fisicoquimico, "Espectrofotometría · NTE INEN 729", "mg/100 g", "Según especificación del producto", true),
            new DefinicionAnalisis("ACIDOS-GRASOS-SATURADOS", "Ácidos grasos saturados", TipoAnalisis.Fisicoquimico, "Cromatografía de gases · AOAC 996.06", "g/100 g", "Según especificación del producto", true),
            new DefinicionAnalisis("ACIDEZ", "Acidez", TipoAnalisis.Fisicoquimico, "Volumetría · NTE INEN 521", "g/100 g", "Según especificación del producto", false),
            new DefinicionAnalisis("ARSENICO", "Arsénico", TipoAnalisis.Fisicoquimico, "Absorción atómica · AOAC 999.11", "mg/kg", "Según especificación del producto", true),
            new DefinicionAnalisis("PLOMO", "Plomo", TipoAnalisis.Fisicoquimico, "Absorción atómica · AOAC 999.11", "mg/kg", "Según especificación del producto", true),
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
            else
            {
                analisis.Actualizar(
                    definicion.Nombre,
                    definicion.Tipo,
                    definicion.Metodo,
                    definicion.Unidad,
                    definicion.Referencia,
                    definicion.TieneFormula);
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
            colorPrimario = "#44ad33",
            piePagina = "Laboratorio CENAIN AssayLab Cía. Ltda. · Quito, Ecuador",
        });
        var configuracionOrden = JsonSerializer.Serialize(new
        {
            organizacion = "Laboratorio CENAIN AssayLab Cía. Ltda.",
            titulo = "ORDEN DE TRABAJO",
            aviso = "Documento interno de ejecución del laboratorio.",
            colorPrimario = "#44ad33",
            piePagina = "Laboratorio CENAIN AssayLab Cía. Ltda. · Quito, Ecuador",
        });
        var configuracionInforme = JsonSerializer.Serialize(new
        {
            organizacion = "Laboratorio CENAIN AssayLab Cía. Ltda.",
            titulo = "INFORME DE RESULTADOS",
            subtitulo = "Análisis físico-químico y microbiológico de alimentos, aguas y afines",
            colorPrimario = "#44ad33",
            piePagina = "Laboratorio CENAIN AssayLab Cía. Ltda. · Quito, Ecuador",
            responsable = "Dirección Técnica",
            cargoResponsable = "Responsable autorizado del laboratorio",
            descripcionLaboratorio = "Análisis Físico - Químico y Microbiológico de Alimentos, Aguas y Afines. Servicios Profesionales",
            notaAcreditacion = "Los métodos cubiertos por acreditación se identifican según el alcance oficial vigente del laboratorio.",
            codigoFormato = "Informe de resultados · formato controlado",
            contactoPie = "Av. Real Audiencia N66-97 y De Los Eucaliptos, Piso 3 • Teléfonos: 248 3333 / 350 0276/ 346 5302 Cel: 0997101449 e-mail: assaylabcenain@gmail.com •Pagina Web: www.assaylabcenain.com.ec Quito - Ecuador",
            acreditacionCabecera = "Información de acreditación según alcance oficial vigente",
        });
        await AsegurarPlantillaAsync(db, TipoPlantillaDocumento.Cotizacion, "Cotización institucional", configuracionCotizacion);
        if (!await db.PlantillasDocumento.AnyAsync(p => p.Tipo == TipoPlantillaDocumento.Solicitud))
        {
            var cotizacionBase = JsonSerializer.Deserialize<ConfiguracionPlantillaCotizacion>(configuracionCotizacion,
                new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            var solicitudBase = new ConfiguracionPlantillaSolicitud(cotizacionBase.Lema, cotizacionBase.PiePagina,
                cotizacionBase.LogoBase64, cotizacionBase.FirmaBase64, cotizacionBase.SelloBase64);
            await AsegurarPlantillaAsync(db, TipoPlantillaDocumento.Solicitud, "Solicitud de análisis",
                JsonSerializer.Serialize(solicitudBase, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        }
        await AsegurarPlantillaAsync(db, TipoPlantillaDocumento.OrdenTrabajo, "Orden de trabajo institucional", configuracionOrden);
        await AsegurarPlantillaAsync(db, TipoPlantillaDocumento.InformeResultados, "Informe de resultados institucional", configuracionInforme);
        await db.SaveChangesAsync();

        var formulas = new[]
        {
            new DefinicionFormula("HUMEDAD", "((peso_caja+peso_muestra)-peso_caja_residuo)/peso_muestra*100", "g/100 g", 2,
                [V("peso_caja", "Peso de caja", "g"), V("peso_muestra", "Peso de muestra", "g"), V("peso_caja_residuo", "Peso de caja con residuo", "g")]),
            new DefinicionFormula("CENIZAS", "(peso_crisol_residuo-peso_crisol)/peso_muestra*100", "g/100 g", 2,
                [V("peso_crisol", "Peso de crisol", "g"), V("peso_muestra", "Peso de muestra", "g"), V("peso_crisol_residuo", "Peso de crisol con residuo", "g")]),
            new DefinicionFormula("PROTEINA", "((volumen_h2so4*normalidad_h2so4)-((volumen_naoh_final-volumen_naoh_inicial)*normalidad_naoh)-meq_blanco)*1.4*factor/peso_muestra", "g/100 g", 2,
                [V("volumen_h2so4", "Volumen de H2SO4", "mL"), V("normalidad_h2so4", "Normalidad de H2SO4", "N"), V("volumen_naoh_inicial", "Volumen inicial de NaOH", "mL"), V("volumen_naoh_final", "Volumen final de NaOH", "mL"), V("normalidad_naoh", "Normalidad de NaOH", "N"), V("meq_blanco", "Miliequivalentes del blanco", "meq"), V("factor", "Factor de proteína", "factor"), V("peso_muestra", "Peso de muestra", "g")]),
            new DefinicionFormula("GRASA-TOTAL", "(peso_balon_residuo-peso_balon)/peso_muestra_corregida*100", "g/100 g", 2,
                [V("peso_balon", "Peso de balón", "g"), V("peso_balon_residuo", "Peso de balón con residuo", "g"), V("peso_muestra_corregida", "Peso de muestra corregida", "g")]),
            new DefinicionFormula("FIBRA", "(peso_residuo-peso_soporte)/peso_muestra_corregida*100", "g/100 g", 2,
                [V("peso_residuo", "Peso de soporte con residuo", "g"), V("peso_soporte", "Peso de soporte o residuo de cenizas", "g"), V("peso_muestra_corregida", "Peso de muestra corregida", "g")]),
            new DefinicionFormula("CARBOHIDRATOS", "100-humedad-cenizas-proteina-grasa-fibra", "g/100 g", 2,
                [V("humedad", "Humedad", "g/100 g"), V("cenizas", "Cenizas", "g/100 g"), V("proteina", "Proteína", "g/100 g"), V("grasa", "Grasa", "g/100 g"), V("fibra", "Fibra", "g/100 g")]),
            new DefinicionFormula("ENERGIA", "carbohidratos*4+proteina*4+grasa*9", "kcal/100 g", 2,
                [V("carbohidratos", "Carbohidratos totales", "g/100 g"), V("proteina", "Proteína", "g/100 g"), V("grasa", "Grasa", "g/100 g")]),
            new DefinicionFormula("SODIO", "(cloruro_sodio*22.99/58.443)*1000", "mg/100 g", 2,
                [V("cloruro_sodio", "Cloruro de sodio en 100 g de muestra", "g NaCl/100 g")]),
            new DefinicionFormula("AZUCARES-TOTALES", "resultado", "g/100 g", 2,
                [V("resultado", "Resultado del ensayo", "g/100 g")]),
            new DefinicionFormula("COLESTEROL", "resultado", "mg/100 g", 2,
                [V("resultado", "Resultado del ensayo", "mg/100 g")]),
            new DefinicionFormula("ACIDOS-GRASOS-SATURADOS", "resultado", "g/100 g", 2,
                [V("resultado", "Resultado del ensayo", "g/100 g")]),
            new DefinicionFormula("ARSENICO", "resultado", "mg/kg", 3,
                [V("resultado", "Resultado del ensayo", "mg/kg")]),
            new DefinicionFormula("PLOMO", "resultado", "mg/kg", 2,
                [V("resultado", "Resultado del ensayo", "mg/kg")]),
        };
        foreach (var definicion in formulas)
            await AsegurarFormulaAsync(db, existentes[definicion.Codigo], definicion);
        await db.SaveChangesAsync();
    }

    private static VariableFormulaEntrada V(string nombre, string etiqueta, string unidad) =>
        new(nombre, etiqueta, unidad, TipoVariableFormula.Decimal);

    private static async Task AsegurarFormulaAsync(
        AssayLabDbContext db,
        Analisis analisis,
        DefinicionFormula definicion)
    {
        if (await db.FormulasVersion.AnyAsync(x => x.AnalisisId == analisis.Id)) return;
        var formula = new FormulaVersion(
            analisis.Id,
            1,
            definicion.Expresion,
            definicion.UnidadResultado,
            definicion.EscalaResultado,
            definicion.Variables,
            nombre: analisis.Nombre);
        var valores = definicion.Variables.Select((x, indice) => new { x.Nombre, Valor = 2m + indice })
            .ToDictionary(x => x.Nombre, x => x.Valor, StringComparer.Ordinal);
        var esperado = new EvaluadorFormulaDecimal().Evaluar(
            definicion.Expresion,
            valores,
            definicion.EscalaResultado,
            definicion.Variables.Select(x => x.Nombre));
        formula.CasosPrueba.Add(new CasoPruebaFormula(
            formula.Id,
            "Caso base verificado",
            JsonSerializer.Serialize(valores.ToDictionary(
                x => x.Key,
                x => x.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
                StringComparer.Ordinal)),
            esperado,
            0m));
        var ahora = DateTime.UtcNow;
        formula.Validar(ahora);
        formula.Aprobar(Guid.Parse("00000000-0000-0000-0000-000000000001"), ahora);
        formula.Activar(ahora);
        db.FormulasVersion.Add(formula);
    }

    private static async Task AsegurarPlantillaAsync(
        AssayLabDbContext db,
        TipoPlantillaDocumento tipo,
        string nombre,
        string configuracion)
    {
        var activas = await db.PlantillasDocumento.Where(x => x.Tipo == tipo && x.Activa).ToListAsync();
        if (activas.Any(x => x.Nombre == nombre && x.ConfiguracionJson == configuracion))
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

    private sealed record DefinicionFormula(
        string Codigo,
        string Expresion,
        string UnidadResultado,
        int EscalaResultado,
        IReadOnlyList<VariableFormulaEntrada> Variables);
}
