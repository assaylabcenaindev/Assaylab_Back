namespace AssayLab.Infrastructure.Identidad;

/// <summary>Token rotativo; solo persiste su hash, nunca el secreto remitido al navegador.</summary>
public sealed class TokenActualizacion
{
    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public Guid UsuarioId { get; private set; }
    public string Hash { get; private set; } = null!;
    public string Familia { get; private set; } = null!;
    public DateTime ExpiraEn { get; private set; }
    public DateTime? RevocadoEn { get; private set; }

    private TokenActualizacion() { }

    public TokenActualizacion(Guid usuarioId, string hash, string familia, DateTime expiraEn)
    {
        UsuarioId = usuarioId;
        Hash = hash;
        Familia = familia;
        ExpiraEn = expiraEn;
    }

    public bool EstaActivo(DateTime ahora) => RevocadoEn is null && ExpiraEn > ahora;
    public void Revocar(DateTime ahora) => RevocadoEn ??= ahora;
}
