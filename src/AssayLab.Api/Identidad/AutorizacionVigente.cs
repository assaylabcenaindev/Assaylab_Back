using System.Security.Claims;
using AssayLab.Infrastructure.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace AssayLab.Api.Identidad;

public sealed class UsuarioVigenteRequirement(string? permiso = null, IReadOnlyCollection<string>? permisosAlternativos = null) : IAuthorizationRequirement
{
    public string? Permiso { get; } = permiso;
    public IReadOnlyCollection<string> PermisosAlternativos { get; } = permisosAlternativos ?? [];
}

public sealed class UsuarioVigenteHandler(UserManager<UsuarioAssayLab> usuarios) : AuthorizationHandler<UsuarioVigenteRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        UsuarioVigenteRequirement requirement)
    {
        var id = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.User.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(id))
        {
            return;
        }

        var usuario = await usuarios.FindByIdAsync(id);
        if (usuario is null || await usuarios.IsLockedOutAsync(usuario))
        {
            return;
        }

        var roles = await usuarios.GetRolesAsync(usuario);
        var permisos = roles
            .SelectMany(rol => Permisos.Roles.TryGetValue(rol, out var permisosRol) ? permisosRol : [])
            .ToHashSet(StringComparer.Ordinal);
        if (requirement.Permiso is not null)
        {
            if (!permisos.Contains(requirement.Permiso))
            {
                return;
            }
        }

        if (requirement.PermisosAlternativos.Count > 0
            && !requirement.PermisosAlternativos.Any(permisos.Contains))
        {
            return;
        }

        context.Succeed(requirement);
    }
}
