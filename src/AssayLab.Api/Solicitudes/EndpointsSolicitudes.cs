using System.Text.Json;
using AssayLab.Api.Portal;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Formulas;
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
            return Results.Ok(await db.Clientes.AsNoTracking().Where(x => normalizada == null || x.Identificacion == normalizada).Select(x => new ClienteRespuesta(x.Id, x.Identificacion, x.RazonSocial, x.Email, x.Telefono, x.Direccion, x.Celular)).ToListAsync(ct));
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
        solicitudes.MapPost("/{id:guid}/enviar-revision", EnviarRevision).RequireAuthorization(Permisos.SolicitudEditar)
            .WithName("EnviarSolicitudRevisionCliente")
            .WithSummary("Envía una solicitud completa al portal del cliente para aprobación o corrección.")
            .Produces<SolicitudRespuesta>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return app;
    }

    private static async Task<IResult> Crear(CrearSolicitudRequest? req, HttpResponse response, AssayLabDbContext db, CancellationToken ct)
    {
        if (req is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["solicitud"] = ["El cuerpo es obligatorio."] });
        if (req.Cliente is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["cliente"] = ["El cliente es obligatorio."] }, statusCode: 422);
        if (!await CasoYAnalisisValidosAsync(req.CasoEstudioId, req.AnalisisIds, db, ct)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["casoEstudioId"] = ["El caso de estudio no existe o los análisis no pertenecen al caso seleccionado."] }, statusCode: 422);
        Cliente cliente;
        Solicitud solicitud;
        try
        {
            var identificacion = Cliente.Normalizar(req.Cliente.Identificacion);
            cliente = await db.Clientes.FirstOrDefaultAsync(x => x.Identificacion == identificacion, ct)
                ?? new Cliente(identificacion, req.Cliente.RazonSocial ?? "", req.Cliente.Email, req.Cliente.Telefono, req.Cliente.Direccion, req.Cliente.Celular);
            if (db.Entry(cliente).State != EntityState.Detached)
                cliente.Actualizar(req.Cliente.RazonSocial ?? cliente.RazonSocial, req.Cliente.Email ?? cliente.Email, req.Cliente.Telefono ?? cliente.Telefono, req.Cliente.Direccion ?? cliente.Direccion, req.Cliente.Celular ?? cliente.Celular);
            else db.Clientes.Add(cliente);
            solicitud = new Solicitud(cliente, req.TipoServicio, req.CasoEstudioId);
            solicitud.Actualizar(
                req.TipoServicio,
                req.CasoEstudioId,
                req.Muestras ?? [],
                req.AnalisisIds ?? [],
                Facturacion(req.Cliente, cliente),
                req.DatosInforme,
                req.Entrega,
                req.NumeroOfertaServicios);
        }
        catch (ArgumentException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["solicitud"] = [ex.Message] }, statusCode: 422);
        }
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

    private static async Task<IResult> Listar(int? pagina, int? tamano, string? filtro, string? grupoEstado, AssayLabDbContext db, CancellationToken ct)
    {
        pagina ??= 1;
        tamano ??= 20;
        if (pagina < 1 || tamano is < 1 or > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["paginacion"] = ["La página debe ser positiva y el tamaño debe estar entre 1 y 100."] }, statusCode: 422);
        var consulta = db.Solicitudes.AsNoTracking()
            .Include(x => x.Cliente).Include(x => x.Muestras).Include(x => x.AnalisisSolicitados).Include(x => x.RevisionesCliente)
            .AsSplitQuery();
        if (!string.IsNullOrWhiteSpace(filtro))
        {
            var termino = filtro.Trim();
            consulta = consulta.Where(x => EF.Functions.ILike(x.NumeroOrden, $"%{termino}%")
                || EF.Functions.ILike(x.Cliente.RazonSocial, $"%{termino}%")
                || EF.Functions.ILike(x.Cliente.Identificacion, $"%{termino}%"));
        }
        if (!string.IsNullOrWhiteSpace(grupoEstado))
        {
            var grupoNormalizado = grupoEstado.Trim().ToLowerInvariant();
            if (grupoNormalizado is not ("todas" or "borradores" or "listas" or "revision" or "aprobadas" or "cerradas"))
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["grupoEstado"] = ["Use todas, borradores, listas, revision, aprobadas o cerradas."],
                }, statusCode: 422);

            consulta = grupoNormalizado switch
            {
                "borradores" => consulta.Where(x =>
                    x.Estado == EstadoSolicitud.Borrador
                    || x.Estado == EstadoSolicitud.Incompleta
                    || x.Estado == EstadoSolicitud.CorreccionSolicitada),
                "listas" => consulta.Where(x => x.Estado == EstadoSolicitud.Completa),
                "revision" => consulta.Where(x => x.Estado == EstadoSolicitud.PendienteRevisionCliente),
                "aprobadas" => consulta.Where(x =>
                    x.Estado == EstadoSolicitud.SolicitudAprobada
                    || x.Estado == EstadoSolicitud.Cotizada
                    || x.Estado == EstadoSolicitud.Aprobada
                    || x.Estado == EstadoSolicitud.Pagada
                    || x.Estado == EstadoSolicitud.EnAnalisis
                    || x.Estado == EstadoSolicitud.EnInforme
                    || x.Estado == EstadoSolicitud.Finalizada),
                "cerradas" => consulta.Where(x => x.Estado == EstadoSolicitud.CerradaRechazada),
                _ => consulta,
            };
        }
        var total = await consulta.CountAsync(ct);
        var items = await consulta.OrderByDescending(x => x.AnioOrden).ThenByDescending(x => x.SecuenciaOrden)
            .Skip((pagina.Value - 1) * tamano.Value).Take(tamano.Value).ToListAsync(ct);
        return Results.Ok(new PaginaSolicitudesRespuesta(items.Select(Respuesta).ToList(), pagina.Value, tamano.Value, total));
    }

    private static async Task<IResult> Obtener(Guid id, HttpResponse http, AssayLabDbContext db, CancellationToken ct)
    {
        var x = await db.Solicitudes.AsNoTracking().Include(x => x.Cliente).Include(x => x.Muestras).Include(x => x.AnalisisSolicitados).Include(x => x.RevisionesCliente).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (x is null) return Results.NotFound();
        http.Headers.ETag = Etag(x.Version);
        return Results.Ok(Respuesta(x));
    }

    private static async Task<IResult> Actualizar(Guid id, ActualizarSolicitudRequest? req, HttpRequest http, AssayLabDbContext db, CancellationToken ct)
    {
        var x = await db.Solicitudes.Include(x => x.Cliente).Include(x => x.Muestras).Include(x => x.AnalisisSolicitados).Include(x => x.RevisionesCliente).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (x is null) return Results.NotFound();
        if (!TryIfMatch(http, x.Version, out var error)) { http.HttpContext.Response.Headers.ETag = Etag(x.Version); return error!; }
        if (req is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["solicitud"] = ["El cuerpo es obligatorio."] });
        var casoEstudioId = req.CasoEstudioId ?? x.CasoEstudioId;
        if (!await CasoYAnalisisValidosAsync(casoEstudioId, req.AnalisisIds, db, ct)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["casoEstudioId"] = ["El caso de estudio no existe o los análisis no pertenecen al caso seleccionado."] }, statusCode: 422);
        try
        {
            DatosFacturacionEntrada? facturacion = null;
            if (req.Cliente is not null)
            {
                if (Cliente.Normalizar(req.Cliente.Identificacion) != x.Cliente.Identificacion)
                    throw new ArgumentException("La identificación del cliente de una solicitud existente no puede cambiar.", nameof(req.Cliente));
                x.Cliente.Actualizar(req.Cliente.RazonSocial ?? x.Cliente.RazonSocial, req.Cliente.Email ?? x.Cliente.Email, req.Cliente.Telefono ?? x.Cliente.Telefono, req.Cliente.Direccion ?? x.Cliente.Direccion, req.Cliente.Celular ?? x.Cliente.Celular);
                facturacion = Facturacion(req.Cliente, x.Cliente);
            }
            x.Actualizar(req.TipoServicio, casoEstudioId, req.Muestras, req.AnalisisIds, facturacion, req.DatosInforme, req.Entrega, req.NumeroOfertaServicios);
            await db.SaveChangesAsync(ct);
        }
        catch (ArgumentException ex) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["solicitud"] = [ex.Message] }, statusCode: 422); }
        catch (InvalidOperationException ex) { return Results.Conflict(new { title = ex.Message }); }
        http.HttpContext.Response.Headers.ETag = Etag(x.Version);
        return Results.Ok(Respuesta(x));
    }

    private static async Task<IResult> Validar(Guid id, HttpResponse response, AssayLabDbContext db, CancellationToken ct)
    {
        var x = await db.Solicitudes.Include(x => x.Cliente).Include(x => x.Muestras).Include(x => x.AnalisisSolicitados).Include(x => x.RevisionesCliente).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (x is null) return Results.NotFound();
        bool completa;
        try { completa = x.Validar(); }
        catch (InvalidOperationException ex) { return Results.Conflict(new { title = ex.Message }); }
        await db.SaveChangesAsync(ct);
        response.Headers.ETag = Etag(x.Version);
        return Results.Ok(new ValidacionRespuesta(completa, x.Faltantes(), x.Version));
    }

    private static async Task<IResult> EnviarRevision(
        Guid id,
        ServicioPortalCliente portal,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var solicitud = await db.Solicitudes
            .Include(x => x.Cliente)
            .Include(x => x.Muestras)
            .Include(x => x.AnalisisSolicitados)
            .Include(x => x.RevisionesCliente)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (solicitud is null) return Results.NotFound();
        try
        {
            await portal.PrepararRevisionSolicitudAsync(solicitud, ct);
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return Results.Accepted($"/api/v1/solicitudes/{solicitud.Id}", Respuesta(solicitud));
        }
        catch (ConflictoCuentaPortalException ex)
        {
            await transaccion.RollbackAsync(ct);
            return Results.Conflict(new { title = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            await transaccion.RollbackAsync(ct);
            return Results.Conflict(new { title = ex.Message });
        }
    }

    private static bool TryIfMatch(HttpRequest request, uint version, out IResult? error)
    { error = null; var raw = request.Headers.IfMatch.ToString().Trim(); raw = raw.StartsWith("W/", StringComparison.OrdinalIgnoreCase) ? raw[2..] : raw; raw = raw.Trim('"'); if (!uint.TryParse(raw, out var recibido) || recibido != version) { error = Results.StatusCode(StatusCodes.Status412PreconditionFailed); return false; } return true; }
    private static string Etag(uint version) => $"\"{version}\"";
    private static async Task<bool> CasoYAnalisisValidosAsync(Guid? casoEstudioId, IReadOnlyList<Guid>? analisisIds, AssayLabDbContext db, CancellationToken ct)
    {
        var ids = analisisIds?.Distinct().ToArray() ?? [];
        if (casoEstudioId is null)
            return ids.Length == 0 || await db.Analisis.CountAsync(x => ids.Contains(x.Id) && x.Activo
                && db.FormulasVersion.Any(f => f.AnalisisId == x.Id && f.Estado == EstadoFormula.Activa), ct) == ids.Length;
        if (!await db.CasosEstudio.AnyAsync(x => x.Id == casoEstudioId && x.Activo, ct)) return false;
        if (ids.Length == 0) return true;
        return await db.CasoEstudioAnalisis.CountAsync(x => x.CasoEstudioId == casoEstudioId
            && ids.Contains(x.AnalisisId)
            && x.Analisis.Activo
            && db.FormulasVersion.Any(f => f.AnalisisId == x.AnalisisId && f.Estado == EstadoFormula.Activa), ct) == ids.Length;
    }
    private static DatosFacturacionEntrada Facturacion(ClienteEntrada entrada, Cliente cliente) => new(
        entrada.RazonSocial ?? cliente.RazonSocial,
        entrada.Direccion ?? cliente.Direccion,
        cliente.Identificacion,
        entrada.Telefono ?? cliente.Telefono,
        entrada.Celular ?? cliente.Celular,
        entrada.Email ?? cliente.Email);

    private static SolicitudRespuesta Respuesta(Solicitud x)
    {
        var revision = x.RevisionesCliente.OrderByDescending(r => r.NumeroRevision).FirstOrDefault();
        return new(
        x.Id,
        x.NumeroOrden,
        x.Estado.ToString().ToUpperInvariant(),
        x.ClienteId,
        new ClienteRespuesta(
            x.Cliente.Id,
            x.FacturacionIdentificacion ?? x.Cliente.Identificacion,
            x.FacturacionRazonSocial ?? x.Cliente.RazonSocial,
            x.FacturacionEmail ?? x.Cliente.Email,
            x.FacturacionTelefono ?? x.Cliente.Telefono,
            x.FacturacionDireccion ?? x.Cliente.Direccion,
            x.FacturacionCelular ?? x.Cliente.Celular),
        new DatosInformeRespuesta(x.InformeRazonSocial, x.InformeDireccion, x.InformeDestinatario, x.InformeIdentificacion, x.InformeTelefono, x.InformeEmail),
        new EntregaSolicitudRespuesta(x.FormaEntregaInforme, x.EntregadoPor, x.RecibidoPor, x.FechaEnvio, x.FechaRecepcion),
        x.NumeroOfertaServicios,
        x.TipoServicio,
        x.CasoEstudioId,
        x.Muestras.Select(m => new MuestraRespuesta(
            m.Id,
            m.Nombre,
            m.Matriz,
            m.Cantidad,
            m.Observaciones,
            m.Marca,
            m.Lote,
            m.FechaElaboracion,
            m.FechaVencimiento,
            m.Conservacion,
            new InformacionSanitariaNutricionalRespuesta(m.AplicaInformacionSanitariaNutricional, m.TipoEmpaque, m.TamanosPresentacion, m.TiempoVidaUtil, m.TamanoPorcion),
            new SuperficieRespuesta(m.AplicaSuperficie, m.DescripcionSuperficie, m.TipoSuperficie, m.DimensionAreaMuestreada, m.Diluciones),
            new ValidacionDesinfectanteRespuesta(m.AplicaValidacionDesinfectante, m.TiemposAccion),
            m.Descripcion, m.FechaHoraToma, m.LugarToma, m.MuestraTomadaPor, m.FechaRecepcion,
            m.PeriodoEnsayoInicio, m.PeriodoEnsayoFin, m.CondicionesRecepcion, m.TemperaturaRecepcion,
            m.ContenidoDeclarado, m.ContenidoEncontrado, m.TipoEnvase,
            new OrganolepticosRespuesta(m.Color, m.Olor, m.Sabor, m.Textura, m.Aspecto, m.EstadoOrganoleptico, m.Apariencia))).ToList(),
        x.AnalisisSolicitados.Select(a => a.AnalisisId).ToList(),
        x.Version,
        revision is null
            ? null
            : new SolicitudRevisionRespuesta(
                revision.Id,
                revision.NumeroRevision,
                revision.Estado.ToString(),
                revision.Comentario,
                revision.EnviadaEn,
                revision.RespondidaEn));
    }
    public sealed record ClienteEntrada(string Identificacion, string? RazonSocial, string? Email = null, string? Telefono = null, string? Direccion = null, string? Celular = null);
    public sealed record CrearSolicitudRequest(ClienteEntrada Cliente, string? TipoServicio, Guid? CasoEstudioId, IReadOnlyList<MuestraEntrada>? Muestras, IReadOnlyList<Guid>? AnalisisIds, DatosInformeEntrada? DatosInforme = null, EntregaSolicitudEntrada? Entrega = null, string? NumeroOfertaServicios = null);
    public sealed record ActualizarSolicitudRequest(ClienteEntrada? Cliente, string? TipoServicio, Guid? CasoEstudioId, IReadOnlyList<MuestraEntrada>? Muestras, IReadOnlyList<Guid>? AnalisisIds, DatosInformeEntrada? DatosInforme = null, EntregaSolicitudEntrada? Entrega = null, string? NumeroOfertaServicios = null);
    public sealed record ClienteRespuesta(Guid Id, string Identificacion, string RazonSocial, string? Email, string? Telefono, string? Direccion, string? Celular);
    public sealed record DatosInformeRespuesta(string? RazonSocial, string? Direccion, string? Destinatario, string? Identificacion, string? Telefono, string? Email);
    public sealed record EntregaSolicitudRespuesta(FormaEntregaInforme? FormaInforme, string? EntregadoPor, string? RecibidoPor, DateOnly? FechaEnvio, DateOnly? FechaRecepcion);
    public sealed record InformacionSanitariaNutricionalRespuesta(bool Aplica, string? TipoEmpaque, string? TamanosPresentacion, string? TiempoVidaUtil, string? TamanoPorcion);
    public sealed record SuperficieRespuesta(bool Aplica, string? Descripcion, TipoSuperficie? Tipo, string? DimensionAreaMuestreada, string? Diluciones);
    public sealed record ValidacionDesinfectanteRespuesta(bool Aplica, string? TiemposAccion);
    public sealed record OrganolepticosRespuesta(string? Color, string? Olor, string? Sabor, string? Textura, string? Aspecto, string? Estado, string? Apariencia);
    public sealed record MuestraRespuesta(Guid Id, string Nombre, string? Matriz, string? Cantidad, string? Observaciones, string? Marca, string? Lote, DateOnly? FechaElaboracion, DateOnly? FechaVencimiento, ConservacionMuestra? Conservacion, InformacionSanitariaNutricionalRespuesta InformacionSanitariaNutricional, SuperficieRespuesta Superficie, ValidacionDesinfectanteRespuesta ValidacionDesinfectante, string? Descripcion, DateTime? FechaHoraToma, string? LugarToma, string? MuestraTomadaPor, DateOnly? FechaRecepcion, DateOnly? PeriodoEnsayoInicio, DateOnly? PeriodoEnsayoFin, string? CondicionesRecepcion, string? TemperaturaRecepcion, string? ContenidoDeclarado, string? ContenidoEncontrado, string? TipoEnvase, OrganolepticosRespuesta Organolepticos);
    public sealed record SolicitudRespuesta(Guid Id, string NumeroOrden, string Estado, Guid ClienteId, ClienteRespuesta Cliente, DatosInformeRespuesta DatosInforme, EntregaSolicitudRespuesta Entrega, string? NumeroOfertaServicios, string? TipoServicio, Guid? CasoEstudioId, IReadOnlyList<MuestraRespuesta> Muestras, IReadOnlyList<Guid> AnalisisIds, uint Version, SolicitudRevisionRespuesta? RevisionCliente);
    public sealed record SolicitudRevisionRespuesta(Guid Id, int NumeroRevision, string Estado, string? Comentario, DateTime EnviadaEn, DateTime? RespondidaEn);
    public sealed record PaginaSolicitudesRespuesta(IReadOnlyList<SolicitudRespuesta> Items, int Pagina, int Tamano, int Total);
    public sealed record ValidacionRespuesta(bool Completa, IReadOnlyList<string> Faltantes, uint Version);
}
