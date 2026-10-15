namespace AssayLab.Application.Abstractions.Correo;

public sealed record CorreoPreparado(
    Guid CorreoId,
    string Destinatario,
    string Asunto,
    string CuerpoTexto);

public sealed record ResultadoEnvioCorreo(string IdProveedor);

public interface IProveedorCorreo
{
    Task<ResultadoEnvioCorreo> EnviarAsync(CorreoPreparado correo, CancellationToken cancellationToken);
}
