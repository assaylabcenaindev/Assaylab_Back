using System.IO.Compression;
using System.Security.Cryptography;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Auditoria;
using AssayLab.Infrastructure.Documentos;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

internal static class ImportadorDocumentosReferencia
{
    private const long MaximoBytes = 25L * 1024 * 1024;

    public static async Task<ResultadoImportacion> ImportarAsync(
        string rutaZip,
        string creadorEmail,
        IConfiguration configuracion,
        IServiceProvider servicios,
        CancellationToken cancellationToken)
    {
        var rutaCompleta = Path.GetFullPath(rutaZip);
        if (!File.Exists(rutaCompleta) || !string.Equals(Path.GetExtension(rutaCompleta), ".zip", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("La ruta indicada debe corresponder a un archivo ZIP existente.");

        var usuarios = servicios.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var creador = await usuarios.FindByEmailAsync(creadorEmail)
            ?? throw new InvalidOperationException("No existe la cuenta indicada como creadora de la importación.");

        var db = servicios.GetRequiredService<AssayLabDbContext>();
        var hashesExistentes = await db.ArchivosDocumento.AsNoTracking()
            .Where(x => x.Categoria == CategoriaDocumento.Referencia)
            .Select(x => x.Sha256)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);

        var directorio = configuracion["Documentos:Directorio"];
        if (string.IsNullOrWhiteSpace(directorio))
            directorio = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AssayLab", "archivos");
        IAlmacenamientoArchivos almacenamiento = new AlmacenamientoArchivosLocal(directorio);

        using var zip = ZipFile.OpenRead(rutaCompleta);
        var entradas = zip.Entries
            .Where(x => !string.IsNullOrWhiteSpace(x.Name))
            .Select(x => new EntradaDocumento(x, Path.GetExtension(x.Name).ToLowerInvariant()))
            .Where(x => TipoContenido(x.Extension) is not null)
            .ToArray();
        if (entradas.Length == 0)
            throw new InvalidOperationException("El ZIP no contiene archivos PDF, XLS o XLSX.");
        if (entradas.Any(x => x.Entrada.Length is <= 0 or > MaximoBytes))
            throw new InvalidOperationException("Cada documento debe tener entre 1 byte y 25 MB.");

        var rutasCreadas = new List<string>();
        var creados = 0;
        var omitidos = 0;
        try
        {
            foreach (var entrada in entradas)
            {
                await using var origen = entrada.Entrada.Open();
                await using var destino = new MemoryStream(capacity: checked((int)entrada.Entrada.Length));
                await origen.CopyToAsync(destino, cancellationToken);
                var contenido = destino.ToArray();
                var sha256 = Convert.ToHexStringLower(SHA256.HashData(contenido));
                if (hashesExistentes.Contains(sha256))
                {
                    omitidos++;
                    continue;
                }

                var nombre = Path.GetFileName(entrada.Entrada.Name);
                var documento = new DocumentoReferencia(
                    creador.Id,
                    TituloDesdeNombre(nombre),
                    entrada.Extension == ".pdf" ? TipoDocumentoReferencia.Informe : TipoDocumentoReferencia.HojaCalculo,
                    "Fuente institucional recibida para consulta interna y trazabilidad.");
                var rutaRelativa = $"referencias/{documento.Id:N}/{Guid.CreateVersion7():N}{entrada.Extension}";
                var archivo = new ArchivoDocumento(
                    CategoriaDocumento.Referencia,
                    nameof(DocumentoReferencia),
                    documento.Id,
                    creador.Id,
                    null,
                    nombre,
                    TipoContenido(entrada.Extension)!,
                    rutaRelativa,
                    sha256,
                    contenido.LongLength);
                documento.AsociarArchivo(archivo.Id);

                await almacenamiento.GuardarAsync(rutaRelativa, contenido, cancellationToken);
                rutasCreadas.Add(rutaRelativa);
                db.DocumentosReferencia.Add(documento);
                db.ArchivosDocumento.Add(archivo);
                db.AuditoriaEventos.Add(AuditoriaEvento.Crear(
                    "DocumentoReferencia",
                    documento.Id.ToString(),
                    "DOCUMENTO_REFERENCIA_IMPORTADO",
                    "OK",
                    null,
                    null,
                    creador.Id,
                    "ADMIN",
                    null,
                    "importacion-documentos-referencia",
                    DateTime.UtcNow));
                hashesExistentes.Add(sha256);
                creados++;
            }

            await db.SaveChangesAsync(cancellationToken);
            return new ResultadoImportacion(entradas.Length, creados, omitidos);
        }
        catch
        {
            foreach (var ruta in rutasCreadas)
                await almacenamiento.EliminarSiExisteAsync(ruta, CancellationToken.None);
            throw;
        }
    }

    private static string? TipoContenido(string extension) => extension switch
    {
        ".pdf" => "application/pdf",
        ".xls" => "application/vnd.ms-excel",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        _ => null,
    };

    private static string TituloDesdeNombre(string nombre) =>
        Path.GetFileNameWithoutExtension(nombre).Replace('_', ' ').Trim();

    private sealed record EntradaDocumento(ZipArchiveEntry Entrada, string Extension);
}

internal sealed record ResultadoImportacion(int Procesados, int Creados, int Omitidos);

internal sealed record ArgumentosImportacion(string Zip, string CreadorEmail)
{
    public static ArgumentosImportacion Parsear(string[] args)
    {
        var valores = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var indice = 1; indice < args.Length - 1; indice += 2)
            valores[args[indice]] = args[indice + 1];
        if (!valores.TryGetValue("--zip", out var zip) || string.IsNullOrWhiteSpace(zip))
            throw new InvalidOperationException("El argumento --zip es obligatorio.");
        if (!valores.TryGetValue("--creador-email", out var creadorEmail) || string.IsNullOrWhiteSpace(creadorEmail))
            throw new InvalidOperationException("El argumento --creador-email es obligatorio.");
        return new(zip.Trim(), creadorEmail.Trim());
    }
}
