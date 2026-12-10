using System.Security.Claims;
using AssayLab.Api.Auditoria;
using AssayLab.Api.Identidad;
using AssayLab.Infrastructure.Identidad;
using Microsoft.AspNetCore.Http;

namespace AssayLab.IntegrationTests.Identidad;

public sealed class RolesPersonalizadosTests
{
    [Fact]
    public void CatalogoCubreLosPermisosExistentesSinDuplicarlosNiInventarCodigos()
    {
        var catalogo = CatalogoPermisos.Todos;
        Assert.Equal(Permisos.Todos.Order(), catalogo.Select(x => x.Codigo).Order());
        Assert.Equal(catalogo.Length, catalogo.Select(x => x.Codigo).Distinct().Count());
        Assert.All(catalogo, p => Assert.All(p.Requiere ?? [], requerido => Assert.Contains(requerido, Permisos.Todos)));
        Assert.All(CatalogoPermisos.Secciones, m => Assert.NotEmpty(m.Nombre));
    }

    [Fact]
    public void RolNuevoNormalizaCodigoPeroConservaNombrePropositoYPermisos()
    {
        var resultado = CatalogoPermisos.Validar(new("  Revisor de calidad  ", [Permisos.ConsultarAuditoria, Permisos.ConsultarAuditoria], "Revisión independiente."));
        Assert.Equal("ROL_REVISOR_DE_CALIDAD", resultado.Codigo);
        Assert.Equal("Revisor de calidad", resultado.Nombre);
        Assert.Equal("Revisión independiente.", resultado.Proposito);
        Assert.Equal([Permisos.ConsultarAuditoria], resultado.Permisos);
        Assert.Equal([Permisos.ConsultarAuditoria], Permisos.Roles["AUDITOR"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("ADMIN")]
    [InlineData("Auditor")]
    [InlineData("Dirección Técnica")]
    [InlineData("Nombre\nalterado")]
    [InlineData("!!!")]
    public void NombresInvalidosONombresInstitucionalesNoCreanPerfilesConfusos(string nombre) =>
        Assert.Throws<ArgumentException>(() => CatalogoPermisos.Validar(new(nombre, [Permisos.ConsultarAuditoria])));

    [Fact]
    public void RechazaNombreLargoPermisosVaciosDesconocidosYRequisitosOmitidos()
    {
        Assert.Throws<ArgumentException>(() => CatalogoPermisos.Validar(new(new string('x', 81), [Permisos.ConsultarAuditoria])));
        Assert.Throws<ArgumentException>(() => CatalogoPermisos.Validar(new("Perfil sintético", [])));
        Assert.Throws<ArgumentException>(() => CatalogoPermisos.Validar(new("Perfil sintético", ["PERMISO_INVENTADO"])));
        Assert.Throws<ArgumentException>(() => CatalogoPermisos.Validar(new("Perfil sintético", [Permisos.InformeAutorizar])));
        var valido = CatalogoPermisos.Validar(new("Revisor técnico adicional", [Permisos.InformeAutorizar, Permisos.InformeRevisar]));
        Assert.Equal(2, valido.Permisos.Length);
    }

    [Fact]
    public void PermisosPersonalizadosSoloReconocenElCatalogoYNoSuplantanRolesInstitucionales()
    {
        Assert.Empty(PermisosRoles.Combinar(["ROL_INEXISTENTE"], []));
        Assert.Equal([Permisos.ConsultarAuditoria],
            PermisosRoles.Combinar(["ROL_REVISOR"], [Permisos.ConsultarAuditoria, "ADMIN", "PERMISO_INVENTADO"]));
        Assert.Equal(Permisos.Todos.Order(), PermisosRoles.Combinar(["ADMIN"], ["PERMISO_INVENTADO"]).Order());
        Assert.False(UsuarioVigenteHandler.PermitePermisos([Permisos.ConsultarAuditoria],
            new UsuarioVigenteRequirement(Permisos.GestionarUsuarios)));
        Assert.True(UsuarioVigenteHandler.PermitePermisos([Permisos.ConsultarAuditoria],
            new UsuarioVigenteRequirement(Permisos.ConsultarAuditoria)));
    }

    [Fact]
    public void AuditoriaUtilizaRolesVigentesYNoLosRolesObsoletosDelJwt()
    {
        var usuario = Guid.CreateVersion7();
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, usuario.ToString()), new Claim(ClaimTypes.Role, "ADMIN")], "sintetica"))
        };
        http.Items["AuditoriaRolesVigentes"] = new[] { "SECRETARIA", "ROL_REVISOR" };
        var contexto = new ContextoAuditoriaHttp(new HttpContextAccessor { HttpContext = http });
        Assert.Equal(usuario, contexto.UsuarioId);
        Assert.Equal("ROL_REVISOR,SECRETARIA", contexto.Rol);
    }

    [Fact]
    public void LoginAutenticadoPuedeRegistrarActorSinAtribuirIntentosFallidosAUnaPersona()
    {
        var http = new DefaultHttpContext();
        var contexto = new ContextoAuditoriaHttp(new HttpContextAccessor { HttpContext = http });
        Assert.Null(contexto.UsuarioId);
        var usuario = Guid.CreateVersion7();
        http.Items["AuditoriaUsuarioAutenticado"] = usuario;
        http.Items["AuditoriaRolesVigentes"] = new[] { "AUDITOR" };
        Assert.Equal(usuario, contexto.UsuarioId);
        Assert.Equal("AUDITOR", contexto.Rol);
    }
}
