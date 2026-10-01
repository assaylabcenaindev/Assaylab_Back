using System.Security.Claims;
using AssayLab.Application.Abstractions.Auditoria;

namespace AssayLab.Api.Auditoria;

/// <summary>Obtiene atribución desde la solicitud actual sin incluir credenciales ni tokens.</summary>
public sealed class ContextoAuditoriaHttp(IHttpContextAccessor accesoHttp) : IContextoAuditoria
{
    private HttpContext? Contexto => accesoHttp.HttpContext;

    public Guid? UsuarioId => Guid.TryParse(
        Contexto?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId)
        ? usuarioId
        : null;

    public string? Rol
    {
        get
        {
            var roles = Contexto?.User.FindAll(ClaimTypes.Role)
                .Select(claim => claim.Value)
                .Where(rol => !string.IsNullOrWhiteSpace(rol))
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            return roles is { Length: > 0 } ? string.Join(',', roles) : null;
        }
    }

    public string? DireccionIp => Contexto?.Connection.RemoteIpAddress?.ToString();

    public string? IdCorrelacion => Contexto?.TraceIdentifier;
}
