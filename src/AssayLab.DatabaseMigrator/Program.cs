using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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

await SemillaIdentidad.AplicarRolesAsync(proveedor);
Console.WriteLine("Migraciones y roles aplicados correctamente.");
