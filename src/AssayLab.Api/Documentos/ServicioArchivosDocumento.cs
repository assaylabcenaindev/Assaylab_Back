using System.Security.Cryptography;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Documentos;

public sealed class ServicioArchivosDocumento(
    AssayLabDbContext db,
    IAlmacenamientoArchivos almacenamiento)
{
    public Task GuardarAsync(string rutaRelativa, ReadOnlyMemory<byte> contenido, CancellationToken ct) =>
        almacenamiento.GuardarAsync(rutaRelativa, contenido, ct);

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
