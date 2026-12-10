using System.Security.Cryptography;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Documentos;

public sealed class ServicioArchivosDocumento(
    AssayLabDbContext db,
    IAlmacenamientoArchivos almacenamiento,
    IGeneradorPdfCotizacion cotizacion,
    IGeneradorPdfOrdenTrabajo orden,
    IGeneradorPdfInformeResultados informe,
    IGeneradorPdfSolicitud? solicitud = null)
{
    public Task GuardarAsync(string rutaRelativa, ReadOnlyMemory<byte> contenido, CancellationToken ct) =>
        almacenamiento.GuardarAsync(rutaRelativa, contenido, ct);

    public Task EliminarSiExisteAsync(ArchivoDocumento archivo, CancellationToken ct) =>
        archivo.OrigenGeneracionJson is null ? almacenamiento.EliminarSiExisteAsync(archivo.RutaRelativa, ct) : Task.CompletedTask;

    public async Task<(ArchivoDocumento Archivo, byte[] Contenido)?> LeerVerificadoAsync(Guid archivoId, CancellationToken ct)
    {
        var archivo = await db.ArchivosDocumento.AsNoTracking().Include(x => x.Plantilla).SingleOrDefaultAsync(x => x.Id == archivoId, ct);
        if (archivo is null) return null;
        try
        {
            if (archivo.OrigenGeneracionJson is { } origen)
            {
                var huella = Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(origen)));
                if (archivo.HuellaOrigen is null || !CryptographicOperations.FixedTimeEquals(
                    Convert.FromHexString(huella), Convert.FromHexString(archivo.HuellaOrigen)))
                    throw new InvalidDataException("Los datos documentales no superaron la verificación de integridad.");
                var generado = OrigenDocumentoGenerado.Generar(origen, archivo.Plantilla ?? throw new InvalidDataException("Falta la plantilla registrada."), cotizacion, orden, informe, solicitud);
                if (generado.LongLength != archivo.TamanoBytes || !CryptographicOperations.FixedTimeEquals(
                    SHA256.HashData(generado), Convert.FromHexString(archivo.Sha256)))
                    throw new InvalidDataException("La reconstrucción no coincide con el documento registrado.");
                return (archivo, generado);
            }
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
