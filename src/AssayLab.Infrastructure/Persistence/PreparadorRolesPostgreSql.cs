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

    public static async Task EsperarConexionAsync(
        string cadenaConexion,
        int intentos = 6,
        TimeSpan? intervalo = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cadenaConexion);
        if (intentos < 1) throw new ArgumentOutOfRangeException(nameof(intentos));
        var demora = intervalo ?? TimeSpan.FromSeconds(5);

        for (var intento = 1; intento <= intentos; intento++)
        {
            try
            {
                await VerificarConexionAsync(cadenaConexion, cancellationToken);
                return;
            }
            catch (PostgresException excepcion) when (excepcion.SqlState == PostgresErrorCodes.InvalidPassword && intento < intentos)
            {
                await Task.Delay(demora, cancellationToken);
            }
        }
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

        await AplicarPermisosAsync(conexion, cancellationToken);

        await transaccion.CommitAsync(cancellationToken);
    }

    public static async Task FinalizarPermisosAsync(
        string conexionAdministrativa,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(conexionAdministrativa);
        await using var conexion = new NpgsqlConnection(conexionAdministrativa);
        await conexion.OpenAsync(cancellationToken);
        await using var transaccion = await conexion.BeginTransactionAsync(cancellationToken);
        await EjecutarAsync(conexion, "SELECT pg_advisory_xact_lock(4193872008);", cancellationToken);
        await AplicarPermisosAsync(conexion, cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
    }

    public static async Task NormalizarObjetosPropiosAsync(
        string conexionMigrador,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(conexionMigrador);
        await using var conexion = new NpgsqlConnection(conexionMigrador);
        await conexion.OpenAsync(cancellationToken);

        await using var usuario = new NpgsqlCommand("SELECT current_user;", conexion);
        var rolActual = Convert.ToString(await usuario.ExecuteScalarAsync(cancellationToken));
        if (!string.Equals(rolActual, "assaylab_migrator", StringComparison.Ordinal))
            throw new InvalidOperationException("La normalizacion de propiedad debe ejecutarse como assaylab_migrator y sin Options=role.");

        await using var transaccion = await conexion.BeginTransactionAsync(cancellationToken);
        await EjecutarAsync(conexion, "SELECT pg_advisory_xact_lock(4193872008);", cancellationToken);
        await TransferirObjetosPropiosAsync(conexion, cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
    }

    private static async Task AplicarPermisosAsync(NpgsqlConnection conexion, CancellationToken cancellationToken)
    {
        // Una ejecución anterior puede haber creado objetos con el usuario administrativo.
        // Solo se transfieren los objetos que pertenecen a la sesión actual; nunca se
        // intentan alterar objetos administrados por Supabase u otros propietarios.
        await TransferirObjetosPropiosAsync(conexion, cancellationToken);
        await EjecutarAsync(conexion, "SET LOCAL ROLE assaylab_owner;", cancellationToken);
        await EjecutarAsync(conexion, "CREATE SCHEMA IF NOT EXISTS assaylab AUTHORIZATION assaylab_owner; ALTER SCHEMA assaylab OWNER TO assaylab_owner;", cancellationToken);

        await EjecutarAsync(conexion, "GRANT USAGE ON SCHEMA assaylab TO assaylab_app;", cancellationToken);
        foreach (var tabla in await ListarObjetosPropiosAsync(conexion, TipoObjeto.Tabla, cancellationToken))
            await EjecutarAsync(conexion, $"GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE assaylab.{Citar(tabla)} TO assaylab_app;", cancellationToken);
        foreach (var secuencia in await ListarObjetosPropiosAsync(conexion, TipoObjeto.Secuencia, cancellationToken))
            await EjecutarAsync(conexion, $"GRANT USAGE, SELECT ON SEQUENCE assaylab.{Citar(secuencia)} TO assaylab_app;", cancellationToken);

        await EjecutarAsync(conexion, """
            ALTER DEFAULT PRIVILEGES FOR ROLE assaylab_owner IN SCHEMA assaylab
                GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO assaylab_app;
            ALTER DEFAULT PRIVILEGES FOR ROLE assaylab_owner IN SCHEMA assaylab
                GRANT USAGE, SELECT ON SEQUENCES TO assaylab_app;
            """, cancellationToken);

        if (await ExisteTablaPropiaAsync(conexion, "auditoria_evento", cancellationToken))
            await EjecutarAsync(conexion, "REVOKE UPDATE, DELETE, TRUNCATE ON assaylab.auditoria_evento FROM assaylab_app;", cancellationToken);
    }

    private static async Task TransferirObjetosPropiosAsync(NpgsqlConnection conexion, CancellationToken cancellationToken)
    {
        foreach (var tabla in await ListarObjetosPropiosAsync(conexion, TipoObjeto.Tabla, cancellationToken))
            await EjecutarAsync(conexion, $"ALTER TABLE assaylab.{Citar(tabla)} OWNER TO assaylab_owner;", cancellationToken);
        foreach (var secuencia in await ListarObjetosPropiosAsync(conexion, TipoObjeto.Secuencia, cancellationToken))
            await EjecutarAsync(conexion, $"ALTER SEQUENCE assaylab.{Citar(secuencia)} OWNER TO assaylab_owner;", cancellationToken);
    }

    private static async Task<IReadOnlyCollection<string>> ListarObjetosPropiosAsync(
        NpgsqlConnection conexion,
        TipoObjeto tipo,
        CancellationToken cancellationToken)
    {
        var filtroTipo = tipo == TipoObjeto.Tabla ? "c.relkind IN ('r', 'p')" : "c.relkind = 'S'";
        await using var comando = new NpgsqlCommand($"""
            SELECT c.relname
            FROM pg_class c
            JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname = 'assaylab'
              AND {filtroTipo}
              AND pg_get_userbyid(c.relowner) = current_user
            ORDER BY c.relname;
            """, conexion);
        var resultado = new List<string>();
        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        while (await lector.ReadAsync(cancellationToken)) resultado.Add(lector.GetString(0));
        return resultado;
    }

    private static async Task<bool> ExisteTablaPropiaAsync(NpgsqlConnection conexion, string tabla, CancellationToken cancellationToken)
    {
        await using var comando = new NpgsqlCommand("""
            SELECT EXISTS (
                SELECT 1
                FROM pg_class c
                JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE n.nspname = 'assaylab'
                  AND c.relname = @tabla
                  AND c.relkind IN ('r', 'p')
                  AND pg_get_userbyid(c.relowner) = current_user);
            """, conexion);
        comando.Parameters.AddWithValue("tabla", tabla);
        return (bool)(await comando.ExecuteScalarAsync(cancellationToken) ?? false);
    }

    private enum TipoObjeto { Tabla, Secuencia }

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
