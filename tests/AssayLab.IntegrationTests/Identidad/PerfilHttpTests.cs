using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AssayLab.Api.Identidad;
using AssayLab.Domain.Portal;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Identidad;

[Trait("Categoria", "HTTP")]
public sealed class PerfilHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task CambiaCorreoConservaPortalEHistorialYRevocaAccesoYRefreshAnteriores()
    {
        await using (var db = fixture.CrearContexto()) await db.Database.MigrateAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        var cuenta = await Crear(fabrica.Services, "CLIENTE");
        Guid clienteId;
        Guid solicitudId;
        using (var scope = fabrica.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var cliente = new Cliente("0999988888", "Nombre anterior", cuenta.Email);
            var solicitud = new Solicitud(cliente);
            solicitud.AsignarNumero(2098, 800, "2098-00800");
            var portal = new CuentaPortal(cuenta.Id);
            portal.Activar(DateTime.UtcNow);
            db.Clientes.Add(cliente);
            db.Solicitudes.Add(solicitud);
            db.CuentasPortal.Add(portal);
            db.CuentasPortalClientes.Add(new CuentaPortalCliente(portal.Id, cliente.Id));
            await db.SaveChangesAsync();
            clienteId = cliente.Id;
            solicitudId = solicitud.Id;
        }
        using var anterior = fabrica.CreateClient();
        var sesion = await Login(anterior, cuenta.Email!, Clave);
        var correo = $"nuevo-{Guid.NewGuid():N}@example.test";
        var r = await anterior.PutAsJsonAsync("/api/v1/auth/perfil",
            new ActualizarPerfilEntrada("Nombre actual", correo, Clave, "NuevaSintetica!2026"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.True((await r.Content.ReadFromJsonAsync<PerfilActualizadoRespuesta>())!.RequiereReingreso);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anterior.GetAsync("/api/v1/auth/me")).StatusCode);
        anterior.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Unauthorized, (await anterior.PostAsJsonAsync("/api/v1/auth/refresh", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anterior.PostAsJsonAsync("/api/v1/auth/login",
            new CredencialesLogin(cuenta.Email!, "NuevaSintetica!2026"))).StatusCode);
        using var nuevo = fabrica.CreateClient();
        var nuevaSesion = await Login(nuevo, correo, "NuevaSintetica!2026");
        Assert.Equal(sesion.Usuario.Id, nuevaSesion.Usuario.Id);
        Assert.Equal(HttpStatusCode.OK, (await nuevo.GetAsync("/api/v1/portal/procesos")).StatusCode);
        using var verificacion = fabrica.Services.CreateScope();
        var dbVerificacion = verificacion.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        var guardada = await dbVerificacion.Solicitudes.AsNoTracking().SingleAsync(x => x.Id == solicitudId);
        Assert.Equal(cuenta.Email, guardada.FacturacionEmail);
        Assert.Equal("Nombre anterior", guardada.FacturacionRazonSocial);
        Assert.Equal(clienteId, guardada.ClienteId);
        Assert.Equal(cuenta.Id, await dbVerificacion.CuentasPortal.Select(x => x.UsuarioId).SingleAsync(x => x == cuenta.Id));
    }

    [Fact]
    public async Task PerfilDisponibleParaCadaRolSinPermitirEscaladoYRechazaDuplicadosAtomicamente()
    {
        await using (var db = fixture.CrearContexto()) await db.Database.MigrateAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        var otra = await Crear(fabrica.Services, "CLIENTE");
        foreach (var rol in Permisos.Roles.Keys)
        {
            var usuario = await Crear(fabrica.Services, rol);
            using var cliente = fabrica.CreateClient();
            await Login(cliente, usuario.Email!, Clave);
            var r = await cliente.PutAsJsonAsync("/api/v1/auth/perfil", new
            {
                nombre = "Nombre actualizado",
                email = usuario.Email,
                claveActual = Clave,
                roles = new[] { "ADMIN" }
            });
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            var perfil = (await r.Content.ReadFromJsonAsync<PerfilActualizadoRespuesta>())!;
            Assert.False(perfil.RequiereReingreso);
            Assert.Equal(new[] { rol }, perfil.Usuario.Roles);
            Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PutAsJsonAsync("/api/v1/auth/perfil",
                new ActualizarPerfilEntrada("No guardar", otra.Email!, Clave, "NuevaSintetica!2026"))).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PutAsJsonAsync("/api/v1/auth/perfil",
                new ActualizarPerfilEntrada("No guardar", usuario.Email!, "Incorrecta"))).StatusCode);
            var actual = (await cliente.GetFromJsonAsync<UsuarioRespuesta>("/api/v1/auth/me"))!;
            Assert.Equal("Nombre actualizado", actual.Nombre);
            Assert.Equal(usuario.Email, actual.Email);
        }
    }

    [Fact]
    public async Task AdministradorCambiaEmailDeLaMismaCuentaYUnaCuentaSinPermisoNoLoHace()
    {
        await using (var db = fixture.CrearContexto()) await db.Database.MigrateAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        var admin = await Crear(fabrica.Services, "ADMIN");
        var usuario = await Crear(fabrica.Services, "ANALISTA");
        using var objetivo = fabrica.CreateClient();
        await Login(objetivo, usuario.Email!, Clave);
        using var gestor = fabrica.CreateClient();
        await Login(gestor, admin.Email!, Clave);
        var correo = $"actual-{Guid.NewGuid():N}@example.test";
        Assert.Equal(HttpStatusCode.NoContent, (await gestor.PutAsJsonAsync($"/api/v1/usuarios/{usuario.Id}",
            new EditarUsuario("Nombre actualizado", ["ANALISTA"], true, correo))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await objetivo.GetAsync("/api/v1/auth/me")).StatusCode);
        objetivo.DefaultRequestHeaders.Authorization = null;
        await Login(objetivo, correo, Clave);
        Assert.Equal(HttpStatusCode.Forbidden, (await objetivo.PutAsJsonAsync($"/api/v1/usuarios/{admin.Id}",
            new EditarUsuario("No permitido", ["ADMIN"], true, "intruso@example.test"))).StatusCode);
    }

    private static async Task<UsuarioAssayLab> Crear(IServiceProvider servicios, string rol)
    {
        using var scope = servicios.CreateScope();
        var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var correo = $"perfil-{Guid.NewGuid():N}@example.test";
        var usuario = new UsuarioAssayLab
        {
            Id = Guid.CreateVersion7(),
            Nombre = "Persona sintética",
            Email = correo,
            UserName = correo,
            LockoutEnabled = true,
            EmailConfirmed = true
        };
        Assert.True((await usuarios.CreateAsync(usuario, Clave)).Succeeded);
        Assert.True((await usuarios.AddToRoleAsync(usuario, rol)).Succeeded);
        return usuario;
    }

    private static async Task<SesionRespuesta> Login(HttpClient cliente, string email, string clave)
    {
        var r = await cliente.PostAsJsonAsync("/api/v1/auth/login", new CredencialesLogin(email, clave));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var sesion = (await r.Content.ReadFromJsonAsync<SesionRespuesta>())!;
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.AccessToken);
        return sesion;
    }

    private const string Clave = "SinteticaPerfil!2026";
}
