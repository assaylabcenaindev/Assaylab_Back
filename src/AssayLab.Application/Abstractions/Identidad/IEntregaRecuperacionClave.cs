namespace AssayLab.Application.Abstractions.Identidad;

public interface IEntregaRecuperacionClave
{
    Task EntregarAsync(string email, string token, CancellationToken cancellationToken);
}
