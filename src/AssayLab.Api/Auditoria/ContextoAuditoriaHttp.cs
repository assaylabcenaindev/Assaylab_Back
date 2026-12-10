using System.Security.Claims;
using AssayLab.Application.Abstractions.Auditoria;

namespace AssayLab.Api.Auditoria;

/// <summary>Obtiene atribución desde la solicitud actual sin incluir credenciales ni tokens.</summary>
public sealed class ContextoAuditoriaHttp(IHttpContextAccessor accesoHttp) : IContextoAuditoria
{
    private HttpContext? Contexto => accesoHttp.HttpContext;

    public Guid? UsuarioId => Contexto?.Items["AuditoriaUsuarioAutenticado"] is Guid autenticado
        ? autenticado
        : Guid.TryParse(Contexto?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? Contexto?.User.FindFirstValue("sub"), out var usuarioId) ? usuarioId : null;

    public string? Rol
    {
        get
        {
            var roles = Contexto?.Items["AuditoriaRolesVigentes"] as string[] ?? Contexto?.User.FindAll(ClaimTypes.Role)
                .Select(claim => claim.Value)
                .Where(rol => !string.IsNullOrWhiteSpace(rol))
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            return roles is { Length: > 0 } ? string.Join(',', roles.Order(StringComparer.Ordinal)) : null;
        }
    }

    public string? DireccionIp => Contexto?.Connection.RemoteIpAddress?.ToString();

    public string? IdCorrelacion => Contexto?.TraceIdentifier;
}
