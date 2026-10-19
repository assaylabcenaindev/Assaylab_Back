using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AssayLab.IntegrationTests.Persistencia;

[Trait("Categoria", "PostgreSQL")]
public sealed class RolesPostgreSqlTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task RolesSeparados_MigranYRestringenAuditoria()
    {
        var claveMigrador = $"Mig-{Guid.NewGuid():N}!aA1";
        var claveAplicacion = $"App-{Guid.NewGuid():N}!aA1";
        await PreparadorRolesPostgreSql.AplicarAsync(fixture.Conexion, claveMigrador, claveAplicacion);

        var baseConexion = new NpgsqlConnectionStringBuilder(fixture.Conexion);
        var conexionMigrador = new NpgsqlConnectionStringBuilder(baseConexion.ConnectionString)
        {
            Username = "assaylab_migrator",
            Password = claveMigrador,
            Options = "-c role=assaylab_owner",
        }.ConnectionString;
        var opcionesMigrador = new DbContextOptionsBuilder<AssayLabDbContext>()
            .UsarPostgreSqlAssayLab(conexionMigrador).Options;
        await using (var db = new AssayLabDbContext(opcionesMigrador)) await db.Database.MigrateAsync();
        await PreparadorRolesPostgreSql.AplicarAsync(fixture.Conexion, claveMigrador, claveAplicacion);

        var conexionAplicacion = new NpgsqlConnectionStringBuilder(baseConexion.ConnectionString)
        {
            Username = "assaylab_app",
            Password = claveAplicacion,
        }.ConnectionString;
        await using (var app = new NpgsqlConnection(conexionAplicacion))
        {
            await app.OpenAsync();
            await using var historial = new NpgsqlCommand("SELECT COUNT(*) FROM assaylab.\"__EFMigrationsHistory\";", app);
            Assert.True((long)(await historial.ExecuteScalarAsync() ?? -1L) > 0);
            await using var lectura = new NpgsqlCommand("SELECT COUNT(*) FROM assaylab.usuario;", app);
            Assert.True((long)(await lectura.ExecuteScalarAsync() ?? -1L) >= 0);
            await using var mutacionAuditoria = new NpgsqlCommand("UPDATE assaylab.auditoria_evento SET accion=accion WHERE false;", app);
            await Assert.ThrowsAsync<PostgresException>(() => mutacionAuditoria.ExecuteNonQueryAsync());
        }

        await using var migrador = new NpgsqlConnection(conexionMigrador);
        await migrador.OpenAsync();
        await using var rol = new NpgsqlCommand("SELECT current_user;", migrador);
        Assert.Equal("assaylab_owner", await rol.ExecuteScalarAsync());
        await using var permisoCrear = new NpgsqlCommand(
            "SELECT has_database_privilege(current_user, current_database(), 'CREATE');", migrador);
        Assert.True((bool)(await permisoCrear.ExecuteScalarAsync() ?? false));
    }
}
