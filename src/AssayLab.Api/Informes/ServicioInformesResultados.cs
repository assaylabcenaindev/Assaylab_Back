using System.Security.Cryptography;
using AssayLab.Api.Documentos;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Informes;

public sealed class ServicioInformesResultados(
    AssayLabDbContext db,
    IGeneradorPdfInformeResultados generador,
    ServicioArchivosDocumento archivos)
{
    public async Task<(byte[] Contenido, string Nombre)> GenerarVistaPreviaAsync(Guid ordenId, CancellationToken ct)
    {
        var contexto = await CargarContextoAsync(ordenId, ct);
        var plantilla = await PlantillaActivaAsync(ct);
        var datos = CrearDatos(contexto.Orden, contexto.Solicitud, contexto.Analisis, plantilla);
        return (generador.Generar(datos, plantilla, vistaPrevia: true), $"vista-previa-informe-{contexto.Orden.NumeroOrden}.pdf");
    }

    public async Task<ArchivoDocumento> EmitirAsync(Guid ordenId, Guid creadoPor, CancellationToken ct)
    {
        if (creadoPor == Guid.Empty) throw new ArgumentException("El usuario emisor es obligatorio.", nameof(creadoPor));
        var contexto = await CargarContextoAsync(ordenId, ct);
        var existente = await db.ArchivosDocumento.SingleOrDefaultAsync(
            x => x.Categoria == CategoriaDocumento.InformeResultados && x.EntidadTipo == nameof(OrdenTrabajo) && x.EntidadId == ordenId, ct);
        if (existente is not null) return existente;

        var plantilla = await PlantillaActivaAsync(ct);
        var datos = CrearDatos(contexto.Orden, contexto.Solicitud, contexto.Analisis, plantilla);
        var contenido = generador.Generar(datos, plantilla, vistaPrevia: false);
        var archivo = new ArchivoDocumento(
            CategoriaDocumento.InformeResultados,
            nameof(OrdenTrabajo),
            contexto.Orden.Id,
            creadoPor,
            plantilla.Id,
            $"informe-resultados-{contexto.Orden.NumeroOrden}.pdf",
            "application/pdf",
            $"informes/{contexto.Orden.Id:N}/{Guid.CreateVersion7():N}.pdf",
            Convert.ToHexStringLower(SHA256.HashData(contenido)),
            contenido.LongLength);
        await archivos.GuardarAsync(archivo.RutaRelativa, contenido, ct);
        try
        {
            db.ArchivosDocumento.Add(archivo);
            await db.SaveChangesAsync(ct);
            return archivo;
        }
        catch
        {
            await archivos.EliminarSiExisteAsync(archivo, ct);
            throw;
        }
    }

    public Task<(ArchivoDocumento Archivo, byte[] Contenido)?> LeerVerificadoAsync(Guid archivoId, CancellationToken ct) =>
        archivos.LeerVerificadoAsync(archivoId, ct);

    private async Task<PlantillaDocumento> PlantillaActivaAsync(CancellationToken ct) =>
        await db.PlantillasDocumento.SingleOrDefaultAsync(
            x => x.Tipo == TipoPlantillaDocumento.InformeResultados && x.Activa, ct)
        ?? throw new InvalidOperationException("No existe una plantilla activa para el informe de resultados.");

    private async Task<ContextoInforme> CargarContextoAsync(Guid ordenId, CancellationToken ct)
    {
        var orden = await db.OrdenesTrabajo
            .AsNoTracking()
            .Include(x => x.Analisis).ThenInclude(x => x.Resultado).ThenInclude(x => x.Campos)
            .SingleOrDefaultAsync(x => x.Id == ordenId, ct)
            ?? throw new KeyNotFoundException("La orden de trabajo no existe.");
        if (orden.Estado != EstadoOrdenTrabajo.EnviadaAInforme)
            throw new InvalidOperationException("La orden debe estar cerrada y enviada a informe.");
        if (orden.Analisis.Count == 0 || orden.Analisis.Any(x => x.Resultado.Estado != AssayLab.Domain.Resultados.EstadoResultadoAnalisis.Completado))
            throw new InvalidOperationException("Todos los análisis deben tener resultados completos.");

        var solicitud = await db.Solicitudes.AsNoTracking()
            .Include(x => x.Cliente)
            .Include(x => x.Muestras)
            .SingleAsync(x => x.Id == orden.SolicitudId, ct);
        var ids = orden.Analisis.Select(x => x.AnalisisId).Distinct().ToArray();
        var analisis = await db.Analisis.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        return new ContextoInforme(orden, solicitud, analisis);
    }

    private static InformeResultadosDatos CrearDatos(
        OrdenTrabajo orden,
        Solicitud solicitud,
        IReadOnlyDictionary<Guid, Analisis> catalogo,
        PlantillaDocumento plantilla)
    {
        var config = System.Text.Json.JsonSerializer.Deserialize<AssayLab.Infrastructure.Documentos.ConfiguracionPlantillaInformeResultados>(
            plantilla.ConfiguracionJson, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException("La configuración de la plantilla no es válida.");
        var muestras = solicitud.Muestras.ToDictionary(x => x.Id);
        var principal = solicitud.Muestras.OrderBy(x => x.CreadoEn).First();
        var filas = orden.Analisis.OrderBy(x => x.MuestraNombre, StringComparer.Ordinal)
            .ThenBy(x => x.CodigoAnalisis, StringComparer.Ordinal)
            .Select(x => new InformeResultadoFila(
                x.MuestraNombre,
                x.DescripcionAnalisis,
                x.Resultado.UnidadResultado ?? x.Unidad ?? "-",
                Resultado(x.Resultado),
                x.MetodoNorma ?? "No consta",
                catalogo.TryGetValue(x.AnalisisId, out var item) ? item.Referencia : "No consta"))
            .ToArray();
        return new InformeResultadosDatos(
            orden.NumeroOrden,
            DateOnly.FromDateTime(DateTime.UtcNow),
            solicitud.InformeRazonSocial ?? solicitud.Cliente.RazonSocial,
            solicitud.InformeDireccion ?? solicitud.Cliente.Direccion,
            string.Join("; ", solicitud.Muestras.Select(x => x.Nombre)),
            principal.Matriz,
            principal.Lote,
            Fecha(principal.FechaElaboracion),
            Fecha(principal.FechaVencimiento),
            null,
            principal.Conservacion?.ToString(),
            principal.Cantidad,
            principal.Cantidad,
            principal.TipoEmpaque,
            filas,
            principal.Observaciones,
            null,
            config.Responsable,
            config.CargoResponsable);
    }

    private static string Resultado(AssayLab.Domain.Resultados.ResultadoAnalisis resultado)
    {
        if (!string.IsNullOrWhiteSpace(resultado.ValorCalculado)) return resultado.ValorCalculado;
        var directo = resultado.Campos.OrderBy(x => x.Orden).Select(x => x.Valor).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
        return directo ?? "No consta";
    }

    private static string? Fecha(DateOnly? fecha) => fecha?.ToString("dd-MM-yyyy");

    private sealed record ContextoInforme(
        OrdenTrabajo Orden,
        Solicitud Solicitud,
        IReadOnlyDictionary<Guid, Analisis> Analisis);
}
