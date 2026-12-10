using AssayLab.Domain.Common;

namespace AssayLab.Domain.Portal;

public enum DecisionCotizacionCliente
{
    Aprobar,
    Rechazar,
    Recotizar,
}

[Auditable]
public sealed class CuentaPortal : Entidad
{
    private CuentaPortal() { }

    public CuentaPortal(Guid usuarioId)
    {
        if (usuarioId == Guid.Empty)
            throw new ArgumentException("El usuario es obligatorio.", nameof(usuarioId));
        UsuarioId = usuarioId;
    }

    public Guid UsuarioId { get; private set; }
    public DateTime? ActivadaEn { get; private set; }

    public void Activar(DateTime ahora)
    {
        if (ahora.Kind != DateTimeKind.Utc)
            throw new ArgumentException("La fecha debe usar UTC.", nameof(ahora));
        ActivadaEn ??= ahora;
    }
}

[Auditable]
public sealed class CuentaPortalCliente : Entidad
{
    private CuentaPortalCliente() { }

    public CuentaPortalCliente(Guid cuentaPortalId, Guid clienteId)
    {
        if (cuentaPortalId == Guid.Empty || clienteId == Guid.Empty)
            throw new ArgumentException("La cuenta y el cliente son obligatorios.");
        CuentaPortalId = cuentaPortalId;
        ClienteId = clienteId;
    }

    public Guid CuentaPortalId { get; private set; }
    public Guid ClienteId { get; private set; }
    public CuentaPortal CuentaPortal { get; private set; } = null!;
}

public sealed class TokenActivacionPortal
{
    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public Guid CuentaPortalId { get; private set; }
    public string Hash { get; private set; } = null!;
    public DateTime ExpiraEn { get; private set; }
    public DateTime? ConsumidoEn { get; private set; }
    public CuentaPortal CuentaPortal { get; private set; } = null!;

    private TokenActivacionPortal() { }

    public TokenActivacionPortal(Guid cuentaPortalId, string hash, DateTime expiraEn)
    {
        if (cuentaPortalId == Guid.Empty)
            throw new ArgumentException("La cuenta es obligatoria.", nameof(cuentaPortalId));
        ArgumentException.ThrowIfNullOrWhiteSpace(hash);
        if (expiraEn.Kind != DateTimeKind.Utc)
            throw new ArgumentException("La fecha debe usar UTC.", nameof(expiraEn));
        CuentaPortalId = cuentaPortalId;
        Hash = hash;
        ExpiraEn = expiraEn;
    }

    public bool EstaActivo(DateTime ahora) => ConsumidoEn is null && ExpiraEn > ahora;

    public void Consumir(DateTime ahora)
    {
        if (ahora.Kind != DateTimeKind.Utc)
            throw new ArgumentException("La fecha debe usar UTC.", nameof(ahora));
        ConsumidoEn ??= ahora;
    }
}

[Auditable]
public sealed class RespuestaCotizacionCliente : Entidad
{
    private RespuestaCotizacionCliente() { }

    public RespuestaCotizacionCliente(
        Guid cuentaPortalId,
        Guid cotizacionId,
        DecisionCotizacionCliente decision,
        string? comentario,
        string claveIdempotencia,
        DateTime respondidaEn)
    {
        if (cuentaPortalId == Guid.Empty || cotizacionId == Guid.Empty)
            throw new ArgumentException("La cuenta y la cotización son obligatorias.");
        ArgumentException.ThrowIfNullOrWhiteSpace(claveIdempotencia);
        if (claveIdempotencia.Trim().Length > 128)
            throw new ArgumentException("La clave de idempotencia admite hasta 128 caracteres.", nameof(claveIdempotencia));
        if (respondidaEn.Kind != DateTimeKind.Utc)
            throw new ArgumentException("La fecha debe usar UTC.", nameof(respondidaEn));

        comentario = Limpiar(comentario);
        if (decision == DecisionCotizacionCliente.Recotizar && comentario is null)
            throw new ArgumentException("El comentario es obligatorio al solicitar una recotización.", nameof(comentario));
        if (comentario?.Length > 2000)
            throw new ArgumentException("El comentario admite hasta 2000 caracteres.", nameof(comentario));

        CuentaPortalId = cuentaPortalId;
        CotizacionId = cotizacionId;
        Decision = decision;
        Comentario = comentario;
        ClaveIdempotencia = claveIdempotencia.Trim();
        RespondidaEn = respondidaEn;
    }

    public DateTime? AnuladaEn { get; private set; }
    public string? MotivoAnulacion { get; private set; }
    public void AnularPorCorreccion(DateTime ahoraUtc, string motivo)
    {
        if (ahoraUtc.Kind != DateTimeKind.Utc || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
            throw new ArgumentException("Indica fecha UTC y motivo de corrección de hasta 500 caracteres.");
        AnuladaEn ??= ahoraUtc; MotivoAnulacion ??= motivo.Trim();
    }
    public Guid CuentaPortalId { get; private set; }
    public Guid CotizacionId { get; private set; }
    public DecisionCotizacionCliente Decision { get; private set; }
    public string? Comentario { get; private set; }
    public string ClaveIdempotencia { get; private set; } = null!;
    public DateTime RespondidaEn { get; private set; }
    public CuentaPortal CuentaPortal { get; private set; } = null!;

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
