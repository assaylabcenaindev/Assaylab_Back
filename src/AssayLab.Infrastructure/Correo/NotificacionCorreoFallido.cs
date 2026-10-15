using AssayLab.Domain.Common;

namespace AssayLab.Infrastructure.Correo;

public sealed class NotificacionCorreoFallido : Entidad
{
    public Guid CorreoSalidaId { get; private set; }
    public string Titulo { get; private set; } = null!;
    public bool Leida { get; private set; }

    private NotificacionCorreoFallido() { }

    public NotificacionCorreoFallido(Guid correoSalidaId)
    {
        if (correoSalidaId == Guid.Empty) throw new ArgumentException("El correo es obligatorio.", nameof(correoSalidaId));
        CorreoSalidaId = correoSalidaId;
        Titulo = "Un correo agotó sus reintentos y requiere revisión.";
    }
}
