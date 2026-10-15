using System.Security.Cryptography;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Documentos;

public sealed class ServicioDocumentosCotizacion(
    AssayLabDbContext db,
    IGeneradorPdfCotizacion generador,
    IAlmacenamientoArchivos almacenamiento)
{
    public async Task<ArchivoDocumento> GenerarYGuardarAsync(Cotizacion cotizacion, CancellationToken ct)
    {
        var plantilla = await db.PlantillasDocumento
            .SingleOrDefaultAsync(x => x.Tipo == TipoPlantillaDocumento.Cotizacion && x.Activa, ct)
            ?? throw new InvalidOperationException("No existe una plantilla activa para la cotización.");
        var contenido = generador.Generar(cotizacion, plantilla);
        var hash = Convert.ToHexStringLower(SHA256.HashData(contenido));
        var nombre = $"cotizacion-{cotizacion.NumeroOrden}-v{cotizacion.NumeroVersion}.pdf";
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
            contenido.LongLength);
        await almacenamiento.GuardarAsync(archivo.RutaRelativa, contenido, ct);
        try
        {
            db.ArchivosDocumento.Add(archivo);
            cotizacion.AsociarDocumento(archivo.Id);
            return archivo;
        }
        catch
        {
            await almacenamiento.EliminarSiExisteAsync(archivo.RutaRelativa, ct);
            throw;
        }
    }

    public Task EliminarSiExisteAsync(ArchivoDocumento archivo, CancellationToken ct) =>
        almacenamiento.EliminarSiExisteAsync(archivo.RutaRelativa, ct);

    public async Task<(ArchivoDocumento Archivo, byte[] Contenido)?> LeerVerificadoAsync(Guid archivoId, CancellationToken ct)
    {
        var archivo = await db.ArchivosDocumento.AsNoTracking().SingleOrDefaultAsync(x => x.Id == archivoId, ct);
        if (archivo is null) return null;
        try
        {
            var contenido = await almacenamiento.LeerAsync(archivo.RutaRelativa, ct);
            var hash = Convert.ToHexStringLower(SHA256.HashData(contenido));
            if (contenido.LongLength != archivo.TamanoBytes || !CryptographicOperations.FixedTimeEquals(
                    Convert.FromHexString(hash), Convert.FromHexString(archivo.Sha256)))
                throw new InvalidDataException("El archivo no coincide con su huella registrada.");
            return (archivo, contenido);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException)
        {
            throw new InvalidDataException("El documento almacenado no está disponible o no superó la verificación de integridad.", ex);
        }
    }
}
