using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

var configuracion = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables()
    .Build();
var servicios = new ServiceCollection();
servicios.AddSingleton<IConfiguration>(configuracion);
servicios.AddLogging();
servicios.AgregarPersistencia();
servicios.AgregarIdentidad();
servicios.AgregarProteccionDatos(configuracion);

await using var proveedor = servicios.BuildServiceProvider(validateScopes: true);
await using var alcance = proveedor.CreateAsyncScope();
var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
if ((await db.Database.GetPendingMigrationsAsync()).Any())
    throw new InvalidOperationException("Existen migraciones pendientes. Ejecute AssayLab.DatabaseMigrator antes de aprovisionar datos.");

var accion = args.FirstOrDefault();
if (accion is "documentos-importar")
{
    var parametrosImportacion = ArgumentosImportacion.Parsear(args);
    var resultado = await ImportadorDocumentosReferencia.ImportarAsync(
        parametrosImportacion.Zip,
        parametrosImportacion.CreadorEmail,
        configuracion,
        alcance.ServiceProvider,
        CancellationToken.None);
    Console.WriteLine($"Documentos de referencia procesados: {resultado.Procesados}. Creados: {resultado.Creados}. Ya existentes: {resultado.Omitidos}.");
    return;
}

if (accion is not "admin-crear")
    throw new InvalidOperationException("Uso: admin-crear --email correo --nombre nombre | documentos-importar --zip ruta --creador-email correo");

var parametros = Argumentos.Parsear(args);
var clave = Environment.GetEnvironmentVariable("ASSAYLAB_ADMIN_PASSWORD");
if (string.IsNullOrWhiteSpace(clave))
    throw new InvalidOperationException("Defina ASSAYLAB_ADMIN_PASSWORD solo para este proceso. La clave no se acepta como argumento ni se imprime.");

await SemillaIdentidad.AplicarRolesAsync(proveedor);
var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
if (await usuarios.FindByEmailAsync(parametros.Email) is not null)
    throw new InvalidOperationException("El usuario ya existe. El aprovisionador nunca reemplaza ni restablece claves existentes.");

var usuario = new UsuarioAssayLab
{
    Id = Guid.CreateVersion7(),
    UserName = parametros.Email,
    Email = parametros.Email,
    EmailConfirmed = true,
    Nombre = parametros.Nombre,
    LockoutEnabled = true,
    RequiereCambioClave = true,
};
var creado = await usuarios.CreateAsync(usuario, clave);
if (!creado.Succeeded)
    throw new InvalidOperationException(string.Join("; ", creado.Errors.Select(error => error.Description)));

var asignado = await usuarios.AddToRoleAsync(usuario, "ADMIN");
if (!asignado.Succeeded)
    throw new InvalidOperationException(string.Join("; ", asignado.Errors.Select(error => error.Description)));

Console.WriteLine($"Administrador aprovisionado: {parametros.Email}. Debe cambiar la clave en el primer acceso.");

file sealed record Argumentos(string Accion, string Email, string Nombre)
{
    public static Argumentos Parsear(string[] args)
    {
        if (args.Length == 0) return new(string.Empty, string.Empty, string.Empty);
        var valores = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var indice = 1; indice < args.Length - 1; indice += 2)
            valores[args[indice]] = args[indice + 1];

        if (!valores.TryGetValue("--email", out var email) || string.IsNullOrWhiteSpace(email))
            throw new InvalidOperationException("El argumento --email es obligatorio.");
        if (!valores.TryGetValue("--nombre", out var nombre) || string.IsNullOrWhiteSpace(nombre))
            throw new InvalidOperationException("El argumento --nombre es obligatorio.");
        return new(args[0], email.Trim(), nombre.Trim());
    }
}
