using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using AssayLab.Api.Identidad;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Informes;

[Trait("Categoria", "PostgreSQL")]
public sealed class InformesHistoricosHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task Importacion_ConservaPdfOriginalYPortalAislaClientes()
    {
        await using (var migrador = fixture.CrearContexto()) await migrador.Database.MigrateAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        var admin = await CrearUsuarioAsync(fabrica.Services, "historico-admin", "ADMIN");
        var clienteA = await CrearUsuarioAsync(fabrica.Services, "historico-a", "CLIENTE");
        var clienteB = await CrearUsuarioAsync(fabrica.Services, "historico-b", "CLIENTE");
        using var interno = fabrica.CreateClient();
        using var portalA = fabrica.CreateClient();
        using var portalB = fabrica.CreateClient();
        await AutenticarAsync(interno, admin.Email!);
        await AutenticarAsync(portalA, clienteA.Email!);
        await AutenticarAsync(portalB, clienteB.Email!);

        var respuestaCliente = await interno.PostAsJsonAsync("/api/v1/clientes-historicos", new
        {
            razonSocial = $"Laboratorio de prueba {Guid.CreateVersion7():N}",
            correoCuentaPortal = clienteA.Email,
        });
        Assert.Equal(HttpStatusCode.OK, respuestaCliente.StatusCode);
        var cliente = (await respuestaCliente.Content.ReadFromJsonAsync<ClienteCreado>())!;
        Assert.True(cliente.IdentificacionSimulada);
        Assert.True(cliente.PortalAsociado);
        var respuestaClienteB = await interno.PostAsJsonAsync("/api/v1/clientes-historicos", new
        {
            razonSocial = $"Otro cliente de prueba {Guid.CreateVersion7():N}",
            correoCuentaPortal = clienteB.Email,
        });
        Assert.Equal(HttpStatusCode.OK, respuestaClienteB.StatusCode);

        var pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n" + new string(' ', 120) + "\n%%EOF\n");
        using var formulario = new MultipartFormDataContent();
        formulario.Add(new StringContent(cliente.Id.ToString()), "clienteId");
        formulario.Add(new StringContent("HIST-TEST-001"), "numeroOriginal");
        formulario.Add(new StringContent("2026-03-01"), "fechaEmisionOriginal");
        formulario.Add(new StringContent("Muestra de prueba"), "muestra");
        formulario.Add(new ByteArrayContent(pdf) { Headers = { ContentType = new MediaTypeHeaderValue("application/pdf") } },
            "archivo", "original.pdf");
        var respuestaImportacion = await interno.PostAsync("/api/v1/informes-historicos", formulario);
        Assert.Equal(HttpStatusCode.Created, respuestaImportacion.StatusCode);
        var informe = (await respuestaImportacion.Content.ReadFromJsonAsync<InformeCreado>())!;

        var visiblesInternos = await interno.GetFromJsonAsync<InformeInterno[]>("/api/v1/informes-historicos");
        var listado = Assert.Single(visiblesInternos!, x => x.Id == informe.Id);
        Assert.Equal("HIST-TEST-001", listado.NumeroOriginal);
        Assert.Equal(cliente.Id, listado.ClienteId);

        var visiblesA = await portalA.GetFromJsonAsync<InformePortal[]>("/api/v1/portal/informes-historicos");
        Assert.Equal(informe.Id, Assert.Single(visiblesA!).Id);
        var visiblesB = await portalB.GetFromJsonAsync<InformePortal[]>("/api/v1/portal/informes-historicos");
        Assert.Empty(visiblesB!);
        Assert.Equal(HttpStatusCode.NotFound,
            (await portalB.GetAsync($"/api/v1/portal/informes-historicos/{informe.Id}/documento")).StatusCode);
        Assert.Equal(pdf, await portalA.GetByteArrayAsync($"/api/v1/portal/informes-historicos/{informe.Id}/documento"));

        var incompleto = await interno.PutAsJsonAsync($"/api/v1/informes-historicos/{informe.Id}/transcripcion", new
        {
            datosTranscritosJson = "{\"resultados\":[{\"parametro\":\"pH\",\"valor\":\"7\"},{\"parametro\":\"Grasa\",\"valor\":\"  \"}]}",
            verificados = true,
            motivo = "Cotejo pendiente de la fila",
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, incompleto.StatusCode);

        var datos = "{\"observaciones\":\"Controlado con original\",\"resultados\":[{\"parametro\":\"pH\",\"valor\":\"7\",\"unidad\":\"\",\"metodo\":\"\",\"referencia\":\"\"}]}";
        var cambio = await interno.PutAsJsonAsync($"/api/v1/informes-historicos/{informe.Id}/transcripcion", new
        {
            datosTranscritosJson = datos,
            verificados = true,
            motivo = "Transcripción cotejada con PDF",
        });
        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        Assert.Equal(pdf, await interno.GetByteArrayAsync($"/api/v1/informes-historicos/{informe.Id}/documento"));
        var revisiones = await interno.GetFromJsonAsync<Revision[]>(
            $"/api/v1/informes-historicos/{informe.Id}/revisiones");
        Assert.Single(revisiones!);
        await using var db = fixture.CrearContexto();
        Assert.True(await db.InformesHistoricos.AnyAsync(x => x.Id == informe.Id && x.DatosVerificados));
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

    private static async Task AutenticarAsync(HttpClient cliente, string email)
    {
        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email, clave = Clave });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);
    }

    private const string Clave = "ClaveLocalPrueba!2026";
    private sealed record ClienteCreado(Guid Id, bool IdentificacionSimulada, bool PortalAsociado);
    private sealed record InformeCreado(Guid Id, string PdfSha256);
    private sealed record InformeInterno(Guid Id, string NumeroOriginal, Guid ClienteId);
    private sealed record InformePortal(Guid Id);
    private sealed record Revision(DateTime CreadaEn, string Motivo);
}
