using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AssayLab.Api.Identidad;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Catalogo;

[Trait("Categoria", "PostgreSQL")]
public sealed class CatalogoHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task Precios_SecretariaEsSoloLecturaYAdministradorAuditaMutaciones()
    {
        await using (var migrador = fixture.CrearContexto())
        {
            await migrador.Database.MigrateAsync();
        }

        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "catalogo-secretaria", "SECRETARIA");
        var administrador = await CrearUsuarioAsync(fabrica.Services, "catalogo-admin", "ADMIN");
        var direccion = await CrearUsuarioAsync(fabrica.Services, "catalogo-direccion", "DIRECCION_TECNICA");

        await AutenticarAsync(cliente, secretaria.Email!);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/v1/catalogo/listas-precio")).StatusCode);
        var intentoSinPermiso = await cliente.PostAsJsonAsync("/api/v1/catalogo/listas-precio", new
        {
            nombre = "Lista no autorizada",
            vigenteDesde = DateOnly.FromDateTime(DateTime.UtcNow),
            precios = new[] { new { analisisId = Guid.CreateVersion7(), precio = 1m } },
        });
        Assert.Equal(HttpStatusCode.Forbidden, intentoSinPermiso.StatusCode);

        await AutenticarAsync(cliente, administrador.Email!);
        Guid[] analisisIds;
        using (var alcance = fabrica.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            analisisIds = await db.Analisis.Where(x => x.Activo).Select(x => x.Id).ToArrayAsync();
        }
        Assert.NotEmpty(analisisIds);

        await AutenticarAsync(cliente, direccion.Email!);
        var creacionDireccion = await cliente.PostAsJsonAsync("/api/v1/catalogo/listas-precio", new
        {
            nombre = $"Lista Dirección QA {Guid.CreateVersion7():N}",
            vigenteDesde = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
            precios = analisisIds.Select((id, indice) => new { analisisId = id, precio = 20m + indice }).ToArray(),
        });
        Assert.Equal(HttpStatusCode.Created, creacionDireccion.StatusCode);

        await AutenticarAsync(cliente, administrador.Email!);
        var creacion = await cliente.PostAsJsonAsync("/api/v1/catalogo/listas-precio", new
        {
            nombre = $"Lista QA {Guid.CreateVersion7():N}",
            vigenteDesde = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
            precios = analisisIds.Select((id, indice) => new { analisisId = id, precio = 10m + indice }).ToArray(),
        });
        Assert.Equal(HttpStatusCode.Created, creacion.StatusCode);
        using var json = JsonDocument.Parse(await creacion.Content.ReadAsStringAsync());
        var listaId = json.RootElement.GetProperty("id").GetGuid();

        var activacion = await cliente.PostAsync($"/api/v1/catalogo/listas-precio/{listaId}/activar", null);
        Assert.Equal(HttpStatusCode.NoContent, activacion.StatusCode);

        using var verificacion = fabrica.Services.CreateScope();
        var contexto = verificacion.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        Assert.True(await contexto.AuditoriaEventos.AnyAsync(x => x.EntidadId == listaId.ToString() && x.Accion == "LISTA_PRECIO_CREADA"));
        Assert.True(await contexto.AuditoriaEventos.AnyAsync(x => x.EntidadId == listaId.ToString() && x.Accion == "LISTA_PRECIO_ACTIVADA"));
    }

    private static async Task AutenticarAsync(HttpClient cliente, string email)
    {
        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email, clave = Clave });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);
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
            Nombre = prefijo,
            LockoutEnabled = true,
        };
        Assert.True((await usuarios.CreateAsync(usuario, Clave)).Succeeded);
        Assert.True((await usuarios.AddToRoleAsync(usuario, rol)).Succeeded);
        return usuario;
    }

    private const string Clave = "ClaveLocalPrueba!2026";
}
