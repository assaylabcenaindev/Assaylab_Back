using AssayLab.Application.Abstractions.Identidad;
using AssayLab.Domain.Common;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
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
        .UseNpgsql(Conexion, postgres => postgres.SetPostgresVersion(17, 0))
        .AddInterceptors(new FechasUtcInterceptor(TimeProvider.System)).Options);

    public ContextoPrueba CrearContextoPrueba() => new(new DbContextOptionsBuilder<ContextoPrueba>()
        .UseNpgsql(Conexion, postgres => postgres.SetPostgresVersion(17, 0))
        .AddInterceptors(new FechasUtcInterceptor(TimeProvider.System)).Options);
}

public sealed class FabricaApi(string? conexion, string entorno = "Testing") : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(entorno);
        builder.UseSetting("Identidad:Jwt:Clave", "clave-local-de-pruebas-con-longitud-suficiente-2026");
        builder.ConfigureAppConfiguration((_, configuracion) => configuracion.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:AssayLab"] = conexion,
                ["Identidad:Jwt:Clave"] = "clave-local-de-pruebas-con-longitud-suficiente-2026",
                ["Identidad:Jwt:MinutosAcceso"] = "15",
                ["Cors:AllowedOrigins:0"] = "http://localhost:4600",
                ["Cors:AllowedOrigins:1"] = "http://127.0.0.1:4600",
            }));
        builder.ConfigureServices(servicios =>
        {
            servicios.RemoveAll<IEntregaRecuperacionClave>();
            servicios.AddSingleton<IEntregaRecuperacionClave, EntregaRecuperacionPruebaSilenciosa>();
        });
    }
}

public sealed class EntregaRecuperacionPruebaSilenciosa : IEntregaRecuperacionClave
{
    public Task EntregarAsync(string email, string token, CancellationToken cancellationToken)
        => Task.CompletedTask;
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
