using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AssayLab.Infrastructure.Persistence;

public static class NormalizadorHistorialMigraciones
{
    private const long ClaveBloqueo = 4_193_872_007;

    public static async Task PrepararAsync(string conexion, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(conexion);
        await using var baseDatos = new NpgsqlConnection(conexion);
        await baseDatos.OpenAsync(cancellationToken);
        await using var transaccion = await baseDatos.BeginTransactionAsync(cancellationToken);

        await EjecutarAsync(baseDatos, $"SELECT pg_advisory_xact_lock({ClaveBloqueo});", cancellationToken);
        await EjecutarAsync(baseDatos, $"CREATE SCHEMA IF NOT EXISTS {ConfiguracionPostgreSql.Esquema};", cancellationToken);

        var historialPublico = await ExisteTablaAsync(baseDatos, "public", ConfiguracionPostgreSql.TablaHistorialMigraciones, cancellationToken);
        var historialAssayLab = await ExisteTablaAsync(baseDatos, ConfiguracionPostgreSql.Esquema, ConfiguracionPostgreSql.TablaHistorialMigraciones, cancellationToken);

        if (!historialPublico && !historialAssayLab)
        {
            var tablasNegocio = await ContarTablasNegocioAsync(baseDatos, cancellationToken);
            if (tablasNegocio > 0)
                throw new InvalidOperationException("La base contiene tablas en assaylab, pero no posee historial de migraciones. Se requiere conciliacion manual antes de continuar.");
        }
        else if (historialPublico && !historialAssayLab)
        {
            await EjecutarAsync(baseDatos,
                $"ALTER TABLE public.\"{ConfiguracionPostgreSql.TablaHistorialMigraciones}\" SET SCHEMA {ConfiguracionPostgreSql.Esquema};",
                cancellationToken);
        }
        else if (historialPublico && historialAssayLab)
        {
            var sonIguales = await HistoriasIgualesAsync(baseDatos, cancellationToken);
            if (!sonIguales)
                throw new InvalidOperationException("Los historiales de migraciones de public y assaylab son diferentes. Se cancelo la migracion para evitar perdida de trazabilidad.");

            await EjecutarAsync(baseDatos,
                $"DROP TABLE public.\"{ConfiguracionPostgreSql.TablaHistorialMigraciones}\";",
                cancellationToken);
        }

        await transaccion.CommitAsync(cancellationToken);
    }

    public static async Task MigrarAsync(AssayLabDbContext contexto, CancellationToken cancellationToken = default)
    {
        var conexion = contexto.Database.GetConnectionString()
            ?? throw new InvalidOperationException("No se configuro ConnectionStrings:AssayLab.");
        await PrepararAsync(conexion, cancellationToken);
        await contexto.Database.MigrateAsync(cancellationToken);
    }

    private static async Task<bool> ExisteTablaAsync(NpgsqlConnection conexion, string esquema, string tabla, CancellationToken cancellationToken)
    {
        await using var comando = new NpgsqlCommand("SELECT to_regclass(@nombre) IS NOT NULL;", conexion);
        comando.Parameters.AddWithValue("nombre", $"{esquema}.\"{tabla}\"");
        return (bool)(await comando.ExecuteScalarAsync(cancellationToken) ?? false);
    }

    private static async Task<long> ContarTablasNegocioAsync(NpgsqlConnection conexion, CancellationToken cancellationToken)
    {
        await using var comando = new NpgsqlCommand(
            "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = @esquema AND table_type = 'BASE TABLE';", conexion);
        comando.Parameters.AddWithValue("esquema", ConfiguracionPostgreSql.Esquema);
        return (long)(await comando.ExecuteScalarAsync(cancellationToken) ?? 0L);
    }

    private static async Task<bool> HistoriasIgualesAsync(NpgsqlConnection conexion, CancellationToken cancellationToken)
    {
        var sql = $"""
            SELECT NOT EXISTS (
                (SELECT \"MigrationId\", \"ProductVersion\" FROM public.\"{ConfiguracionPostgreSql.TablaHistorialMigraciones}\"
                 EXCEPT
                 SELECT \"MigrationId\", \"ProductVersion\" FROM {ConfiguracionPostgreSql.Esquema}.\"{ConfiguracionPostgreSql.TablaHistorialMigraciones}\")
                UNION ALL
                (SELECT \"MigrationId\", \"ProductVersion\" FROM {ConfiguracionPostgreSql.Esquema}.\"{ConfiguracionPostgreSql.TablaHistorialMigraciones}\"
                 EXCEPT
                 SELECT \"MigrationId\", \"ProductVersion\" FROM public.\"{ConfiguracionPostgreSql.TablaHistorialMigraciones}\")
            );
            """;
        await using var comando = new NpgsqlCommand(sql, conexion);
        return (bool)(await comando.ExecuteScalarAsync(cancellationToken) ?? false);
    }

    private static async Task EjecutarAsync(NpgsqlConnection conexion, string sql, CancellationToken cancellationToken)
    {
        await using var comando = new NpgsqlCommand(sql, conexion);
        await comando.ExecuteNonQueryAsync(cancellationToken);
    }
}
