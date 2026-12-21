using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Informes;
using AssayLab.Domain.Portal;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Informes;

public static class EndpointsInformesHistoricos
{
    internal static readonly string[] ReservadosIngresoManual = ["4491-00-FQ1M1-S01", "4706-00-FQ1M1"];
    public static IEndpointRouteBuilder MapearInformesHistoricos(this IEndpointRouteBuilder app)
    {
        var internos = app.MapGroup("/api/v1/informes-historicos").WithTags("Informes históricos");
        internos.MapGet("", Listar).RequireAuthorization("INFORME_REVISAR");
        internos.MapGet("/{id:guid}", Obtener).RequireAuthorization("INFORME_REVISAR");
        internos.MapGet("/{id:guid}/revisiones", ListarRevisiones).RequireAuthorization("INFORME_REVISAR");
        internos.MapGet("/{id:guid}/documento", Descargar).RequireAuthorization("INFORME_REVISAR");
        internos.MapGet("/{id:guid}/pdf-final", GenerarPdfFinal).RequireAuthorization("INFORME_REVISAR");
        internos.MapPost("", Importar)
            .RequireAuthorization(Permisos.DocumentosReferenciaGestionar)
            .DisableAntiforgery();
        internos.MapPut("/{id:guid}/transcripcion", ActualizarTranscripcion)
            .RequireAuthorization(Permisos.DocumentosReferenciaGestionar);
        internos.MapPost("/{id:guid}/reconstruir-proceso", ReconstruirProceso)
            .RequireAuthorization(Permisos.DocumentosReferenciaGestionar);
        internos.MapPost("/reconstruir-procesos", ReconstruirProcesos)
            .RequireAuthorization(Permisos.DocumentosReferenciaGestionar);
        internos.MapPost("/preparar-carga-operativa", PrepararCargaOperativa)
            .RequireAuthorization(Permisos.SolicitudRegistrar, Permisos.CotizacionEmitir)
            .WithName("PrepararCargaOperativaHistorica")
            .WithSummary("Registra aceptación previa declarada y prepara una orden histórica pendiente, sin simular decisiones del cliente ni enviar correos.")
            .Produces<CargaOperativaHistoricaRespuesta>().Produces(404).Produces(409).Produces(422);
        internos.MapGet("/fuentes-carga", async (AssayLabDbContext db, CancellationToken ct) =>
            Results.Ok(await db.InformesHistoricos.AsNoTracking().OrderBy(i => i.NumeroOriginal)
                .Select(i => new { i.Id, i.NumeroOriginal, i.PdfSha256, i.FechaEmisionOriginal })
                .ToListAsync(ct)))
            .RequireAuthorization(Permisos.DocumentosReferenciaGestionar)
            .WithName("ConsultarFuentesCargaHistorica")
            .WithSummary("Identifica las fuentes originales para carga operativa manual; no reconstruye ni modifica expedientes.");
        app.MapPost("/api/v1/clientes-historicos", CrearClienteHistorico)
            .RequireAuthorization(Permisos.DocumentosReferenciaGestionar)
            .WithTags("Informes históricos");
        app.MapGet("/api/v1/clientes-historicos", async (AssayLabDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Clientes.AsNoTracking().Where(x => x.IdentificacionSimulada)
                .OrderBy(x => x.RazonSocial)
                .Select(x => new { x.Id, x.RazonSocial })
                .ToListAsync(ct)))
            .RequireAuthorization(Permisos.DocumentosReferenciaGestionar)
            .WithTags("Informes históricos");

        var portal = app.MapGroup("/api/v1/portal/informes-historicos")
            .RequireAuthorization(Permisos.PortalPropio)
            .RequireAuthorization(p => p.RequireRole("CLIENTE"))
            .WithTags("Portal");
        portal.MapGet("", ListarPortal);
        portal.MapGet("/{id:guid}/documento", DescargarPortal);
        return app;
    }

    private static async Task<IResult> PrepararCargaOperativa(
        CargaOperativaHistoricaEntrada entrada, ClaimsPrincipal principal,
        ServicioCargaOperativaHistorica servicio, CancellationToken ct)
    {
        var identificador = principal.FindFirstValue("sub") ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(identificador, out var usuarioId)) return Results.Unauthorized();
        try { return Results.Ok(await servicio.PrepararAsync(entrada, usuarioId, ct)); }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (ArgumentException ex) { return Results.UnprocessableEntity(new { title = ex.Message }); }
        catch (InvalidOperationException ex) { return Results.Conflict(new { title = ex.Message }); }
    }

    private static async Task<IResult> Listar(AssayLabDbContext db, CancellationToken ct)
    {
        var informes = (await ResumenesAsync(db, "%", ct))
            .OrderByDescending(x => x.FechaEmisionOriginal)
            .ThenByDescending(x => x.NumeroOriginal)
            .ToArray();
        return Results.Ok(informes);
    }

    internal static async Task<InformeHistoricoResumen[]> ResumenesAsync(
        AssayLabDbContext db, string patronCodigo, CancellationToken ct)
    {
        var filas = await (from informe in db.InformesHistoricos.AsNoTracking()
                           join cliente in db.Clientes on informe.ClienteId equals cliente.Id
                           where EF.Functions.ILike(informe.NumeroOriginal, patronCodigo)
                           select new
                           {
                               informe.DatosTranscritosJson,
                               Resumen = new InformeHistoricoResumen(informe.Id, informe.NumeroOriginal,
                                   informe.FechaEmisionOriginal, informe.Muestra, cliente.Id, cliente.RazonSocial,
                                   cliente.Email ?? "", cliente.IdentificacionSimulada, informe.DatosVerificados, informe.PdfSha256)
                           }).ToArrayAsync(ct);
        return filas.Select(x =>
        {
            using var transcripcion = JsonDocument.Parse(x.DatosTranscritosJson);
            if (transcripcion.RootElement.ValueKind == JsonValueKind.Object
                && transcripcion.RootElement.TryGetProperty("correoContacto", out var campo)
                && campo.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(campo.GetString()))
                return x.Resumen with { ClienteEmail = campo.GetString()! };
            return x.Resumen;
        }).ToArray();
    }

    private static async Task<IResult> Obtener(Guid id, AssayLabDbContext db, CancellationToken ct)
    {
        var informe = await db.InformesHistoricos.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new InformeHistoricoDetalle(x.Id, x.NumeroOriginal, x.FechaEmisionOriginal,
                x.Muestra, x.ClienteId, x.DatosTranscritosJson, x.DatosVerificados, x.PdfSha256))
            .SingleOrDefaultAsync(ct);
        return informe is null ? Results.NotFound() : Results.Ok(informe);
    }

    private static async Task<IResult> ListarRevisiones(Guid id, AssayLabDbContext db, CancellationToken ct)
    {
        if (!await db.InformesHistoricos.AnyAsync(x => x.Id == id, ct)) return Results.NotFound();
        return Results.Ok(await db.RevisionesInformesHistoricos.AsNoTracking()
            .Where(x => x.InformeHistoricoId == id)
            .OrderByDescending(x => x.CreadoEn)
            .Select(x => new RevisionHistoricaResumen(x.CreadoEn, x.Motivo))
            .ToListAsync(ct));
    }

    private static async Task<IResult> Importar(HttpRequest request, ClaimsPrincipal principal, AssayLabDbContext db, CancellationToken ct)
    {
        if (!UsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        if (!request.HasFormContentType) return Results.BadRequest();
        var form = await request.ReadFormAsync(ct);
        var archivo = form.Files.GetFile("archivo");
        if (!Guid.TryParse(form["clienteId"], out var clienteId)
            || !DateOnly.TryParseExact(form["fechaEmisionOriginal"], "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha)
            || archivo is null || archivo.Length is < 100 or > 10_000_000)
            return Invalido("Faltan cliente, fecha o un PDF válido de hasta 10 MB.");
        if (!await db.Clientes.AnyAsync(x => x.Id == clienteId, ct)) return Invalido("El cliente indicado no existe.");
        await using var stream = archivo.OpenReadStream();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        if (await db.InformesHistoricos.AnyAsync(x => x.PdfSha256 == hash, ct))
            return Results.Conflict(new { title = "El PDF original ya fue importado." });
        try
        {
            var datos = form["datosTranscritosJson"].ToString();
            if (string.IsNullOrWhiteSpace(datos)) datos = "{}";
            using var json = JsonDocument.Parse(datos);
            if (json.RootElement.ValueKind != JsonValueKind.Object) return Invalido("La transcripción debe ser un objeto JSON.");
            var informe = new InformeHistorico(clienteId, form["numeroOriginal"].ToString(), fecha,
                form["muestra"].ToString(), bytes, usuarioId, datos);
            db.InformesHistoricos.Add(informe);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/informes-historicos/{informe.Id}", new { informe.Id, informe.PdfSha256 });
        }
        catch (Exception ex) when (ex is ArgumentException or JsonException)
        {
            return Invalido("Los metadatos del informe no son válidos.");
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { title = "El PDF original ya fue importado." });
        }
    }

    private static async Task<IResult> ActualizarTranscripcion(Guid id, TranscripcionHistoricaRequest request,
        ClaimsPrincipal principal, AssayLabDbContext db, CancellationToken ct)
    {
        if (!UsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var informe = await db.InformesHistoricos.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (informe is null) return Results.NotFound();
        try
        {
            using var json = JsonDocument.Parse(request.DatosTranscritosJson);
            if (json.RootElement.ValueKind != JsonValueKind.Object) return Invalido("La transcripción debe ser un objeto JSON.");
            if (request.Verificados && (!json.RootElement.TryGetProperty("resultados", out var resultados)
                || resultados.ValueKind != JsonValueKind.Array || resultados.GetArrayLength() == 0
                || resultados.EnumerateArray().Any(x => !ResultadoCompleto(x))))
                return Invalido("Cada resultado confirmado requiere un parámetro y un valor.");
            var anterior = informe.DatosTranscritosJson;
            informe.ActualizarTranscripcion(request.DatosTranscritosJson, request.Verificados);
            db.RevisionesInformesHistoricos.Add(new RevisionInformeHistorico(id, usuarioId, anterior,
                request.DatosTranscritosJson, request.Motivo));
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }
        catch (Exception ex) when (ex is ArgumentException or JsonException)
        {
            return Invalido("La transcripción o el motivo no son válidos.");
        }
    }

    private static async Task<IResult> ReconstruirProceso(
        Guid id,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        ServicioReconstruccionInformesHistoricos servicio,
        CancellationToken ct)
    {
        if (!UsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        if (await db.InformesHistoricos.AsNoTracking().AnyAsync(
            x => x.Id == id && ReservadosIngresoManual.Contains(x.NumeroOriginal), ct))
            return Results.Problem(statusCode: 409, title: "Este informe está reservado para ingreso manual.");
        try
        {
            return Results.Ok(await servicio.ReconstruirAsync(id, usuarioId, ct));
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Results.Problem(statusCode: 409, title: ex.Message);
        }
    }

    private static async Task<IResult> ReconstruirProcesos(
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        ServicioReconstruccionInformesHistoricos servicio,
        CancellationToken ct)
    {
        if (!UsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var ids = await db.InformesHistoricos.AsNoTracking()
            .Where(x => !ReservadosIngresoManual.Contains(x.NumeroOriginal))
            .OrderBy(x => x.FechaEmisionOriginal)
            .ThenBy(x => x.NumeroOriginal)
            .Select(x => x.Id)
            .ToArrayAsync(ct);
        var reconstruidos = new List<ReconstruccionHistoricaResultado>();
        var errores = new List<object>();
        foreach (var id in ids)
        {
            try
            {
                reconstruidos.Add(await servicio.ReconstruirAsync(id, usuarioId, ct));
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or KeyNotFoundException)
            {
                errores.Add(new { InformeHistoricoId = id, Error = ex.Message });
            }
        }
        return Results.Ok(new { Total = ids.Length, Reconstruidos = reconstruidos, Errores = errores });
    }

    private static bool ResultadoCompleto(JsonElement resultado) =>
        resultado.ValueKind == JsonValueKind.Object
        && resultado.TryGetProperty("parametro", out var parametro)
        && parametro.ValueKind == JsonValueKind.String
        && !string.IsNullOrWhiteSpace(parametro.GetString())
        && resultado.TryGetProperty("valor", out var valor)
        && valor.ValueKind == JsonValueKind.String
        && !string.IsNullOrWhiteSpace(valor.GetString());

    private static async Task<IResult> CrearClienteHistorico(ClienteHistoricoRequest request,
        AssayLabDbContext db, UserManager<UsuarioAssayLab> usuarios, CancellationToken ct)
    {
        var nombre = request.RazonSocial?.Trim();
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 250)
            return Invalido("El nombre del cliente debe tener entre 1 y 250 caracteres.");
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(nombre.ToUpperInvariant()));
        var identificacion = "999" + (BitConverter.ToUInt64(hash, 0) % 10_000_000_000UL).ToString("D10");
        var cliente = await db.Clientes.SingleOrDefaultAsync(x => x.Identificacion == identificacion, ct);
        if (cliente is not null && (!cliente.IdentificacionSimulada
            || !string.Equals(cliente.RazonSocial, nombre, StringComparison.OrdinalIgnoreCase)))
            return Results.Conflict(new { title = "El identificador de demostración ya está ocupado." });

        UsuarioAssayLab? usuario = null;
        if (!string.IsNullOrWhiteSpace(request.CorreoCuentaPortal))
        {
            usuario = await usuarios.FindByEmailAsync(request.CorreoCuentaPortal.Trim());
            if (usuario is null || !usuario.EmailConfirmed || usuario.PasswordHash is null)
                return Invalido("La cuenta de portal indicada no está activa como cliente.");
            var roles = await usuarios.GetRolesAsync(usuario);
            if (roles.Count != 1 || roles[0] != "CLIENTE")
                return Invalido("La cuenta debe tener únicamente el rol CLIENTE.");
        }

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        if (cliente is null)
        {
            cliente = new Cliente(identificacion, nombre,
                $"historico-{Convert.ToHexStringLower(hash.AsSpan(0, 6))}@example.invalid",
                identificacionSimulada: true);
            db.Clientes.Add(cliente);
            await db.SaveChangesAsync(ct);
        }
        if (usuario is not null)
        {
            var cuenta = await db.CuentasPortal.SingleOrDefaultAsync(x => x.UsuarioId == usuario.Id, ct);
            if (cuenta is null)
            {
                cuenta = new CuentaPortal(usuario.Id);
                db.CuentasPortal.Add(cuenta);
            }
            cuenta.Activar(DateTime.UtcNow);
            await db.SaveChangesAsync(ct);
            if (!await db.CuentasPortalClientes.AnyAsync(x => x.CuentaPortalId == cuenta.Id && x.ClienteId == cliente.Id, ct))
                db.CuentasPortalClientes.Add(new CuentaPortalCliente(cuenta.Id, cliente.Id));
        }
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return Results.Ok(new
        {
            cliente.Id,
            cliente.RazonSocial,
            cliente.IdentificacionSimulada,
            PortalAsociado = usuario is not null
        });
    }

    private static async Task<IResult> Descargar(Guid id, AssayLabDbContext db, CancellationToken ct) =>
        await Archivo(id, db, ct, clienteIds: null);

    private static async Task<IResult> GenerarPdfFinal(Guid id, AssayLabDbContext db,
        ServicioInformesResultados informes, IGeneradorPdfInformeResultados generador, CancellationToken ct)
    {
        var origen = await (from informe in db.InformesHistoricos.AsNoTracking()
                            join cliente in db.Clientes on informe.ClienteId equals cliente.Id
                            where informe.Id == id
                            select new
                            {
                                informe.NumeroOriginal,
                                informe.FechaEmisionOriginal,
                                informe.Muestra,
                                informe.DatosTranscritosJson,
                                cliente.RazonSocial,
                                cliente.Direccion
                            }).SingleOrDefaultAsync(ct);
        if (origen is null) return Results.NotFound();
        var snapshot = await (from informe in db.InformesResultados.AsNoTracking()
                              join orden in db.OrdenesTrabajo on informe.OrdenTrabajoId equals orden.Id
                              where orden.NumeroOrden == origen.NumeroOriginal
                              orderby informe.NumeroVersion descending
                              select new
                              {
                                  informe.DatosSnapshotJson,
                                  informe.FirmaUsuarioId,
                                  informe.SelloUsuarioId
                              }).FirstOrDefaultAsync(ct);
        try
        {
            var expediente = snapshot is null ? null : JsonSerializer.Deserialize<InformeResultadosDatos>(
                snapshot.DatosSnapshotJson, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            var datos = GeneradorInformeHistorico.Preparar(origen.NumeroOriginal, origen.FechaEmisionOriginal,
                origen.RazonSocial, origen.Direccion, origen.Muestra, origen.DatosTranscritosJson, expediente);
            var plantilla = await informes.PlantillaActivaAsync(ct);
            var opciones = await informes.OpcionesPdfHistoricoAsync(
                snapshot?.FirmaUsuarioId ?? expediente?.FirmaInstitucionalId,
                snapshot?.SelloUsuarioId ?? expediente?.SelloInstitucionalId, ct);
            var contenido = generador.Generar(datos, plantilla, opciones);
            return Results.File(contenido, "application/pdf", $"informe-historico-{origen.NumeroOriginal}.pdf");
        }
        catch (JsonException) { return Invalido("Los datos del informe histórico tienen un formato inválido."); }
        catch (InvalidOperationException ex) { return Invalido(ex.Message); }
        catch (InvalidDataException ex) { return Invalido(ex.Message); }
        catch (FileNotFoundException) { return Invalido("Falta la imagen de firma o sello registrada para el informe histórico."); }
    }

    private static async Task<IResult> ListarPortal(ClaimsPrincipal principal, AssayLabDbContext db, CancellationToken ct, int? pagina)
    {
        if (pagina is < 1 or > 1_000_000) return Results.BadRequest();
        var clienteIds = await ClientesPortal(principal, db, ct);
        if (clienteIds is null)
            return pagina.HasValue ? Results.Ok(new { items = Array.Empty<InformeHistoricoPortal>(), pagina, haySiguiente = false }) : Results.Ok(Array.Empty<InformeHistoricoPortal>());
        var consulta = db.InformesHistoricos.AsNoTracking()
            .Where(x => clienteIds.Contains(x.ClienteId))
            .Where(x => !ReservadosIngresoManual.Contains(x.NumeroOriginal))
            .OrderByDescending(x => x.FechaEmisionOriginal).ThenBy(x => x.Id)
            .Select(x => new InformeHistoricoPortal(x.Id, x.NumeroOriginal, x.FechaEmisionOriginal, x.Muestra));
        if (pagina is int numero) consulta = consulta.Skip((numero - 1) * 20).Take(21);
        var informes = await consulta.ToListAsync(ct);
        return pagina.HasValue ? Results.Ok(new { items = informes.Take(20), pagina, haySiguiente = informes.Count > 20 }) : Results.Ok(informes);
    }

    private static async Task<IResult> DescargarPortal(Guid id, ClaimsPrincipal principal, AssayLabDbContext db, CancellationToken ct)
    {
        var clienteIds = await ClientesPortal(principal, db, ct);
        return clienteIds is null ? Results.Unauthorized() : await Archivo(id, db, ct, clienteIds);
    }

    private static async Task<IResult> Archivo(Guid id, AssayLabDbContext db, CancellationToken ct, Guid[]? clienteIds)
    {
        var consulta = db.InformesHistoricos.AsNoTracking().Where(x => x.Id == id);
        if (clienteIds is not null) consulta = consulta.Where(x => clienteIds.Contains(x.ClienteId));
        var informe = await consulta.SingleOrDefaultAsync(ct);
        if (informe is null) return Results.NotFound();
        if (!CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(informe.PdfSha256), SHA256.HashData(informe.PdfOriginal)))
            return Results.Problem(statusCode: 409, title: "El documento no superó la verificación de integridad.");
        return Results.File(informe.PdfOriginal, "application/pdf", $"informe-historico-{informe.Id:N}.pdf",
            enableRangeProcessing: false);
    }

    private static async Task<Guid[]?> ClientesPortal(ClaimsPrincipal principal, AssayLabDbContext db, CancellationToken ct)
    {
        if (!UsuarioId(principal, out var usuarioId)) return null;
        var cuenta = await db.CuentasPortal.AsNoTracking()
            .Where(x => x.UsuarioId == usuarioId && x.ActivadaEn != null)
            .Select(x => (Guid?)x.Id).SingleOrDefaultAsync(ct);
        return cuenta is null ? null : await db.CuentasPortalClientes.AsNoTracking()
            .Where(x => x.CuentaPortalId == cuenta.Value).Select(x => x.ClienteId).ToArrayAsync(ct);
    }

    private static bool UsuarioId(ClaimsPrincipal principal, out Guid id) => Guid.TryParse(
        principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out id);

    private static IResult Invalido(string mensaje) => Results.ValidationProblem(
        new Dictionary<string, string[]> { ["informe"] = [mensaje] }, statusCode: 422);
}

public sealed record InformeHistoricoResumen(Guid Id, string NumeroOriginal, DateOnly FechaEmisionOriginal,
    string Muestra, Guid ClienteId, string ClienteNombre, string ClienteEmail, bool IdentificacionSimulada,
    bool DatosVerificados, string PdfSha256);
public sealed record InformeHistoricoDetalle(Guid Id, string NumeroOriginal, DateOnly FechaEmisionOriginal,
    string Muestra, Guid ClienteId, string DatosTranscritosJson, bool DatosVerificados, string PdfSha256);
public sealed record InformeHistoricoPortal(Guid Id, string NumeroOriginal, DateOnly FechaEmisionOriginal, string Muestra);
public sealed record TranscripcionHistoricaRequest(string DatosTranscritosJson, bool Verificados, string Motivo);
public sealed record ClienteHistoricoRequest(string RazonSocial, string? CorreoCuentaPortal);
public sealed record RevisionHistoricaResumen(DateTime CreadaEn, string Motivo);
