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
        var directorio = configuracion["Correo:Desarrollo:DirectorioSalida"];
        if (string.IsNullOrWhiteSpace(directorio))
            directorio = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AssayLab", "correo-salida");
        Directory.CreateDirectory(directorio);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(directorio, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        var idProveedor = $"local-{correo.CorreoId:N}";
        var destino = Path.Combine(directorio, $"{idProveedor}.eml");
        if (File.Exists(destino)) return new ResultadoEnvioCorreo(idProveedor);

        var contenido = new StringBuilder()
            .Append("To: ").AppendLine(correo.Destinatario)
            .Append("Subject: ").AppendLine(correo.Asunto)
            .AppendLine("MIME-Version: 1.0")
            .AppendLine("Content-Type: text/plain; charset=utf-8")
            .AppendLine()
            .Append(correo.CuerpoTexto)
            .ToString();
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
}
