using System.Net;
using System.Text.Json;
using AssayLab.IntegrationTests.Persistencia;

namespace AssayLab.IntegrationTests.OpenApi;

[Trait("Categoria", "HTTP")]
public sealed class OpenApiContratoTests
{
    [Fact]
    public async Task DocumentoPublicadoCoincideConRutasVersionadasYDeclaraSeguridad()
    {
        using var fabrica = new FabricaApi(null, "Development");
        using var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var publicado = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var rutaContrato = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "contracts", "openapi.v1.json"));
        using var versionado = JsonDocument.Parse(await File.ReadAllTextAsync(rutaContrato));

        var rutasPublicadas = publicado.RootElement.GetProperty("paths").EnumerateObject().Select(x => x.Name).Order().ToArray();
        var rutasVersionadas = versionado.RootElement.GetProperty("paths").EnumerateObject().Select(x => x.Name).Order().ToArray();
        Assert.True(rutasPublicadas.Length >= 22);
        Assert.Equal(rutasVersionadas, rutasPublicadas);

        var esquemasSeguridad = publicado.RootElement.GetProperty("components").GetProperty("securitySchemes");
        Assert.True(esquemasSeguridad.TryGetProperty("bearerAuth", out _));
        Assert.True(esquemasSeguridad.TryGetProperty("refreshCookie", out _));

        var listado = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/solicitudes").GetProperty("get");
        Assert.True(listado.GetProperty("security")[0].TryGetProperty("bearerAuth", out _));
        foreach (var nombre in new[] { "pagina", "tamano", "filtro" })
        {
            var parametro = listado.GetProperty("parameters").EnumerateArray().Single(x => x.GetProperty("name").GetString() == nombre);
            Assert.False(parametro.TryGetProperty("required", out var requerido) && requerido.GetBoolean());
        }

        var recuperar = publicado.RootElement.GetProperty("paths").GetProperty("/api/v1/auth/recuperar").GetProperty("post");
        Assert.False(recuperar.TryGetProperty("security", out _));
    }
}
