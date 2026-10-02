namespace AssayLab.Infrastructure.Identidad;

/// <summary>Solicitud de recuperación; persiste solo el hash y permite un único consumo.</summary>
public sealed class TokenRecuperacionClave
{
    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public Guid UsuarioId { get; private set; }
    public string Hash { get; private set; } = null!;
    public DateTime ExpiraEn { get; private set; }
    public DateTime? ConsumidoEn { get; private set; }

    private TokenRecuperacionClave() { }

    public TokenRecuperacionClave(Guid usuarioId, string hash, DateTime expiraEn)
    {
        UsuarioId = usuarioId;
        Hash = hash;
        ExpiraEn = expiraEn;
    }

    public bool EstaActivo(DateTime ahora) => ConsumidoEn is null && ExpiraEn > ahora;
    public void Consumir(DateTime ahora) => ConsumidoEn ??= ahora;
}
