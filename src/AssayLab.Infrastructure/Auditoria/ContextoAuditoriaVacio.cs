using AssayLab.Application.Abstractions.Auditoria;

namespace AssayLab.Infrastructure.Auditoria;

/// <summary>Contexto seguro para procesos sin solicitud HTTP ni usuario autenticado.</summary>
public sealed class ContextoAuditoriaVacio : IContextoAuditoria
{
    public Guid? UsuarioId => null;

    public string? Rol => null;

    public string? DireccionIp => null;

    public string? IdCorrelacion => null;
}
