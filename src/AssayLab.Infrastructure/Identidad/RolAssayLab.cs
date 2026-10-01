using Microsoft.AspNetCore.Identity;

namespace AssayLab.Infrastructure.Identidad;

public sealed class RolAssayLab : IdentityRole<Guid>
{
    public RolAssayLab() { }

    public RolAssayLab(string nombre) : base(nombre) { }
}
