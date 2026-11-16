using AssayLab.Domain.Common;

namespace AssayLab.Domain.Notificaciones;

[Auditable]
public sealed class NotificacionInterna : Entidad
{
    private NotificacionInterna() { }

    public NotificacionInterna(string evento, string titulo, string mensaje, string? entidadTipo, string? entidadId)
    {
        Evento = Requerido(evento, nameof(evento), 100);
        Titulo = Requerido(titulo, nameof(titulo), 200);
        Mensaje = Requerido(mensaje, nameof(mensaje), 1000);
        EntidadTipo = Opcional(entidadTipo, nameof(entidadTipo), 100);
        EntidadId = Opcional(entidadId, nameof(entidadId), 100);
    }

    public string Evento { get; private set; } = null!;
    public string Titulo { get; private set; } = null!;
    public string Mensaje { get; private set; } = null!;
    public string? EntidadTipo { get; private set; }
    public string? EntidadId { get; private set; }
    public ICollection<NotificacionDestinatario> Destinatarios { get; private set; } = [];

    public void AgregarDestinatario(Guid usuarioId)
    {
        if (usuarioId == Guid.Empty) throw new ArgumentException("El usuario es obligatorio.", nameof(usuarioId));
        if (Destinatarios.All(x => x.UsuarioId != usuarioId)) Destinatarios.Add(new NotificacionDestinatario(Id, usuarioId));
    }

    private static string Requerido(string? valor, string nombre, int maximo) =>
        Opcional(valor, nombre, maximo) ?? throw new ArgumentException("El valor es obligatorio.", nombre);

    private static string? Opcional(string? valor, string nombre, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.", nombre);
        return limpio;
    }
}

[Auditable]
public sealed class NotificacionDestinatario
{
    private NotificacionDestinatario() { }

    public NotificacionDestinatario(Guid notificacionId, Guid usuarioId)
    {
        if (notificacionId == Guid.Empty || usuarioId == Guid.Empty)
            throw new ArgumentException("La notificación y el usuario son obligatorios.");
        NotificacionId = notificacionId;
        UsuarioId = usuarioId;
    }

    public Guid NotificacionId { get; private set; }
    public Guid UsuarioId { get; private set; }
    public DateTime? LeidaEn { get; private set; }
    public NotificacionInterna Notificacion { get; private set; } = null!;

    public void MarcarLeida(DateTime ahora)
    {
        if (ahora.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahora));
        LeidaEn ??= ahora;
    }
}
