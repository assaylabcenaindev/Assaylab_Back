using System.Security.Claims;
using AssayLab.Api.Identidad;
using AssayLab.Api.Persistencia;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Persistencia;

public sealed class CancelacionLecturaTests
{
    [Fact]
    public async Task CancelarDuranteElCorte_NoIniciaOtroIntento()
    {
        using var cancelacion = new CancellationTokenSource();
        var intentos = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReintentoPostgreSql.EjecutarAsync<int>(() =>
        {
            intentos++; cancelacion.Cancel();
            throw new TimeoutException("Corte simulado");
        }, cancelacion.Token));
        Assert.Equal(1, intentos);
    }

    [Fact]
    public async Task ValidacionDeAcceso_RespetaLaCancelacionAntesDeConectar()
    {
        using var servicios = new ServiceCollection().AddDbContext<AssayLabDbContext>(x =>
            x.UseNpgsql("Host=localhost;Database=sin_conexion")).BuildServiceProvider();
        using var cancelacion = new CancellationTokenSource(); cancelacion.Cancel();
        var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext { RequestAborted = cancelacion.Token } };
        var requisito = new UsuarioVigenteRequirement(Permisos.OtBandeja);
        var usuario = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())], "prueba"));
        var contexto = new AuthorizationHandlerContext([requisito], usuario, null);
        var handler = new UsuarioVigenteHandler(servicios.GetRequiredService<IServiceScopeFactory>(), http, TimeProvider.System);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => handler.HandleAsync(contexto));
        Assert.False(contexto.HasSucceeded);
    }

    [Fact]
    public void RolesActuales_ConservanRestriccionesYAlternativas()
    {
        Assert.True(UsuarioVigenteHandler.Permite(["ANALISTA"], new UsuarioVigenteRequirement(Permisos.OtBandeja)));
        Assert.False(UsuarioVigenteHandler.Permite(["CLIENTE"], new UsuarioVigenteRequirement(Permisos.OtBandeja)));
        Assert.False(UsuarioVigenteHandler.Permite([], new UsuarioVigenteRequirement(Permisos.OtBandeja)));
        Assert.False(UsuarioVigenteHandler.Permite(["ANALISTA"], new UsuarioVigenteRequirement(Permisos.GestionarUsuarios)));
        Assert.True(UsuarioVigenteHandler.Permite(["ANALISTA"], new UsuarioVigenteRequirement(permisosAlternativos: [Permisos.GestionarUsuarios, Permisos.OtBandeja])));
    }
}
