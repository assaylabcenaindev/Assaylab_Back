using AssayLab.Api.Correo;
using AssayLab.Api.Notificaciones;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Application.Abstractions.Correo;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Infrastructure.Auditoria;
using AssayLab.Infrastructure.Correo;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Auditoria;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Correo;

[Trait("Categoria", "PostgreSQL")]
public sealed class CorreoOutboxPostgreSqlTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task Outbox_Idempotente_ReintentaNotificaYPermiteReintentoManual()
    {
        await using var migrador = fixture.CrearContexto();
        await migrador.Database.MigrateAsync();
        var reloj = new RelojPrueba(new DateTimeOffset(2026, 10, 15, 14, 30, 0, TimeSpan.Zero));
        await using var servicios = CrearServicios(reloj);
        await CrearAdministradorAsync(servicios);

        Guid correoId;
        using (var alcance = servicios.CreateScope())
        {
            var bandeja = alcance.ServiceProvider.GetRequiredService<ServicioBandejaCorreo>();
            var primero = await bandeja.EncolarRecuperacionAsync(
                "destinatario@prueba.local", "Destinatario de prueba", "token-sensible-no-persistir-plano", Guid.CreateVersion7(), CancellationToken.None);
            var segundo = await bandeja.EncolarAsync(
                TipoPlantillaCorreo.RecuperacionClave,
                "destinatario@prueba.local",
                new Dictionary<string, string> { ["enlace"] = "http://local/inutil" },
                primero.ClaveIdempotencia,
                CancellationToken.None);
            Assert.Same(primero, segundo);
            Assert.DoesNotContain("token-sensible", primero.ContenidoProtegido, StringComparison.Ordinal);
            await alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>().SaveChangesAsync();
            correoId = primero.Id;
        }

        var proveedor = servicios.GetRequiredService<ProveedorCorreoPrueba>();
        proveedor.FallosPendientes = 2;
        using (var alcance = servicios.CreateScope())
            Assert.Equal(1, await alcance.ServiceProvider.GetRequiredService<ProcesadorCorreo>().ProcesarLoteAsync(CancellationToken.None));
        reloj.Avanzar(TimeSpan.FromSeconds(2));
        using (var alcance = servicios.CreateScope())
            Assert.Equal(1, await alcance.ServiceProvider.GetRequiredService<ProcesadorCorreo>().ProcesarLoteAsync(CancellationToken.None));

        using (var alcance = servicios.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var fallido = await db.CorreosSalida.SingleAsync(x => x.Id == correoId);
            Assert.Equal(EstadoCorreoSalida.Fallido, fallido.Estado);
            Assert.Equal(2, fallido.Intentos);
            Assert.Equal(nameof(InvalidOperationException), fallido.UltimoError);
            Assert.Single(await db.NotificacionesCorreoFallido.Where(x => x.CorreoSalidaId == correoId).ToListAsync());
            Assert.Single(await db.NotificacionesInternas.Where(x => x.Evento == "CORREO_FALLIDO" && x.EntidadId == correoId.ToString()).ToListAsync());
            fallido.SolicitarReintentoManual(reloj.GetUtcNow().UtcDateTime);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            var reintentado = await db.CorreosSalida.AsNoTracking().SingleAsync(x => x.Id == correoId);
            Assert.Equal(EstadoCorreoSalida.Pendiente, reintentado.Estado);
            Assert.True(reintentado.ProximoIntentoEn <= reloj.GetUtcNow().UtcDateTime);
        }

        using (var alcance = servicios.CreateScope())
            Assert.Equal(1, await alcance.ServiceProvider.GetRequiredService<ProcesadorCorreo>().ProcesarLoteAsync(CancellationToken.None));
        await using var verificacion = fixture.CrearContexto();
        var enviado = await verificacion.CorreosSalida.SingleAsync(x => x.Id == correoId);
        Assert.Equal(EstadoCorreoSalida.Enviado, enviado.Estado);
        Assert.Equal(1, enviado.Intentos);
        Assert.Equal($"prueba-{correoId:N}", enviado.IdProveedor);
        Assert.Equal(3, proveedor.Llamadas);
    }

    private ServiceProvider CrearServicios(TimeProvider reloj)
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:AssayLab"] = fixture.Conexion,
            ["Identidad:Recuperacion:BaseUrl"] = "http://127.0.0.1:4600/restablecer-clave",
            ["Correo:Worker:MaximoIntentos"] = "2",
            ["Correo:Worker:SegundosReintentoInicial"] = "1",
            ["Correo:Worker:SegundosReintentoMaximo"] = "1",
            ["Correo:Worker:SegundosLease"] = "10",
        }).Build();
        var servicios = new ServiceCollection();
        servicios.AddSingleton<IConfiguration>(configuracion);
        servicios.AddSingleton(reloj);
        servicios.AddSingleton<TimeProvider>(reloj);
        servicios.AddDbContext<AssayLabDbContext>(opciones => opciones
            .UsarPostgreSqlAssayLab(fixture.Conexion)
            .AddInterceptors(new FechasUtcInterceptor(reloj)));
        servicios.AgregarIdentidad();
        servicios.AddSingleton<IContextoAuditoria>(ContextoAuditoriaPrueba.Vacio);
        servicios.AddScoped<IAuditoria, AuditoriaEf>();
        servicios.AddScoped<ServicioBandejaCorreo>();
        servicios.AddScoped<ServicioNotificaciones>();
        servicios.AddScoped<ProcesadorCorreo>();
        servicios.AddScoped<AssayLab.Api.Documentos.ServicioArchivosDocumento>();
        servicios.AddSingleton<IGeneradorPdfCotizacion, AssayLab.Infrastructure.Documentos.GeneradorPdfCotizacionQuest>();
        servicios.AddSingleton<IGeneradorPdfOrdenTrabajo, AssayLab.Infrastructure.Documentos.GeneradorPdfOrdenTrabajoQuest>();
        servicios.AddSingleton<IGeneradorPdfInformeResultados, AssayLab.Infrastructure.Documentos.GeneradorPdfInformeResultadosQuest>();
        servicios.AddSingleton<IGeneradorPdfSolicitud, AssayLab.Infrastructure.Documentos.GeneradorPdfSolicitudQuest>();
        servicios.AddSingleton<IAlmacenamientoArchivos, AlmacenamientoArchivosPrueba>();
        servicios.AddSingleton<ProveedorCorreoPrueba>();
        servicios.AddSingleton<IProveedorCorreo>(sp => sp.GetRequiredService<ProveedorCorreoPrueba>());
        return servicios.BuildServiceProvider();
    }

    private static async Task CrearAdministradorAsync(IServiceProvider servicios)
    {
        using var alcance = servicios.CreateScope();
        var roles = alcance.ServiceProvider.GetRequiredService<RoleManager<RolAssayLab>>();
        if (!await roles.RoleExistsAsync("ADMIN"))
            Assert.True((await roles.CreateAsync(new RolAssayLab("ADMIN"))).Succeeded);
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var admin = new UsuarioAssayLab
        {
            Id = Guid.CreateVersion7(),
            UserName = $"correo-admin-{Guid.NewGuid():N}@prueba.local",
            Email = $"correo-admin-{Guid.NewGuid():N}@prueba.local",
            Nombre = "Administración de prueba",
            EmailConfirmed = true,
        };
        admin.UserName = admin.Email;
        Assert.True((await usuarios.CreateAsync(admin, "CorreoPrueba!2026")).Succeeded);
        Assert.True((await usuarios.AddToRoleAsync(admin, "ADMIN")).Succeeded);
    }

    private sealed class ProveedorCorreoPrueba : IProveedorCorreo
    {
        public int FallosPendientes { get; set; }
        public int Llamadas { get; private set; }

        public Task<ResultadoEnvioCorreo> EnviarAsync(CorreoPreparado correo, CancellationToken cancellationToken)
        {
            Llamadas++;
            if (FallosPendientes-- > 0) throw new InvalidOperationException("Fallo sintético cuyo texto no debe persistirse.");
            return Task.FromResult(new ResultadoEnvioCorreo($"prueba-{correo.CorreoId:N}"));
        }
    }

    private sealed class AlmacenamientoArchivosPrueba : IAlmacenamientoArchivos
    {
        public Task GuardarAsync(string rutaRelativa, ReadOnlyMemory<byte> contenido, CancellationToken cancellationToken) =>
            throw new NotSupportedException("Esta prueba no almacena adjuntos.");

        public Task<byte[]> LeerAsync(string rutaRelativa, CancellationToken cancellationToken) =>
            throw new FileNotFoundException("La prueba no registró adjuntos.", rutaRelativa);

        public Task EliminarSiExisteAsync(string rutaRelativa, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class RelojPrueba(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
        public void Avanzar(TimeSpan tiempo) => ahora = ahora.Add(tiempo);
    }
}
