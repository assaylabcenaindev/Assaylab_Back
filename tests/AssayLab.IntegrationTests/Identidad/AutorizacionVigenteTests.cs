using System.Security.Claims;
using AssayLab.Api.Identidad;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Identidad;

[Trait("Categoria", "PostgreSQL")]
public sealed class AutorizacionVigenteTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task UsuarioConRolDegradado_NoConservaPermisosDeJwtPrevio()
    {
        await using var migrador = fixture.CrearContexto();
        await migrador.Database.MigrateAsync();

        await using var servicios = CrearServicios();
        using var alcance = servicios.CreateScope();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        await CrearRolesAsync(alcance.ServiceProvider.GetRequiredService<RoleManager<RolAssayLab>>());
        var usuario = await CrearUsuarioAsync(usuarios, "vigencia-roles");
        Assert.True((await usuarios.AddToRoleAsync(usuario, "ADMIN")).Succeeded);

        Assert.True(await AutorizaAsync(alcance.ServiceProvider, usuario.Id, Permisos.GestionarUsuarios));

        Assert.True((await usuarios.RemoveFromRoleAsync(usuario, "ADMIN")).Succeeded);
        Assert.True((await usuarios.AddToRoleAsync(usuario, "SECRETARIA")).Succeeded);

        Assert.False(await AutorizaAsync(alcance.ServiceProvider, usuario.Id, Permisos.GestionarUsuarios));
    }

    [Fact]
    public async Task UsuarioDeshabilitado_NoConservaAccesoConJwtVigente()
    {
        await using var migrador = fixture.CrearContexto();
        await migrador.Database.MigrateAsync();

        await using var servicios = CrearServicios();
        using var alcance = servicios.CreateScope();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        await CrearRolesAsync(alcance.ServiceProvider.GetRequiredService<RoleManager<RolAssayLab>>());
        var usuario = await CrearUsuarioAsync(usuarios, "vigencia-activo");
        Assert.True((await usuarios.AddToRoleAsync(usuario, "ADMIN")).Succeeded);

        Assert.True(await AutorizaAsync(alcance.ServiceProvider, usuario.Id, permiso: null));

        usuario.LockoutEnd = DateTimeOffset.MaxValue;
        Assert.True((await usuarios.UpdateAsync(usuario)).Succeeded);

        Assert.False(await AutorizaAsync(alcance.ServiceProvider, usuario.Id, permiso: null));
    }

    private ServiceProvider CrearServicios()
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:AssayLab"] = fixture.Conexion,
        }).Build();
        var servicios = new ServiceCollection();
        servicios.AddSingleton<IConfiguration>(configuracion);
        servicios.AddDbContext<AssayLabDbContext>(opciones => opciones.UsarPostgreSqlAssayLab(fixture.Conexion));
        servicios.AgregarIdentidad();
        return servicios.BuildServiceProvider();
    }

    private static async Task CrearRolesAsync(RoleManager<RolAssayLab> roles)
    {
        foreach (var rol in Permisos.Roles.Keys)
        {
            if (!await roles.RoleExistsAsync(rol))
            {
                var resultado = await roles.CreateAsync(new RolAssayLab(rol));
                Assert.True(resultado.Succeeded, string.Join(", ", resultado.Errors.Select(error => error.Description)));
            }
        }
    }

    private static async Task<UsuarioAssayLab> CrearUsuarioAsync(UserManager<UsuarioAssayLab> usuarios, string prefijo)
    {
        var correo = $"{prefijo}-{Guid.CreateVersion7()}@prueba.local";
        var usuario = new UsuarioAssayLab
        {
            Id = Guid.CreateVersion7(),
            UserName = correo,
            Email = correo,
            EmailConfirmed = true,
            LockoutEnabled = true,
            Nombre = "Prueba de vigencia",
        };
        var resultado = await usuarios.CreateAsync(usuario, "ClaveLocalPrueba!2026");
        Assert.True(resultado.Succeeded, string.Join(", ", resultado.Errors.Select(error => error.Description)));
        return usuario;
    }

    private static async Task<bool> AutorizaAsync(IServiceProvider servicios, Guid usuarioId, string? permiso)
    {
        var requisito = new UsuarioVigenteRequirement(permiso);
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, usuarioId.ToString())],
            authenticationType: "prueba"));
        var contexto = new AuthorizationHandlerContext([requisito], principal, resource: null);
        await new UsuarioVigenteHandler(servicios.GetRequiredService<IServiceScopeFactory>(), new Microsoft.AspNetCore.Http.HttpContextAccessor(), TimeProvider.System).HandleAsync(contexto);
        return contexto.HasSucceeded;
    }
}
