using System.Net;
using AssayLab.Application.Abstractions.Identidad;

namespace AssayLab.Api.Identidad;

public sealed class EntregaRecuperacionClaveArchivo(IConfiguration configuracion) : IEntregaRecuperacionClave
{
    public async Task EntregarAsync(string email, string token, CancellationToken cancellationToken)
    {
        var directorio = configuracion["Identidad:Recuperacion:DirectorioSalida"];
        if (string.IsNullOrWhiteSpace(directorio))
        {
            directorio = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AssayLab",
                "recuperacion");
        }

        var baseUrl = configuracion["Identidad:Recuperacion:BaseUrl"]
            ?? "http://127.0.0.1:4600/restablecer-clave";
        var destinatario = email.Replace("\r", string.Empty, StringComparison.Ordinal)
            .Replace("\n", string.Empty, StringComparison.Ordinal);
        var enlace = $"{baseUrl}?token={Uri.EscapeDataString(token)}";
        var contenido = $"""
            To: {destinatario}
            Subject: Recuperacion de acceso a AssayLab
            MIME-Version: 1.0
            Content-Type: text/plain; charset=utf-8

            Se solicito restablecer la clave de acceso a AssayLab.

            Abra este enlace local de un solo uso:
            {WebUtility.HtmlDecode(enlace)}

            Si usted no realizo la solicitud, ignore este archivo.
            """;

        Directory.CreateDirectory(directorio);
        var destino = Path.Combine(directorio, $"recuperacion-{Guid.CreateVersion7():N}.eml");
        await File.WriteAllTextAsync(destino, contenido, cancellationToken);
    }
}
