using System.Security.Cryptography;
using AssayLab.Api.Catalogo;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Informes;
using AssayLab.Infrastructure.Documentos;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

var configuracion = new ConfigurationBuilder()
    .AddUserSecrets<ProvisioningSecretsMarker>(optional: true)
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
if (accion == "clientes-demo-crear")
{
    await SemillaIdentidad.AplicarRolesAsync(proveedor);
    var gestorClientes = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
    for (var numero = 1; numero <= 8; numero++)
    {
        var sufijo = numero == 1 ? string.Empty : numero.ToString();
        var email = $"cliente{sufijo}@assaylab.com";
        if (await gestorClientes.FindByEmailAsync(email) is not null)
        {
            Console.WriteLine($"{email}: ya existe; no se modificó su clave.");
            continue;
        }
        var claveCliente = Argumentos.LeerClave($"Clave inicial para {email}: ");
        var cuentaCliente = new UsuarioAssayLab
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Nombre = $"Cliente {numero}",
            LockoutEnabled = true,
            RequiereCambioClave = true,
        };
        var creadoCliente = await gestorClientes.CreateAsync(cuentaCliente, claveCliente);
        claveCliente = string.Empty;
        if (!creadoCliente.Succeeded)
            throw new InvalidOperationException($"{email}: {string.Join("; ", creadoCliente.Errors.Select(x => x.Description))}");
        var rolCliente = await gestorClientes.AddToRoleAsync(cuentaCliente, "CLIENTE");
        if (!rolCliente.Succeeded)
            throw new InvalidOperationException($"{email}: {string.Join("; ", rolCliente.Errors.Select(x => x.Description))}");
        Console.WriteLine($"{email}: cuenta CLIENTE creada; deberá cambiar la clave al ingresar.");
    }
    return;
}
if (accion == "estado-operativo")
{
    var informes = await db.InformesHistoricos.AsNoTracking()
        .OrderBy(x => x.NumeroOriginal)
        .Select(x => x.NumeroOriginal)
        .ToArrayAsync();
    var procesosHistoricos = await db.Solicitudes.AsNoTracking()
        .CountAsync(x => x.NumeroOfertaServicios != null && x.NumeroOfertaServicios.StartsWith("MIGRACION-HISTORICA:"));
    var gestorResumen = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
    var clientes = new List<string>();
    var cuentasResumen = await gestorResumen.Users.OrderBy(x => x.Email).ToListAsync();
    foreach (var cuentaResumen in cuentasResumen)
        if ((await gestorResumen.GetRolesAsync(cuentaResumen)).Contains("CLIENTE"))
            clientes.Add($"{cuentaResumen.Email}|{(cuentaResumen.LockoutEnd is null ? "activo" : "sin-acceso")}");
    Console.WriteLine($"Informes históricos: {informes.Length} ({string.Join(", ", informes)}).");
    Console.WriteLine($"Procesos históricos reconstruidos: {procesosHistoricos}.");
    Console.WriteLine($"Cuentas CLIENTE: {clientes.Count} ({string.Join(", ", clientes)}).");
    return;
}
if (accion == "usuario-deshabilitar")
{
    var email = Argumentos.Valor(args, "--email").Trim();
    var gestorDeshabilitacion = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
    var cuentaDeshabilitada = await gestorDeshabilitacion.FindByEmailAsync(email);
    if (cuentaDeshabilitada is null)
    {
        Console.WriteLine("La cuenta indicada no existe; no se modificó ningún histórico.");
        return;
    }
    cuentaDeshabilitada.LockoutEnd = DateTimeOffset.MaxValue;
    var actualizado = await gestorDeshabilitacion.UpdateAsync(cuentaDeshabilitada);
    if (!actualizado.Succeeded)
        throw new InvalidOperationException(string.Join("; ", actualizado.Errors.Select(x => x.Description)));
    var tokens = await db.TokensActualizacion.Where(x => x.UsuarioId == cuentaDeshabilitada.Id).ToListAsync();
    foreach (var token in tokens) token.Revocar(DateTime.UtcNow);
    await db.SaveChangesAsync();
    Console.WriteLine("Acceso deshabilitado y sesiones revocadas. Los clientes, procesos e informes permanecen intactos.");
    return;
}
if (accion == "informes-reservar-manual")
{
    var numeros = new[] { "4491-00-FQ1M1-S01", "4706-00-FQ1M1" };
    var encontrados = await db.InformesHistoricos.CountAsync(x => numeros.Contains(x.NumeroOriginal));
    Console.WriteLine($"Reservados para ingreso manual: {string.Join(", ", numeros)}. Originales inmutables conservados: {encontrados}; visibles en flujo histórico: {await db.InformesHistoricos.CountAsync() - encontrados}.");
    return;
}
if (accion == "catalogo-oficial-aplicar")
{
    var ruta = Argumentos.Valor(args, "--archivo");
    var contenido = await File.ReadAllBytesAsync(ruta);
    var vista = LectorListaAnalisisXlsx.Leer(contenido);
    var auditoria = alcance.ServiceProvider.GetRequiredService<IAuditoria>();
    var resultado = await EndpointsImportacionLista.AplicarAsync(vista, db, auditoria, CancellationToken.None);
    Console.WriteLine($"Catálogo oficial aplicado: {resultado.Filas} filas, {resultado.PreciosCargados} precios activos y {resultado.SinPrecio} pendientes.");
    return;
}
if (accion == "credenciales-informe-aplicar")
{
    var rutaFirma = Argumentos.Valor(args, "--firma");
    var rutaSello = Argumentos.Valor(args, "--sello");
    var contenidoFirma = await File.ReadAllBytesAsync(rutaFirma);
    var contenidoSello = await File.ReadAllBytesAsync(rutaSello);
    var tipoFirma = TipoImagen(contenidoFirma);
    var tipoSello = TipoImagen(contenidoSello);
    if (contenidoFirma.Length is 0 or > 2_000_000 || tipoFirma is null)
        throw new InvalidOperationException("La firma debe ser una imagen PNG o JPEG válida de hasta 2 MB.");
    if (contenidoSello.Length is 0 or > 2_000_000 || tipoSello is null)
        throw new InvalidOperationException("El sello debe ser una imagen PNG o JPEG válida de hasta 2 MB.");

    var gestorCredenciales = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
    var administradores = await gestorCredenciales.GetUsersInRoleAsync("ADMIN");
    var activos = administradores.Where(x => x.LockoutEnd is null || x.LockoutEnd <= DateTimeOffset.UtcNow).ToArray();
    if (activos.Length != 1)
        throw new InvalidOperationException("Debe existir exactamente una cuenta ADMIN activa para registrar las credenciales institucionales.");
    var administrador = activos[0];

    var directorioDocumentos = configuracion["Documentos:Directorio"];
    if (string.IsNullOrWhiteSpace(directorioDocumentos))
        directorioDocumentos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AssayLab", "archivos");
    IAlmacenamientoArchivos almacenamiento = new AlmacenamientoArchivosLocal(directorioDocumentos);
    var rutaRelativaFirma = $"firmas/{administrador.Id:N}/{Guid.CreateVersion7():N}{(tipoFirma == "image/png" ? ".png" : ".jpg")}";
    var rutaRelativaSello = $"sellos/{administrador.Id:N}/{Guid.CreateVersion7():N}{(tipoSello == "image/png" ? ".png" : ".jpg")}";
    await almacenamiento.GuardarAsync(rutaRelativaFirma, contenidoFirma, CancellationToken.None);
    await almacenamiento.GuardarAsync(rutaRelativaSello, contenidoSello, CancellationToken.None);
    try
    {
        await using var transaccion = await db.Database.BeginTransactionAsync();
        foreach (var anterior in await db.FirmasUsuario.Where(x => x.UsuarioId == administrador.Id && x.Activa).ToListAsync())
            anterior.Desactivar();
        foreach (var anterior in await db.SellosUsuario.Where(x => x.UsuarioId == administrador.Id && x.Activa).ToListAsync())
            anterior.Desactivar();
        db.FirmasUsuario.Add(new FirmaUsuario(
            administrador.Id, Path.GetFileName(rutaFirma), tipoFirma, rutaRelativaFirma,
            Convert.ToHexStringLower(SHA256.HashData(contenidoFirma)), contenidoFirma.LongLength));
        db.SellosUsuario.Add(new SelloUsuario(
            administrador.Id, Path.GetFileName(rutaSello), tipoSello, rutaRelativaSello,
            Convert.ToHexStringLower(SHA256.HashData(contenidoSello)), contenidoSello.LongLength));
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
    }
    catch
    {
        await almacenamiento.EliminarSiExisteAsync(rutaRelativaFirma, CancellationToken.None);
        await almacenamiento.EliminarSiExisteAsync(rutaRelativaSello, CancellationToken.None);
        throw;
    }
    Console.WriteLine("Firma y sello institucionales registrados para la cuenta ADMIN activa.");
    return;
}
if (accion is not "admin-crear")
    throw new InvalidOperationException("Uso: admin-crear | clientes-demo-crear | catalogo-oficial-aplicar | credenciales-informe-aplicar | estado-operativo | usuario-deshabilitar | informes-reservar-manual");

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

static string? TipoImagen(byte[] contenido)
{
    if (contenido.Length >= 8 && contenido.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
        return "image/png";
    if (contenido.Length >= 3 && contenido[0] == 0xFF && contenido[1] == 0xD8 && contenido[2] == 0xFF)
        return "image/jpeg";
    return null;
}

file sealed record Argumentos(string Accion, string Email, string Nombre)
{
    public static string LeerClave(string mensaje)
    {
        Console.Write(mensaje);
        var clave = new System.Text.StringBuilder();
        while (true)
        {
            var tecla = Console.ReadKey(intercept: true);
            if (tecla.Key == ConsoleKey.Enter) break;
            if (tecla.Key == ConsoleKey.Backspace)
            {
                if (clave.Length > 0) clave.Length--;
                continue;
            }
            if (!char.IsControl(tecla.KeyChar)) clave.Append(tecla.KeyChar);
        }
        Console.WriteLine();
        return clave.ToString();
    }
    public static string Valor(string[] args, string nombre)
    {
        var indice = Array.FindIndex(args, x => string.Equals(x, nombre, StringComparison.OrdinalIgnoreCase));
        if (indice < 0 || indice + 1 >= args.Length || string.IsNullOrWhiteSpace(args[indice + 1]))
            throw new InvalidOperationException($"El argumento {nombre} es obligatorio.");
        return args[indice + 1];
    }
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

internal sealed class ProvisioningSecretsMarker { }
