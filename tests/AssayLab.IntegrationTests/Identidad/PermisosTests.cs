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
    [InlineData("ANALISTA", Permisos.ResultadoCorregir, false)]
    [InlineData("ADMIN", Permisos.ResultadoCorregir, true)]
    [InlineData("DIRECCION_TECNICA", Permisos.ResultadoCorregir, true)]
    public void MatrizDeRoles_RespetaPermisoEsperado(string rol, string permiso, bool esperado)
    {
        var permitido = Permisos.Roles[rol].Contains(permiso, StringComparer.Ordinal);

        Assert.Equal(esperado, permitido);
    }

    [Fact]
    public void FirmaYSello_SonResponsabilidadExclusivaDeDireccionTecnica()
    {
        Assert.DoesNotContain(Permisos.InformeFirmar, Permisos.Roles["ADMIN"]);
        Assert.DoesNotContain(Permisos.InformeAutorizar, Permisos.Roles["ADMIN"]);
        Assert.Contains(Permisos.InformeFirmar, Permisos.Roles["DIRECCION_TECNICA"]);
        Assert.Contains(Permisos.InformeAutorizar, Permisos.Roles["DIRECCION_TECNICA"]);
        Assert.Contains(Permisos.ConsultarAuditoria, Permisos.Roles["ADMIN"]);
        Assert.Contains(Permisos.ConsultarAuditoria, Permisos.Roles["DIRECCION_TECNICA"]);
        Assert.Contains(Permisos.ConsultarAuditoria, Permisos.Roles["AUDITOR"]);
    }
}
