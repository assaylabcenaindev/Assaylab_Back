using System.Security.Claims;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Informes;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Informes;

public static class EndpointsInformes
{
    public static IEndpointRouteBuilder MapearInformes(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/ot/{ordenId:guid}/informes/vista-previa", CrearVistaPrevia)
            .RequireAuthorization("INFORME_REVISAR")
            .WithTags("Informes de resultados")
            .WithName("CrearVistaPreviaInforme");

        var grupo = app.MapGroup("/api/v1/informes").WithTags("Informes de resultados");
        grupo.MapGet("", Listar).RequireAuthorization("INFORME_REVISAR");
        grupo.MapGet("/{informeId:guid}/datos", ObtenerDatos).RequireAuthorization("INFORME_REVISAR");
        grupo.MapPut("/{informeId:guid}/complementos", GuardarComplementos).RequireAuthorization("INFORME_REVISAR");
        grupo.MapGet("/{informeId:guid}/vista-previa", DescargarVistaPrevia).RequireAuthorization("INFORME_REVISAR");
        grupo.MapPost("/{informeId:guid}/enviar-vista-previa", EnviarVistaPrevia).RequireAuthorization("VISTA_PREVIA_ENVIAR");
        grupo.MapPost("/{informeId:guid}/solicitar-correccion", SolicitarCorreccion).RequireAuthorization("INFORME_REVISAR");
        grupo.MapPost("/{informeId:guid}/autorizar", Autorizar).RequireAuthorization("INFORME_AUTORIZAR");
        grupo.MapPost("/{informeId:guid}/emitir", Emitir)
            .RequireAuthorization("INFORME_FIRMAR")
            .WithName("EmitirInformeResultados");
        grupo.MapPost("/{informeId:guid}/anular", Anular).RequireAuthorization("INFORME_AUTORIZAR");
        grupo.MapGet("/{informeId:guid}/documento", Descargar).RequireAuthorization("INFORME_REVISAR");

        var firmas = app.MapGroup("/api/v1/firmas").WithTags("Firmas").RequireAuthorization("INFORME_FIRMAR");
        firmas.MapPost("", RegistrarFirma).DisableAntiforgery();
        firmas.MapGet("/activa", ObtenerFirmaActiva);
        firmas.MapGet("/activa/imagen", ObtenerFirmaActivaImagen);

        var sellos = app.MapGroup("/api/v1/sellos").WithTags("Sellos").RequireAuthorization("INFORME_FIRMAR");
        sellos.MapPost("", RegistrarSello).DisableAntiforgery();
        sellos.MapGet("/activo", ObtenerSelloActivo);
        sellos.MapGet("/activo/imagen", ObtenerSelloActivoImagen);

        app.MapGet("/api/v1/qr/{token}", ResolverQr)
            .AllowAnonymous()
            .WithTags("Informes de resultados")
            .WithName("ResolverQrInforme");
        return app;
    }

    private static async Task<IResult> Listar(AssayLabDbContext db, CancellationToken ct)
    {
        var ordenes = await (from orden in db.OrdenesTrabajo.AsNoTracking()
                             join solicitud in db.Solicitudes.AsNoTracking() on orden.SolicitudId equals solicitud.Id
                             join cliente in db.Clientes.AsNoTracking() on solicitud.ClienteId equals cliente.Id
                             where orden.Estado == EstadoOrdenTrabajo.EnviadaAInforme
                                 || db.InformesResultados.Any(informe => informe.OrdenTrabajoId == orden.Id)
                             orderby orden.EnviadaAInformeEn descending
                             select new
                             {
                                 orden.Id,
                                 orden.NumeroOrden,
                                 orden.EnviadaAInformeEn,
                                 CantidadAnalisis = orden.Analisis.Count,
                                 ClienteNombre = solicitud.InformeRazonSocial ?? solicitud.FacturacionRazonSocial ?? cliente.RazonSocial,
                                 ClienteEmail = solicitud.InformeEmail ?? solicitud.FacturacionEmail ?? cliente.Email ?? string.Empty,
                             })
            .ToListAsync(ct);
        var ids = ordenes.Select(x => x.Id).ToArray();
        var informes = await db.InformesResultados.AsNoTracking()
            .Where(x => ids.Contains(x.OrdenTrabajoId))
            .OrderByDescending(x => x.NumeroVersion)
            .ToListAsync(ct);
        var respuesta = ordenes.Select(orden =>
        {
            var informe = informes.FirstOrDefault(x => x.OrdenTrabajoId == orden.Id);
            return new InformeBandejaRespuesta(
                orden.Id,
                informe?.Id,
                orden.NumeroOrden,
                orden.ClienteNombre,
                orden.ClienteEmail,
                orden.EnviadaAInformeEn,
                orden.CantidadAnalisis,
                informe?.NumeroVersion,
                informe?.Estado.ToString(),
                informe?.VistaPreviaDocumentoId,
                informe?.DocumentoFinalId,
                informe?.AutorizadoEn,
                informe?.EmitidoEn,
                informe?.AnuladoEn,
                informe?.MotivoAnulacion);
        }).ToArray();
        return Results.Ok(respuesta);
    }

    private static async Task<IResult> CrearVistaPrevia(
        Guid ordenId,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        try
        {
            var resultado = await servicio.CrearVistaPreviaAsync(ordenId, usuarioId, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", resultado.Informe.Id.ToString(), "VISTA_PREVIA_INFORME_GENERADA", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.Ok(Respuesta(resultado.Informe, resultado.Archivo));
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
        catch (DbUpdateException) { return Results.Conflict(new { title = "Otra operación creó primero la versión del informe." }); }
    }

    private static async Task<IResult> ObtenerDatos(Guid informeId, ServicioInformesResultados servicio, CancellationToken ct)
    {
        try { return Results.Ok(await servicio.ObtenerDatosAsync(informeId, ct)); }
        catch (KeyNotFoundException) { return Results.NotFound(); }
    }

    private static async Task<IResult> GuardarComplementos(
        Guid informeId, ComplementosInforme entrada, ClaimsPrincipal principal,
        ServicioInformesResultados servicio, IAuditoria auditoria, AssayLabDbContext db, CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        try
        {
            var resultado = await servicio.GuardarComplementosAsync(informeId, entrada, usuarioId, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", informeId.ToString(), "COMPLEMENTOS_INFORME_ACTUALIZADOS", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.Ok(resultado);
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (ArgumentException ex) { return Results.BadRequest(new { title = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
    }

    private static async Task<IResult> DescargarVistaPrevia(
        Guid informeId,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        try
        {
            var resultado = await servicio.LeerVistaPreviaVerificadaAsync(informeId, ct);
            if (resultado is null) return Results.NotFound();
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", informeId.ToString(), "VISTA_PREVIA_INFORME_DESCARGADA", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.File(
                resultado.Value.Contenido,
                resultado.Value.Archivo.TipoContenido,
                resultado.Value.Archivo.Nombre,
                enableRangeProcessing: false);
        }
        catch (InvalidDataException)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", informeId.ToString(), "INTEGRIDAD_DOCUMENTO_FALLIDA", "RECHAZADO"));
            await db.SaveChangesAsync(ct);
            return IntegridadFallida();
        }
    }

    private static async Task<IResult> EnviarVistaPrevia(
        Guid informeId,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        try
        {
            var correoId = await servicio.EnviarVistaPreviaAsync(informeId, usuarioId, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", informeId.ToString(), "VISTA_PREVIA_ENCOLADA", "OK",
                DespuesJson: System.Text.Json.JsonSerializer.Serialize(new { correoId })));
            await db.SaveChangesAsync(ct);
            return Results.Accepted(value: new { informeId, correoId });
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
    }

    private static async Task<IResult> SolicitarCorreccion(
        Guid informeId,
        SolicitarCorreccionInformeRequest? request,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        if (string.IsNullOrWhiteSpace(request?.Motivo))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["motivo"] = ["El motivo es obligatorio."] }, statusCode: 422);
        try
        {
            await servicio.SolicitarCorreccionAsync(informeId, request.Motivo, usuarioId, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio("InformeResultados", informeId.ToString(), "CORRECCION_INFORME_SOLICITADA", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (ArgumentException ex) { return EntradaInvalida("motivo", ex.Message); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
    }

    private static async Task<IResult> Autorizar(
        Guid informeId,
        AutorizarInformeRequest? request,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        try
        {
            await servicio.AutorizarAsync(informeId, request?.FirmaId, request?.SelloId, usuarioId, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio("InformeResultados", informeId.ToString(), "INFORME_AUTORIZADO", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }
        catch (UnauthorizedAccessException) { return Results.Forbid(); }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
    }

    private static async Task<IResult> Emitir(
        Guid informeId,
        HttpRequest http,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        AssayLabDbContext db,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        var clave = http.Headers["Idempotency-Key"].ToString();
        try
        {
            var resultado = await servicio.EmitirAsync(informeId, usuarioId, clave, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio("InformeResultados", informeId.ToString(), "INFORME_RESULTADOS_EMITIDO", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.Ok(Respuesta(resultado.Informe, resultado.Archivo));
        }
        catch (ArgumentException ex) { return EntradaInvalida("Idempotency-Key", ex.Message); }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (InvalidDataException ex) { return Results.Problem(statusCode: 409, title: ex.Message); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
        catch (DbUpdateException) { return Results.Conflict(new { title = "Otra operación emitió primero el informe." }); }
    }

    private static async Task<IResult> Anular(
        Guid informeId,
        AnularInformeRequest? request,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        if (string.IsNullOrWhiteSpace(request?.Motivo))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["motivo"] = ["El motivo es obligatorio."] }, statusCode: 422);
        try
        {
            await servicio.AnularAsync(informeId, request.Motivo, usuarioId, ct);
            auditoria.Registrar(new EventoAuditoriaNegocio("InformeResultados", informeId.ToString(), "INFORME_ANULADO", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (ArgumentException ex) { return EntradaInvalida("motivo", ex.Message); }
        catch (InvalidOperationException ex) { return Conflicto(ex); }
    }

    private static async Task<IResult> Descargar(
        Guid informeId,
        ServicioInformesResultados servicio,
        IAuditoria auditoria,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        try
        {
            var resultado = await servicio.LeerDocumentoFinalVerificadoAsync(informeId, ct);
            if (resultado is null) return Results.NotFound();
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", informeId.ToString(), "DOCUMENTO_INFORME_DESCARGADO_INTERNO", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.File(
                resultado.Value.Contenido,
                resultado.Value.Archivo.TipoContenido,
                resultado.Value.Archivo.Nombre,
                enableRangeProcessing: false);
        }
        catch (InvalidDataException)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "InformeResultados", informeId.ToString(), "INTEGRIDAD_DOCUMENTO_FALLIDA", "RECHAZADO"));
            await db.SaveChangesAsync(ct);
            return IntegridadFallida();
        }
    }

    private static async Task<IResult> RegistrarFirma(
        HttpRequest request,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        if (!request.HasFormContentType)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["archivo"] = ["Envía la firma como multipart/form-data."] }, statusCode: 422);
        var formulario = await request.ReadFormAsync(ct);
        var archivo = formulario.Files.GetFile("archivo");
        if (archivo is null)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["archivo"] = ["La imagen de firma es obligatoria."] }, statusCode: 422);
        await using var memoria = new MemoryStream();
        await archivo.CopyToAsync(memoria, ct);
        try
        {
            var firma = await servicio.RegistrarFirmaAsync(usuarioId, archivo.FileName, archivo.ContentType, memoria.ToArray(), ct);
            return Results.Created($"/api/v1/firmas/{firma.Id}", new FirmaUsuarioRespuesta(firma.Id, firma.NombreArchivo, firma.TipoContenido, firma.Sha256, firma.CreadoEn));
        }
        catch (ArgumentException ex) { return EntradaInvalida("archivo", ex.Message); }
    }

    private static async Task<IResult> ObtenerFirmaActiva(
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        var firma = await db.FirmasUsuario.AsNoTracking().SingleOrDefaultAsync(x => x.UsuarioId == usuarioId && x.Activa, ct);
        return firma is null
            ? Results.NotFound()
            : Results.Ok(new FirmaUsuarioRespuesta(firma.Id, firma.NombreArchivo, firma.TipoContenido, firma.Sha256, firma.CreadoEn));
    }

    private static async Task<IResult> ObtenerFirmaActivaImagen(
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        var resultado = await servicio.LeerFirmaActivaAsync(usuarioId, ct);
        return resultado is null
            ? Results.NotFound()
            : Results.File(resultado.Value.Contenido, resultado.Value.Firma.TipoContenido, enableRangeProcessing: false);
    }

    private static async Task<IResult> RegistrarSello(
        HttpRequest request,
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        if (!request.HasFormContentType)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["archivo"] = ["Envía el sello como multipart/form-data."] }, statusCode: 422);
        var formulario = await request.ReadFormAsync(ct);
        var archivo = formulario.Files.GetFile("archivo");
        if (archivo is null)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["archivo"] = ["La imagen del sello es obligatoria."] }, statusCode: 422);
        await using var memoria = new MemoryStream();
        await archivo.CopyToAsync(memoria, ct);
        try
        {
            var sello = await servicio.RegistrarSelloAsync(usuarioId, archivo.FileName, archivo.ContentType, memoria.ToArray(), ct);
            return Results.Created($"/api/v1/sellos/{sello.Id}", new SelloUsuarioRespuesta(sello.Id, sello.NombreArchivo, sello.TipoContenido, sello.Sha256, sello.CreadoEn));
        }
        catch (ArgumentException ex) { return EntradaInvalida("archivo", ex.Message); }
    }

    private static async Task<IResult> ObtenerSelloActivo(
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        var sello = await db.SellosUsuario.AsNoTracking().SingleOrDefaultAsync(x => x.UsuarioId == usuarioId && x.Activa, ct);
        return sello is null
            ? Results.NotFound()
            : Results.Ok(new SelloUsuarioRespuesta(sello.Id, sello.NombreArchivo, sello.TipoContenido, sello.Sha256, sello.CreadoEn));
    }

    private static async Task<IResult> ObtenerSelloActivoImagen(
        ClaimsPrincipal principal,
        ServicioInformesResultados servicio,
        CancellationToken ct)
    {
        if (!TryUsuario(principal, out var usuarioId)) return Results.Unauthorized();
        var resultado = await servicio.LeerSelloActivoAsync(usuarioId, ct);
        return resultado is null
            ? Results.NotFound()
            : Results.File(resultado.Value.Contenido, resultado.Value.Sello.TipoContenido, enableRangeProcessing: false);
    }

    private static async Task<IResult> ResolverQr(
        string token,
        ServicioInformesResultados servicio,
        AssayLabDbContext db,
        IConfiguration configuracion,
        CancellationToken ct)
    {
        var informe = await servicio.ResolverQrAsync(token, ct);
        if (informe is null) return Results.NotFound();
        var numero = await db.OrdenesTrabajo.AsNoTracking()
            .Where(x => x.Id == informe.OrdenTrabajoId)
            .Select(x => x.NumeroOrden)
            .SingleAsync(ct);
        var baseUrl = configuracion["Frontend:BaseUrl"]?.TrimEnd('/') ?? "http://127.0.0.1:460";
        return Results.Redirect($"{baseUrl}/portal/procesos/{Uri.EscapeDataString(numero)}");
    }

    private static InformeRespuesta Respuesta(InformeResultados informe, AssayLab.Domain.Documentos.ArchivoDocumento? archivo) => new(
        informe.Id,
        informe.OrdenTrabajoId,
        informe.NumeroVersion,
        informe.Estado.ToString(),
        informe.VistaPreviaDocumentoId,
        informe.DocumentoFinalId,
        archivo?.Nombre,
        archivo?.Sha256,
        informe.AutorizadoEn,
        informe.EmitidoEn,
        informe.AnuladoEn,
        informe.MotivoAnulacion);

    private static bool TryUsuario(ClaimsPrincipal principal, out Guid usuarioId) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out usuarioId);

    private static IResult EntradaInvalida(string campo, string mensaje) => Results.ValidationProblem(
        new Dictionary<string, string[]> { [campo] = [mensaje] },
        statusCode: StatusCodes.Status422UnprocessableEntity);

    private static IResult Conflicto(Exception ex) => Results.Conflict(new { title = ex.Message });

    private static IResult IntegridadFallida() => Results.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "El informe no superó la verificación de integridad.");
}

public sealed record SolicitarCorreccionInformeRequest(string Motivo);
public sealed record AutorizarInformeRequest(Guid? FirmaId, Guid? SelloId);
public sealed record AnularInformeRequest(string Motivo);
public sealed record FirmaUsuarioRespuesta(Guid Id, string NombreArchivo, string TipoContenido, string Sha256, DateTime CreadaEn);
public sealed record SelloUsuarioRespuesta(Guid Id, string NombreArchivo, string TipoContenido, string Sha256, DateTime CreadaEn);
public sealed record InformeRespuesta(
    Guid Id,
    Guid OrdenTrabajoId,
    int NumeroVersion,
    string Estado,
    Guid? VistaPreviaDocumentoId,
    Guid? DocumentoFinalId,
    string? Nombre,
    string? Sha256,
    DateTime? AutorizadoEn,
    DateTime? EmitidoEn,
    DateTime? AnuladoEn,
    string? MotivoAnulacion);
public sealed record InformeBandejaRespuesta(
    Guid OrdenTrabajoId,
    Guid? InformeId,
    string NumeroOrden,
    string ClienteNombre,
    string ClienteEmail,
    DateTime? EnviadaAInformeEn,
    int CantidadAnalisis,
    int? NumeroVersion,
    string? Estado,
    Guid? VistaPreviaDocumentoId,
    Guid? DocumentoFinalId,
    DateTime? AutorizadoEn,
    DateTime? EmitidoEn,
    DateTime? AnuladoEn,
    string? MotivoAnulacion);
