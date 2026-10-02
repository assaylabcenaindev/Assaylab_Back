using AssayLab.Api.Identidad;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Auditoria;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Identidad;

[Trait("Categoria", "PostgreSQL")]
public sealed class RecuperacionClavePostgreSqlTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task RecuperarYRestablecer_ConsumeTokenUnaSolaVez()
    {
        await using var migrador = fixture.CrearContexto();
        await migrador.Database.MigrateAsync();

        var correo = $"recuperacion-{Guid.CreateVersion7()}@prueba.local";
        var usuario = new UsuarioAssayLab
        {
            Id = Guid.CreateVersion7(),
            UserName = correo,
            Email = correo,
            EmailConfirmed = true,
            LockoutEnabled = true,
            Nombre = "Prueba de recuperación",
        };

        await using var servicios = CrearServicios();
        using (var alcance = servicios.CreateScope())
        {
            var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
            var creado = await usuarios.CreateAsync(usuario, "ClaveLocalPrueba!2026");
            Assert.True(creado.Succeeded, string.Join(", ", creado.Errors.Select(error => error.Description)));
        }

        string token;
        using (var alcance = servicios.CreateScope())
        {
            var recuperacion = alcance.ServiceProvider.GetRequiredService<ServicioRecuperacionClave>();
            var emitido = await recuperacion.SolicitarAsync(correo, CancellationToken.None);
            Assert.NotNull(emitido);
            token = emitido!;
        }

        using (var alcance = servicios.CreateScope())
        {
            var recuperacion = alcance.ServiceProvider.GetRequiredService<ServicioRecuperacionClave>();
            Assert.True(await recuperacion.RestablecerAsync(token, "NuevaClaveLocal!2026", CancellationToken.None));
            Assert.False(await recuperacion.RestablecerAsync(token, "OtraClaveLocal!2026", CancellationToken.None));
        }

        using var verificacion = servicios.CreateScope();
        var gestor = verificacion.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var usuarioVerificado = await gestor.FindByEmailAsync(correo);
        Assert.NotNull(usuarioVerificado);
        Assert.True(await gestor.CheckPasswordAsync(usuarioVerificado!, "NuevaClaveLocal!2026"));
    }

    private ServiceProvider CrearServicios()
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:AssayLab"] = fixture.Conexion,
            ["ASPNETCORE_ENVIRONMENT"] = "Development",
            ["Identidad:Recuperacion:DevolverTokenEnDesarrollo"] = "true",
        }).Build();
        var servicios = new ServiceCollection();
        servicios.AddSingleton<IConfiguration>(configuracion);
        servicios.AddSingleton(TimeProvider.System);
        servicios.AddDataProtection();
        servicios.AddDbContext<AssayLabDbContext>(opciones => opciones.UseNpgsql(fixture.Conexion, postgres => postgres.SetPostgresVersion(17, 0)));
        servicios.AgregarIdentidad();
        servicios.AddSingleton<IContextoAuditoria>(AssayLab.IntegrationTests.Auditoria.ContextoAuditoriaPrueba.Vacio);
        servicios.AddScoped<IAuditoria, AuditoriaEf>();
        servicios.AddScoped<ServicioRecuperacionClave>();
        return servicios.BuildServiceProvider();
    }
}
