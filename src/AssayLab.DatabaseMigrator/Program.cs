using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

var configuracion = new ConfigurationBuilder()
    .AddEnvironmentVariables()
    .AddCommandLine(args)
    .Build();

var conexion = configuracion.GetConnectionString("AssayLab");
if (string.IsNullOrWhiteSpace(conexion))
    throw new InvalidOperationException("Defina ConnectionStrings__AssayLab antes de ejecutar el migrador.");

if (args.FirstOrDefault() == "conexion-verificar")
{
    await PreparadorRolesPostgreSql.VerificarConexionAsync(conexion);
    Console.WriteLine("Conexion PostgreSQL verificada. La clave no se imprimio.");
    return;
}

if (args.FirstOrDefault() == "conexion-esperar")
{
    await PreparadorRolesPostgreSql.EsperarConexionAsync(conexion);
    Console.WriteLine("Conexion PostgreSQL disponible despues de la propagacion de credenciales.");
    return;
}

if (args.FirstOrDefault() == "migracion-verificar")
{
    var migracionId = args.ElementAtOrDefault(1);
    if (string.IsNullOrWhiteSpace(migracionId)
        || !System.Text.RegularExpressions.Regex.IsMatch(migracionId, "^[0-9]{14}_[A-Za-z0-9_]+$"))
        throw new InvalidOperationException("Indique un identificador de migración válido.");

    await using var conexionDb = new NpgsqlConnection(conexion);
    await conexionDb.OpenAsync();
    await using var comando = conexionDb.CreateCommand();
    comando.CommandText = """
        SELECT EXISTS (
            SELECT 1
            FROM assaylab."__EFMigrationsHistory"
            WHERE "MigrationId" = @migracion_id
        );
        """;
    comando.Parameters.AddWithValue("migracion_id", migracionId);
    var aplicada = (bool)(await comando.ExecuteScalarAsync() ?? false);
    Console.WriteLine(aplicada ? "Migracion aplicada." : "Migracion pendiente.");
    Environment.ExitCode = aplicada ? 0 : 2;
    return;
}

if (args.FirstOrDefault() == "variantes-formula-verificar")
{
    await using var conexionDb = new NpgsqlConnection(conexion);
    await conexionDb.OpenAsync();
    await using var comando = conexionDb.CreateCommand();
    comando.CommandText = """
        WITH clasificadas AS (
            SELECT
                f.analisis_id,
                f.variante_id,
                NOT EXISTS (
                    SELECT 1
                    FROM assaylab.formula_variable v
                    WHERE v.formula_version_id = f.id
                ) AS es_valor_constante
            FROM assaylab.formula_version f
        )
        SELECT COUNT(*)
        FROM (
            SELECT analisis_id, variante_id
            FROM clasificadas
            GROUP BY analisis_id, variante_id
            HAVING COUNT(DISTINCT es_valor_constante) > 1
        ) mezcladas;
        """;
    var mezcladas = Convert.ToInt64(await comando.ExecuteScalarAsync());
    Console.WriteLine(mezcladas == 0
        ? "Variantes de formula separadas correctamente."
        : $"Se detectaron {mezcladas} variantes con historiales mezclados.");
    Environment.ExitCode = mezcladas == 0 ? 0 : 3;
    return;
}

if (args.FirstOrDefault() == "roles-preparar")
{
    var claveMigrador = Environment.GetEnvironmentVariable("ASSAYLAB_MIGRATOR_PASSWORD");
    var claveAplicacion = Environment.GetEnvironmentVariable("ASSAYLAB_APP_PASSWORD");
    if (string.IsNullOrWhiteSpace(claveMigrador) || string.IsNullOrWhiteSpace(claveAplicacion))
        throw new InvalidOperationException("Defina ASSAYLAB_MIGRATOR_PASSWORD y ASSAYLAB_APP_PASSWORD solo para este proceso.");
    await PreparadorRolesPostgreSql.AplicarAsync(conexion, claveMigrador, claveAplicacion);
    Console.WriteLine("Roles PostgreSQL preparados. Las claves no se imprimieron.");
    return;
}

if (args.FirstOrDefault() == "propiedad-normalizar")
{
    await PreparadorRolesPostgreSql.NormalizarObjetosPropiosAsync(conexion);
    Console.WriteLine("Propiedad de objetos del migrador normalizada. No se alteraron otros esquemas.");
    return;
}

if (args.FirstOrDefault() == "permisos-finalizar")
{
    await PreparadorRolesPostgreSql.FinalizarPermisosAsync(conexion);
    Console.WriteLine("Permisos PostgreSQL finales aplicados sin rotar credenciales.");
    return;
}

if (args.FirstOrDefault() == "roles-sin-migrar")
{
    var serviciosRoles = new ServiceCollection();
    serviciosRoles.AddSingleton<IConfiguration>(configuracion);
    serviciosRoles.AddLogging();
    serviciosRoles.AgregarPersistencia();
    serviciosRoles.AgregarIdentidad();
    serviciosRoles.AgregarProteccionDatos(configuracion);
    await using var proveedorRoles = serviciosRoles.BuildServiceProvider(validateScopes: true);
    await SemillaIdentidad.AplicarRolesAsync(proveedorRoles);
    Console.WriteLine("Roles de identidad sincronizados sin ejecutar migraciones.");
    return;
}

var servicios = new ServiceCollection();
servicios.AddSingleton<IConfiguration>(configuracion);
servicios.AddLogging();
servicios.AgregarPersistencia();
servicios.AgregarIdentidad();
servicios.AgregarProteccionDatos(configuracion);

await using var proveedor = servicios.BuildServiceProvider(validateScopes: true);
await using (var alcance = proveedor.CreateAsyncScope())
{
    var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
    await NormalizadorHistorialMigraciones.MigrarAsync(db);
}

if (args.FirstOrDefault() != "migraciones-sin-roles")
{
    await SemillaIdentidad.AplicarRolesAsync(proveedor);
    Console.WriteLine("Migraciones y roles aplicados correctamente.");
}
else
{
    Console.WriteLine("Migraciones aplicadas. Sincronice los roles tras finalizar los permisos.");
}
