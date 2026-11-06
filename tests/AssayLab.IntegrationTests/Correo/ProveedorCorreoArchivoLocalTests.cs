using AssayLab.Api.Correo;
using AssayLab.Application.Abstractions.Correo;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace AssayLab.IntegrationTests.Correo;

public sealed class ProveedorCorreoArchivoLocalTests
{
    [Fact]
    public async Task ProveedorLocal_RespetaAllowlistYNoDuplicaArchivo()
    {
        var directorio = Path.Combine(Path.GetTempPath(), "assaylab-correo-prueba", Guid.CreateVersion7().ToString("N"));
        try
        {
            var configuracion = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Correo:Desarrollo:DirectorioSalida"] = directorio,
                ["Correo:Desarrollo:DestinatariosPermitidos:0"] = "permitido@prueba.local",
            }).Build();
            var proveedor = new ProveedorCorreoArchivoLocal(configuracion, new EntornoPrueba());
            var correo = new CorreoPreparado(Guid.CreateVersion7(), "permitido@prueba.local", "Asunto sintético", "Contenido sintético");

            var primero = await proveedor.EnviarAsync(correo, CancellationToken.None);
            var segundo = await proveedor.EnviarAsync(correo, CancellationToken.None);

            Assert.Equal(primero, segundo);
            Assert.Single(Directory.GetFiles(directorio, "*.eml"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => proveedor.EnviarAsync(
                correo with { CorreoId = Guid.CreateVersion7(), Destinatario = "no-permitido@prueba.local" },
                CancellationToken.None));
        }
        finally
        {
            if (Directory.Exists(directorio)) Directory.Delete(directorio, recursive: true);
        }
    }

    [Fact]
    public async Task ProveedorLocal_GeneraMimeConAdjuntoPdf()
    {
        var directorio = Path.Combine(Path.GetTempPath(), "assaylab-correo-prueba", Guid.CreateVersion7().ToString("N"));
        try
        {
            var configuracion = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Correo:Desarrollo:DirectorioSalida"] = directorio,
                ["Correo:Desarrollo:DestinatariosPermitidos:0"] = "permitido@prueba.local",
            }).Build();
            var proveedor = new ProveedorCorreoArchivoLocal(configuracion, new EntornoPrueba());
            var correo = new CorreoPreparado(
                Guid.CreateVersion7(),
                "permitido@prueba.local",
                "Informe disponible",
                "Adjuntamos el documento solicitado.",
                [new AdjuntoCorreoPreparado("informe.pdf", "application/pdf", "%PDF-prueba"u8.ToArray())]);

            await proveedor.EnviarAsync(correo, CancellationToken.None);

            var contenido = await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(directorio, "*.eml")));
            Assert.Contains("Content-Type: multipart/mixed", contenido, StringComparison.Ordinal);
            Assert.Contains("filename=\"informe.pdf\"", contenido, StringComparison.Ordinal);
            Assert.Contains(Convert.ToBase64String("%PDF-prueba"u8.ToArray()), contenido, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(directorio)) Directory.Delete(directorio, recursive: true);
        }
    }

    [Fact]
    public async Task ProveedorLocal_ConservaTextoYHtmlComoAlternativasMime()
    {
        var directorio = Path.Combine(Path.GetTempPath(), "assaylab-correo-prueba", Guid.CreateVersion7().ToString("N"));
        try
        {
            var configuracion = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Correo:Desarrollo:DirectorioSalida"] = directorio,
                ["Correo:Desarrollo:DestinatariosPermitidos:0"] = "permitido@prueba.local",
            }).Build();
            var proveedor = new ProveedorCorreoArchivoLocal(configuracion, new EntornoPrueba());
            var correo = new CorreoPreparado(
                Guid.CreateVersion7(),
                "permitido@prueba.local",
                "Cotización disponible",
                "Revisa tu cotización.",
                CuerpoHtml: "<html><body><a href=\"https://assaylab.local/portal\">Revisar cotización</a></body></html>");

            await proveedor.EnviarAsync(correo, CancellationToken.None);

            var contenido = await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(directorio, "*.eml")));
            Assert.Contains("Content-Type: multipart/alternative", contenido, StringComparison.Ordinal);
            Assert.Contains("Content-Type: text/plain", contenido, StringComparison.Ordinal);
            Assert.Contains("Content-Type: text/html", contenido, StringComparison.Ordinal);
            Assert.Contains("Revisar cotización", contenido, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(directorio)) Directory.Delete(directorio, recursive: true);
        }
    }

    private sealed class EntornoPrueba : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "AssayLab.Pruebas";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
