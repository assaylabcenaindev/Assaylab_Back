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
            return Results.Ok(await (from cliente in db.Clientes.AsNoTracking()
                                     where normalizada == null || cliente.Identificacion == normalizada
                                     join contacto in ContactoVigenteCliente.Consultar(db) on cliente.Id equals contacto.ClienteId into actuales
                                     from actual in actuales.DefaultIfEmpty()
                                     select new ClienteRespuesta(cliente.Id, cliente.Identificacion,
                                         actual!.Nombre ?? cliente.RazonSocial,
                                         actual.Email ?? cliente.Email, cliente.Telefono, cliente.Direccion, cliente.Celular)).ToListAsync(ct));
        }).WithName("ListarClientes")
            .WithSummary("Consulta clientes por identificación.")
            .Produces<IReadOnlyList<ClienteRespuesta>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);

        var solicitudes = app.MapGroup("/api/v1/solicitudes").WithTags("Solicitudes");
        solicitudes.MapGet("/conteos", ContarBandejas).RequireAuthorization(Permisos.SolicitudConsultar);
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
        solicitudes.MapDelete("/{id:guid}", EliminarBorrador).RequireAuthorization(Permisos.SolicitudEditar)
            .WithName("EliminarBorradorSolicitud")
            .WithSummary("Elimina únicamente una solicitud que todavía es borrador o está incompleta.")
            .Produces(StatusCodes.Status204NoContent).Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict).Produces(StatusCodes.Status412PreconditionFailed);
        solicitudes.MapPost("/{id:guid}/validar", Validar).RequireAuthorization(Permisos.SolicitudEditar)
            .WithName("ValidarSolicitud").Produces<ValidacionRespuesta>().Produces(StatusCodes.Status404NotFound);
        solicitudes.MapPost("/{id:guid}/enviar-revision", EnviarRevision).RequireAuthorization(Permisos.SolicitudEditar)
            .WithName("EnviarSolicitudRevisionCliente")
            .WithSummary("Envía una solicitud completa al portal del cliente para aprobación o corrección.")
            .Produces<SolicitudRespuesta>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        solicitudes.MapPut("/{id:guid}/muestras/trazabilidad", ActualizarTrazabilidad)
            .RequireAuthorization(Permisos.MuestraTrazabilidadEditar)
            .WithName("ActualizarTrazabilidadMuestras")
            .WithSummary("Completa recepción, ejecución y características de las muestras sin reabrir la solicitud comercial.")
            .Accepts<ActualizarTrazabilidadRequest>("application/json")
            .Produces<SolicitudRespuesta>()
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status412PreconditionFailed)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status409Conflict);
        solicitudes.MapGet("/{id:guid}/correo-revision", ObtenerCorreoRevision)
            .RequireAuthorization(Permisos.SolicitudConsultar)
            .WithName("ObtenerCorreoRevisionSolicitud")
            .Produces<EstadoCorreoRevision>().Produces(StatusCodes.Status204NoContent);
        solicitudes.MapPost("/{id:guid}/reenviar-revision", ReenviarRevision)
            .RequireAuthorization(Permisos.SolicitudEditar)
            .WithName("ReenviarCorreoRevisionSolicitud")
            .Produces<EstadoCorreoRevision>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        return app;
    }

    private static async Task<IResult> Crear(CrearSolicitudRequest? req, HttpResponse response, AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct)
    {
        if (req is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["solicitud"] = ["El cuerpo es obligatorio."] });
        if (req.Cliente is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["cliente"] = ["El cliente es obligatorio."] }, statusCode: 422);
        var analisisSolicitados = ObtenerAnalisisSolicitados(req.Muestras, req.AnalisisIds);
        if (!await CasoYAnalisisValidosAsync(req.CasoEstudioId, analisisSolicitados, db, ct)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["analisis"] = ["Selecciona análisis activos que tengan una variante publicada."] }, statusCode: 422);
        Cliente cliente;
        Solicitud solicitud;
        try
        {
            foreach (var muestra in req.Muestras ?? []) CamposMuestraPorEtapa.ValidarCapturaInicial(muestra);
            var identificacion = Cliente.Normalizar(req.Cliente.Identificacion);
            cliente = await db.Clientes.FirstOrDefaultAsync(x => x.Identificacion == identificacion, ct)
                ?? new Cliente(identificacion, req.Cliente.RazonSocial ?? "", req.Cliente.Email, req.Cliente.Telefono, req.Cliente.Direccion, req.Cliente.Celular);
            var contacto = await ContactoVigenteCliente.ObtenerAsync(db, cliente.Id, ct);
            if (db.Entry(cliente).State != EntityState.Detached && contacto is null)
                cliente.Actualizar(req.Cliente.RazonSocial ?? cliente.RazonSocial, req.Cliente.Email ?? cliente.Email, req.Cliente.Telefono ?? cliente.Telefono, req.Cliente.Direccion ?? cliente.Direccion, req.Cliente.Celular ?? cliente.Celular);
            else if (db.Entry(cliente).State == EntityState.Detached) db.Clientes.Add(cliente);
            var datosCliente = contacto is null ? req.Cliente
                : req.Cliente with { RazonSocial = contacto.Nombre, Email = contacto.Email };
            solicitud = new Solicitud(cliente, req.TipoServicio, req.CasoEstudioId);
            solicitud.Actualizar(
                req.TipoServicio,
                req.CasoEstudioId,
                req.Muestras ?? [],
                req.AnalisisIds ?? [],
                Facturacion(datosCliente, cliente),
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
        auditoria.Registrar(new EventoAuditoriaNegocio("SecuenciaOrden", solicitud.NumeroOrden, "NUMERO_ORDEN_ASIGNADO", "OK",
            JsonSerializer.Serialize(new { anio, ultimaSecuencia = numero - 1 }),
            JsonSerializer.Serialize(new { anio, ultimaSecuencia = numero, solicitud.NumeroOrden })));
        db.Solicitudes.Add(solicitud);
        try { await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); }
        catch (DbUpdateException) { return Results.Conflict(new { title = "No fue posible asignar un número de orden concurrente." }); }
        response.Headers.ETag = Etag(solicitud.Version);
        return Results.Created($"/api/v1/solicitudes/{solicitud.Id}", Respuesta(solicitud));
    }

    internal static async Task<int> SiguienteNumeroAsync(AssayLabDbContext db, int anio, CancellationToken ct)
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

    private static IQueryable<Solicitud> Borradores(IQueryable<Solicitud> consulta) =>
        consulta.Where(x => x.Estado == EstadoSolicitud.Borrador || x.Estado == EstadoSolicitud.Incompleta);

    private static async Task<IResult> ContarBandejas(AssayLabDbContext db, CancellationToken ct)
    {
        var consulta = db.Solicitudes.AsNoTracking();
        var borradores = Borradores(consulta).Select(x => x.Id);
        return Results.Ok(new
        {
            borradores = await borradores.CountAsync(ct),
            seguimiento = await consulta.CountAsync(x => !borradores.Contains(x.Id), ct),
        });
    }

    private static async Task<IResult> Listar(
        int? pagina, int? tamano, string? filtro, string? grupoEstado,
        string? cliente, string? identificacion, string? numeroOrden,
        AssayLabDbContext db, CancellationToken ct)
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
                || EF.Functions.ILike(x.FacturacionRazonSocial ?? x.Cliente.RazonSocial, $"%{termino}%")
                || EF.Functions.ILike(x.Cliente.Identificacion, $"%{termino}%"));
        }
        if (!string.IsNullOrWhiteSpace(cliente))
        {
            var nombre = cliente.Trim();
            consulta = consulta.Where(x => EF.Functions.ILike(x.FacturacionRazonSocial ?? x.Cliente.RazonSocial, $"%{nombre}%"));
        }
        if (!string.IsNullOrWhiteSpace(identificacion))
        {
            var documento = identificacion.Trim().Replace("-", "", StringComparison.Ordinal);
            consulta = consulta.Where(x => x.Cliente.Identificacion == documento);
        }
        if (!string.IsNullOrWhiteSpace(numeroOrden))
        {
            var numero = numeroOrden.Trim();
            consulta = consulta.Where(x => EF.Functions.ILike(x.NumeroOrden, $"%{numero}%"));
        }
        if (!string.IsNullOrWhiteSpace(grupoEstado))
        {
            var grupoNormalizado = grupoEstado.Trim().ToLowerInvariant();
            if (grupoNormalizado is not ("todas" or "borradores" or "seguimiento" or "listas" or "revision" or "correcciones" or "aprobadas" or "pendientescotizacion" or "cerradas"))
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["grupoEstado"] = ["Use todas, borradores, seguimiento, listas, revision, correcciones, aprobadas, pendientesCotizacion o cerradas."],
                }, statusCode: 422);

            var borradores = Borradores(db.Solicitudes).Select(x => x.Id);
            consulta = grupoNormalizado switch
            {
                "borradores" => Borradores(consulta),
                "seguimiento" => consulta.Where(x => !borradores.Contains(x.Id)),
                "listas" => consulta.Where(x => x.Estado == EstadoSolicitud.Completa),
                "revision" => consulta.Where(x => x.Estado == EstadoSolicitud.PendienteRevisionCliente),
                "correcciones" => consulta.Where(x => x.Estado == EstadoSolicitud.CorreccionSolicitada),
                "pendientescotizacion" => consulta.Where(x => x.Estado == EstadoSolicitud.SolicitudAprobada),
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

    private static async Task<IResult> EliminarBorrador(
        Guid id,
        HttpRequest http,
        AssayLabDbContext db,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        var solicitud = await db.Solicitudes
            .Include(x => x.Muestras)
            .Include(x => x.AnalisisSolicitados)
            .Include(x => x.RevisionesCliente)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (solicitud is null) return Results.NotFound();
        if (!TryIfMatch(http, solicitud.Version, out var error))
        {
            http.HttpContext.Response.Headers.ETag = Etag(solicitud.Version);
            return error!;
        }
        if (solicitud.Estado is not (EstadoSolicitud.Borrador or EstadoSolicitud.Incompleta))
            return Results.Conflict(new
            {
                title = "Solo se pueden eliminar solicitudes guardadas como borrador o incompletas. El seguimiento y el historial se conservan."
            });
        if (solicitud.RevisionesCliente.Count != 0)
            return Results.Conflict(new { title = "La solicitud ya tiene historial de revisión y no puede eliminarse." });

        auditoria.Registrar(new EventoAuditoriaNegocio(
            "Solicitud",
            solicitud.Id.ToString(),
            "BORRADOR_SOLICITUD_ELIMINADO",
            "OK",
            AntesJson: JsonSerializer.Serialize(new
            {
                solicitud.NumeroOrden,
                estado = solicitud.Estado.ToString(),
                muestras = solicitud.Muestras.Count,
                analisis = solicitud.AnalisisSolicitados.Count,
            })));
        db.Solicitudes.Remove(solicitud);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> Actualizar(Guid id, ActualizarSolicitudRequest? req, HttpRequest http, AssayLabDbContext db, CancellationToken ct)
    {
        var x = await db.Solicitudes.Include(x => x.Cliente).Include(x => x.Muestras).Include(x => x.AnalisisSolicitados).Include(x => x.RevisionesCliente).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (x is null) return Results.NotFound();
        if (!TryIfMatch(http, x.Version, out var error)) { http.HttpContext.Response.Headers.ETag = Etag(x.Version); return error!; }
        if (req is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["solicitud"] = ["El cuerpo es obligatorio."] });
        var casoEstudioId = req.CasoEstudioId ?? x.CasoEstudioId;
        var analisisSolicitados = req.AnalisisIds is not null || req.Muestras?.Any(m => m.AnalisisIds is not null || m.SeccionesAnalisis is not null) == true
            ? ObtenerAnalisisSolicitados(req.Muestras, req.AnalisisIds)
            : x.AnalisisSolicitados.Select(a => a.AnalisisId).Distinct().ToArray();
        if (!await CasoYAnalisisValidosAsync(casoEstudioId, analisisSolicitados, db, ct)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["analisis"] = ["Selecciona análisis activos que tengan una variante publicada."] }, statusCode: 422);
        try
        {
            foreach (var muestra in req.Muestras ?? [])
                CamposMuestraPorEtapa.ValidarCapturaInicial(muestra, x.Muestras.SingleOrDefault(m => m.Id == muestra.Id));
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

    private static async Task<IResult> ObtenerCorreoRevision(Guid id, ServicioPortalCliente portal, CancellationToken ct)
    {
        var correo = await portal.ObtenerEstadoCorreoRevisionAsync(id, ct);
        return correo is null ? Results.NoContent() : Results.Ok(correo);
    }

    private static async Task<IResult> ReenviarRevision(Guid id, ServicioPortalCliente portal, CancellationToken ct)
    {
        try
        {
            var correo = await portal.ReenviarRevisionSolicitudAsync(id, ct);
            return Results.Accepted($"/api/v1/solicitudes/{id}/correo-revision", correo);
        }
        catch (KeyNotFoundException) { return Results.NotFound(); }
        catch (ConflictoCuentaPortalException ex) { return Results.Conflict(new { title = ex.Message }); }
    }

    private static async Task<IResult> ActualizarTrazabilidad(
        Guid id,
        ActualizarTrazabilidadRequest? req,
        HttpRequest http,
        TimeProvider reloj,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var solicitud = await db.Solicitudes
            .Include(x => x.Cliente)
            .Include(x => x.Muestras)
            .Include(x => x.AnalisisSolicitados)
            .Include(x => x.RevisionesCliente)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (solicitud is null) return Results.NotFound();
        if (!TryIfMatch(http, solicitud.Version, out var error))
        {
            http.HttpContext.Response.Headers.ETag = Etag(solicitud.Version);
            return error!;
        }
        if (req?.Muestras is null || req.Muestras.Count == 0)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["muestras"] = ["Indica al menos una muestra cuya trazabilidad se va a completar."],
            }, statusCode: 422);
        var hoy = DateOnly.FromDateTime(reloj.GetUtcNow().UtcDateTime);
        var entradas = req.Muestras.Select(x => x.ConfirmarRecepcion && x.FechaRecepcion is null
            ? x with { FechaRecepcion = hoy }
            : x).ToArray();
        try
        {
            foreach (var entrada in entradas)
            {
                CamposMuestraPorEtapa.Validar(entrada, "preanalitica");
                var actual = solicitud.Muestras.SingleOrDefault(x => x.Id == entrada.MuestraId)
                    ?? throw new ArgumentException("La muestra no pertenece a la solicitud.");
                CamposMuestraPorEtapa.ValidarSoloParametros(entrada.Organolepticos, actual);
            }
            solicitud.ActualizarTrazabilidad(entradas);
            // El ETag protege el agregado, también cuando solo cambian sus muestras.
            db.Entry(solicitud).Property(x => x.ActualizadoEn).IsModified = true;
            await db.SaveChangesAsync(ct);
        }
        catch (ArgumentException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["muestras"] = [ex.Message] }, statusCode: 422);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.StatusCode(StatusCodes.Status412PreconditionFailed);
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { title = ex.Message });
        }
        http.HttpContext.Response.Headers.ETag = Etag(solicitud.Version);
        return Results.Ok(Respuesta(solicitud));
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
        return await db.Analisis.CountAsync(x => ids.Contains(x.Id) && x.Activo
            && db.FormulasVersion.Any(f => f.AnalisisId == x.Id && f.Estado == EstadoFormula.Activa), ct) == ids.Length;
    }
    private static IReadOnlyList<Guid> ObtenerAnalisisSolicitados(
        IReadOnlyList<MuestraEntrada>? muestras,
        IReadOnlyList<Guid>? analisisGlobales)
    {
        var porMuestra = muestras?.SelectMany(x => (x.AnalisisIds ?? [])
            .Concat(x.SeccionesAnalisis?.SelectMany(g => g.AnalisisIds) ?? [])) ?? [];
        return porMuestra.Concat(analisisGlobales ?? []).Distinct().ToArray();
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
            new OrganolepticosRespuesta(m.Color, m.Olor, m.Sabor, m.Textura, m.Aspecto, m.EstadoOrganoleptico, m.Apariencia, m.OtrosOrganolepticos),
            x.AnalisisSolicitados.Where(a => a.MuestraId is null || a.MuestraId == m.Id)
                .Select(a => a.AnalisisId).Distinct().ToList(),
            x.AnalisisSolicitados.Where(a => a.MuestraId == m.Id && a.Seccion != null)
                .GroupBy(a => new { a.OrdenSeccion, a.Seccion })
                .OrderBy(g => g.Key.OrdenSeccion)
                .Select(g => new SeccionAnalisisRespuesta(g.Key.Seccion!, g.Select(a => a.AnalisisId).ToList())).ToList(),
            m.DatosDocumentales)).ToList(),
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
    public sealed record ActualizarTrazabilidadRequest(IReadOnlyList<MuestraTrazabilidadEntrada> Muestras);
    public sealed record ClienteRespuesta(Guid Id, string Identificacion, string RazonSocial, string? Email, string? Telefono, string? Direccion, string? Celular);
    public sealed record DatosInformeRespuesta(string? RazonSocial, string? Direccion, string? Destinatario, string? Identificacion, string? Telefono, string? Email);
    public sealed record EntregaSolicitudRespuesta(FormaEntregaInforme? FormaInforme, string? EntregadoPor, string? RecibidoPor, DateOnly? FechaEnvio, DateOnly? FechaRecepcion);
    public sealed record InformacionSanitariaNutricionalRespuesta(bool Aplica, string? TipoEmpaque, string? TamanosPresentacion, string? TiempoVidaUtil, string? TamanoPorcion);
    public sealed record SuperficieRespuesta(bool Aplica, string? Descripcion, TipoSuperficie? Tipo, string? DimensionAreaMuestreada, string? Diluciones);
    public sealed record ValidacionDesinfectanteRespuesta(bool Aplica, string? TiemposAccion);
    public sealed record OrganolepticosRespuesta(string? Color, string? Olor, string? Sabor, string? Textura, string? Aspecto, string? Estado, string? Apariencia, IReadOnlyList<OrganolepticoAdicional>? Otros = null);
    public sealed record MuestraRespuesta(Guid Id, string Nombre, string? Matriz, string? Cantidad, string? Observaciones, string? Marca, string? Lote, DateOnly? FechaElaboracion, DateOnly? FechaVencimiento, ConservacionMuestra? Conservacion, InformacionSanitariaNutricionalRespuesta InformacionSanitariaNutricional, SuperficieRespuesta Superficie, ValidacionDesinfectanteRespuesta ValidacionDesinfectante, string? Descripcion, DateTime? FechaHoraToma, string? LugarToma, string? MuestraTomadaPor, DateOnly? FechaRecepcion, DateOnly? PeriodoEnsayoInicio, DateOnly? PeriodoEnsayoFin, string? CondicionesRecepcion, string? TemperaturaRecepcion, string? ContenidoDeclarado, string? ContenidoEncontrado, string? TipoEnvase, OrganolepticosRespuesta Organolepticos, IReadOnlyList<Guid> AnalisisIds, IReadOnlyList<SeccionAnalisisRespuesta> SeccionesAnalisis, DatosDocumentalesMuestra? DatosDocumentales = null);
    public sealed record SeccionAnalisisRespuesta(string Nombre, IReadOnlyList<Guid> AnalisisIds);
    public sealed record SolicitudRespuesta(Guid Id, string NumeroOrden, string Estado, Guid ClienteId, ClienteRespuesta Cliente, DatosInformeRespuesta DatosInforme, EntregaSolicitudRespuesta Entrega, string? NumeroOfertaServicios, string? TipoServicio, Guid? CasoEstudioId, IReadOnlyList<MuestraRespuesta> Muestras, IReadOnlyList<Guid> AnalisisIds, uint Version, SolicitudRevisionRespuesta? RevisionCliente);
    public sealed record SolicitudRevisionRespuesta(Guid Id, int NumeroRevision, string Estado, string? Comentario, DateTime EnviadaEn, DateTime? RespondidaEn);
    public sealed record PaginaSolicitudesRespuesta(IReadOnlyList<SolicitudRespuesta> Items, int Pagina, int Tamano, int Total);
    public sealed record ValidacionRespuesta(bool Completa, IReadOnlyList<string> Faltantes, uint Version);
}
