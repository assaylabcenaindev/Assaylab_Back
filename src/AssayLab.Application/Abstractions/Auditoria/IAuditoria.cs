namespace AssayLab.Application.Abstractions.Auditoria;

/// <summary>Contexto disponible de la solicitud para atribuir un evento de auditoría.</summary>
public interface IContextoAuditoria
{
    Guid? UsuarioId { get; }

    string? Rol { get; }

    string? DireccionIp { get; }

    string? IdCorrelacion { get; }
}

/// <summary>Evento funcional que un caso de uso registra dentro de su misma transacción.</summary>
public sealed record EventoAuditoriaNegocio(
    string TipoEntidad,
    string EntidadId,
    string Accion,
    string Resultado,
    string? AntesJson = null,
    string? DespuesJson = null);

/// <summary>Puerto para auditar acciones que no provienen directamente de un cambio de entidad.</summary>
public interface IAuditoria
{
    void Registrar(EventoAuditoriaNegocio evento);
}
