using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Common;
using AssayLab.Infrastructure.Auditoria;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.IntegrationTests.Auditoria;

[Trait("Categoria", "PostgreSQL")]
public sealed class AuditoriaPostgreSqlTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task EntidadAuditable_CreaEventoConAntesDespuesYContextoSinCamposSensibles()
    {
        var contextoActual = new ContextoAuditoriaPrueba(
            Guid.CreateVersion7(), "SECRETARIA", "203.0.113.7", "correlacion-auditoria");
        await using var contexto = CrearContextoAuditable(contextoActual);
        await PrepararBaseAsync(contexto);

        var registro = new RegistroAuditablePrueba { Nombre = "Muestra sintética", PasswordHash = "no-debe-registrarse" };
        contexto.Registros.Add(registro);
        await contexto.SaveChangesAsync();

        var eventoCreacion = await contexto.AuditoriaEventos.SingleAsync(
            evento => evento.EntidadId == registro.Id.ToString());
        Assert.Equal("CREACION", eventoCreacion.Accion);
        Assert.Equal("OK", eventoCreacion.Resultado);
        Assert.Equal(nameof(RegistroAuditablePrueba), eventoCreacion.TipoEntidad);
        Assert.Equal(registro.Id.ToString(), eventoCreacion.EntidadId);
        Assert.Equal(contextoActual.UsuarioId, eventoCreacion.ActorId);
        Assert.Equal(contextoActual.Rol, eventoCreacion.Rol);
        Assert.Equal(contextoActual.DireccionIp, eventoCreacion.DireccionIp);
        Assert.Equal(contextoActual.IdCorrelacion, eventoCreacion.IdCorrelacion);
        Assert.Null(eventoCreacion.AntesJson);

        using var despues = JsonDocument.Parse(eventoCreacion.DespuesJson!);
        Assert.Equal("Muestra sintética", despues.RootElement.GetProperty("nombre").GetString());
        Assert.False(despues.RootElement.TryGetProperty("passwordHash", out _));

        registro.Nombre = "Muestra corregida";
        await contexto.SaveChangesAsync();

        var eventoModificacion = await contexto.AuditoriaEventos
            .Where(evento => evento.EntidadId == registro.Id.ToString())
            .OrderBy(evento => evento.OcurridoEn)
            .LastAsync();
        Assert.Equal("MODIFICACION", eventoModificacion.Accion);
        using var antes = JsonDocument.Parse(eventoModificacion.AntesJson!);
        using var despuesModificacion = JsonDocument.Parse(eventoModificacion.DespuesJson!);
        Assert.Equal("Muestra sintética", antes.RootElement.GetProperty("nombre").GetString());
        Assert.Equal("Muestra corregida", despuesModificacion.RootElement.GetProperty("nombre").GetString());
        Assert.False(antes.RootElement.TryGetProperty("passwordHash", out _));
        Assert.False(despuesModificacion.RootElement.TryGetProperty("passwordHash", out _));
    }

    [Fact]
    public async Task ServicioAuditoria_RegistraEventoDeNegocioEnElMismoContexto()
    {
        await using var contexto = CrearContextoAuditable(ContextoAuditoriaPrueba.Vacio);
        await PrepararBaseAsync(contexto);
        var auditoria = new AuditoriaEf(contexto, ContextoAuditoriaPrueba.Vacio, TimeProvider.System);

        auditoria.Registrar(new EventoAuditoriaNegocio(
            "Cotizacion",
            "proceso-prueba",
            "EMISION",
            "OK",
            null,
            "{\"version\":\"V1\"}"));
        await contexto.SaveChangesAsync();

        var evento = await contexto.AuditoriaEventos.SingleAsync(evento => evento.Accion == "EMISION");
        Assert.Equal("Cotizacion", evento.TipoEntidad);
        Assert.Equal("proceso-prueba", evento.EntidadId);
        Assert.Equal("{\"version\":\"V1\"}", evento.DespuesJson);
    }

    [Fact]
    public void ServicioAuditoria_ConCampoSensible_RechazaElEventoAntesDePersistir()
    {
        using var contexto = CrearContextoAuditable(ContextoAuditoriaPrueba.Vacio);
        var auditoria = new AuditoriaEf(contexto, ContextoAuditoriaPrueba.Vacio, TimeProvider.System);

        var excepcion = Assert.Throws<ArgumentException>(() => auditoria.Registrar(new EventoAuditoriaNegocio(
            "Cotizacion",
            "proceso-prueba",
            "EMISION",
            "OK",
            null,
            "{\"refreshToken\":\"valor-prohibido\"}")));

        Assert.Equal("DespuesJson", excepcion.ParamName);
        Assert.Empty(contexto.ChangeTracker.Entries());
    }

    [Fact]
    public async Task FalloAlInsertarAuditoria_RevierteLaTransaccionDeLaEntidadAuditada()
    {
        await using var contexto = CrearContextoAuditable(ContextoAuditoriaPrueba.Vacio);
        await PrepararBaseAsync(contexto);
        await contexto.Database.ExecuteSqlRawAsync("""
            CREATE OR REPLACE FUNCTION assaylab.rechazar_evento_auditoria()
            RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                RAISE EXCEPTION 'fallo intencional de auditoria';
            END;
            $$;
            CREATE TRIGGER rechazar_evento_auditoria
            BEFORE INSERT ON assaylab.auditoria_evento
            FOR EACH ROW EXECUTE FUNCTION assaylab.rechazar_evento_auditoria();
            """);

        try
        {
            contexto.Registros.Add(new RegistroAuditablePrueba { Nombre = "No debe persistir" });
            await Assert.ThrowsAnyAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
        }
        finally
        {
            await contexto.Database.ExecuteSqlRawAsync(
                "DROP TRIGGER IF EXISTS rechazar_evento_auditoria ON assaylab.auditoria_evento;");
            await contexto.Database.ExecuteSqlRawAsync("DROP FUNCTION IF EXISTS assaylab.rechazar_evento_auditoria();");
        }

        await using var comprobacion = CrearContextoAuditable(ContextoAuditoriaPrueba.Vacio);
        Assert.DoesNotContain(await comprobacion.Registros.ToListAsync(), registro => registro.Nombre == "No debe persistir");
    }

    private async Task PrepararBaseAsync(ContextoAuditablePrueba contexto)
    {
        await using var migrador = fixture.CrearContexto();
        await migrador.Database.MigrateAsync();
        await contexto.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS assaylab.registro_auditable_prueba (
                id uuid PRIMARY KEY,
                created_at timestamp with time zone NOT NULL,
                updated_at timestamp with time zone NOT NULL,
                nombre varchar(120) NOT NULL,
                password_hash varchar(300) NULL);
            """);
    }

    private ContextoAuditablePrueba CrearContextoAuditable(IContextoAuditoria contextoActual) => new(
        new DbContextOptionsBuilder<ContextoAuditablePrueba>()
            .UseNpgsql(fixture.Conexion, postgres => postgres.SetPostgresVersion(17, 0))
            .AddInterceptors(
                new FechasUtcInterceptor(TimeProvider.System),
                new AuditoriaInterceptor(contextoActual, TimeProvider.System))
            .Options);
}

[Auditable]
public sealed class RegistroAuditablePrueba : Entidad
{
    public string Nombre { get; set; } = string.Empty;

    public string? PasswordHash { get; set; }
}

public sealed class ContextoAuditablePrueba(DbContextOptions<ContextoAuditablePrueba> opciones)
    : AssayLabDbContext(opciones)
{
    public DbSet<RegistroAuditablePrueba> Registros => Set<RegistroAuditablePrueba>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RegistroAuditablePrueba>().ToTable(nameof(RegistroAuditablePrueba));
        modelBuilder.Entity<RegistroAuditablePrueba>().Property(registro => registro.Nombre).HasMaxLength(120);
        base.OnModelCreating(modelBuilder);
    }
}

public sealed record ContextoAuditoriaPrueba(
    Guid? UsuarioId,
    string? Rol,
    string? DireccionIp,
    string? IdCorrelacion) : IContextoAuditoria
{
    public static ContextoAuditoriaPrueba Vacio { get; } = new(null, null, null, null);
}
