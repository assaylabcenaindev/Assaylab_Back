using AssayLab.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace AssayLab.Infrastructure.Identidad;

[Auditable]
public sealed class UsuarioAssayLab : IdentityUser<Guid>
{
    public string Nombre { get; set; } = string.Empty;

    public bool RequiereCambioClave { get; set; }

    public ICollection<TokenActualizacion> TokensActualizacion { get; } = [];
}
