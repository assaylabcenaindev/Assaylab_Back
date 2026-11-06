using AssayLab.Domain.Common;

namespace AssayLab.Domain.Portal;

public enum EstadoRevisionSolicitudCliente
{
    Pendiente,
    Aprobada,
    CorreccionSolicitada,
    Rechazada,
}

public enum DecisionSolicitudCliente
{
    Aprobar,
    Corregir,
    Rechazar,
}

[Auditable]
public sealed class RevisionSolicitudCliente : Entidad
{
    private RevisionSolicitudCliente() { }

    public RevisionSolicitudCliente(
        Guid solicitudId,
        Guid cuentaPortalId,
        int numeroRevision,
        DateTime enviadaEn)
    {
        if (solicitudId == Guid.Empty || cuentaPortalId == Guid.Empty)
            throw new ArgumentException("La solicitud y la cuenta del portal son obligatorias.");
        if (numeroRevision <= 0)
            throw new ArgumentOutOfRangeException(nameof(numeroRevision));
        if (enviadaEn.Kind != DateTimeKind.Utc)
            throw new ArgumentException("La fecha debe usar UTC.", nameof(enviadaEn));

        SolicitudId = solicitudId;
        CuentaPortalId = cuentaPortalId;
        NumeroRevision = numeroRevision;
        Estado = EstadoRevisionSolicitudCliente.Pendiente;
        EnviadaEn = enviadaEn;
    }

    public Guid SolicitudId { get; private set; }
    public Guid CuentaPortalId { get; private set; }
    public int NumeroRevision { get; private set; }
    public EstadoRevisionSolicitudCliente Estado { get; private set; }
    public string? Comentario { get; private set; }
    public DateTime EnviadaEn { get; private set; }
    public DateTime? RespondidaEn { get; private set; }
    public string? ClaveIdempotencia { get; private set; }
    public CuentaPortal CuentaPortal { get; private set; } = null!;

    public bool Responder(
        DecisionSolicitudCliente decision,
        string? comentario,
        string claveIdempotencia,
        DateTime respondidaEn)
    {
        claveIdempotencia = Requerido(claveIdempotencia, nameof(claveIdempotencia));
        if (claveIdempotencia.Length > 128)
            throw new ArgumentException("La clave de idempotencia admite hasta 128 caracteres.", nameof(claveIdempotencia));
        if (respondidaEn.Kind != DateTimeKind.Utc)
            throw new ArgumentException("La fecha debe usar UTC.", nameof(respondidaEn));
        comentario = Limpiar(comentario);
        if (decision == DecisionSolicitudCliente.Corregir && comentario is null)
            throw new ArgumentException("El comentario es obligatorio al solicitar una corrección.", nameof(comentario));
        if (comentario?.Length > 2000)
            throw new ArgumentException("El comentario admite hasta 2000 caracteres.", nameof(comentario));

        if (Estado != EstadoRevisionSolicitudCliente.Pendiente)
        {
            if (string.Equals(ClaveIdempotencia, claveIdempotencia, StringComparison.Ordinal)
                && Estado == EstadoDesdeDecision(decision)
                && string.Equals(Comentario, comentario, StringComparison.Ordinal))
                return false;
            throw new InvalidOperationException("Esta ronda de revisión ya tiene una respuesta definitiva.");
        }

        Estado = EstadoDesdeDecision(decision);
        Comentario = comentario;
        ClaveIdempotencia = claveIdempotencia;
        RespondidaEn = respondidaEn;
        return true;
    }

    private static EstadoRevisionSolicitudCliente EstadoDesdeDecision(DecisionSolicitudCliente decision) => decision switch
    {
        DecisionSolicitudCliente.Aprobar => EstadoRevisionSolicitudCliente.Aprobada,
        DecisionSolicitudCliente.Corregir => EstadoRevisionSolicitudCliente.CorreccionSolicitada,
        DecisionSolicitudCliente.Rechazar => EstadoRevisionSolicitudCliente.Rechazada,
        _ => throw new ArgumentOutOfRangeException(nameof(decision)),
    };

    private static string Requerido(string? valor, string nombre) =>
        string.IsNullOrWhiteSpace(valor) ? throw new ArgumentException("El valor es obligatorio.", nombre) : valor.Trim();

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
