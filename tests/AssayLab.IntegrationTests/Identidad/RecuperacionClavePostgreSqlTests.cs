using AssayLab.Api.Correo;
using AssayLab.Api.Identidad;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Auditoria;
using AssayLab.Infrastructure.Correo;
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
            await recuperacion.SolicitarAsync(correo, CancellationToken.None);
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var correoEncolado = await db.CorreosSalida.Include(x => x.Plantilla)
                .Where(x => x.Destinatario == correo)
                .OrderByDescending(x => x.CreadoEn)
                .FirstAsync();
            var contenido = alcance.ServiceProvider.GetRequiredService<ServicioBandejaCorreo>().Desproteger(correoEncolado);
            Assert.Equal(TipoPlantillaCorreo.RecuperacionClave, correoEncolado.Plantilla.Tipo);
            Assert.Contains("Hola, Prueba de recuperación.", contenido.CuerpoTexto, StringComparison.Ordinal);
            Assert.Contains(
                System.Net.WebUtility.HtmlEncode("Hola, Prueba de recuperación"),
                contenido.CuerpoHtml,
                StringComparison.Ordinal);
            Assert.Contains("Restablece tu contraseña", contenido.CuerpoHtml, StringComparison.Ordinal);
            token = await ObtenerTokenEncoladoAsync(alcance.ServiceProvider, correo);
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

    [Fact]
    public async Task Restablecer_RechazaTokenExpiradoYConservaClave()
    {
        await using var migrador = fixture.CrearContexto();
        await migrador.Database.MigrateAsync();
        var correo = $"recuperacion-expirada-{Guid.CreateVersion7()}@prueba.local";
        var usuario = new UsuarioAssayLab
        {
            Id = Guid.CreateVersion7(),
            UserName = correo,
            Email = correo,
            EmailConfirmed = true,
            LockoutEnabled = true,
            Nombre = "Prueba expirada",
        };
        await using var servicios = CrearServicios();
        using (var alcance = servicios.CreateScope())
        {
            var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
            Assert.True((await usuarios.CreateAsync(usuario, "ClaveLocalPrueba!2026")).Succeeded);
            var recuperacion = alcance.ServiceProvider.GetRequiredService<ServicioRecuperacionClave>();
            await recuperacion.SolicitarAsync(correo, CancellationToken.None);
        }

        string token;
        using (var alcance = servicios.CreateScope())
            token = await ObtenerTokenEncoladoAsync(alcance.ServiceProvider, correo);
        await using (var db = fixture.CrearContexto())
        {
            var expirada = DateTime.UtcNow.AddMinutes(-1);
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE assaylab.token_recuperacion_clave SET expira_en = {expirada} WHERE usuario_id = {usuario.Id}");
        }

        using var verificacion = servicios.CreateScope();
        var servicio = verificacion.ServiceProvider.GetRequiredService<ServicioRecuperacionClave>();
        Assert.False(await servicio.RestablecerAsync(token, "NuevaClaveLocal!2026", CancellationToken.None));
        var usuariosVerificacion = verificacion.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var persistido = await usuariosVerificacion.FindByIdAsync(usuario.Id.ToString());
        Assert.True(await usuariosVerificacion.CheckPasswordAsync(persistido!, "ClaveLocalPrueba!2026"));
    }

    [Fact]
    public async Task ConfiguracionUsuario_UsaPlantillaDistintaYNombrePersonalizado()
    {
        await using var migrador = fixture.CrearContexto();
        await migrador.Database.MigrateAsync();
        var correo = $"configuracion-{Guid.CreateVersion7()}@prueba.local";
        var usuario = new UsuarioAssayLab
        {
            Id = Guid.CreateVersion7(),
            UserName = correo,
            Email = correo,
            EmailConfirmed = true,
            LockoutEnabled = true,
            Nombre = "Ana & Equipo",
        };

        await using var servicios = CrearServicios();
        using var alcance = servicios.CreateScope();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        Assert.True((await usuarios.CreateAsync(usuario, "ClaveLocalPrueba!2026")).Succeeded);

        var recuperacion = alcance.ServiceProvider.GetRequiredService<ServicioRecuperacionClave>();
        await recuperacion.SolicitarConfiguracionUsuarioAsync(correo, CancellationToken.None);

        var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        var correoEncolado = await db.CorreosSalida.Include(x => x.Plantilla)
            .Where(x => x.Destinatario == correo)
            .OrderByDescending(x => x.CreadoEn)
            .FirstAsync();
        var contenido = alcance.ServiceProvider.GetRequiredService<ServicioBandejaCorreo>().Desproteger(correoEncolado);
        Assert.Equal(TipoPlantillaCorreo.ConfiguracionUsuario, correoEncolado.Plantilla.Tipo);
        Assert.Equal("Verifica tu usuario y crea tu contraseña | AssayLab", contenido.Asunto);
        Assert.Contains("Hola, Ana & Equipo.", contenido.CuerpoTexto, StringComparison.Ordinal);
        Assert.Contains("Hola, Ana &amp; Equipo", contenido.CuerpoHtml, StringComparison.Ordinal);
        Assert.Contains("Verificar usuario y crear contraseña", contenido.CuerpoHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Recibimos una solicitud para cambiar", contenido.CuerpoTexto, StringComparison.Ordinal);
    }

    private ServiceProvider CrearServicios()
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:AssayLab"] = fixture.Conexion,
            ["ASPNETCORE_ENVIRONMENT"] = "Development",
            ["Identidad:Jwt:Clave"] = "clave-local-de-pruebas-con-longitud-suficiente-2026",
        }).Build();
        var servicios = new ServiceCollection();
        servicios.AddSingleton<IConfiguration>(configuracion);
        servicios.AddSingleton(TimeProvider.System);
        servicios.AddDataProtection();
        servicios.AddDbContext<AssayLabDbContext>(opciones => opciones.UsarPostgreSqlAssayLab(fixture.Conexion));
        servicios.AgregarIdentidad();
        servicios.AddSingleton<IContextoAuditoria>(AssayLab.IntegrationTests.Auditoria.ContextoAuditoriaPrueba.Vacio);
        servicios.AddScoped<IAuditoria, AuditoriaEf>();
        servicios.AddScoped<ServicioSesion>();
        servicios.AddScoped<ServicioRecuperacionClave>();
        servicios.AddScoped<ServicioBandejaCorreo>();
        return servicios.BuildServiceProvider();
    }

    private static async Task<string> ObtenerTokenEncoladoAsync(IServiceProvider servicios, string destinatario)
    {
        var db = servicios.GetRequiredService<AssayLabDbContext>();
        var correo = await db.CorreosSalida
            .Where(x => x.Destinatario == destinatario)
            .OrderByDescending(x => x.CreadoEn)
            .FirstAsync();
        var contenido = servicios.GetRequiredService<ServicioBandejaCorreo>().Desproteger(correo).CuerpoTexto;
        const string marcador = "token=";
        var inicio = contenido.IndexOf(marcador, StringComparison.Ordinal);
        Assert.True(inicio >= 0, "El correo protegido no contiene el enlace de recuperación.");
        var valor = contenido[(inicio + marcador.Length)..]
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0]
            .TrimEnd('.', ',', ';');
        return Uri.UnescapeDataString(valor);
    }
}
