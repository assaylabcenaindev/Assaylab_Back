using System.Security.Cryptography;
using System.Text.Json;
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
    var contenido = await LeerExcelCompartidoAsync(ruta);
    var vista = LectorListaAnalisisXlsx.Leer(contenido);
    var auditoria = alcance.ServiceProvider.GetRequiredService<IAuditoria>();
    var resultado = await EndpointsImportacionLista.AplicarAsync(vista, db, auditoria, CancellationToken.None);
    Console.WriteLine($"Catálogo oficial aplicado: {resultado.Filas} filas, {resultado.PreciosCargados} precios activos y {resultado.SinPrecio} pendientes.");
    return;
}
if (accion is "catalogo-cotizaciones-corregir" or "catalogo-cotizaciones-previsualizar")
{
    var auditoria = alcance.ServiceProvider.GetRequiredService<IAuditoria>();
    var aplicar = accion == "catalogo-cotizaciones-corregir";
    var resultado = await CorreccionCotizacionesLista.AplicarAsync(db, auditoria, aplicar, CancellationToken.None);
    Console.WriteLine($"Cotizaciones correctivas {(aplicar ? "aplicadas" : "previstas")}: {resultado.BorradoresNuevos} borradores nuevos y {resultado.BorradoresActualizados} borradores actualizados. Sin emisión ni envío.");
    return;
}
if (accion == "catalogo-oficial-previsualizar")
{
    var contenido = await LeerExcelCompartidoAsync(Argumentos.Valor(args, "--archivo"));
    var vista = LectorListaAnalisisXlsx.Leer(contenido);
    var repetidos = vista.Filas.GroupBy(x => x.Codigo.Trim(), StringComparer.OrdinalIgnoreCase)
        .Where(x => x.Count() > 1).Select(x => x.Key).ToArray();
    var existentes = await db.Analisis.AsNoTracking().Select(x => new { x.Codigo, x.Nombre, x.Activo }).ToArrayAsync();
    var porCodigo = existentes.ToDictionary(x => x.Codigo.Trim(), StringComparer.OrdinalIgnoreCase);
    var conflictos = vista.Filas.Where(x => porCodigo.TryGetValue(x.Codigo.Trim(), out var anterior)
        && LectorListaAnalisisXlsx.Normalizar(anterior.Nombre) != LectorListaAnalisisXlsx.Normalizar(x.Nombre))
        .Select(x => x.Codigo).Distinct().ToArray();
    Console.WriteLine($"Entradas: {vista.Total}; positivas: {vista.ConPrecioPositivo}; cero: {vista.PrecioCero}; códigos repetidos: {string.Join(", ", repetidos)}.");
    Console.WriteLine($"Catálogo actual: {existentes.Length}; activos: {existentes.Count(x => x.Activo)}; conflictos de nombre por código: {string.Join(", ", conflictos)}.");
    Console.WriteLine($"Cotizaciones: {await db.Cotizaciones.CountAsync()}; líneas: {await db.CotizacionesLineas.CountAsync()}; variantes: {await db.FormulasVersion.CountAsync()}.");
    var codigosFuente = vista.Filas.Select(x => x.Codigo).ToHashSet(StringComparer.OrdinalIgnoreCase);
    var referencias = await db.CotizacionesLineas.AsNoTracking().Select(x => x.Codigo).Distinct().ToArrayAsync();
    Console.WriteLine($"Códigos ya existentes en la lista: {existentes.Count(x => codigosFuente.Contains(x.Codigo))}; activos fuera de la lista: {existentes.Count(x => x.Activo && !codigosFuente.Contains(x.Codigo))}.");
    Console.WriteLine($"Códigos de cotizaciones fuera de la lista: {string.Join(", ", referencias.Where(x => !codigosFuente.Contains(x)).OrderBy(x => x))}.");
    var variantes = await db.FormulasVersion.AsNoTracking().Join(db.Analisis.AsNoTracking(), f => f.AnalisisId, a => a.Id,
        (f, a) => new { a.Codigo, f.Nombre, f.MetodoNorma, f.LimiteCuantificacion, f.Estado }).ToArrayAsync();
    Console.WriteLine($"Variantes de productos en la lista: {variantes.Count(x => codigosFuente.Contains(x.Codigo))}; fuera: {variantes.Count(x => !codigosFuente.Contains(x.Codigo))}.");
    foreach (var codigo in new[] { "Cebase", "Prot", "Hum", "TN", "Col(Bib)", "AzT", "Grasa Tot", "AGBib", "Sodio", "FiC", "CaNoFi", "ArCuant", "PlCuan", "PorCeni", "PROTEINA", "HUMEDAD", "AZUCARES-TOTALES", "GRASA-TOTAL" })
        Console.WriteLine($"{codigo}: {variantes.Count(x => x.Codigo.Equals(codigo, StringComparison.OrdinalIgnoreCase))} variantes; {string.Join(" | ", variantes.Where(x => x.Codigo.Equals(codigo, StringComparison.OrdinalIgnoreCase)).Take(3).Select(x => x.Nombre))}.");
    var codigosOrigen = new[] { "PorCeni", "PROTEINA", "HUMEDAD", "AZUCARES-TOTALES", "GRASA-TOTAL" };
    var detalles = await db.FormulasVersion.AsNoTracking().Include(x => x.CasosPrueba).Include(x => x.Dependencias)
        .Include(x => x.Variables).Include(x => x.Constantes).Include(x => x.CalculosDerivados)
        .Join(db.Analisis.AsNoTracking(), f => f.AnalisisId, a => a.Id, (f, a) => new { a.Codigo, Formula = f })
        .Where(x => codigosOrigen.Contains(x.Codigo)).ToArrayAsync();
    foreach (var codigo in codigosOrigen)
        Console.WriteLine($"{codigo}: activas={detalles.Count(x => x.Codigo == codigo && x.Formula.Estado == AssayLab.Domain.Formulas.EstadoFormula.Activa)}, sinCasoFormula={detalles.Count(x => x.Codigo == codigo && x.Formula.Estado == AssayLab.Domain.Formulas.EstadoFormula.Activa && x.Formula.CasosPrueba.Count == 0 && !x.Formula.EsResultadoDirecto())}, sinMétodo={detalles.Count(x => x.Codigo == codigo && x.Formula.Estado == AssayLab.Domain.Formulas.EstadoFormula.Activa && string.IsNullOrWhiteSpace(x.Formula.MetodoNorma))}, conDependencia={detalles.Count(x => x.Codigo == codigo && x.Formula.Estado == AssayLab.Domain.Formulas.EstadoFormula.Activa && x.Formula.Dependencias.Count > 0)}.");
    var dependencias = detalles.SelectMany(x => x.Formula.Dependencias).Select(x => x.AnalisisId).Distinct().ToHashSet();
    Console.WriteLine($"Dependencias de fórmulas alias: {string.Join(", ", await db.Analisis.AsNoTracking().Where(x => dependencias.Contains(x.Id)).Select(x => x.Codigo).ToArrayAsync())}.");
    var codigos4474 = new[] { "Cebase", "Prot", "Hum", "TN", "Col(Bib)", "AzT", "Grasa Tot", "AGBib", "Sodio", "FiC", "CaNoFi", "ArCuant", "PlCuan" };
    var preciosVigentes = await db.PreciosAnalisis.AsNoTracking().Where(x => x.ListaPrecio.Activa)
        .Join(db.Analisis.AsNoTracking(), p => p.AnalisisId, a => a.Id, (p, a) => new { a.Codigo, p.Precio })
        .Where(x => codigos4474.Contains(x.Codigo)).ToArrayAsync();
    Console.WriteLine($"Precios 4474 vigentes: {string.Join(", ", codigos4474.Select(c => $"{c}={preciosVigentes.SingleOrDefault(p => p.Codigo == c)?.Precio}"))}.");
    Console.WriteLine($"Cebase variantes: {string.Join(" | ", variantes.Where(x => x.Codigo == "Cebase").Select(x => $"{x.Nombre}: {x.MetodoNorma}; LC={x.LimiteCuantificacion ?? "N/A"}"))}.");
    Console.WriteLine($"Informes históricos={await db.InformesHistoricos.CountAsync()}, informes de resultados={await db.InformesResultados.CountAsync()}, órdenes con informe={await db.InformesResultados.Select(x => x.OrdenTrabajoId).Distinct().CountAsync()}.");
    var informesActuales = await db.InformesResultados.AsNoTracking()
        .Select(x => new { x.OrdenTrabajoId, x.NumeroVersion, x.DatosSnapshotJson }).ToArrayAsync();
    var numerosInformes = informesActuales.GroupBy(x => x.OrdenTrabajoId)
        .Select(x => JsonDocument.Parse(x.MaxBy(i => i.NumeroVersion)!.DatosSnapshotJson).RootElement
            .GetProperty("numeroInforme").GetString()).OrderBy(x => x).ToArray();
    Console.WriteLine($"Informes en flujo: {string.Join(", ", numerosInformes)}.");
    var aliasPrecios = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["PorCeni"] = "Cebase",
        ["PROTEINA"] = "Prot",
        ["HUMEDAD"] = "Hum",
        ["AZUCARES-TOTALES"] = "AzT",
        ["GRASA-TOTAL"] = "Grasa Tot",
        ["CoCuant Instr"] = "Col(Bib)",
    };
    var todosPrecios = await db.PreciosAnalisis.AsNoTracking().Where(x => x.ListaPrecio.Activa)
        .Join(db.Analisis.AsNoTracking(), p => p.AnalisisId, a => a.Id,
            (p, a) => new { a.Codigo, p.Precio }).ToDictionaryAsync(x => x.Codigo, x => x.Precio);
    var cotizaciones = await db.Cotizaciones.AsNoTracking().Include(x => x.Lineas).ToArrayAsync();
    Console.WriteLine($"Cotizaciones V2 emitidas conservadas: {cotizaciones.Count(x => x.NumeroVersion == 2 && x.Estado == AssayLab.Domain.Cotizaciones.EstadoCotizacion.Emitida && x.DocumentoId is not null)}; V3 borradores sin documento: {cotizaciones.Count(x => x.NumeroVersion == 3 && x.Estado == AssayLab.Domain.Cotizaciones.EstadoCotizacion.Borrador && x.DocumentoId is null)}.");
    var formularios = await db.FormulasVersion.AsNoTracking().ToDictionaryAsync(x => x.Id);
    var analisisIds = await db.Analisis.AsNoTracking().ToDictionaryAsync(x => x.Codigo, x => x.Id);
    foreach (var cotizacion in cotizaciones.GroupBy(x => x.SolicitudId)
        .Select(x => x.MaxBy(c => c.NumeroVersion)!).OrderBy(x => x.NumeroDocumento ?? x.NumeroOrden))
    {
        var diferentes = cotizacion.Lineas.Where(linea =>
        {
            var codigo = aliasPrecios.GetValueOrDefault(linea.Codigo, linea.Codigo);
            return todosPrecios.TryGetValue(codigo, out var precio) && linea.PrecioUnitario != precio;
        }).Select(x => x.Codigo).ToArray();
        var sinCatalogo = cotizacion.Lineas.Where(linea =>
            !todosPrecios.ContainsKey(aliasPrecios.GetValueOrDefault(linea.Codigo, linea.Codigo)))
            .Select(x => x.Codigo).ToArray();
        var sinVariante = cotizacion.Lineas.Where(linea =>
        {
            if (!aliasPrecios.TryGetValue(linea.Codigo, out var destino) || linea.Codigo == "CoCuant Instr") return false;
            if (linea.FormulaVersionId is not Guid fid || !formularios.TryGetValue(fid, out var fuente)) return true;
            var hash = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"lista-laboratorio:{analisisIds[destino]:N}:{fuente.VarianteId:N}"));
            var varianteId = new Guid(hash.AsSpan(0, 16));
            return !formularios.Values.Any(x => x.AnalisisId == analisisIds[destino] && x.VarianteId == varianteId);
        }).Select(x => x.Codigo).ToArray();
        Console.WriteLine($"Cotización {cotizacion.NumeroDocumento ?? cotizacion.NumeroOrden} V{cotizacion.NumeroVersion} {cotizacion.Estado}: subtotal={cotizacion.Subtotal}, total={cotizacion.Total}, pendientes={cotizacion.DatosDocumento?.PreciosPendientes?.Count ?? 0}; precios distintos={string.Join(",", diferentes)}; sin catálogo={string.Join(",", sinCatalogo)}; sin variante equivalente={string.Join(",", sinVariante)}.");
    }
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
    throw new InvalidOperationException("Uso: admin-crear | clientes-demo-crear | catalogo-oficial-previsualizar | catalogo-oficial-aplicar | catalogo-cotizaciones-previsualizar | catalogo-cotizaciones-corregir | credenciales-informe-aplicar | estado-operativo | usuario-deshabilitar | informes-reservar-manual");

static async Task<byte[]> LeerExcelCompartidoAsync(string ruta)
{
    await using var archivo = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    using var memoria = new MemoryStream();
    await archivo.CopyToAsync(memoria);
    return memoria.ToArray();
}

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
