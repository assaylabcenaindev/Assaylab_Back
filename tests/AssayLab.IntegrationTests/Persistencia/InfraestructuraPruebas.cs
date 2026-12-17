using AssayLab.Api.Persistencia;
using AssayLab.Domain.Common;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;

namespace AssayLab.IntegrationTests.Persistencia;

public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer contenedor = new PostgreSqlBuilder("postgres:17.9-alpine")
        .WithPassword(Guid.NewGuid().ToString("N"))
        .Build();

    public string Conexion => contenedor.GetConnectionString();

    public async Task InitializeAsync() => await contenedor.StartAsync();

    public async Task DisposeAsync() => await contenedor.DisposeAsync();

    public AssayLabDbContext CrearContexto() => new(new DbContextOptionsBuilder<AssayLabDbContext>()
        .UsarPostgreSqlAssayLab(Conexion)
        .AddInterceptors(new FechasUtcInterceptor(TimeProvider.System)).Options);

    public ContextoPrueba CrearContextoPrueba() => new(new DbContextOptionsBuilder<ContextoPrueba>()
        .UseNpgsql(Conexion, postgres => postgres.SetPostgresVersion(17, 0))
        .AddInterceptors(new FechasUtcInterceptor(TimeProvider.System)).Options);
}

public sealed class FabricaApi(string? conexion, string entorno = "Testing", string? directorioDocumentos = null) : WebApplicationFactory<Program>
{
    private readonly string directorioDocumentosPrueba = directorioDocumentos
        ?? Path.Combine(Path.GetTempPath(), "assaylab-documentos-prueba", Guid.CreateVersion7().ToString("N"));

    protected override IHost CreateHost(IHostBuilder builder)
    {
        // La entrada minimal carga los valores predeterminados antes de ejecutar
        // ConfigureAppConfiguration. Evita cargar user-secrets durante esa fase.
        builder.UseEnvironment("Testing");
        builder.ConfigureHostConfiguration(configuracion => configuracion.AddInMemoryCollection(ConfiguracionPrueba()));
        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(entorno);
        builder.UseSetting("Identidad:Jwt:Clave", "clave-local-de-pruebas-con-longitud-suficiente-2026");
        builder.UseSetting("Documentos:Directorio", directorioDocumentosPrueba);
        builder.UseSetting("Pruebas:SembrarRoles", entorno == "Development" && !string.IsNullOrWhiteSpace(conexion) ? "true" : "false");
        builder.ConfigureServices(servicios =>
        {
            foreach (var servicio in servicios)
                if (servicio.ImplementationInstance is IHostEnvironment ambiente)
                    ambiente.EnvironmentName = entorno;
            servicios.AddHostedService<SemillaRolesPrueba>();
            // El arranque inicial Testing no registra estos observadores de Development.
            if (entorno == "Development")
            {
                servicios.AddScoped<MedicionLecturas>();
                servicios.AddSingleton<IInterceptor, MedicionLecturas.Conexion>();
                servicios.AddSingleton<IInterceptor, MedicionLecturas.Lectura>();
            }
        });
        builder.ConfigureAppConfiguration((contexto, configuracion) =>
        {
            // Una superposicion no elimina claves adicionales del perfil (PFX, CORS,
            // SMTP). Solo se admiten los valores versionados y los de esta fabrica.
            configuracion.Sources.Clear();
            configuracion.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);
            configuracion.AddJsonFile($"appsettings.{entorno}.json", optional: true, reloadOnChange: false);
            contexto.HostingEnvironment.EnvironmentName = entorno;
            configuracion.AddInMemoryCollection(ConfiguracionPrueba());
        });
    }

    private Dictionary<string, string?> ConfiguracionPrueba() => new()
    {
        ["ConnectionStrings:AssayLab"] = conexion,
        ["Identidad:Jwt:Clave"] = "clave-local-de-pruebas-con-longitud-suficiente-2026",
        ["Identidad:Jwt:MinutosAcceso"] = "15",
        ["Cors:AllowedOrigins:0"] = "http://localhost:460",
        ["Cors:AllowedOrigins:1"] = "http://127.0.0.1:460",
        ["Correo:Worker:Habilitado"] = "false",
        ["Correo:Proveedor"] = "ArchivoLocal",
        ["Documentos:Directorio"] = directorioDocumentosPrueba,
        ["Catalogo:SemillaDesarrollo:Habilitada"] = entorno == "Development" && !string.IsNullOrWhiteSpace(conexion) ? "true" : "false",
        ["Formulas:SemillaFormatosReales:Habilitada"] = "false",
        ["Plantillas:SemillaInstitucional:Habilitada"] = "false",
        ["Pruebas:SembrarRoles"] = entorno == "Development" && !string.IsNullOrWhiteSpace(conexion) ? "true" : "false",
    };

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(directorioDocumentosPrueba))
            Directory.Delete(directorioDocumentosPrueba, recursive: true);
    }
}

internal sealed class SemillaRolesPrueba(IServiceProvider servicios, IConfiguration configuracion) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!configuracion.GetValue<bool>("Pruebas:SembrarRoles")) return;

        await SemillaIdentidad.AplicarRolesAsync(servicios, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

// Exclusiva del ensamblado de pruebas: no se agrega una entidad de negocio ficticia al producto.
public sealed class RegistroPrueba : Entidad
{
    public string Nombre { get; set; } = string.Empty;

    public DateTime FechaMedicion { get; set; } = DateTime.UtcNow;
}

public sealed class ContextoPrueba(DbContextOptions<ContextoPrueba> opciones) : AssayLabDbContext(opciones)
{
    public DbSet<RegistroPrueba> Registros => Set<RegistroPrueba>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RegistroPrueba>().ToTable(nameof(RegistroPrueba));
        modelBuilder.Entity<RegistroPrueba>().Property(r => r.Nombre).HasMaxLength(120);
        base.OnModelCreating(modelBuilder);
    }
}
