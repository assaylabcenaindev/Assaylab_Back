using AssayLab.Infrastructure.Identidad;

namespace AssayLab.IntegrationTests.Identidad;

public sealed class PermisosTests
{
    [Theory]
    [InlineData("ADMIN", Permisos.GestionarUsuarios, true)]
    [InlineData("DIRECCION_TECNICA", Permisos.GestionarUsuarios, true)]
    [InlineData("SECRETARIA", Permisos.GestionarUsuarios, false)]
    [InlineData("AUDITOR", Permisos.ConsultarAuditoria, true)]
    [InlineData("CLIENTE", Permisos.PortalPropio, true)]
    [InlineData("ANALISTA", Permisos.PortalPropio, false)]
    public void MatrizDeRoles_RespetaPermisoEsperado(string rol, string permiso, bool esperado)
    {
        var permitido = Permisos.Roles[rol].Contains(permiso, StringComparer.Ordinal);

        Assert.Equal(esperado, permitido);
    }

    [Fact]
    public void Administrador_TieneTodosLosPermisosDefinidos()
    {
        Assert.Equal(Permisos.Todos.Order(), Permisos.Roles["ADMIN"].Order());
    }
}
