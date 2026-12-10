using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Documentos;

public sealed class ServicioDocumentosCotizacion(
    AssayLabDbContext db,
    IGeneradorPdfCotizacion generador,
    ServicioArchivosDocumento archivos)
{
    public async Task<ArchivoDocumento> GenerarYGuardarAsync(Cotizacion cotizacion, CancellationToken ct)
    {
        var plantilla = await db.PlantillasDocumento
            .SingleOrDefaultAsync(x => x.Tipo == TipoPlantillaDocumento.Cotizacion && x.Activa, ct)
            ?? throw new InvalidOperationException("No existe una plantilla activa para la cotización.");
        var contenido = generador.Generar(cotizacion, plantilla);
        var hash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(contenido));
        var nombre = $"cotizacion-{cotizacion.NumeroDocumento ?? cotizacion.NumeroOrden}-v{cotizacion.NumeroVersion}.pdf";
        var identificadorFisico = Guid.CreateVersion7().ToString("N");
        var creadoPor = cotizacion.EmitidaPor
            ?? throw new InvalidOperationException("La cotización emitida no registra el usuario creador.");
        var archivo = new ArchivoDocumento(
            CategoriaDocumento.Cotizacion,
            nameof(Cotizacion),
            cotizacion.Id,
            creadoPor,
            plantilla.Id,
            nombre,
            "application/pdf",
            $"cotizaciones/{cotizacion.Id:N}/v{cotizacion.NumeroVersion}-{identificadorFisico}.pdf",
            hash,
            contenido.LongLength, OrigenDocumentoGenerado.Capturar(CotizacionPdfDatos.Capturar(cotizacion), plantilla));

        try
        {
            db.ArchivosDocumento.Add(archivo);
            cotizacion.AsociarDocumento(archivo.Id);
            return archivo;
        }
        catch
        {
            await archivos.EliminarSiExisteAsync(archivo, ct);
            throw;
        }
    }

    public Task EliminarSiExisteAsync(ArchivoDocumento archivo, CancellationToken ct) =>
        archivos.EliminarSiExisteAsync(archivo, ct);

    public Task<(ArchivoDocumento Archivo, byte[] Contenido)?> LeerVerificadoAsync(Guid archivoId, CancellationToken ct) =>
        archivos.LeerVerificadoAsync(archivoId, ct);
}
