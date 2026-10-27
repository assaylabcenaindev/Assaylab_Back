using AssayLab.Application.Abstractions.Correo;
using MailKit.Security;
using MimeKit;
using SmtpClient = MailKit.Net.Smtp.SmtpClient;

namespace AssayLab.Api.Correo;

public sealed class ProveedorCorreoSmtp : IProveedorCorreo
{
    private readonly string host;
    private readonly int puerto;
    private readonly string usuario;
    private readonly string clave;
    private readonly string remitente;
    private readonly string nombreRemitente;
    private readonly SecureSocketOptions seguridad;
    private readonly string[] destinatariosPermitidos;

    public ProveedorCorreoSmtp(IConfiguration configuracion, IHostEnvironment entorno)
    {
        host = Requerido(configuracion["Correo:Smtp:Host"], "Host");
        usuario = Requerido(configuracion["Correo:Smtp:Usuario"], "Usuario");
        clave = Requerido(configuracion["Correo:Smtp:Clave"], "Clave");
        remitente = Requerido(configuracion["Correo:Smtp:Remitente"], "Remitente");
        nombreRemitente = configuracion["Correo:Smtp:NombreRemitente"]?.Trim() ?? "AssayLab";
        puerto = configuracion.GetValue("Correo:Smtp:Puerto", 587);
        if (puerto is < 1 or > 65535)
            throw new InvalidOperationException("Correo:Smtp:Puerto no es válido.");
        seguridad = configuracion["Correo:Smtp:Seguridad"]?.Trim().ToLowerInvariant() switch
        {
            "starttls" => SecureSocketOptions.StartTls,
            "ssl" or "sslonconnect" => SecureSocketOptions.SslOnConnect,
            _ => throw new InvalidOperationException("Correo:Smtp:Seguridad debe ser StartTls o SslOnConnect."),
        };
        _ = MailboxAddress.Parse(remitente);
        destinatariosPermitidos = configuracion.GetSection("Correo:Smtp:DestinatariosPermitidos").Get<string[]>() ?? [];
        if (!entorno.IsProduction() && destinatariosPermitidos.Length == 0)
            throw new InvalidOperationException("Correo:Smtp:DestinatariosPermitidos es obligatorio fuera de producción.");
    }

    public async Task<ResultadoEnvioCorreo> EnviarAsync(CorreoPreparado correo, CancellationToken cancellationToken)
    {
        if (destinatariosPermitidos.Length > 0 && !destinatariosPermitidos.Any(x =>
                string.Equals(x.Trim(), correo.Destinatario, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("El destinatario no pertenece a la lista permitida SMTP.");

        var mensaje = new MimeMessage();
        mensaje.From.Add(new MailboxAddress(nombreRemitente, remitente));
        mensaje.To.Add(MailboxAddress.Parse(correo.Destinatario));
        mensaje.Subject = correo.Asunto;
        mensaje.MessageId = $"{correo.CorreoId:N}@{remitente[(remitente.LastIndexOf('@') + 1)..]}";

        var cuerpo = new BodyBuilder { TextBody = correo.CuerpoTexto };
        foreach (var adjunto in correo.Adjuntos ?? [])
        {
            var nombre = Path.GetFileName(adjunto.Nombre);
            if (string.IsNullOrWhiteSpace(nombre) || nombre.Contains('\r') || nombre.Contains('\n'))
                throw new InvalidOperationException("El nombre de un adjunto no es válido.");
            cuerpo.Attachments.Add(nombre, adjunto.Contenido, ContentType.Parse(adjunto.TipoContenido));
        }
        mensaje.Body = cuerpo.ToMessageBody();

        using var cliente = new SmtpClient { Timeout = 30000 };
        await cliente.ConnectAsync(host, puerto, seguridad, cancellationToken);
        await cliente.AuthenticateAsync(usuario, clave, cancellationToken);
        await cliente.SendAsync(mensaje, cancellationToken);
        await cliente.DisconnectAsync(true, cancellationToken);
        return new ResultadoEnvioCorreo(mensaje.MessageId);
    }

    private static string Requerido(string? valor, string nombre)
        => string.IsNullOrWhiteSpace(valor)
            ? throw new InvalidOperationException($"Falta Correo:Smtp:{nombre}.")
            : valor.Trim();
}
