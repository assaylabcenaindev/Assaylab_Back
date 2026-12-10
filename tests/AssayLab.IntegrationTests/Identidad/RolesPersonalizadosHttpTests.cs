using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AssayLab.Api.Identidad;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Identidad;

[Trait("Categoria", "HTTP")]
public sealed class RolesPersonalizadosHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task CreaRolLoAsignaYRevocaSuPermisoSinConfiarEnElJwtAnterior()
    {
        await using (var db = fixture.CrearContexto()) await db.Database.MigrateAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        var admin = await Cuenta(fabrica.Services, "ADMIN");
        using var cliente = fabrica.CreateClient();
        await Login(cliente, admin.Email!);
        var nombre = "Revisor sintético " + Guid.CreateVersion7().ToString("N");
        var alta = await cliente.PostAsJsonAsync("/api/v1/usuarios/roles",
            new CrearRolEntrada(nombre, [Permisos.ConsultarAuditoria]));
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var rol = await alta.Content.ReadFromJsonAsync<RolPermisosRespuesta>();
        Assert.NotNull(rol);
        Assert.True(rol.Personalizado);
        Assert.Contains(rol.Codigo, (await cliente.GetFromJsonAsync<RolPermisosRespuesta[]>("/api/v1/usuarios/roles"))!.Select(x => x.Codigo));
        var cuenta = await Cuenta(fabrica.Services, rol.Codigo);
        using var limitado = fabrica.CreateClient();
        var sesion = await Login(limitado, cuenta.Email!);
        Assert.Contains(Permisos.ConsultarAuditoria, sesion.Usuario.Permisos);
        Assert.Equal(HttpStatusCode.OK, (await limitado.GetAsync("/api/v1/auditoria/eventos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await limitado.GetAsync("/api/v1/usuarios/pagina?pagina=1")).StatusCode);
        var duplicado = await cliente.PostAsJsonAsync("/api/v1/usuarios/roles",
            new CrearRolEntrada(nombre, [Permisos.ConsultarAuditoria]));
        Assert.Equal(HttpStatusCode.Conflict, duplicado.StatusCode);
        using var alcance = fabrica.Services.CreateScope();
        var roles = alcance.ServiceProvider.GetRequiredService<RoleManager<RolAssayLab>>();
        var persistido = (await roles.FindByNameAsync(rol.Codigo))!;
        Assert.True((await roles.RemoveClaimAsync(persistido, new("permiso", Permisos.ConsultarAuditoria))).Succeeded);
        Assert.Equal(HttpStatusCode.Forbidden, (await limitado.GetAsync("/api/v1/auditoria/eventos")).StatusCode);
        var dbVerificacion = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        var evento = Assert.Single(await dbVerificacion.AuditoriaEventos.Where(x => x.TipoEntidad == "Rol"
            && x.EntidadId == persistido.Id.ToString() && x.Accion == "ROL_CREADO").ToListAsync());
        Assert.Equal(admin.Id, evento.ActorId);
        Assert.Contains(Permisos.ConsultarAuditoria, evento.DespuesJson);
    }

    [Fact]
    public async Task SecretariaNoCreaRolesYGestorLimitadoNoPuedeDelegarNiAsignarseAdministracionSuperior()
    {
        await using (var db = fixture.CrearContexto()) await db.Database.MigrateAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        var admin = await Cuenta(fabrica.Services, "ADMIN");
        var secretaria = await Cuenta(fabrica.Services, "SECRETARIA");
        using var cliente = fabrica.CreateClient();
        await Login(cliente, secretaria.Email!);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/v1/usuarios/permisos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsJsonAsync("/api/v1/usuarios/roles",
            new CrearRolEntrada("Perfil no autorizado", [Permisos.ConsultarAuditoria]))).StatusCode);
        await Login(cliente, admin.Email!);
        var alta = await cliente.PostAsJsonAsync("/api/v1/usuarios/roles",
            new CrearRolEntrada("Gestor sintético " + Guid.CreateVersion7().ToString("N"), [Permisos.GestionarUsuarios]));
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var rol = (await alta.Content.ReadFromJsonAsync<RolPermisosRespuesta>())!;
        var gestor = await Cuenta(fabrica.Services, rol.Codigo);
        await Login(cliente, gestor.Email!);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsJsonAsync("/api/v1/usuarios/roles",
            new CrearRolEntrada("Privilegio no poseído", [Permisos.ConsultarAuditoria]))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PutAsJsonAsync($"/api/v1/usuarios/{gestor.Id}",
            new EditarUsuario("Gestor sintético", ["ADMIN"], true))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.DeleteAsync($"/api/v1/usuarios/{admin.Id}")).StatusCode);
    }

    private static async Task<UsuarioAssayLab> Cuenta(IServiceProvider servicios, string rol)
    {
        using var alcance = servicios.CreateScope();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var correo = $"rol-sintetico-{Guid.CreateVersion7():N}@prueba.local";
        var cuenta = new UsuarioAssayLab
        {
            Id = Guid.CreateVersion7(),
            Nombre = "Cuenta sintética",
            Email = correo,
            UserName = correo,
            EmailConfirmed = true,
            LockoutEnabled = true
        };
        Assert.True((await usuarios.CreateAsync(cuenta, Clave)).Succeeded);
        Assert.True((await usuarios.AddToRoleAsync(cuenta, rol)).Succeeded);
        return cuenta;
    }

    private static async Task<SesionRespuesta> Login(HttpClient cliente, string correo)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = correo, clave = Clave });
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var sesion = (await respuesta.Content.ReadFromJsonAsync<SesionRespuesta>())!;
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.AccessToken);
        return sesion;
    }

    private const string Clave = "SinteticaSegura!2026";
}
