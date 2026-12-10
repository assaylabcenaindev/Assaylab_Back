using System.Security.Cryptography;
using System.Text.Json;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace AssayLab.Api.Documentos;

public sealed class ServicioDocumentosSolicitud(AssayLabDbContext db, IGeneradorPdfSolicitud generador,
    ServicioArchivosDocumento documentos, TimeProvider reloj)
{
    public static async Task<SolicitudPdfDatos> CapturarAsync(AssayLabDbContext db, Solicitud s, int revision, CancellationToken ct)
    {
        var ids = s.AnalisisSolicitados.Select(a => a.AnalisisId).Distinct().ToArray();
        var products = await db.Analisis.AsNoTracking().Where(a => ids.Contains(a.Id)).Select(a => new { a.Id, a.Codigo, a.Nombre }).ToArrayAsync(ct);
        return SolicitudPdfDatos.Capturar(s, products.ToDictionary(a => a.Id, a => (a.Codigo, a.Nombre)), revision);
    }
    public async Task<(ArchivoDocumento Archivo, byte[] Contenido)?> ObtenerAsync(Guid id, Guid usuario, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({"solicitud-pdf:" + id.ToString()},0))", ct);
        var s = await db.Solicitudes.AsNoTracking().Include(x => x.Muestras).Include(x => x.AnalisisSolicitados).AsSplitQuery().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (s is null) return null;
        var plantilla = await db.PlantillasDocumento.AsNoTracking().SingleOrDefaultAsync(x => x.Tipo == TipoPlantillaDocumento.Solicitud && x.Activa, ct)
            ?? throw new InvalidOperationException("Configura una plantilla activa de Solicitud de análisis.");
        var ultimo = await db.ArchivosDocumento.AsNoTracking().Where(x => x.EntidadTipo == nameof(Solicitud) && x.EntidadId == id && x.Categoria == CategoriaDocumento.Solicitud)
            .OrderByDescending(x => x.RevisionDocumento).FirstOrDefaultAsync(ct);
        var fecha = reloj.GetUtcNow().UtcDateTime;
        if (ultimo?.OrigenGeneracionJson is { } anterior)
        {
            var previo = JsonSerializer.Deserialize<OrigenDocumentoGenerado>(anterior, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            fecha = JsonSerializer.Deserialize<SolicitudPdfDatos>(previo.DatosJson, new JsonSerializerOptions(JsonSerializerDefaults.Web))!.FechaRevision;
        }
        var datos = (await CapturarAsync(db, s, ultimo?.RevisionDocumento ?? 1, ct)) with { FechaRevision = fecha };
        var origen = OrigenDocumentoGenerado.Capturar(datos, plantilla);
        if (ultimo is not null && ultimo.OrigenGeneracionJson == origen)
        {
            await tx.CommitAsync(ct); return await documentos.LeerVerificadoAsync(ultimo.Id, ct);
        }
        var revision = (ultimo?.RevisionDocumento ?? 0) + 1; datos = datos with { Revision = revision, FechaRevision = reloj.GetUtcNow().UtcDateTime };
        origen = OrigenDocumentoGenerado.Capturar(datos, plantilla);
        var bytes = generador.Generar(datos, plantilla);
        var archivo = new ArchivoDocumento(CategoriaDocumento.Solicitud, nameof(Solicitud), id, usuario, plantilla.Id,
            $"solicitud-{s.NumeroOrden}-r{revision}.pdf", "application/pdf", $"solicitudes/{id:N}/r{revision}.pdf",
            Convert.ToHexStringLower(SHA256.HashData(bytes)), bytes.LongLength, origen, revision);
        db.ArchivosDocumento.Add(archivo); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return (archivo, bytes);
    }
}
