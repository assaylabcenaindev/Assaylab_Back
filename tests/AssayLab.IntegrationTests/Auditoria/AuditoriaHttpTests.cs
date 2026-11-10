using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AssayLab.Api.Auditoria;
using AssayLab.Api.Identidad;
using AssayLab.Infrastructure.Auditoria;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Auditoria;

[Trait("Categoria", "HTTP")]
public sealed class AuditoriaHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task Consulta_EstaDisponibleParaAdminDireccionYAuditor_PeroNoParaSecretaria()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        var admin = await CrearUsuarioAsync(fabrica.Services, "auditoria-admin", "ADMIN");
        var direccion = await CrearUsuarioAsync(fabrica.Services, "auditoria-direccion", "DIRECCION_TECNICA");
        var auditor = await CrearUsuarioAsync(fabrica.Services, "auditoria-auditor", "AUDITOR");
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "auditoria-secretaria", "SECRETARIA");

        foreach (var usuario in new[] { admin, direccion, auditor })
        {
            using var cliente = fabrica.CreateClient();
            await AutenticarAsync(cliente, usuario.Email!);
            Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/v1/auditoria")).StatusCode);
        }

        using var clienteSecretaria = fabrica.CreateClient();
        await AutenticarAsync(clienteSecretaria, secretaria.Email!);
        Assert.Equal(HttpStatusCode.Forbidden, (await clienteSecretaria.GetAsync("/api/v1/auditoria")).StatusCode);
    }

    [Fact]
    public async Task Consulta_FiltraDetalleAntesDespues_YExportaCsv()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        var auditor = await CrearUsuarioAsync(fabrica.Services, "auditoria-filtros", "AUDITOR");
        var correlacion = $"traza-{Guid.CreateVersion7():N}";
        var entidadId = Guid.CreateVersion7().ToString();

        using (var alcance = fabrica.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            db.AuditoriaEventos.Add(AuditoriaEvento.Crear(
                "InformeResultados", entidadId, "INFORME_AUTORIZADO", "OK",
                "{\"estado\":\"BORRADOR\"}", "{\"estado\":\"AUTORIZADO\"}", auditor.Id,
                "AUDITOR", "127.0.0.1", correlacion, DateTime.UtcNow));
            await db.SaveChangesAsync();
        }

        using var cliente = fabrica.CreateClient();
        await AutenticarAsync(cliente, auditor.Email!);
        var pagina = await cliente.GetFromJsonAsync<PaginaAuditoria>(
            $"/api/v1/auditoria?tema=informes&resultado=OK&correlacion={correlacion}&usuario={Uri.EscapeDataString(auditor.Email!)}");

        Assert.NotNull(pagina);
        var evento = Assert.Single(pagina.Items);
        Assert.Equal(entidadId, evento.EntidadId);
        Assert.Contains("BORRADOR", evento.AntesJson);
        Assert.Contains("AUTORIZADO", evento.DespuesJson);
        Assert.Equal("Informes y documentos", evento.TemaEtiqueta);

        var csv = await cliente.GetAsync($"/api/v1/auditoria/exportar?correlacion={correlacion}");
        Assert.Equal(HttpStatusCode.OK, csv.StatusCode);
        Assert.Equal("text/csv", csv.Content.Headers.ContentType?.MediaType);
        Assert.Contains("INFORME_AUTORIZADO", await csv.Content.ReadAsStringAsync());
    }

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
        var creado = await usuarios.CreateAsync(usuario, Clave);
        Assert.True(creado.Succeeded, string.Join(", ", creado.Errors.Select(x => x.Description)));
        var asignado = await usuarios.AddToRoleAsync(usuario, rol);
        Assert.True(asignado.Succeeded, string.Join(", ", asignado.Errors.Select(x => x.Description)));
        return usuario;
    }

    private static async Task AutenticarAsync(HttpClient cliente, string email)
    {
        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email, clave = Clave });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);
    }

    private const string Clave = "ClaveLocalPrueba!2026";
}
