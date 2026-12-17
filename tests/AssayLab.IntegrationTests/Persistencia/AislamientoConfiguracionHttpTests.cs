using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AssayLab.IntegrationTests.Persistencia;

[Trait("Categoria", "HTTP")]
public sealed class AislamientoConfiguracionHttpTests
{
    [Theory]
    [InlineData("Development")]
    [InlineData("Testing")]
    public async Task Fabrica_IgnoraSecretosDelPerfilYConservaEntornoSolicitado(string entorno)
    {
        // El ejecutor crea un perfil desechable; nunca se modifica el perfil real.
        if (Environment.GetEnvironmentVariable("ASSAYLAB_PERFIL_CONTAMINADO") == "1")
        {
            using var perfil = (ConfigurationRoot)new ConfigurationBuilder().AddUserSecrets<Program>().Build();
            Assert.Equal("perfil-sintetico", perfil["Pruebas:SecretoExterno"]);
        }

        using var fabrica = new FabricaApi(null, entorno);
        using var http = fabrica.CreateClient();
        var configuracion = fabrica.Services.GetRequiredService<IConfiguration>();
        Assert.Equal(entorno, fabrica.Services.GetRequiredService<IHostEnvironment>().EnvironmentName);
        Assert.Null(configuracion["Pruebas:SecretoExterno"]);
        Assert.Null(configuracion["Identidad:ProteccionDatos:CertificadoRuta"]);
        Assert.Equal(new[] { "http://localhost:460", "http://127.0.0.1:460" },
            configuracion.GetSection("Cors:AllowedOrigins").Get<string[]>());
        Assert.DoesNotContain(((IConfigurationRoot)configuracion).Providers,
            proveedor => proveedor is JsonConfigurationProvider json && json.Source.Path == "secrets.json");
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/v1/procesos")).StatusCode);
        Assert.Equal(entorno == "Development" ? HttpStatusCode.OK : HttpStatusCode.NotFound,
            (await http.GetAsync("/openapi/v1.json")).StatusCode);
    }
}
