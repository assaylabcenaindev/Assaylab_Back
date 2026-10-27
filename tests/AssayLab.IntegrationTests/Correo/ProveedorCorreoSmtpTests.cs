using AssayLab.Api.Correo;
using AssayLab.Application.Abstractions.Correo;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace AssayLab.IntegrationTests.Correo;

public sealed class ProveedorCorreoSmtpTests
{
    [Fact]
    public void ConfiguracionInsegura_NoPermiteTlsImplicitoNiEnvioLibreEnDesarrollo()
    {
        var sinTls = Configuracion(new KeyValuePair<string, string?>("Correo:Smtp:Seguridad", "Ninguna"));
        Assert.Throws<InvalidOperationException>(() => new ProveedorCorreoSmtp(sinTls, new EntornoPrueba()));

        var sinDestinatarios = Configuracion();
        Assert.Throws<InvalidOperationException>(() => new ProveedorCorreoSmtp(sinDestinatarios, new EntornoPrueba()));
    }

    [Fact]
    public async Task Desarrollo_RechazaDestinatarioNoPermitidoAntesDeConectar()
    {
        var configuracion = Configuracion(new KeyValuePair<string, string?>("Correo:Smtp:DestinatariosPermitidos:0", "permitido@prueba.local"));
        var proveedor = new ProveedorCorreoSmtp(configuracion, new EntornoPrueba());
        var correo = new CorreoPreparado(Guid.CreateVersion7(), "externo@prueba.local", "Prueba", "Texto");

        await Assert.ThrowsAsync<InvalidOperationException>(() => proveedor.EnviarAsync(correo, CancellationToken.None));
    }

    private static IConfiguration Configuracion(params KeyValuePair<string, string?>[] adicionales)
    {
        var valores = new Dictionary<string, string?>
        {
            ["Correo:Smtp:Host"] = "smtp.prueba.local",
            ["Correo:Smtp:Puerto"] = "587",
            ["Correo:Smtp:Seguridad"] = "StartTls",
            ["Correo:Smtp:Usuario"] = "usuario",
            ["Correo:Smtp:Clave"] = "clave-sintetica",
            ["Correo:Smtp:Remitente"] = "remitente@prueba.local",
        };
        foreach (var adicional in adicionales) valores[adicional.Key] = adicional.Value;
        return new ConfigurationBuilder().AddInMemoryCollection(valores).Build();
    }

    private sealed class EntornoPrueba : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "AssayLab.Pruebas";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
