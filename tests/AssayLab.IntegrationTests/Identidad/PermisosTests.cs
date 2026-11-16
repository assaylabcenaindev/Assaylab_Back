using AssayLab.Infrastructure.Identidad;

namespace AssayLab.IntegrationTests.Identidad;

public sealed class PermisosTests
{
    [Theory]
    [InlineData("ADMIN", Permisos.GestionarUsuarios, true)]
    [InlineData("DIRECCION_TECNICA", Permisos.GestionarUsuarios, false)]
    [InlineData("SECRETARIA", Permisos.GestionarUsuarios, false)]
    [InlineData("SECRETARIA", Permisos.GestionarUsuariosOperativos, true)]
    [InlineData("SECRETARIA", Permisos.CatalogoGestionar, true)]
    [InlineData("SECRETARIA", Permisos.PreciosGestionar, true)]
    [InlineData("SECRETARIA", Permisos.FormulasGestionar, false)]
    [InlineData("SECRETARIA", Permisos.OtBandeja, true)]
    [InlineData("SECRETARIA", Permisos.OtTomar, false)]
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
    public void FirmaYSello_EstanDisponiblesParaAdministracionYDireccionTecnica()
    {
        Assert.Contains(Permisos.InformeFirmar, Permisos.Roles["ADMIN"]);
        Assert.Contains(Permisos.InformeAutorizar, Permisos.Roles["ADMIN"]);
        Assert.Contains(Permisos.InformeFirmar, Permisos.Roles["DIRECCION_TECNICA"]);
        Assert.Contains(Permisos.InformeAutorizar, Permisos.Roles["DIRECCION_TECNICA"]);
        Assert.Contains(Permisos.ConsultarAuditoria, Permisos.Roles["ADMIN"]);
        Assert.Contains(Permisos.ConsultarAuditoria, Permisos.Roles["DIRECCION_TECNICA"]);
        Assert.Equal(new[] { Permisos.ConsultarAuditoria }, Permisos.Roles["AUDITOR"]);
    }
}
