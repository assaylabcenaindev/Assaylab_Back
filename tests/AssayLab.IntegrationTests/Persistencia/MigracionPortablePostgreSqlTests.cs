using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AssayLab.IntegrationTests.Persistencia;

[Trait("Categoria", "PostgreSQL")]
public sealed class MigracionPortablePostgreSqlTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task HistorialLegacyEnPublic_SeMueveAAssayLabSinPerderMigraciones()
    {
        var opcionesLegacy = new DbContextOptionsBuilder<AssayLabDbContext>()
            .UseNpgsql(fixture.Conexion, postgres => postgres.SetPostgresVersion(17, 0))
            .AddInterceptors(new FechasUtcInterceptor(TimeProvider.System))
            .Options;
        await using (var legacy = new AssayLabDbContext(opcionesLegacy))
            await legacy.Database.MigrateAsync();

        await using var contextoPortable = fixture.CrearContexto();
        await NormalizadorHistorialMigraciones.MigrarAsync(contextoPortable);

        await using var conexion = new NpgsqlConnection(fixture.Conexion);
        await conexion.OpenAsync();
        Assert.False(await ExisteAsync(conexion, "public.\"__EFMigrationsHistory\""));
        Assert.True(await ExisteAsync(conexion, "assaylab.\"__EFMigrationsHistory\""));
        Assert.Empty(await contextoPortable.Database.GetPendingMigrationsAsync());
    }

    private static async Task<bool> ExisteAsync(NpgsqlConnection conexion, string nombre)
    {
        await using var comando = new NpgsqlCommand("SELECT to_regclass(@nombre) IS NOT NULL;", conexion);
        comando.Parameters.AddWithValue("nombre", nombre);
        return (bool)(await comando.ExecuteScalarAsync() ?? false);
    }
}
