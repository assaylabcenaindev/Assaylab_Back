using System.Security.Claims;
using AssayLab.Infrastructure.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace AssayLab.Api.Identidad;

public sealed class UsuarioVigenteRequirement(string? permiso = null) : IAuthorizationRequirement
{
    public string? Permiso { get; } = permiso;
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
        if (usuario is null || !usuario.LockoutEnabled || await usuarios.IsLockedOutAsync(usuario))
        {
            return;
        }

        var roles = await usuarios.GetRolesAsync(usuario);
        if (requirement.Permiso is not null)
        {
            var permisos = roles
                .SelectMany(rol => Permisos.Roles.TryGetValue(rol, out var permisosRol) ? permisosRol : [])
                .ToHashSet(StringComparer.Ordinal);

            if (!permisos.Contains(requirement.Permiso))
            {
                return;
            }
        }

        context.Succeed(requirement);
    }
}
