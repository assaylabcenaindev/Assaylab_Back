using AssayLab.Api.Identidad;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Identidad;

[Trait("Categoria", "PostgreSQL")]
public sealed class RotacionSesionPostgreSqlTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task ReutilizarTokenAnterior_RevocaTodaLaFamiliaIncluidoSuDescendiente()
    {
        await using var migrador = fixture.CrearContexto();
        await migrador.Database.MigrateAsync();

        var correo = $"rotacion-{Guid.CreateVersion7()}@prueba.local";
        var usuario = new UsuarioAssayLab
        {
            Id = Guid.CreateVersion7(),
            UserName = correo,
            Email = correo,
            EmailConfirmed = true,
            LockoutEnabled = true,
            Nombre = "Prueba de rotación",
        };

        await using var servicios = CrearServicios();
        using var alcance = servicios.CreateScope();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var creado = await usuarios.CreateAsync(usuario, "ClaveLocalPrueba!2026");
        Assert.True(creado.Succeeded, string.Join(", ", creado.Errors.Select(error => error.Description)));

        var sesiones = alcance.ServiceProvider.GetRequiredService<ServicioSesion>();
        var respuestaInicial = new DefaultHttpContext().Response;
        await sesiones.CrearAsync(usuario, respuestaInicial, CancellationToken.None);
        var tokenInicial = ObtenerRefresh(respuestaInicial);

        var respuestaRotada = new DefaultHttpContext().Response;
        var sesionRotada = await sesiones.RotarAsync(tokenInicial, respuestaRotada, CancellationToken.None);
        Assert.NotNull(sesionRotada);
        var tokenDescendiente = ObtenerRefresh(respuestaRotada);

        var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        var familia = await db.TokensActualizacion.SingleAsync(token => token.UsuarioId == usuario.Id && token.RevocadoEn == null);
        Assert.Equal(2, await db.TokensActualizacion.CountAsync(token => token.UsuarioId == usuario.Id && token.Familia == familia.Familia));

        var respuestaAtaque = new DefaultHttpContext().Response;
        var sesionPorReuso = await sesiones.RotarAsync(tokenInicial, respuestaAtaque, CancellationToken.None);
        Assert.Null(sesionPorReuso);
        Assert.Equal(2, await db.TokensActualizacion.CountAsync(token => token.UsuarioId == usuario.Id && token.Familia == familia.Familia && token.RevocadoEn != null));

        var respuestaDescendiente = new DefaultHttpContext().Response;
        var sesionDescendiente = await sesiones.RotarAsync(tokenDescendiente, respuestaDescendiente, CancellationToken.None);
        Assert.Null(sesionDescendiente);
    }

    private ServiceProvider CrearServicios()
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:AssayLab"] = fixture.Conexion,
            ["Identidad:Jwt:Clave"] = "clave-local-de-pruebas-con-longitud-suficiente-2026",
        }).Build();
        var servicios = new ServiceCollection();
        servicios.AddSingleton<IConfiguration>(configuracion);
        servicios.AddSingleton(TimeProvider.System);
        servicios.AddDbContext<AssayLabDbContext>(opciones => opciones.UseNpgsql(fixture.Conexion, postgres => postgres.SetPostgresVersion(17, 0)));
        servicios.AgregarIdentidad();
        servicios.AddScoped<ServicioSesion>();
        return servicios.BuildServiceProvider();
    }

    private static string ObtenerRefresh(HttpResponse respuesta)
    {
        var cabecera = Assert.Single(respuesta.Headers.SetCookie) ?? throw new InvalidOperationException("No se emitió la cookie de actualización.");
        return cabecera.Split(';', 2)[0].Split('=', 2)[1]!;
    }
}
