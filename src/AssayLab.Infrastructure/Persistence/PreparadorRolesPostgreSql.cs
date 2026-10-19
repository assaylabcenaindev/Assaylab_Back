using Npgsql;

namespace AssayLab.Infrastructure.Persistence;

public static class PreparadorRolesPostgreSql
{
    public static async Task VerificarConexionAsync(
        string conexionAdministrativa,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(conexionAdministrativa);
        await using var conexion = new NpgsqlConnection(conexionAdministrativa);
        await conexion.OpenAsync(cancellationToken);
        await using var comando = new NpgsqlCommand("SELECT 1;", conexion);
        await comando.ExecuteScalarAsync(cancellationToken);
    }

    public static async Task AplicarAsync(
        string conexionAdministrativa,
        string claveMigrador,
        string claveAplicacion,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(conexionAdministrativa);
        ArgumentException.ThrowIfNullOrWhiteSpace(claveMigrador);
        ArgumentException.ThrowIfNullOrWhiteSpace(claveAplicacion);
        if (claveMigrador == claveAplicacion)
            throw new InvalidOperationException("Las claves del migrador y de la aplicacion deben ser diferentes.");

        await using var conexion = new NpgsqlConnection(conexionAdministrativa);
        await conexion.OpenAsync(cancellationToken);
        await using var transaccion = await conexion.BeginTransactionAsync(cancellationToken);
        await EjecutarAsync(conexion, "SELECT pg_advisory_xact_lock(4193872008);", cancellationToken);

        await EjecutarAsync(conexion, """
            DO $$ BEGIN
                IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'assaylab_owner') THEN
                    CREATE ROLE assaylab_owner NOLOGIN;
                END IF;
                IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'assaylab_migrator') THEN
                    CREATE ROLE assaylab_migrator LOGIN;
                END IF;
                IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'assaylab_app') THEN
                    CREATE ROLE assaylab_app LOGIN;
                END IF;
            END $$;
            """, cancellationToken);

        await EjecutarConParametrosAsync(conexion,
            "SELECT set_config('assaylab.clave_migrador', @clave_migrador, true), set_config('assaylab.clave_aplicacion', @clave_aplicacion, true);",
            [("clave_migrador", claveMigrador), ("clave_aplicacion", claveAplicacion)], cancellationToken);
        await EjecutarAsync(conexion, """
            DO $$ BEGIN
                EXECUTE format('ALTER ROLE assaylab_migrator PASSWORD %L', current_setting('assaylab.clave_migrador'));
                EXECUTE format('ALTER ROLE assaylab_app PASSWORD %L', current_setting('assaylab.clave_aplicacion'));
                EXECUTE format('GRANT assaylab_owner TO %I', current_user);
            END $$;
            """, cancellationToken);
        await EjecutarAsync(conexion, "GRANT assaylab_owner TO assaylab_migrator;", cancellationToken);
        await EjecutarAsync(conexion, """
            DO $$ BEGIN
                EXECUTE format('GRANT CONNECT, CREATE ON DATABASE %I TO assaylab_owner', current_database());
                EXECUTE format('GRANT CONNECT ON DATABASE %I TO assaylab_migrator, assaylab_app', current_database());
            END $$;
            """, cancellationToken);
        await EjecutarAsync(conexion, "SET LOCAL ROLE assaylab_owner;", cancellationToken);
        await EjecutarAsync(conexion, "CREATE SCHEMA IF NOT EXISTS assaylab AUTHORIZATION assaylab_owner; ALTER SCHEMA assaylab OWNER TO assaylab_owner;", cancellationToken);

        foreach (var objeto in await ListarObjetosAsync(conexion, "r", cancellationToken))
            await EjecutarAsync(conexion, $"ALTER TABLE assaylab.{Citar(objeto)} OWNER TO assaylab_owner;", cancellationToken);
        foreach (var objeto in await ListarObjetosAsync(conexion, "S", cancellationToken))
            await EjecutarAsync(conexion, $"ALTER SEQUENCE assaylab.{Citar(objeto)} OWNER TO assaylab_owner;", cancellationToken);

        await EjecutarAsync(conexion, """
            GRANT USAGE ON SCHEMA assaylab TO assaylab_app;
            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA assaylab TO assaylab_app;
            GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA assaylab TO assaylab_app;
            ALTER DEFAULT PRIVILEGES FOR ROLE assaylab_owner IN SCHEMA assaylab
                GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO assaylab_app;
            ALTER DEFAULT PRIVILEGES FOR ROLE assaylab_owner IN SCHEMA assaylab
                GRANT USAGE, SELECT ON SEQUENCES TO assaylab_app;
            """, cancellationToken);

        if (await ExisteTablaAsync(conexion, "auditoria_evento", cancellationToken))
            await EjecutarAsync(conexion, "REVOKE UPDATE, DELETE, TRUNCATE ON assaylab.auditoria_evento FROM assaylab_app;", cancellationToken);

        await transaccion.CommitAsync(cancellationToken);
    }

    private static async Task<IReadOnlyCollection<string>> ListarObjetosAsync(NpgsqlConnection conexion, string tipo, CancellationToken cancellationToken)
    {
        await using var comando = new NpgsqlCommand("SELECT c.relname FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='assaylab' AND c.relkind=@tipo;", conexion);
        comando.Parameters.AddWithValue("tipo", tipo);
        var resultado = new List<string>();
        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        while (await lector.ReadAsync(cancellationToken)) resultado.Add(lector.GetString(0));
        return resultado;
    }

    private static async Task<bool> ExisteTablaAsync(NpgsqlConnection conexion, string tabla, CancellationToken cancellationToken)
    {
        await using var comando = new NpgsqlCommand("SELECT to_regclass(@nombre) IS NOT NULL;", conexion);
        comando.Parameters.AddWithValue("nombre", $"assaylab.{tabla}");
        return (bool)(await comando.ExecuteScalarAsync(cancellationToken) ?? false);
    }

    private static string Citar(string identificador) => $"\"{identificador.Replace("\"", "\"\"")}\"";

    private static async Task EjecutarAsync(NpgsqlConnection conexion, string sql, CancellationToken cancellationToken)
    {
        await using var comando = new NpgsqlCommand(sql, conexion);
        await comando.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task EjecutarConParametrosAsync(
        NpgsqlConnection conexion,
        string sql,
        IReadOnlyCollection<(string Nombre, string Valor)> parametros,
        CancellationToken cancellationToken)
    {
        await using var comando = new NpgsqlCommand(sql, conexion);
        foreach (var (nombre, valor) in parametros) comando.Parameters.AddWithValue(nombre, valor);
        await comando.ExecuteNonQueryAsync(cancellationToken);
    }
}
