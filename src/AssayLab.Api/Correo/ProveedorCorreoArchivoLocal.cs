using System.Text;
using AssayLab.Application.Abstractions.Correo;

namespace AssayLab.Api.Correo;

public sealed class ProveedorCorreoArchivoLocal(
    IConfiguration configuracion,
    IHostEnvironment entorno) : IProveedorCorreo
{
    public async Task<ResultadoEnvioCorreo> EnviarAsync(CorreoPreparado correo, CancellationToken cancellationToken)
    {
        if (!entorno.IsDevelopment() && !entorno.IsEnvironment("Testing"))
            throw new InvalidOperationException("El proveedor local de correo está deshabilitado fuera de entornos locales.");

        var permitidos = configuracion.GetSection("Correo:Desarrollo:DestinatariosPermitidos").Get<string[]>() ?? [];
        if (!permitidos.Any(x => string.Equals(x.Trim(), correo.Destinatario, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("El destinatario no pertenece a la lista permitida local.");

        ValidarCabecera(correo.Destinatario);
        ValidarCabecera(correo.Asunto);
        foreach (var adjunto in correo.Adjuntos ?? [])
        {
            ValidarCabecera(adjunto.Nombre);
            ValidarCabecera(adjunto.TipoContenido);
        }
        var directorio = configuracion["Correo:Desarrollo:DirectorioSalida"];
        if (string.IsNullOrWhiteSpace(directorio))
            directorio = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AssayLab", "correo-salida");
        Directory.CreateDirectory(directorio);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(directorio, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        var idProveedor = $"local-{correo.CorreoId:N}";
        var destino = Path.Combine(directorio, $"{idProveedor}.eml");
        if (File.Exists(destino)) return new ResultadoEnvioCorreo(idProveedor);

        var adjuntos = correo.Adjuntos ?? [];
        var contenido = adjuntos.Count == 0
            ? CrearSinAdjuntos(correo)
            : CrearMultiparte(correo, adjuntos);
        var temporal = Path.Combine(directorio, $".{idProveedor}-{Guid.CreateVersion7():N}.tmp");
        await File.WriteAllTextAsync(temporal, contenido, new UTF8Encoding(false), cancellationToken);
        try
        {
            File.Move(temporal, destino, overwrite: false);
        }
        catch (IOException) when (File.Exists(destino))
        {
            File.Delete(temporal);
        }
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(destino, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        return new ResultadoEnvioCorreo(idProveedor);
    }

    private static void ValidarCabecera(string valor)
    {
        if (valor.Contains('\r', StringComparison.Ordinal) || valor.Contains('\n', StringComparison.Ordinal))
            throw new InvalidOperationException("Una cabecera de correo contiene caracteres no válidos.");
    }

    private static string CrearSinAdjuntos(CorreoPreparado correo)
    {
        var texto = Cabeceras(correo);
        if (string.IsNullOrWhiteSpace(correo.CuerpoHtml))
            return texto.Append("Content-Type: text/plain; charset=utf-8\r\n\r\n")
                .Append(correo.CuerpoTexto)
                .ToString();

        var limite = $"assaylab-alternativo-{correo.CorreoId:N}";
        texto.Append("Content-Type: multipart/alternative; boundary=\"").Append(limite).Append("\"\r\n\r\n");
        AgregarCuerpoAlternativo(texto, correo, limite);
        return texto.ToString();
    }

    private static string CrearMultiparte(CorreoPreparado correo, IReadOnlyList<AdjuntoCorreoPreparado> adjuntos)
    {
        var limite = $"assaylab-{correo.CorreoId:N}";
        var texto = Cabeceras(correo)
            .Append("Content-Type: multipart/mixed; boundary=\"").Append(limite).Append("\"\r\n\r\n");
        if (string.IsNullOrWhiteSpace(correo.CuerpoHtml))
        {
            texto.Append("--").Append(limite).Append("\r\n")
                .Append("Content-Type: text/plain; charset=utf-8\r\n\r\n")
                .Append(correo.CuerpoTexto).Append("\r\n");
        }
        else
        {
            var limiteAlternativo = $"assaylab-alternativo-{correo.CorreoId:N}";
            texto.Append("--").Append(limite).Append("\r\n")
                .Append("Content-Type: multipart/alternative; boundary=\"")
                .Append(limiteAlternativo).Append("\"\r\n\r\n");
            AgregarCuerpoAlternativo(texto, correo, limiteAlternativo);
        }
        foreach (var adjunto in adjuntos)
        {
            var nombre = Path.GetFileName(adjunto.Nombre);
            texto.Append("--").Append(limite).Append("\r\n")
                .Append("Content-Type: ").Append(adjunto.TipoContenido).Append("; name=\"").Append(nombre).Append("\"\r\n")
                .Append("Content-Disposition: attachment; filename=\"").Append(nombre).Append("\"\r\n")
                .Append("Content-Transfer-Encoding: base64\r\n\r\n")
                .Append(Convert.ToBase64String(adjunto.Contenido, Base64FormattingOptions.InsertLineBreaks)).Append("\r\n");
        }
        return texto.Append("--").Append(limite).Append("--\r\n").ToString();
    }

    private static StringBuilder Cabeceras(CorreoPreparado correo) => new StringBuilder()
        .Append("To: ").Append(correo.Destinatario).Append("\r\n")
        .Append("Subject: ").Append(correo.Asunto).Append("\r\n")
        .Append("MIME-Version: 1.0\r\n");

    private static void AgregarCuerpoAlternativo(StringBuilder texto, CorreoPreparado correo, string limite)
    {
        texto.Append("--").Append(limite).Append("\r\n")
            .Append("Content-Type: text/plain; charset=utf-8\r\n\r\n")
            .Append(correo.CuerpoTexto).Append("\r\n")
            .Append("--").Append(limite).Append("\r\n")
            .Append("Content-Type: text/html; charset=utf-8\r\n\r\n")
            .Append(correo.CuerpoHtml).Append("\r\n")
            .Append("--").Append(limite).Append("--\r\n");
    }
}
