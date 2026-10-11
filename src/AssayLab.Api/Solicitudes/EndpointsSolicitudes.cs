using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Numeracion;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AssayLab.Api.Solicitudes;

public static class EndpointsSolicitudes
{
    public static IEndpointRouteBuilder MapearSolicitudes(this IEndpointRouteBuilder app)
    {
        var clientes = app.MapGroup("/api/v1/clientes").WithTags("Clientes").RequireAuthorization(Permisos.SolicitudConsultar);
        clientes.MapGet("", async (string? identificacion, AssayLabDbContext db, CancellationToken ct) =>
        {
            if (identificacion is not null && (identificacion.Trim().Replace("-", "", StringComparison.Ordinal).Length is < 10 or > 13 || !identificacion.Trim().Replace("-", "", StringComparison.Ordinal).All(char.IsDigit))) return Results.UnprocessableEntity(new { title = "La identificación debe contener entre 10 y 13 dígitos." });
            var normalizada = identificacion is null ? null : Cliente.Normalizar(identificacion);
            return Results.Ok(await db.Clientes.AsNoTracking().Where(x => normalizada == null || x.Identificacion == normalizada).Select(x => new ClienteRespuesta(x.Id, x.Identificacion, x.RazonSocial, x.Email, x.Telefono, x.Direccion)).ToListAsync(ct));
        }).WithName("ListarClientes")
            .WithSummary("Consulta clientes por identificación.")
            .Produces<IReadOnlyList<ClienteRespuesta>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);

        var solicitudes = app.MapGroup("/api/v1/solicitudes").WithTags("Solicitudes");
        solicitudes.MapGet("", Listar).RequireAuthorization(Permisos.SolicitudConsultar)
            .WithName("ListarSolicitudes").WithSummary("Lista solicitudes persistidas con paginación y filtro.")
            .Produces<PaginaSolicitudesRespuesta>().ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);
        solicitudes.MapPost("", Crear).RequireAuthorization(Permisos.SolicitudRegistrar)
            .WithName("CrearSolicitud").WithSummary("Registra una solicitud y asigna el número de orden en el servidor.")
            .Accepts<CrearSolicitudRequest>("application/json").Produces<SolicitudRespuesta>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity).ProducesProblem(StatusCodes.Status409Conflict);
        solicitudes.MapGet("/{id:guid}", Obtener).RequireAuthorization(Permisos.SolicitudConsultar)
            .WithName("ObtenerSolicitud").Produces<SolicitudRespuesta>().Produces(StatusCodes.Status404NotFound);
        solicitudes.MapPut("/{id:guid}", Actualizar).RequireAuthorization(Permisos.SolicitudEditar)
            .WithName("ActualizarSolicitud").Accepts<ActualizarSolicitudRequest>("application/json")
            .Produces<SolicitudRespuesta>().Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status412PreconditionFailed).ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);
        solicitudes.MapPost("/{id:guid}/validar", Validar).RequireAuthorization(Permisos.SolicitudEditar)
            .WithName("ValidarSolicitud").Produces<ValidacionRespuesta>().Produces(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<IResult> Crear(CrearSolicitudRequest? req, HttpResponse response, AssayLabDbContext db, CancellationToken ct)
    {
        if (req is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["solicitud"] = ["El cuerpo es obligatorio."] });
        if (req.Cliente is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["cliente"] = ["El cliente es obligatorio."] }, statusCode: 422);
        if (!await CasoYAnalisisValidosAsync(req.CasoEstudioId, req.AnalisisIds, db, ct)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["casoEstudioId"] = ["El caso de estudio no existe o los análisis no pertenecen al caso seleccionado."] }, statusCode: 422);
        Cliente cliente;
        try { cliente = await db.Clientes.FirstOrDefaultAsync(x => x.Identificacion == Cliente.Normalizar(req.Cliente.Identificacion), ct) ?? new Cliente(req.Cliente.Identificacion, req.Cliente.RazonSocial ?? "", req.Cliente.Email, req.Cliente.Telefono, req.Cliente.Direccion); }
        catch (ArgumentException ex) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["cliente.identificacion"] = [ex.Message] }, statusCode: 422); }
        if (cliente.Id == Guid.Empty || db.Entry(cliente).State == EntityState.Detached) db.Clientes.Add(cliente);
        var solicitud = new Solicitud(cliente, req.TipoServicio, req.CasoEstudioId);
        solicitud.Actualizar(req.TipoServicio, req.CasoEstudioId, req.Muestras ?? [], req.AnalisisIds ?? []);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var anio = DateTime.UtcNow.Year;
        var numero = await SiguienteNumeroAsync(db, anio, ct);
        solicitud.AsignarNumero(anio, numero, NumeroOrden.Crear(anio, numero).ToString());
        db.Solicitudes.Add(solicitud);
        try { await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); }
        catch (DbUpdateException) { return Results.Conflict(new { title = "No fue posible asignar un número de orden concurrente." }); }
        response.Headers.ETag = Etag(solicitud.Version);
        return Results.Created($"/api/v1/solicitudes/{solicitud.Id}", Respuesta(solicitud));
    }

    private static async Task<int> SiguienteNumeroAsync(AssayLabDbContext db, int anio, CancellationToken ct)
    {
        await using var comando = db.Database.GetDbConnection().CreateCommand();
        comando.Transaction = db.Database.CurrentTransaction?.GetDbTransaction()
            ?? throw new InvalidOperationException("La numeración requiere una transacción activa.");
        comando.CommandText = """
            INSERT INTO assaylab.secuencia_orden (anio, ultima_secuencia)
            VALUES (@anio, 1)
            ON CONFLICT (anio) DO UPDATE
            SET ultima_secuencia = assaylab.secuencia_orden.ultima_secuencia + 1
            RETURNING ultima_secuencia
            """;
        var parametro = comando.CreateParameter();
        parametro.ParameterName = "anio";
        parametro.Value = anio;
        comando.Parameters.Add(parametro);
        return Convert.ToInt32(await comando.ExecuteScalarAsync(ct));
    }

    private static async Task<IResult> Listar(int? pagina, int? tamano, string? filtro, AssayLabDbContext db, CancellationToken ct)
    {
        pagina ??= 1;
        tamano ??= 20;
        if (pagina < 1 || tamano is < 1 or > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["paginacion"] = ["La página debe ser positiva y el tamaño debe estar entre 1 y 100."] }, statusCode: 422);
        var consulta = db.Solicitudes.AsNoTracking()
            .Include(x => x.Cliente).Include(x => x.Muestras).Include(x => x.AnalisisSolicitados)
            .AsSplitQuery();
        if (!string.IsNullOrWhiteSpace(filtro))
        {
            var termino = filtro.Trim();
            consulta = consulta.Where(x => EF.Functions.ILike(x.NumeroOrden, $"%{termino}%")
                || EF.Functions.ILike(x.Cliente.RazonSocial, $"%{termino}%")
                || EF.Functions.ILike(x.Cliente.Identificacion, $"%{termino}%"));
        }
        var total = await consulta.CountAsync(ct);
        var items = await consulta.OrderByDescending(x => x.AnioOrden).ThenByDescending(x => x.SecuenciaOrden)
            .Skip((pagina.Value - 1) * tamano.Value).Take(tamano.Value).ToListAsync(ct);
        return Results.Ok(new PaginaSolicitudesRespuesta(items.Select(Respuesta).ToList(), pagina.Value, tamano.Value, total));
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
        var casoEstudioId = req.CasoEstudioId ?? x.CasoEstudioId;
        if (!await CasoYAnalisisValidosAsync(casoEstudioId, req.AnalisisIds, db, ct)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["casoEstudioId"] = ["El caso de estudio no existe o los análisis no pertenecen al caso seleccionado."] }, statusCode: 422);
        try { if (req.Cliente is not null) x.Cliente.Actualizar(req.Cliente.RazonSocial ?? x.Cliente.RazonSocial, req.Cliente.Email ?? x.Cliente.Email, req.Cliente.Telefono ?? x.Cliente.Telefono, req.Cliente.Direccion ?? x.Cliente.Direccion); x.Actualizar(req.TipoServicio, casoEstudioId, req.Muestras, req.AnalisisIds); await db.SaveChangesAsync(ct); }
        catch (ArgumentException ex) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["solicitud"] = [ex.Message] }, statusCode: 422); }
        http.HttpContext.Response.Headers.ETag = Etag(x.Version);
        return Results.Ok(Respuesta(x));
    }

    private static async Task<IResult> Validar(Guid id, AssayLabDbContext db, CancellationToken ct)
    { var x = await db.Solicitudes.Include(x => x.Cliente).Include(x => x.Muestras).Include(x => x.AnalisisSolicitados).FirstOrDefaultAsync(x => x.Id == id, ct); if (x is null) return Results.NotFound(); var completa = x.Validar(); await db.SaveChangesAsync(ct); return Results.Ok(new ValidacionRespuesta(completa, x.Faltantes())); }

    private static bool TryIfMatch(HttpRequest request, uint version, out IResult? error)
    { error = null; var raw = request.Headers.IfMatch.ToString().Trim(); raw = raw.StartsWith("W/", StringComparison.OrdinalIgnoreCase) ? raw[2..] : raw; raw = raw.Trim('"'); if (!uint.TryParse(raw, out var recibido) || recibido != version) { error = Results.StatusCode(StatusCodes.Status412PreconditionFailed); return false; } return true; }
    private static string Etag(uint version) => $"\"{version}\"";
    private static async Task<bool> CasoYAnalisisValidosAsync(Guid? casoEstudioId, IReadOnlyList<Guid>? analisisIds, AssayLabDbContext db, CancellationToken ct)
    {
        if (casoEstudioId is null) return true;
        if (!await db.CasosEstudio.AnyAsync(x => x.Id == casoEstudioId && x.Activo, ct)) return false;
        var ids = analisisIds?.Distinct().ToArray() ?? [];
        if (ids.Length == 0) return true;
        return await db.CasoEstudioAnalisis.CountAsync(x => x.CasoEstudioId == casoEstudioId && ids.Contains(x.AnalisisId), ct) == ids.Length;
    }
    private static SolicitudRespuesta Respuesta(Solicitud x) => new(x.Id, x.NumeroOrden, x.Estado.ToString().ToUpperInvariant(), x.ClienteId, new ClienteRespuesta(x.Cliente.Id, x.Cliente.Identificacion, x.Cliente.RazonSocial, x.Cliente.Email, x.Cliente.Telefono, x.Cliente.Direccion), x.TipoServicio, x.CasoEstudioId, x.Muestras.Select(m => new MuestraRespuesta(m.Id, m.Nombre, m.Matriz, m.Cantidad, m.Observaciones)).ToList(), x.AnalisisSolicitados.Select(a => a.AnalisisId).ToList(), x.Version);
    public sealed record ClienteEntrada(string Identificacion, string? RazonSocial, string? Email = null, string? Telefono = null, string? Direccion = null);
    public sealed record CrearSolicitudRequest(ClienteEntrada Cliente, string? TipoServicio, Guid? CasoEstudioId, IReadOnlyList<MuestraEntrada>? Muestras, IReadOnlyList<Guid>? AnalisisIds);
    public sealed record ActualizarSolicitudRequest(ClienteEntrada? Cliente, string? TipoServicio, Guid? CasoEstudioId, IReadOnlyList<MuestraEntrada>? Muestras, IReadOnlyList<Guid>? AnalisisIds);
    public sealed record ClienteRespuesta(Guid Id, string Identificacion, string RazonSocial, string? Email, string? Telefono, string? Direccion);
    public sealed record MuestraRespuesta(Guid Id, string Nombre, string? Matriz, string? Cantidad, string? Observaciones);
    public sealed record SolicitudRespuesta(Guid Id, string NumeroOrden, string Estado, Guid ClienteId, ClienteRespuesta Cliente, string? TipoServicio, Guid? CasoEstudioId, IReadOnlyList<MuestraRespuesta> Muestras, IReadOnlyList<Guid> AnalisisIds, uint Version);
    public sealed record PaginaSolicitudesRespuesta(IReadOnlyList<SolicitudRespuesta> Items, int Pagina, int Tamano, int Total);
    public sealed record ValidacionRespuesta(bool Completa, IReadOnlyList<string> Faltantes);
}
