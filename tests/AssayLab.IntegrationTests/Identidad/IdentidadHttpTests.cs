using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AssayLab.Api.Identidad;
using AssayLab.Domain.Portal;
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
        var cookieInicial = ExtraerCookie(login);
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);

        var cambio = await cliente.PostAsJsonAsync("/api/v1/auth/cambiar-clave", new { claveActual = Clave, nuevaClave = NuevaClave });

        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        var refreshAnterior = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        refreshAnterior.Headers.Add("Cookie", cookieInicial);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.SendAsync(refreshAnterior)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/v1/auth/me")).StatusCode);
        cliente.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = usuario.Email, clave = Clave })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = usuario.Email, clave = NuevaClave })).StatusCode);
    }

    [Fact]
    public async Task Recuperar_NoRevelaExistenciaNiToken()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "http-recuperacion", "SECRETARIA");

        var existente = await cliente.PostAsJsonAsync("/api/v1/auth/recuperar", new { email = usuario.Email });
        var inexistente = await cliente.PostAsJsonAsync("/api/v1/auth/recuperar", new { email = $"inexistente-{Guid.CreateVersion7()}@prueba.local" });

        Assert.Equal(HttpStatusCode.Accepted, existente.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, inexistente.StatusCode);
        using var jsonExistente = JsonDocument.Parse(await existente.Content.ReadAsStringAsync());
        using var jsonInexistente = JsonDocument.Parse(await inexistente.Content.ReadAsStringAsync());
        Assert.Equal(jsonExistente.RootElement.GetProperty("mensaje").GetString(), jsonInexistente.RootElement.GetProperty("mensaje").GetString());
        Assert.False(jsonExistente.RootElement.TryGetProperty("token", out _));
        Assert.False(jsonInexistente.RootElement.TryGetProperty("token", out _));
    }

    [Fact]
    public async Task Cors_PermiteSpaLocalYRechazaOrigenAjeno()
    {
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();

        var permitida = new HttpRequestMessage(HttpMethod.Options, "/api/v1/auth/login");
        permitida.Headers.Add("Origin", "http://127.0.0.1:460");
        permitida.Headers.Add("Access-Control-Request-Method", "POST");
        var respuestaPermitida = await cliente.SendAsync(permitida);

        Assert.Equal(HttpStatusCode.NoContent, respuestaPermitida.StatusCode);
        Assert.Equal("http://127.0.0.1:460", respuestaPermitida.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal("true", respuestaPermitida.Headers.GetValues("Access-Control-Allow-Credentials").Single());

        var rechazada = new HttpRequestMessage(HttpMethod.Options, "/api/v1/auth/login");
        rechazada.Headers.Add("Origin", "https://origen-no-autorizado.example");
        rechazada.Headers.Add("Access-Control-Request-Method", "POST");
        var respuestaRechazada = await cliente.SendAsync(rechazada);

        Assert.False(respuestaRechazada.Headers.Contains("Access-Control-Allow-Origin"));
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
    public async Task PermisosHttp_PermitenSecretariaYAdministrador()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "http-secretaria", "SECRETARIA");
        var administrador = await CrearUsuarioAsync(fabrica.Services, "http-admin", "ADMIN");

        var loginSecretaria = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = secretaria.Email, clave = Clave });
        var sesionSecretaria = await loginSecretaria.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesionSecretaria!.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/v1/usuarios/")).StatusCode);

        var loginAdmin = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = administrador.Email, clave = Clave });
        var sesionAdmin = await loginAdmin.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesionAdmin!.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/v1/usuarios/")).StatusCode);
    }

    [Theory]
    [InlineData("ADMIN", true)]
    [InlineData("DIRECCION_TECNICA", false)]
    [InlineData("SECRETARIA", true)]
    [InlineData("ANALISTA", false)]
    [InlineData("AUDITOR", false)]
    [InlineData("CLIENTE", false)]
    public async Task GestionUsuarios_CubreMatrizCompletaPorRol(string rol, bool permitido)
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, $"matriz-{rol.ToLowerInvariant()}", rol);
        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = usuario.Email, clave = Clave });
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);

        var listado = await cliente.GetAsync("/api/v1/usuarios/");
        var creacion = await cliente.PostAsJsonAsync("/api/v1/usuarios/", new
        {
            nombre = "Inválido para comprobar autorización",
            email = $"matriz-alta-{Guid.CreateVersion7()}@prueba.local",
            roles = Array.Empty<string>(),
            claveInicial = Clave,
        });
        var inexistente = Guid.CreateVersion7();
        var edicion = await cliente.PutAsJsonAsync($"/api/v1/usuarios/{inexistente}", new
        {
            nombre = "No existe",
            roles = new[] { "SECRETARIA" },
            activo = true,
        });
        var deshabilitar = await cliente.PostAsync($"/api/v1/usuarios/{inexistente}/deshabilitar", null);
        var eliminar = await cliente.DeleteAsync($"/api/v1/usuarios/{inexistente}");

        if (permitido)
        {
            Assert.Equal(HttpStatusCode.OK, listado.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, creacion.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, edicion.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, deshabilitar.StatusCode);
            Assert.Equal(rol == "ADMIN" ? HttpStatusCode.NotFound : HttpStatusCode.Forbidden, eliminar.StatusCode);
            if (rol == "SECRETARIA")
            {
                using var elevar = await cliente.PostAsJsonAsync("/api/v1/usuarios/", new
                {
                    nombre = "Alta administrativa",
                    email = "matriz-elevacion@prueba.local",
                    roles = new[] { "ADMIN" },
                    claveInicial = Clave,
                });
                Assert.Equal(HttpStatusCode.Forbidden, elevar.StatusCode);
            }
        }
        else
        {
            Assert.All(new[] { listado, creacion, edicion, deshabilitar, eliminar }, respuesta =>
                Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode));
        }
    }

    [Fact]
    public async Task GestionUsuarios_SinSesionRechazaTodosLosEndpoints()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var id = Guid.CreateVersion7();

        var respuestas = new[]
        {
            await cliente.GetAsync("/api/v1/usuarios/"),
            await cliente.PostAsJsonAsync("/api/v1/usuarios/", new { }),
            await cliente.PutAsJsonAsync($"/api/v1/usuarios/{id}", new { }),
            await cliente.PostAsync($"/api/v1/usuarios/{id}/deshabilitar", null),
            await cliente.DeleteAsync($"/api/v1/usuarios/{id}"),
        };

        Assert.All(respuestas, respuesta => Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode));
    }

    [Fact]
    public async Task EliminarUsuario_BorraFisicamenteCuentaSinHistorial()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var administrador = await CrearUsuarioAsync(fabrica.Services, "eliminar-admin", "ADMIN");
        var objetivo = await CrearUsuarioAsync(fabrica.Services, "eliminar-objetivo", "ANALISTA");
        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = administrador.Email, clave = Clave });
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);

        var respuesta = await cliente.DeleteAsync($"/api/v1/usuarios/{objetivo.Id}");

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        using var alcance = fabrica.Services.CreateScope();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        Assert.Null(await usuarios.FindByIdAsync(objetivo.Id.ToString()));
    }

    [Fact]
    public async Task EliminarUsuario_RechazaSesionActualEHistorialRelacionado()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var administrador = await CrearUsuarioAsync(fabrica.Services, "eliminar-proteccion-admin", "ADMIN");
        var objetivo = await CrearUsuarioAsync(fabrica.Services, "eliminar-proteccion-cliente", "CLIENTE");
        using (var alcance = fabrica.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            db.CuentasPortal.Add(new CuentaPortal(objetivo.Id));
            await db.SaveChangesAsync();
        }
        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = administrador.Email, clave = Clave });
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);

        Assert.Equal(HttpStatusCode.Conflict, (await cliente.DeleteAsync($"/api/v1/usuarios/{administrador.Id}")).StatusCode);
        var respuestaHistorial = await cliente.DeleteAsync($"/api/v1/usuarios/{objetivo.Id}");

        Assert.Equal(HttpStatusCode.Conflict, respuestaHistorial.StatusCode);
        var problema = await respuestaHistorial.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("Eliminar acceso", problema.GetProperty("detail").GetString());
        using var verificacion = fabrica.Services.CreateScope();
        var usuarios = verificacion.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        Assert.NotNull(await usuarios.FindByIdAsync(objetivo.Id.ToString()));
    }

    [Fact]
    public async Task Identidad_PersisteAuditoriaCorrelacionadaSinCredenciales()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "auditoria-identidad", "ADMIN");
        var correlacionFallida = $"prueba-{Guid.CreateVersion7():N}";
        var correlacionExitosa = $"prueba-{Guid.CreateVersion7():N}";

        using var loginFallido = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
        {
            Content = JsonContent.Create(new { email = usuario.Email, clave = "ClaveIncorrecta!2026" }),
        };
        loginFallido.Headers.Add("X-Correlation-ID", correlacionFallida);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.SendAsync(loginFallido)).StatusCode);

        using var loginExitoso = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
        {
            Content = JsonContent.Create(new { email = usuario.Email, clave = Clave }),
        };
        loginExitoso.Headers.Add("X-Correlation-ID", correlacionExitosa);
        var respuestaExitosa = await cliente.SendAsync(loginExitoso);
        Assert.Equal(HttpStatusCode.OK, respuestaExitosa.StatusCode);

        using var alcance = fabrica.Services.CreateScope();
        var contexto = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        var eventos = await contexto.AuditoriaEventos.AsNoTracking()
            .Where(x => x.IdCorrelacion == correlacionFallida || x.IdCorrelacion == correlacionExitosa)
            .OrderBy(x => x.OcurridoEn)
            .ToListAsync();

        Assert.Contains(eventos, x => x.IdCorrelacion == correlacionFallida && x.Accion == "LOGIN_FALLIDO" && x.Resultado == "RECHAZADO");
        Assert.Contains(eventos, x => x.IdCorrelacion == correlacionExitosa && x.Accion == "LOGIN_EXITOSO" && x.Resultado == "OK");
        foreach (var evento in eventos)
        {
            var detalle = $"{evento.AntesJson} {evento.DespuesJson}";
            Assert.DoesNotContain(Clave, detalle, StringComparison.Ordinal);
            Assert.DoesNotContain("ClaveIncorrecta", detalle, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("accessToken", detalle, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("assaylab_refresh", detalle, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task ActualizarRoles_RevocaRefreshEmitidoAnteriormente()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var objetivo = await CrearUsuarioAsync(fabrica.Services, "http-rol-objetivo", "SECRETARIA");
        var administrador = await CrearUsuarioAsync(fabrica.Services, "http-rol-admin", "ADMIN");

        var loginObjetivo = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = objetivo.Email, clave = Clave });
        var cookieAnterior = ExtraerCookie(loginObjetivo);
        var loginAdmin = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = administrador.Email, clave = Clave });
        var sesionAdmin = await loginAdmin.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesionAdmin!.AccessToken);

        var actualizacion = await cliente.PutAsJsonAsync($"/api/v1/usuarios/{objetivo.Id}", new
        {
            nombre = objetivo.Nombre,
            roles = new[] { "ANALISTA" },
            activo = true,
        });
        Assert.Equal(HttpStatusCode.NoContent, actualizacion.StatusCode);

        var refreshAnterior = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        refreshAnterior.Headers.Add("Cookie", cookieAnterior);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.SendAsync(refreshAnterior)).StatusCode);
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
