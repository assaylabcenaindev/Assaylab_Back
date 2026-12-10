using System.Security.Claims;
using AssayLab.Api.Identidad;
using AssayLab.Api.Portal;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.IntegrationTests.Identidad;

public sealed class PerfilTests
{
    [Fact]
    public void ValidaDatosDelPerfilSinInterpretarElCorreoComoIdentidadNueva()
    {
        var datos = ServicioPerfil.Validar("  Persona sintética  ", "  NUEVO@EXAMPLE.TEST ");
        Assert.Equal("Persona sintética", datos.Nombre);
        Assert.Equal("nuevo@example.test", datos.Email);
    }

    [Theory]
    [InlineData("", "valido@example.test")]
    [InlineData("Nombre\nalterado", "valido@example.test")]
    [InlineData("Nombre", "no es correo")]
    [InlineData("Nombre", "a\n@b.test")]
    public void DatosInvalidosNoSeAceptan(string nombre, string email)
    {
        Assert.Throws<PerfilInvalidoException>(() => ServicioPerfil.Validar(nombre, email));
    }

    [Fact]
    public void LaHuellaInvalidaLosJwtAnterioresSinExponerElSelloOriginal()
    {
        const string anterior = "sello-sintetico-anterior";
        var huella = ServicioSesion.HuellaSesion(anterior);
        Assert.DoesNotContain(anterior, huella);
        Assert.True(ServicioSesion.HuellaVigente(huella, anterior));
        Assert.False(ServicioSesion.HuellaVigente(huella, "sello-sintetico-nuevo"));
        Assert.False(ServicioSesion.HuellaVigente(null, anterior));
        Assert.False(ServicioSesion.HuellaVigente(huella, null));
    }

    [Fact]
    public async Task MiddlewareNoAdmiteJwtLegadoSinVigenciaYNoBloqueaElAccesoAnonimo()
    {
        var llamado = false;
        var middleware = new VigenciaSesionMiddleware(_ => { llamado = true; return Task.CompletedTask; });
        var http = new DefaultHttpContext();
        await middleware.InvokeAsync(http);
        Assert.True(llamado);
        llamado = false;
        http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())], "sintetica"));
        await middleware.InvokeAsync(http);
        Assert.Equal(401, http.Response.StatusCode);
        Assert.False(llamado);
    }

    [Fact]
    public void ContactoActualSeTraduceComoVinculoPorIdsSinReescrituraDeSnapshots()
    {
        using var db = new AssayLabDbContext(new DbContextOptionsBuilder<AssayLabDbContext>()
            .UsarPostgreSqlAssayLab("Host=localhost;Database=solo_traduccion;Username=sintetico").Options);
        var sql = ContactoVigenteCliente.Consultar(db).Where(x => x.ClienteId == Guid.Empty).ToQueryString();
        Assert.Contains("cuenta_portal", sql);
        Assert.Contains("usuario", sql);
        Assert.DoesNotContain("UPDATE", sql);
    }

    [Fact]
    public void SolicitudCapturaDatosDeOrigenYNoCambiaCuandoCambiaLaFichaActual()
    {
        var cliente = new Cliente("0999999999", "Nombre anterior", "anterior@example.test");
        var anterior = new Solicitud(cliente);
        cliente.Actualizar("Nombre actual", "actual@example.test", null, null);
        var nueva = new Solicitud(cliente);
        Assert.Equal("Nombre anterior", anterior.FacturacionRazonSocial);
        Assert.Equal("anterior@example.test", anterior.FacturacionEmail);
        Assert.Equal("Nombre actual", nueva.FacturacionRazonSocial);
        Assert.Equal("actual@example.test", nueva.FacturacionEmail);
        Assert.Equal(anterior.ClienteId, nueva.ClienteId);
    }
}
