using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AssayLab.Api.Identidad;
using AssayLab.Infrastructure.Correo;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Correo;

[Trait("Categoria", "HTTP")]
public sealed class CorreoHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task ReintentoManual_ExigePermisoYReencolaCorreoFallido()
    {
        await using (var migrador = fixture.CrearContexto()) await migrador.Database.MigrateAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var administrador = await CrearUsuarioAsync(fabrica.Services, "ADMIN");
        var analista = await CrearUsuarioAsync(fabrica.Services, "ANALISTA");
        Guid correoId;
        using (var alcance = fabrica.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var plantilla = await db.PlantillasCorreo.SingleAsync(x => x.Tipo == TipoPlantillaCorreo.RecuperacionClave && x.Activa);
            var ahora = DateTime.UtcNow;
            var correo = new CorreoSalida(plantilla.Id, "sintetico@prueba.local", "contenido-protegido-sintetico", $"http:{Guid.CreateVersion7():N}", ahora, 1);
            var lease = correo.Reclamar(ahora, TimeSpan.FromMinutes(1));
            Assert.True(correo.RegistrarFallo(lease, "FalloSintetico", ahora, TimeSpan.Zero));
            db.CorreosSalida.Add(correo);
            await db.SaveChangesAsync();
            correoId = correo.Id;
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PostAsync($"/api/v1/correos/{correoId}/reintentar", null)).StatusCode);
        await AutenticarAsync(cliente, analista.Email!);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsync($"/api/v1/correos/{correoId}/reintentar", null)).StatusCode);
        await AutenticarAsync(cliente, administrador.Email!);
        Assert.Equal(HttpStatusCode.Accepted, (await cliente.PostAsync($"/api/v1/correos/{correoId}/reintentar", null)).StatusCode);

        await using var verificacion = fixture.CrearContexto();
        var persistido = await verificacion.CorreosSalida.SingleAsync(x => x.Id == correoId);
        Assert.Equal(EstadoCorreoSalida.Pendiente, persistido.Estado);
        Assert.Equal(0, persistido.Intentos);
    }

    private static async Task<UsuarioAssayLab> CrearUsuarioAsync(IServiceProvider servicios, string rol)
    {
        using var alcance = servicios.CreateScope();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var correo = $"correo-{rol.ToLowerInvariant()}-{Guid.CreateVersion7()}@prueba.local";
        var usuario = new UsuarioAssayLab
        {
            Id = Guid.CreateVersion7(),
            UserName = correo,
            Email = correo,
            EmailConfirmed = true,
            LockoutEnabled = true,
            Nombre = $"Usuario {rol}",
        };
        Assert.True((await usuarios.CreateAsync(usuario, Clave)).Succeeded);
        Assert.True((await usuarios.AddToRoleAsync(usuario, rol)).Succeeded);
        return usuario;
    }

    private static async Task AutenticarAsync(HttpClient cliente, string email)
    {
        cliente.DefaultRequestHeaders.Authorization = null;
        var respuesta = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email, clave = Clave });
        var sesion = await respuesta.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);
    }

    private const string Clave = "ClaveLocalPrueba!2026";
}
