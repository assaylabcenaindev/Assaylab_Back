using AssayLab.Application.Abstractions.Documentos;

namespace AssayLab.Infrastructure.Documentos;

public sealed class AlmacenamientoArchivosLocal : IAlmacenamientoArchivos
{
    private readonly string raiz;

    public AlmacenamientoArchivosLocal(string directorioRaiz)
    {
        if (string.IsNullOrWhiteSpace(directorioRaiz) || !Path.IsPathFullyQualified(directorioRaiz))
            throw new ArgumentException("El directorio de archivos debe ser una ruta absoluta.", nameof(directorioRaiz));
        raiz = Path.GetFullPath(directorioRaiz);
        var directorioTrabajo = Path.GetFullPath(Environment.CurrentDirectory);
        if (EstaDentroDe(raiz, directorioTrabajo))
            throw new InvalidOperationException("El directorio de documentos debe estar fuera del repositorio o directorio de ejecución.");
        Directory.CreateDirectory(raiz);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(raiz, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }

    public async Task GuardarAsync(string rutaRelativa, ReadOnlyMemory<byte> contenido, CancellationToken cancellationToken)
    {
        if (contenido.IsEmpty) throw new ArgumentException("El archivo no puede estar vacío.", nameof(contenido));
        var destino = Resolver(rutaRelativa);
        Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
        if (File.Exists(destino))
        {
            var existente = await File.ReadAllBytesAsync(destino, cancellationToken);
            if (existente.AsSpan().SequenceEqual(contenido.Span)) return;
            throw new InvalidOperationException("El archivo inmutable ya existe con otro contenido.");
        }
        var temporal = $"{destino}.{Guid.CreateVersion7():N}.tmp";
        await File.WriteAllBytesAsync(temporal, contenido.ToArray(), cancellationToken);
        try
        {
            File.Move(temporal, destino, overwrite: false);
        }
        catch (IOException) when (File.Exists(destino))
        {
            File.Delete(temporal);
            var existente = await File.ReadAllBytesAsync(destino, cancellationToken);
            if (existente.AsSpan().SequenceEqual(contenido.Span)) return;
            throw new InvalidOperationException("El archivo inmutable ya existe con otro contenido.");
        }
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(destino, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }

    public Task<byte[]> LeerAsync(string rutaRelativa, CancellationToken cancellationToken) =>
        File.ReadAllBytesAsync(Resolver(rutaRelativa), cancellationToken);

    public Task EliminarSiExisteAsync(string rutaRelativa, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var destino = Resolver(rutaRelativa);
        if (File.Exists(destino)) File.Delete(destino);
        return Task.CompletedTask;
    }

    private string Resolver(string rutaRelativa)
    {
        if (string.IsNullOrWhiteSpace(rutaRelativa) || Path.IsPathRooted(rutaRelativa))
            throw new ArgumentException("La ruta debe ser relativa.", nameof(rutaRelativa));
        var completa = Path.GetFullPath(Path.Combine(raiz, rutaRelativa.Replace('/', Path.DirectorySeparatorChar)));
        var prefijo = raiz.EndsWith(Path.DirectorySeparatorChar) ? raiz : raiz + Path.DirectorySeparatorChar;
        if (!completa.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("La ruta solicitada está fuera del almacenamiento permitido.");
        return completa;
    }

    private static bool EstaDentroDe(string candidato, string padre)
    {
        var relativo = Path.GetRelativePath(padre, candidato);
        return relativo == "." || (!relativo.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            && !Path.IsPathRooted(relativo));
    }
}
