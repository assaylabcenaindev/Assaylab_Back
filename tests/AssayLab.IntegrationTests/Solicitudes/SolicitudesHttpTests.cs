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

    [Fact]
    public async Task Solicitud_DevuelveClienteTipoServicioYListadoPersistente()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-listado", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);
        Guid casoEstudioId;
        Guid analisisId;
        using (var alcance = fabrica.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var relacion = await db.CasoEstudioAnalisis.AsNoTracking().FirstAsync();
            casoEstudioId = relacion.CasoEstudioId;
            analisisId = relacion.AnalisisId;
        }
        var identificacion = $"09{Random.Shared.Next(10000000, 99999999)}";
        var crear = await cliente.PostAsJsonAsync("/api/v1/solicitudes", new
        {
            cliente = new { identificacion, razonSocial = "Cliente listado", email = "lista@prueba.local" },
            tipoServicio = "MICROBIOLOGIA",
            casoEstudioId,
            muestras = new[] { new { nombre = "Muestra persistida", matriz = "Agua" } },
            analisisIds = new[] { analisisId }
        });
        var creada = await crear.Content.ReadFromJsonAsync<JsonSolicitudCompleta>();
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        Assert.Equal(identificacion, creada!.Cliente.Identificacion);
        Assert.Equal("MICROBIOLOGIA", creada.TipoServicio);
        Assert.Equal(casoEstudioId, creada.CasoEstudioId);
        Assert.Contains(analisisId, creada.AnalisisIds);
        var listado = await cliente.GetFromJsonAsync<PaginaSolicitudes>($"/api/v1/solicitudes?pagina=1&tamano=10&filtro={identificacion}");
        var persistida = Assert.Single(listado!.Items);
        Assert.Equal(creada.Id, persistida.Id);
        Assert.Equal("Cliente listado", persistida.Cliente.RazonSocial);
        Assert.Equal("MICROBIOLOGIA", persistida.TipoServicio);
        Assert.Equal(casoEstudioId, persistida.CasoEstudioId);
    }

    [Fact]
    public async Task Solicitud_ConservaUuidDeMuestraDuranteEdicion()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-muestra", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);
        var crear = await cliente.PostAsJsonAsync("/api/v1/solicitudes", new { cliente = new { identificacion = $"09{Random.Shared.Next(10000000, 99999999)}", razonSocial = "Cliente UUID" }, muestras = new[] { new { nombre = "Original" } }, analisisIds = Array.Empty<Guid>() });
        var creada = (await crear.Content.ReadFromJsonAsync<JsonSolicitudCompleta>())!;
        var editar = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/solicitudes/{creada.Id}")
        {
            Content = JsonContent.Create(new { muestras = new[] { new { id = creada.Muestras[0].Id, nombre = "Actualizada" } } })
        };
        editar.Headers.TryAddWithoutValidation("If-Match", $"\"{creada.Version}\"");
        var respuesta = await cliente.SendAsync(editar);
        var actualizada = await respuesta.Content.ReadFromJsonAsync<JsonSolicitudCompleta>();
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(creada.Muestras[0].Id, actualizada!.Muestras[0].Id);
        Assert.Equal("Actualizada", actualizada.Muestras[0].Nombre);
    }

    [Fact]
    public async Task Solicitudes_CincuentaAltasConcurrentesGeneranNumerosUnicosYConsecutivos()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-concurrencia", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);
        var prefijo = Random.Shared.Next(1000, 8999);
        var tareas = Enumerable.Range(0, 50).Select(i => cliente.PostAsJsonAsync("/api/v1/solicitudes", new
        {
            cliente = new { identificacion = $"09{prefijo:0000}{i:0000}", razonSocial = $"Cliente concurrente {i}" },
            tipoServicio = "CONCURRENCIA",
            muestras = new[] { new { nombre = $"Muestra {i}" } },
            analisisIds = Array.Empty<Guid>()
        })).ToArray();
        var respuestas = await Task.WhenAll(tareas);
        Assert.All(respuestas, respuesta => Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode));
        var creadas = await Task.WhenAll(respuestas.Select(x => x.Content.ReadFromJsonAsync<JsonSolicitudCompleta>()));
        var secuencias = creadas.Select(x => int.Parse(x!.NumeroOrden.Split('-')[1])).Order().ToArray();
        Assert.Equal(50, secuencias.Distinct().Count());
        Assert.Equal(Enumerable.Range(secuencias[0], 50), secuencias);
    }

    private async Task PrepararBaseAsync() { await using var db = fixture.CrearContexto(); await db.Database.MigrateAsync(); }
    private static async Task<UsuarioAssayLab> CrearUsuarioAsync(IServiceProvider servicios, string prefijo, string rol)
    { using var scope = servicios.CreateScope(); var users = scope.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>(); var email = $"{prefijo}-{Guid.CreateVersion7()}@prueba.local"; var user = new UsuarioAssayLab { Id = Guid.CreateVersion7(), UserName = email, Email = email, EmailConfirmed = true, Nombre = prefijo, LockoutEnabled = true }; Assert.True((await users.CreateAsync(user, Clave)).Succeeded); Assert.True((await users.AddToRoleAsync(user, rol)).Succeeded); return user; }
    private static async Task AutenticarAsync(HttpClient cliente, string email) { var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email, clave = Clave }); var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>(); cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken); }
    private sealed record JsonSolicitud(Guid Id);
    private sealed record JsonCliente(string Identificacion, string RazonSocial);
    private sealed record JsonMuestra(Guid Id, string Nombre);
    private sealed record JsonSolicitudCompleta(Guid Id, string NumeroOrden, JsonCliente Cliente, string? TipoServicio, Guid? CasoEstudioId, IReadOnlyList<JsonMuestra> Muestras, IReadOnlyList<Guid> AnalisisIds, uint Version);
    private sealed record PaginaSolicitudes(IReadOnlyList<JsonSolicitudCompleta> Items, int Pagina, int Tamano, int Total);
}
