using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AssayLab.Api.Identidad;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Identidad;

[Trait("Categoria", "HTTP")]
public sealed class IdentidadHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task LoginYMe_DevuelvenSesionYUsuarioActual()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "http-me", "ADMIN");

        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = usuario.Email, clave = Clave });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        Assert.NotNull(sesion);
        Assert.False(string.IsNullOrWhiteSpace(sesion.AccessToken));
        Assert.Contains("assaylab_refresh=", string.Join(";", login.Headers.GetValues("Set-Cookie")));

        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.AccessToken);
        var me = await cliente.GetAsync("/api/v1/auth/me");
        Assert.True(me.StatusCode == HttpStatusCode.OK, $"Estado inesperado {me.StatusCode}: {await me.Content.ReadAsStringAsync()}");
        var respuesta = await me.Content.ReadFromJsonAsync<UsuarioRespuesta>();
        Assert.Equal(usuario.Email, respuesta?.Email);
        Assert.Contains(Permisos.GestionarUsuarios, respuesta?.Permisos ?? []);
    }

    [Fact]
    public async Task LoginInvalido_BloqueaUsuarioYRechazaClaveCorrecta()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "http-bloqueo", "SECRETARIA");

        for (var intento = 0; intento < 5; intento++)
        {
            var respuesta = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = usuario.Email, clave = "ClaveIncorrecta!2026" });
            Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        }

        var loginCorrecto = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = usuario.Email, clave = Clave });
        Assert.Equal(HttpStatusCode.Unauthorized, loginCorrecto.StatusCode);

        using var alcance = fabrica.Services.CreateScope();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var persistido = await usuarios.FindByEmailAsync(usuario.Email!);
        Assert.NotNull(persistido);
        Assert.True(await usuarios.IsLockedOutAsync(persistido));
    }

    [Fact]
    public async Task CambiarClave_UsaLaIdentidadDeLaSesion()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "http-cambio-clave", "ADMIN");

        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = usuario.Email, clave = Clave });
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);

        var cambio = await cliente.PostAsJsonAsync("/api/v1/auth/cambiar-clave", new { claveActual = Clave, nuevaClave = NuevaClave });

        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = usuario.Email, clave = Clave })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = usuario.Email, clave = NuevaClave })).StatusCode);
    }

    [Fact]
    public async Task Refresh_RotaCookieYRechazaElTokenAnterior()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "http-refresh", "SECRETARIA");

        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = usuario.Email, clave = Clave });
        var cookieInicial = ExtraerCookie(login);
        var refresh = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        refresh.Headers.Add("Cookie", cookieInicial);
        var rotacion = await cliente.SendAsync(refresh);
        Assert.Equal(HttpStatusCode.OK, rotacion.StatusCode);
        var cookieNueva = ExtraerCookie(rotacion);
        Assert.NotEqual(cookieInicial, cookieNueva);

        var reutilizacion = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        reutilizacion.Headers.Add("Cookie", cookieInicial);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.SendAsync(reutilizacion)).StatusCode);
    }

    [Fact]
    public async Task PermisosHttp_RechazanSecretariaYPermitenAdministrador()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "http-secretaria", "SECRETARIA");
        var administrador = await CrearUsuarioAsync(fabrica.Services, "http-admin", "ADMIN");

        var loginSecretaria = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = secretaria.Email, clave = Clave });
        var sesionSecretaria = await loginSecretaria.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesionSecretaria!.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/v1/usuarios/")).StatusCode);

        var loginAdmin = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = administrador.Email, clave = Clave });
        var sesionAdmin = await loginAdmin.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesionAdmin!.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/v1/usuarios/")).StatusCode);
    }

    private const string Clave = "ClaveLocalPrueba!2026";
    private const string NuevaClave = "NuevaClaveLocalPrueba!2026";

    private async Task PrepararBaseAsync()
    {
        await using var contexto = fixture.CrearContexto();
        await contexto.Database.MigrateAsync();
    }

    private static async Task<UsuarioAssayLab> CrearUsuarioAsync(IServiceProvider servicios, string prefijo, string rol)
    {
        using var alcance = servicios.CreateScope();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var correo = $"{prefijo}-{Guid.CreateVersion7()}@prueba.local";
        var usuario = new UsuarioAssayLab
        {
            Id = Guid.CreateVersion7(),
            UserName = correo,
            Email = correo,
            EmailConfirmed = true,
            Nombre = $"Usuario {prefijo}",
            LockoutEnabled = true,
        };
        var resultado = await usuarios.CreateAsync(usuario, Clave);
        Assert.True(resultado.Succeeded, string.Join(", ", resultado.Errors.Select(error => error.Description)));
        var rolResultado = await usuarios.AddToRoleAsync(usuario, rol);
        Assert.True(rolResultado.Succeeded, string.Join(", ", rolResultado.Errors.Select(error => error.Description)));
        return usuario;
    }

    private static string ExtraerCookie(HttpResponseMessage respuesta)
        => respuesta.Headers.GetValues("Set-Cookie").Single(valor => valor.StartsWith("assaylab_refresh=", StringComparison.Ordinal)).Split(';')[0];
}
