using System.Data;
using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Numeracion;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Solicitudes;

public static class EndpointsSolicitudes
{
    public static IEndpointRouteBuilder MapearSolicitudes(this IEndpointRouteBuilder app)
    {
        var clientes = app.MapGroup("/api/v1/clientes").WithTags("Clientes").RequireAuthorization("SOLICITUD_REGISTRAR");
        clientes.MapGet("", async (string? identificacion, AssayLabDbContext db, CancellationToken ct) =>
        {
            if (identificacion is not null && (identificacion.Trim().Replace("-", "", StringComparison.Ordinal).Length is < 10 or > 13 || !identificacion.Trim().Replace("-", "", StringComparison.Ordinal).All(char.IsDigit))) return Results.UnprocessableEntity(new { title = "La identificación debe contener entre 10 y 13 dígitos." });
            var normalizada = identificacion is null ? null : Cliente.Normalizar(identificacion);
            return Results.Ok(await db.Clientes.AsNoTracking().Where(x => normalizada == null || x.Identificacion == normalizada).Select(x => new ClienteRespuesta(x.Id, x.Identificacion, x.RazonSocial, x.Email, x.Telefono, x.Direccion)).ToListAsync(ct));
        });

        var solicitudes = app.MapGroup("/api/v1/solicitudes").WithTags("Solicitudes");
        solicitudes.MapPost("", Crear).RequireAuthorization("SOLICITUD_REGISTRAR");
        solicitudes.MapGet("/{id:guid}", Obtener).RequireAuthorization("SOLICITUD_REGISTRAR");
        solicitudes.MapPut("/{id:guid}", Actualizar).RequireAuthorization("SOLICITUD_EDITAR");
        solicitudes.MapPost("/{id:guid}/validar", Validar).RequireAuthorization("SOLICITUD_EDITAR");
        return app;
    }

    private static async Task<IResult> Crear(CrearSolicitudRequest? req, HttpResponse response, AssayLabDbContext db, CancellationToken ct)
    {
        if (req is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["solicitud"] = ["El cuerpo es obligatorio."] });
        Cliente cliente;
        try { cliente = await db.Clientes.FirstOrDefaultAsync(x => x.Identificacion == Cliente.Normalizar(req.Cliente.Identificacion), ct) ?? new Cliente(req.Cliente.Identificacion, req.Cliente.RazonSocial ?? "", req.Cliente.Email, req.Cliente.Telefono, req.Cliente.Direccion); }
        catch (ArgumentException ex) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["cliente.identificacion"] = [ex.Message] }, statusCode: 422); }
        if (cliente.Id == Guid.Empty || db.Entry(cliente).State == EntityState.Detached) db.Clientes.Add(cliente);
        var solicitud = new Solicitud(cliente, req.TipoServicio);
        solicitud.Actualizar(req.TipoServicio, req.Muestras ?? [], req.AnalisisIds ?? []);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var anio = DateTime.UtcNow.Year;
        var secuencia = await db.SecuenciasOrden.SingleOrDefaultAsync(x => x.Anio == anio, ct);
        if (secuencia is null) { secuencia = new SecuenciaOrden(anio); db.SecuenciasOrden.Add(secuencia); }
        var numero = secuencia.Siguiente();
        solicitud.AsignarNumero(anio, numero, NumeroOrden.Crear(anio, numero).ToString());
        db.Solicitudes.Add(solicitud);
        try { await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); }
        catch (DbUpdateException) { return Results.Conflict(new { title = "No fue posible asignar un número de orden concurrente." }); }
        response.Headers.ETag = Etag(solicitud.Version);
        return Results.Created($"/api/v1/solicitudes/{solicitud.Id}", Respuesta(solicitud));
    }

    private static async Task<IResult> Obtener(Guid id, HttpResponse http, AssayLabDbContext db, CancellationToken ct)
    {
        var x = await db.Solicitudes.AsNoTracking().Include(x => x.Cliente).Include(x => x.Muestras).Include(x => x.AnalisisSolicitados).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (x is null) return Results.NotFound();
        http.Headers.ETag = Etag(x.Version);
        return Results.Ok(Respuesta(x));
    }

    private static async Task<IResult> Actualizar(Guid id, ActualizarSolicitudRequest? req, HttpRequest http, AssayLabDbContext db, CancellationToken ct)
    {
        var x = await db.Solicitudes.Include(x => x.Cliente).Include(x => x.Muestras).Include(x => x.AnalisisSolicitados).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (x is null) return Results.NotFound();
        if (!TryIfMatch(http, x.Version, out var error)) { http.HttpContext.Response.Headers.ETag = Etag(x.Version); return error!; }
        if (req is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["solicitud"] = ["El cuerpo es obligatorio."] });
        try { if (req.Cliente is not null) x.Cliente.Actualizar(req.Cliente.RazonSocial ?? x.Cliente.RazonSocial, req.Cliente.Email ?? x.Cliente.Email, req.Cliente.Telefono ?? x.Cliente.Telefono, req.Cliente.Direccion ?? x.Cliente.Direccion); x.Actualizar(req.TipoServicio, req.Muestras, req.AnalisisIds); await db.SaveChangesAsync(ct); }
        catch (ArgumentException ex) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["solicitud"] = [ex.Message] }, statusCode: 422); }
        http.HttpContext.Response.Headers.ETag = Etag(x.Version);
        return Results.Ok(Respuesta(x));
    }

    private static async Task<IResult> Validar(Guid id, AssayLabDbContext db, CancellationToken ct)
    { var x = await db.Solicitudes.Include(x => x.Cliente).Include(x => x.Muestras).Include(x => x.AnalisisSolicitados).FirstOrDefaultAsync(x => x.Id == id, ct); if (x is null) return Results.NotFound(); var completa = x.Validar(); await db.SaveChangesAsync(ct); return Results.Ok(new ValidacionRespuesta(completa, x.Faltantes())); }

    private static bool TryIfMatch(HttpRequest request, uint version, out IResult? error)
    { error = null; var raw = request.Headers.IfMatch.ToString().Trim(); raw = raw.StartsWith("W/", StringComparison.OrdinalIgnoreCase) ? raw[2..] : raw; raw = raw.Trim('"'); if (!uint.TryParse(raw, out var recibido) || recibido != version) { error = Results.StatusCode(StatusCodes.Status412PreconditionFailed); return false; } return true; }
    private static string Etag(uint version) => $"\"{version}\"";
    private static SolicitudRespuesta Respuesta(Solicitud x) => new(x.Id, x.NumeroOrden, x.Estado.ToString().ToUpperInvariant(), x.ClienteId, x.Muestras.Select(m => new MuestraRespuesta(m.Id, m.Nombre, m.Matriz, m.Cantidad, m.Observaciones)).ToList(), x.AnalisisSolicitados.Select(a => a.AnalisisId).ToList(), x.Version);
    public sealed record ClienteEntrada(string Identificacion, string? RazonSocial, string? Email = null, string? Telefono = null, string? Direccion = null);
    public sealed record CrearSolicitudRequest(ClienteEntrada Cliente, string? TipoServicio, IReadOnlyList<MuestraEntrada>? Muestras, IReadOnlyList<Guid>? AnalisisIds);
    public sealed record ActualizarSolicitudRequest(ClienteEntrada? Cliente, string? TipoServicio, IReadOnlyList<MuestraEntrada>? Muestras, IReadOnlyList<Guid>? AnalisisIds);
    public sealed record ClienteRespuesta(Guid Id, string Identificacion, string RazonSocial, string? Email, string? Telefono, string? Direccion);
    public sealed record MuestraRespuesta(Guid Id, string Nombre, string? Matriz, string? Cantidad, string? Observaciones);
    public sealed record SolicitudRespuesta(Guid Id, string NumeroOrden, string Estado, Guid ClienteId, IReadOnlyList<MuestraRespuesta> Muestras, IReadOnlyList<Guid> AnalisisIds, uint Version);
    public sealed record ValidacionRespuesta(bool Completa, IReadOnlyList<string> Faltantes);
}
