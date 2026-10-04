using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AssayLab.Api.Identidad;
using AssayLab.Domain.Catalogo;
using AssayLab.Infrastructure.Auditoria;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Solicitudes;

[Trait("Categoria", "HTTP")]
public sealed class SolicitudesHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private const string Clave = "ClaveLocalPrueba!2026";

    [Fact]
    public async Task Solicitud_ExponeEtag_AceptaWeakIfMatchYRechazaVersionObsoleta()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-qa", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);
        var crear = await cliente.PostAsJsonAsync("/api/v1/solicitudes", new { cliente = new { identificacion = "0991234567001", razonSocial = "Cliente sintético" }, tipoServicio = "AGUA", muestras = new[] { new { nombre = "Muestra A" } }, analisisIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var id = (await crear.Content.ReadFromJsonAsync<JsonSolicitud>())!.Id;
        var consulta = await cliente.GetAsync($"/api/v1/solicitudes/{id}");
        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
        var etag = consulta.Headers.ETag!.Tag;
        Assert.False(string.IsNullOrWhiteSpace(etag));
        var editar = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/solicitudes/{id}") { Content = JsonContent.Create(new { tipoServicio = "AGUA-CONTROL" }) };
        editar.Headers.TryAddWithoutValidation("If-Match", $"W/{etag}");
        var actualizado = await cliente.SendAsync(editar);
        Assert.Equal(HttpStatusCode.OK, actualizado.StatusCode);
        Assert.Contains("Muestra A", await actualizado.Content.ReadAsStringAsync());
        var obsoleto = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/solicitudes/{id}") { Content = JsonContent.Create(new { tipoServicio = "OBSOLETO" }) };
        obsoleto.Headers.TryAddWithoutValidation("If-Match", etag);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await cliente.SendAsync(obsoleto)).StatusCode);
        using var alcance = fabrica.Services.CreateScope();
        Assert.True(await alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>().AuditoriaEventos.AnyAsync(x => x.TipoEntidad == "Solicitud" && x.EntidadId == id.ToString() && x.Accion == "MODIFICACION"));
    }

    [Fact]
    public async Task Solicitudes_ExigenPermisoExplicito()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var anonimo = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync($"/api/v1/solicitudes/{Guid.CreateVersion7()}")).StatusCode);
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-permiso", "ANALISTA");
        await AutenticarAsync(cliente, usuario.Email!);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync($"/api/v1/solicitudes/{Guid.CreateVersion7()}")).StatusCode);
    }

    [Fact]
    public async Task Clientes_RechazanIdentificacionInvalida()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "cliente-validacion", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await cliente.GetAsync("/api/v1/clientes?identificacion=abc")).StatusCode);
    }

    private async Task PrepararBaseAsync() { await using var db = fixture.CrearContexto(); await db.Database.MigrateAsync(); }
    private static async Task<UsuarioAssayLab> CrearUsuarioAsync(IServiceProvider servicios, string prefijo, string rol)
    { using var scope = servicios.CreateScope(); var users = scope.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>(); var email = $"{prefijo}-{Guid.CreateVersion7()}@prueba.local"; var user = new UsuarioAssayLab { Id = Guid.CreateVersion7(), UserName = email, Email = email, EmailConfirmed = true, Nombre = prefijo, LockoutEnabled = true }; Assert.True((await users.CreateAsync(user, Clave)).Succeeded); Assert.True((await users.AddToRoleAsync(user, rol)).Succeeded); return user; }
    private static async Task AutenticarAsync(HttpClient cliente, string email) { var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email, clave = Clave }); var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>(); cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken); }
    private sealed record JsonSolicitud(Guid Id);
}
