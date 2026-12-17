using System.Text.Json;
using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.Infrastructure.Documentos;

/// <summary>
/// Garantiza en todos los entornos una plantilla activa por tipo documental para que los
/// documentos puedan construirse desde la base. Solo crea la plantilla de un tipo que no
/// tiene ninguna activa: nunca reemplaza ni desactiva versiones configuradas por la
/// administración. Logo, firma y sello no viven en código: se cargan desde Plantillas
/// institucionales.
/// </summary>
public static class SemillaPlantillasInstitucionales
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    public static async Task<int> AplicarAsync(IServiceProvider servicios, CancellationToken ct = default)
    {
        await using var alcance = servicios.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        if ((await db.Database.GetPendingMigrationsAsync(ct)).Any()) return 0;
        return await AsegurarAsync(db, ct);
    }

    public static async Task<int> AsegurarAsync(AssayLabDbContext db, CancellationToken ct = default)
    {
        var activos = await db.PlantillasDocumento.Where(x => x.Activa).Select(x => x.Tipo).ToListAsync(ct);
        var creadas = 0;
        foreach (var (tipo, nombre, configuracion) in Definiciones())
        {
            if (activos.Contains(tipo)) continue;
            var normalizada = IdentidadPlantillaInstitucional.Normalizar(tipo, nombre, configuracion);
            var siguiente = (await db.PlantillasDocumento.Where(x => x.Tipo == tipo)
                .Select(x => (int?)x.NumeroVersion).MaxAsync(ct) ?? 0) + 1;
            db.PlantillasDocumento.Add(new PlantillaDocumento(
                tipo, siguiente, normalizada.Nombre, normalizada.ConfiguracionJson, activa: true));
            creadas++;
        }

        if (creadas > 0)
        {
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Otra instancia creó primero la plantilla; el índice único conserva una sola activa.
                db.ChangeTracker.Clear();
                return 0;
            }
        }

        return creadas;
    }

    public static IReadOnlyList<(TipoPlantillaDocumento Tipo, string Nombre, string ConfiguracionJson)> Definiciones()
    {
        var cotizacion = ModeloCotizacionOficial.Crear();
        var solicitud = new ConfiguracionPlantillaSolicitud(
            cotizacion.Lema, cotizacion.PiePagina, cotizacion.LogoBase64, cotizacion.FirmaBase64, cotizacion.SelloBase64);
        return
        [
            (TipoPlantillaDocumento.Solicitud, "Solicitud de análisis", JsonSerializer.Serialize(solicitud, Web)),
            (TipoPlantillaDocumento.Cotizacion, "Oferta de servicios", ModeloCotizacionOficial.Json()),
            (TipoPlantillaDocumento.OrdenTrabajo, "Orden de trabajo institucional", ConfiguracionOrdenTrabajo()),
            (TipoPlantillaDocumento.InformeResultados, "Informe de resultados", ConfiguracionInforme()),
        ];
    }

    public static string ConfiguracionOrdenTrabajo() => JsonSerializer.Serialize(new
    {
        organizacion = "Laboratorio CENAIN AssayLab Cía. Ltda.",
        titulo = "ORDEN DE TRABAJO",
        aviso = "Documento interno de ejecución del laboratorio.",
        colorPrimario = "#44ad33",
        piePagina = "Laboratorio CENAIN AssayLab Cía. Ltda. · Quito, Ecuador",
    });

    public static string ConfiguracionInforme() => JsonSerializer.Serialize(new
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
}
