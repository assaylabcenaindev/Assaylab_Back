namespace AssayLab.Application.Abstractions.Correo;

public sealed record AdjuntoCorreoPreparado(
    string Nombre,
    string TipoContenido,
    byte[] Contenido);

public sealed record CorreoPreparado(
    Guid CorreoId,
    string Destinatario,
    string Asunto,
    string CuerpoTexto,
    IReadOnlyList<AdjuntoCorreoPreparado>? Adjuntos = null,
    string? CuerpoHtml = null);

public sealed record ResultadoEnvioCorreo(string IdProveedor);

public interface IProveedorCorreo
{
    Task<ResultadoEnvioCorreo> EnviarAsync(CorreoPreparado correo, CancellationToken cancellationToken);
}
