using System.Data;
using System.Security.Claims;
using System.Text.Json;
using AssayLab.Api.Persistencia;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Resultados;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AssayLab.Api.OrdenesTrabajo;

public static partial class EndpointsOrdenesTrabajo
{
    public static IEndpointRouteBuilder MapearOrdenesTrabajo(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/ot")
            .RequireAuthorization(Permisos.OtBandeja)
            .WithTags("Órdenes de trabajo");

        grupo.MapGet("/bandeja-general", BandejaGeneral)
            .WithName("ListarBandejaGeneralOrdenesTrabajo")
            .WithSummary("Lista las órdenes activas y su avance.")
            .Produces<IReadOnlyList<OrdenTrabajoBandejaRespuesta>>()
            .Produces(401)
            .Produces(403);

        grupo.MapGet("/bandeja-personal", BandejaPersonal)
            .WithName("ListarBandejaPersonalOrdenesTrabajo")
            .WithSummary("Lista las órdenes tomadas por el analista actual, separadas por estado.")
            .Produces<IReadOnlyList<OrdenTrabajoBandejaRespuesta>>()
            .ProducesValidationProblem()
            .Produces(401)
            .Produces(403);

        grupo.MapGet("/conteos", ContarBandejas);
        grupo.MapGet("/bandeja", BandejaPaginada)
            .WithName("ListarPaginaBandejaOrdenesTrabajo")
            .WithSummary("Lista hasta 20 órdenes por vista, con filtros y alcance según el rol.")
            .ProducesValidationProblem()
            .Produces(401).Produces(403);
        grupo.MapGet("/{id:guid}/analisis", ObtenerPaginaAnalisis).WithName("ListarPaginaAnalisisOrdenTrabajo");

        grupo.MapPost("/{id:guid}/tomar", Tomar)
            .RequireAuthorization(Permisos.OtTomar)
            .WithName("TomarOrdenTrabajo")
            .WithSummary("Agrega una orden a la bandeja personal sin retirarla de la bandeja general.")
            .Produces<AsignacionOrdenTrabajoRespuesta>(200)
            .Produces<AsignacionOrdenTrabajoRespuesta>(201)
            .Produces(401)
            .Produces(403)
            .Produces(404)
            .Produces(409);

        grupo.MapPost("/{id:guid}/dejar", Dejar)
            .RequireAuthorization(Permisos.OtTomar)
            .WithName("DejarOrdenTrabajo")
            .WithSummary("Retira la orden de la bandeja personal solo si el analista no conserva análisis asignados.")
            .Produces(204).Produces(401).Produces(403).Produces(404).ProducesProblem(409);

        app.MapPost("/api/v1/ot/{id:guid}/enviar-a-informe", EnviarAInforme)
            .RequireAuthorization(Permisos.OtCerrar)
            .WithTags("Órdenes de trabajo")
            .WithName("EnviarOrdenTrabajoAInforme")
            .WithSummary("Cierra técnicamente una orden solo cuando todos sus análisis están completados.")
            .Produces<OrdenTrabajoRespuesta>()
            .Produces(401)
            .Produces(403)
            .Produces(404)
            .ProducesProblem(409)
            .ProducesProblem(412);

        app.MapGet("/api/v1/ot/{id:guid}", Obtener)
            .RequireAuthorization(Permisos.OtBandeja)
            .WithTags("Órdenes de trabajo")
            .WithName("ObtenerOrdenTrabajo")
            .WithSummary("Consulta una orden de trabajo y sus análisis sin información comercial.")
            .Produces<OrdenTrabajoRespuesta>()
            .Produces(404);

        app.MapPost("/api/v1/ot/{id:guid}/analisis/{otAnalisisId:guid}/seleccionar-variante", SeleccionarVariante)
            .RequireAuthorization(Permisos.ResultadoRegistrar)
            .WithTags("Órdenes de trabajo")
            .WithName("SeleccionarVarianteFormulaOrdenTrabajo")
            .WithSummary("Fija la variante activa que utilizará un análisis antes de iniciar su resultado.")
            .Produces<OrdenTrabajoRespuesta>()
            .ProducesValidationProblem(422)
            .Produces(401).Produces(403).Produces(404).ProducesProblem(409);

        app.MapPost("/api/v1/ot/{id:guid}/analisis/{otAnalisisId:guid}/tomar", TomarAnalisis)
            .RequireAuthorization(Permisos.ResultadoRegistrar)
            .WithTags("Órdenes de trabajo")
            .WithName("TomarAnalisisOrdenTrabajo")
            .WithSummary("Reserva exclusivamente un análisis para el analista actual.")
            .Produces<OrdenTrabajoRespuesta>()
            .Produces(401).Produces(403).Produces(404).ProducesProblem(409).ProducesProblem(412);

        app.MapPost("/api/v1/ot/{id:guid}/analisis/{otAnalisisId:guid}/liberar", LiberarAnalisis)
            .RequireAuthorization(Permisos.ResultadoRegistrar)
            .WithTags("Órdenes de trabajo")
            .WithName("LiberarAnalisisOrdenTrabajo")
            .WithSummary("Libera un análisis en curso para que pueda tomarlo otro analista.")
            .Produces<OrdenTrabajoRespuesta>()
            .Produces(401).Produces(403).Produces(404).ProducesProblem(409).ProducesProblem(412);
        MapearDatosMuestra(app);
        return app;
    }

    private static Task<IResult> BandejaGeneral(IServiceScopeFactory scopes, CancellationToken ct) =>
        ConsultarAsync(scopes, BandejaGeneralUnaVez, ct);

    private const int TamanoPagina = 20;

    private static readonly TimeSpan HoraEcuadorContinental = TimeSpan.FromHours(-5);

    private static Task<IResult> BandejaPaginada(string vista, int pagina, [AsParameters] FiltrosBandeja filtros, ClaimsPrincipal principal,
        IServiceScopeFactory scopes, CancellationToken ct)
    {
        if (pagina is < 1 or > 1_000_000 || vista is not ("general" or "editables" or "completadas" or "todas"))
            return Task.FromResult(Results.BadRequest());
        if ((filtros.Desde is { } desde && filtros.Hasta is { } hasta && desde > hasta)
            || filtros.Hasta == DateOnly.MaxValue)
            return Task.FromResult(Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["hasta"] = ["Indica una fecha final válida e igual o posterior a la inicial."],
            }));
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Task.FromResult(Results.Unauthorized());
        return ConsultarAsync(scopes, async (db, token) =>
        {
            var alcanceGlobal = false;
            if (vista is "completadas" or "todas")
            {
                alcanceGlobal = await TieneAlcanceGlobal(db, usuarioId, vista == "todas", token);
                if (vista == "todas" && !alcanceGlobal) return Results.Forbid();
            }

            var consulta = db.OrdenesTrabajo.AsNoTracking().AsQueryable();
            consulta = vista switch
            {
                "general" => OrdenesActivas(consulta),
                "editables" => OrdenesEditables(consulta, usuarioId),
                "completadas" => OrdenesFinalizadas(consulta, alcanceGlobal ? null : usuarioId),
                _ => consulta,
            };
            consulta = AplicarFiltros(consulta, filtros, db);
            var ordenadas = vista == "general"
                ? consulta.OrderByDescending(x => x.Prioridad == PrioridadOrdenTrabajo.Urgente).ThenBy(x => x.CreadoEn)
                : consulta.OrderByDescending(x => x.ActualizadoEn);
            var filas = await ordenadas.ThenBy(x => x.Id)
                .Skip((pagina - 1) * TamanoPagina).Take(TamanoPagina + 1)
                .Select(x => new
                {
                    x.Id,
                    x.NumeroOrden,
                    x.Estado,
                    x.Prioridad,
                    x.CreadoEn,
                    x.SolicitudId,
                    Total = x.Analisis.Count,
                    Completados = x.Analisis.Count(a => a.Estado == EstadoOrdenTrabajoAnalisis.Completado),
                }).ToListAsync(token);
            var visibles = filas.Take(TamanoPagina).ToArray();
            var idsOrdenes = visibles.Select(x => x.Id).ToArray();
            var idsSolicitudes = visibles.Select(x => x.SolicitudId).Distinct().ToArray();
            var muestras = await db.Muestras.AsNoTracking()
                .Where(m => idsSolicitudes.Contains(m.SolicitudId))
                .Select(m => new { m.SolicitudId, Nombre = m.Descripcion ?? m.Nombre })
                .ToArrayAsync(token);
            var muestrasPorSolicitud = muestras.GroupBy(m => m.SolicitudId)
                .ToDictionary(g => g.Key, g => g.Select(m => m.Nombre).Distinct().Order().ToArray());
            var asignaciones = await db.AsignacionesOrdenTrabajo.AsNoTracking()
                .Where(a => idsOrdenes.Contains(a.OrdenTrabajoId))
                .OrderBy(a => a.CreadoEn)
                .Select(a => new { a.OrdenTrabajoId, a.UsuarioId, a.CreadoEn })
                .ToArrayAsync(token);
            var asignacionesPorOrden = asignaciones.GroupBy(a => a.OrdenTrabajoId)
                .ToDictionary(g => g.Key, g => g.ToArray());
            var nombres = await ObtenerNombresAnalistasAsync(asignaciones.Select(a => a.UsuarioId), db, token);
            var items = visibles.Select(x => new OrdenTrabajoBandejaRespuesta(
                x.Id, x.NumeroOrden, x.Estado.ToString(), x.Prioridad.ToString(), x.CreadoEn,
                CalcularAvance(x.Total, x.Completados), x.Total, x.Completados,
                muestrasPorSolicitud.GetValueOrDefault(x.SolicitudId) ?? [],
                (asignacionesPorOrden.GetValueOrDefault(x.Id) ?? []).Select(a => new AnalistaAsignadoRespuesta(a.UsuarioId,
                    nombres.GetValueOrDefault(a.UsuarioId, "Analista"), a.CreadoEn)).ToArray())).ToArray();
            return Results.Ok(new { items, pagina, haySiguiente = filas.Count > TamanoPagina });
        }, ct);
    }

    private static Task<bool> TieneAlcanceGlobal(AssayLabDbContext db, Guid usuarioId, bool incluirSecretaria, CancellationToken ct) =>
        (from asignacion in db.UserRoles
         join rol in db.Roles on asignacion.RoleId equals rol.Id
         where asignacion.UserId == usuarioId &&
             (rol.Name == "ADMIN" || (incluirSecretaria && rol.Name == "SECRETARIA"))
         select rol.Id).AnyAsync(ct);

    private static async Task<IResult> ContarBandejas(ClaimsPrincipal principal, IAuthorizationService autorizacion,
        IServiceScopeFactory scopes, CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var puedeRegistrar = (await autorizacion.AuthorizeAsync(principal, Permisos.ResultadoRegistrar)).Succeeded;
        return await ConsultarAsync(scopes, async (db, token) =>
        {
            var consulta = db.OrdenesTrabajo.AsNoTracking();
            if (!puedeRegistrar)
            {
                if (!await TieneAlcanceGlobal(db, usuarioId, incluirSecretaria: true, token)) return Results.Forbid();
                return Results.Ok(new { general = await consulta.CountAsync(token) });
            }

            var alcanceGlobal = await TieneAlcanceGlobal(db, usuarioId, incluirSecretaria: false, token);
            return Results.Ok(new
            {
                general = await OrdenesActivas(consulta).CountAsync(token),
                editables = await OrdenesEditables(consulta, usuarioId).CountAsync(token),
                completadas = await OrdenesFinalizadas(consulta, alcanceGlobal ? null : usuarioId).CountAsync(token),
            });
        }, ct);
    }

    private static IQueryable<OrdenTrabajo> OrdenesEditables(IQueryable<OrdenTrabajo> consulta, Guid usuarioId) =>
        OrdenesActivas(consulta).Where(x => x.Asignaciones.Any(a => a.UsuarioId == usuarioId));

    private static IQueryable<OrdenTrabajo> OrdenesActivas(IQueryable<OrdenTrabajo> consulta) =>
        consulta.Where(x => x.Estado == EstadoOrdenTrabajo.Pendiente || x.Estado == EstadoOrdenTrabajo.EnProceso);

    private static IQueryable<OrdenTrabajo> OrdenesFinalizadas(IQueryable<OrdenTrabajo> consulta, Guid? participante)
    {
        consulta = consulta.Where(x => x.Estado == EstadoOrdenTrabajo.Completada || x.Estado == EstadoOrdenTrabajo.EnviadaAInforme);
        if (participante is not { } usuarioId) return consulta;
        return consulta.Where(x => x.EnviadaAInformePorId == usuarioId
            || x.Analisis.Any(a => a.Estado == EstadoOrdenTrabajoAnalisis.Completado && a.AnalistaAsignadoId == usuarioId));
    }

    private static IQueryable<OrdenTrabajo> AplicarFiltros(IQueryable<OrdenTrabajo> consulta, FiltrosBandeja filtros, AssayLabDbContext db)
    {
        if (!string.IsNullOrWhiteSpace(filtros.Buscar))
        {
            var patron = PatronBusqueda(filtros.Buscar);
            consulta = consulta.Where(x => EF.Functions.ILike(x.NumeroOrden, patron)
                || db.Muestras.Any(m => m.SolicitudId == x.SolicitudId
                    && EF.Functions.ILike(m.Descripcion ?? m.Nombre, patron)));
        }
        if (!string.IsNullOrWhiteSpace(filtros.Analista))
        {
            var patron = PatronBusqueda(filtros.Analista);
            var ids = db.Users.Where(u => EF.Functions.ILike(u.Nombre, patron)
                || (u.Email != null && EF.Functions.ILike(u.Email, patron))).Select(u => u.Id);
            consulta = consulta.Where(x => x.Asignaciones.Any(a => ids.Contains(a.UsuarioId)));
        }
        if (filtros.Estado is { } estado) consulta = consulta.Where(x => x.Estado == estado);
        if (filtros.Prioridad is { } prioridad) consulta = consulta.Where(x => x.Prioridad == prioridad);
        if (filtros.Desde is { } desde)
        {
            var inicio = new DateTimeOffset(desde.ToDateTime(TimeOnly.MinValue), HoraEcuadorContinental).UtcDateTime;
            consulta = consulta.Where(x => x.CreadoEn >= inicio);
        }
        if (filtros.Hasta is { } hasta)
        {
            var finExclusivo = new DateTimeOffset(hasta.AddDays(1).ToDateTime(TimeOnly.MinValue), HoraEcuadorContinental).UtcDateTime;
            consulta = consulta.Where(x => x.CreadoEn < finExclusivo);
        }
        return consulta;
    }

    private static string PatronBusqueda(string texto) =>
        $"%{texto.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";

    private static Task<IResult> ObtenerPaginaAnalisis(Guid id, int pagina, IServiceScopeFactory scopes, CancellationToken ct)
    {
        if (pagina is < 1 or > 1_000_000) return Task.FromResult(Results.BadRequest());
        return ConsultarAsync(scopes, async (db, token) =>
        {
            var totales = await db.OrdenesTrabajo.AsNoTracking().Where(x => x.Id == id)
                .Select(x => new
                {
                    Total = x.Analisis.Count,
                    Disponibles = x.Analisis.Count(a => a.Estado != EstadoOrdenTrabajoAnalisis.Completado && a.AnalistaAsignadoId == null),
                    EnCurso = x.Analisis.Count(a => a.Estado != EstadoOrdenTrabajoAnalisis.Completado && a.AnalistaAsignadoId != null),
                    Completados = x.Analisis.Count(a => a.Estado == EstadoOrdenTrabajoAnalisis.Completado),
                }).SingleOrDefaultAsync(token);
            if (totales is null) return Results.NotFound();
            var ids = await db.OrdenesTrabajoAnalisis.AsNoTracking().Where(x => x.OrdenTrabajoId == id)
                .OrderBy(x => x.MuestraNombre)
                .ThenBy(x => db.FormulasDependencias.Any(d => d.FormulaVersionId == (x.Resultado.FormulaVersionId
                    ?? db.CotizacionesLineas.Where(l => l.CotizacionId == x.OrdenTrabajo.CotizacionId && l.AnalisisId == x.AnalisisId).Select(l => l.FormulaVersionId).FirstOrDefault())))
                .ThenBy(x => x.CodigoAnalisis.ToUpper() == "HUMEDAD" || x.CodigoAnalisis.ToUpper() == "HUM" ? 0
                    : new[] { "PORCENI", "CENIZAS", "CEN" }.Contains(x.CodigoAnalisis.ToUpper()) ? 1
                    : new[] { "PROTEINA", "PROT" }.Contains(x.CodigoAnalisis.ToUpper()) ? 2
                    : new[] { "GRASA-TOTAL", "GRA" }.Contains(x.CodigoAnalisis.ToUpper()) ? 3
                    : new[] { "FIC", "FIBC", "FIBRA" }.Contains(x.CodigoAnalisis.ToUpper()) ? 4
                    : new[] { "CANOFI", "CARTOT", "CARBOHIDRATOS" }.Contains(x.CodigoAnalisis.ToUpper()) ? 5
                    : new[] { "ENERGIA", "ENER" }.Contains(x.CodigoAnalisis.ToUpper()) ? 6
                    : new[] { "SODIO", "CLSO-VOL" }.Contains(x.CodigoAnalisis.ToUpper()) || EF.Functions.ILike(x.DescripcionAnalisis, "%sodio%") ? 7 : 8)
                .ThenBy(x => x.CodigoAnalisis).ThenBy(x => x.Id)
                .Skip((pagina - 1) * TamanoPagina).Take(TamanoPagina).Select(x => x.Id).ToArrayAsync(token);
            var orden = await db.OrdenesTrabajo.AsNoTracking().AsSingleQuery()
                .Include(x => x.Analisis.Where(a => ids.Contains(a.Id)))
                .ThenInclude(x => x.Resultado).ThenInclude(x => x.Campos.Where(c => c.Clave == "valor"))
                .Include(x => x.Asignaciones).SingleOrDefaultAsync(x => x.Id == id, token);
            if (orden is null) return Results.NotFound();
            var detalle = await MapearDetalleAsync(orden, db, token);
            var porId = detalle.Analisis.ToDictionary(x => x.Id);
            return Results.Ok(new
            {
                detalle = detalle with { AvancePorcentaje = CalcularAvance(totales.Total, totales.Completados), Analisis = ids.Where(porId.ContainsKey).Select(x => porId[x]).ToArray() },
                pagina,
                totales.Total,
                totales.Disponibles,
                totales.EnCurso,
                totales.Completados,
            });
        }, ct);
    }

    private static async Task<IResult> BandejaGeneralUnaVez(AssayLabDbContext db, CancellationToken ct)
    {
        var ordenes = await OrdenesActivas(ConsultaBandeja(db))
            .OrderByDescending(x => x.Prioridad == PrioridadOrdenTrabajo.Urgente)
            .ThenBy(x => x.CreadoEn)
            .ToListAsync(ct);
        return Results.Ok(await MapearBandejaAsync(ordenes, db, ct));
    }

    private static async Task<IResult> BandejaPersonal(
        string? estado,
        ClaimsPrincipal principal,
        IServiceScopeFactory scopes,
        CancellationToken ct) =>
        await ConsultarAsync(scopes, (db, token) => BandejaPersonalUnaVez(estado, principal, db, token), ct);

    private static async Task<IResult> BandejaPersonalUnaVez(
        string? estado, ClaimsPrincipal principal, AssayLabDbContext db, CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var filtro = string.IsNullOrWhiteSpace(estado) ? "editables" : estado.Trim().ToLowerInvariant();
        if (filtro is not ("editables" or "completadas"))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["estado"] = ["El estado debe ser 'editables' o 'completadas'."],
            });

        var consulta = ConsultaBandeja(db);
        consulta = filtro == "editables"
            ? OrdenesActivas(consulta).Where(x => x.Asignaciones.Any(a => a.UsuarioId == usuarioId))
            : OrdenesFinalizadas(consulta, usuarioId);
        var ordenes = await consulta.OrderByDescending(x => x.ActualizadoEn).ToListAsync(ct);
        return Results.Ok(await MapearBandejaAsync(ordenes, db, ct));
    }

    // Solo lecturas: cada reintento obtiene una conexión/contexto nuevos, sin repetir escrituras.
    private static async Task<IResult> ConsultarAsync(
        IServiceScopeFactory scopes,
        Func<AssayLabDbContext, CancellationToken, Task<IResult>> consulta,
        CancellationToken ct)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limite.CancelAfter(TimeSpan.FromSeconds(12));
        try
        {
            return await ReintentoPostgreSql.EjecutarAsync(async () =>
            {
                limite.Token.ThrowIfCancellationRequested();
                await using var scope = scopes.CreateAsyncScope();
                return await consulta(scope.ServiceProvider.GetRequiredService<AssayLabDbContext>(), limite.Token);
            }, limite.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested && limite.IsCancellationRequested)
        {
            return Results.Problem(
                title: "La consulta de la orden tardó demasiado. Intenta nuevamente.", statusCode: 503);
        }
    }

    private static async Task<IResult> Tomar(
        Guid id,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        IAuditoria auditoria,
        TimeProvider reloj,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var orden = await db.OrdenesTrabajo.Include(x => x.Asignaciones).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (orden is null) return Results.NotFound();
        if (orden.Estado is EstadoOrdenTrabajo.Completada or EstadoOrdenTrabajo.EnviadaAInforme)
            return Results.Conflict(new { title = "La orden ya fue completada y no se puede tomar." });

        var existente = orden.Asignaciones.SingleOrDefault(x => x.UsuarioId == usuarioId);
        if (existente is not null)
            return Results.Ok(await MapearAsignacionAsync(existente, db, ct));

        orden.AsignarAnalista(usuarioId);
        var origen = await db.Solicitudes.Include(x => x.Muestras).SingleAsync(x => x.Id == orden.SolicitudId, ct);
        foreach (var muestra in origen.Muestras) muestra.RegistrarInicioEnsayo(reloj.GetUtcNow().UtcDateTime);
        db.Entry(origen).Property(x => x.ActualizadoEn).IsModified = true;
        var asignacion = orden.Asignaciones.Single(x => x.UsuarioId == usuarioId);
        auditoria.Registrar(new EventoAuditoriaNegocio(
            "OrdenTrabajo",
            orden.Id.ToString(),
            "ORDEN_TRABAJO_TOMADA",
            "OK",
            DespuesJson: JsonSerializer.Serialize(new { usuarioId })));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var concurrente = await db.AsignacionesOrdenTrabajo.AsNoTracking()
                .SingleOrDefaultAsync(x => x.OrdenTrabajoId == id && x.UsuarioId == usuarioId, ct);
            if (concurrente is not null) return Results.Ok(await MapearAsignacionAsync(concurrente, db, ct));
            return Results.Problem(statusCode: 412, title: "La orden o sus datos cambiaron. Actualiza antes de tomarla.");
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            var creadaConcurrentemente = await db.AsignacionesOrdenTrabajo.AsNoTracking()
                .SingleOrDefaultAsync(x => x.OrdenTrabajoId == id && x.UsuarioId == usuarioId, ct);
            if (creadaConcurrentemente is null) throw;
            return Results.Ok(await MapearAsignacionAsync(creadaConcurrentemente, db, ct));
        }

        return Results.Created($"/api/v1/ot/{id}", await MapearAsignacionAsync(asignacion, db, ct));
    }

    private static async Task<IResult> Dejar(
        Guid id,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        try
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var orden = await db.OrdenesTrabajo
                .Include(x => x.Asignaciones)
                .Include(x => x.Analisis)
                .SingleOrDefaultAsync(x => x.Id == id, ct);
            if (orden is null) return Results.NotFound();
            var asignacion = orden.DejarAnalista(usuarioId);
            if (asignacion is null) return Results.NoContent();

            db.AsignacionesOrdenTrabajo.Remove(asignacion);
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "OrdenTrabajo", id.ToString(), "ORDEN_TRABAJO_DEJADA", "OK",
                AntesJson: JsonSerializer.Serialize(new { usuarioId, asignacionId = asignacion.Id })));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return Results.NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: ex.Message,
                extensions: new Dictionary<string, object?> { ["codigo"] = "ANALISIS_ASIGNADOS" });
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConflictoSalidaConcurrente();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException postgres
            && postgres.SqlState == PostgresErrorCodes.SerializationFailure)
        {
            return ConflictoSalidaConcurrente();
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.SerializationFailure)
        {
            return ConflictoSalidaConcurrente();
        }
    }

    private static IResult ConflictoSalidaConcurrente() => Results.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "La asignación cambió mientras intentabas dejar la orden. Actualiza la orden y vuelve a intentarlo.",
        extensions: new Dictionary<string, object?> { ["codigo"] = "ASIGNACION_CAMBIO" });

    private static Task<IResult> Obtener(Guid id, IServiceScopeFactory scopes, CancellationToken ct) =>
        ConsultarAsync(scopes, (db, token) => ObtenerUnaVez(id, db, token), ct);

    private static async Task<IResult> ObtenerUnaVez(Guid id, AssayLabDbContext db, CancellationToken ct)
    {
        var orden = await db.OrdenesTrabajo.AsNoTracking().AsSplitQuery()
            .Include(x => x.Analisis).ThenInclude(x => x.Resultado).ThenInclude(x => x.Campos)
            .Include(x => x.Asignaciones)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (orden is null) return Results.NotFound();
        return Results.Ok(await MapearDetalleAsync(orden, db, ct));
    }

    private static async Task<IResult> SeleccionarVariante(
        Guid id,
        Guid otAnalisisId,
        SeleccionarVarianteRequest? solicitud,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        if (solicitud is null || solicitud.FormulaVersionId == Guid.Empty)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["formulaVersionId"] = ["Selecciona una variante válida."],
            }, statusCode: 422);

        var orden = await db.OrdenesTrabajo
            .Include(x => x.Analisis).ThenInclude(x => x.Resultado).ThenInclude(x => x.Campos)
            .Include(x => x.Asignaciones)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (orden is null) return Results.NotFound();
        if (!orden.Asignaciones.Any(x => x.UsuarioId == usuarioId)) return Results.Forbid();
        var detalle = orden.Analisis.SingleOrDefault(x => x.Id == otAnalisisId);
        if (detalle is null) return Results.NotFound();
        if (detalle.AnalistaAsignadoId != usuarioId)
            return ConflictoAsignacion(detalle.AnalistaAsignadoId is null
                ? "Toma este análisis antes de seleccionar su variante."
                : "Otro analista está trabajando en este análisis.");
        if (detalle.Estado == EstadoOrdenTrabajoAnalisis.Completado
            || detalle.Resultado.Estado == EstadoResultadoAnalisis.Completado)
            return Results.Conflict(new { title = "La variante solo puede elegirse antes de completar el análisis." });
        var formulaCotizada = await db.CotizacionesLineas.AsNoTracking()
            .Where(l => l.CotizacionId == orden.CotizacionId && l.AnalisisId == detalle.AnalisisId)
            .Select(l => l.FormulaVersionId).SingleOrDefaultAsync(ct);
        if (formulaCotizada is Guid cotizadaId && solicitud.FormulaVersionId != cotizadaId)
            return Results.Conflict(new { title = "Este análisis conserva la fórmula seleccionada en cotización. Una modificación técnica requiere revisión del proceso." });

        var formula = await db.FormulasVersion.AsNoTracking()
            .Include(x => x.Variables)
            .Include(x => x.Constantes)
            .Include(x => x.Dependencias)
            .Include(x => x.CalculosDerivados)
            .Include(x => x.CasosPrueba)
            .SingleOrDefaultAsync(x => x.Id == solicitud.FormulaVersionId
                && x.AnalisisId == detalle.AnalisisId
                && (x.Estado == EstadoFormula.Activa || x.Id == formulaCotizada)
                && !x.SoloCotizacion, ct);
        if (formula is null)
            return Results.Conflict(new { title = "La variante seleccionada ya no está activa para este análisis." });
        if (!string.IsNullOrWhiteSpace(formula.Nombre))
            detalle.CambiarDescripcion(formula.Nombre);

        try
        {
            var versionAnterior = detalle.Resultado.FormulaVersionId;
            var medicionesAnteriores = detalle.Resultado.Campos.ToDictionary(x => x.Clave, x => x.Valor);
            if (formula.EsValorConstante())
            {
                detalle.Resultado.ConfigurarValorConstante(
                    formula.Id, formula.Expresion, formula.UnidadResultado);
            }
            else
            {
                var definiciones = formula.Variables.OrderBy(x => x.Orden).Select(x => new DefinicionCampoResultado(
                        x.Nombre,
                        x.Etiqueta,
                        x.Unidad,
                        x.Tipo switch
                        {
                            TipoVariableFormula.Decimal => TipoCampoResultado.Decimal,
                            TipoVariableFormula.Entero => TipoCampoResultado.Entero,
                            _ => TipoCampoResultado.Texto,
                        },
                        x.Orden))
                    .Concat(formula.Dependencias.OrderBy(x => x.Orden).Select(x => new DefinicionCampoResultado(
                        x.Nombre, $"Dependencia: {x.Etiqueta}", x.Unidad, TipoCampoResultado.Decimal,
                        formula.Variables.Count + x.Orden))).ToArray();
                if (versionAnterior is Guid anterior && anterior != formula.Id)
                    detalle.Resultado.ActualizarFormulaPendiente(
                        formula.Id, formula.UnidadResultado, definiciones, solicitud.ReiniciarMediciones);
                else
                    detalle.Resultado.ConfigurarFormula(
                        formula.Id, formula.UnidadResultado, definiciones);
            }
            if (versionAnterior != formula.Id)
                auditoria.Registrar(new EventoAuditoriaNegocio(
                    "OrdenTrabajoAnalisis", detalle.Id.ToString(), "FORMULA_OT_SELECCIONADA", "OK",
                    AntesJson: JsonSerializer.Serialize(new { formulaVersionId = versionAnterior, valores = medicionesAnteriores }),
                    DespuesJson: JsonSerializer.Serialize(new { formulaVersionId = formula.Id, usuarioId })));
            await db.SaveChangesAsync(ct);
            return Results.Ok(await MapearDetalleAsync(orden, db, ct));
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { title = ex.Message });
        }
    }

    private static async Task<IResult> TomarAnalisis(
        Guid id,
        Guid otAnalisisId,
        ClaimsPrincipal principal,
        IServiceScopeFactory scopes,
        TimeProvider reloj,
        CancellationToken ct)
    {
        // Una reserva es idempotente por usuario. Un contexto nuevo permite recuperarse
        // también si la conexión se perdió después de confirmar la transacción.
        return await ReintentoPostgreSql.EjecutarAsync(async () =>
        {
            ct.ThrowIfCancellationRequested();
            await using var scope = scopes.CreateAsyncScope();
            return await TomarAnalisisUnaVez(id, otAnalisisId, principal,
                scope.ServiceProvider.GetRequiredService<AssayLabDbContext>(),
                scope.ServiceProvider.GetRequiredService<IAuditoria>(), reloj, ct);
        });
    }

    private static async Task<IResult> TomarAnalisisUnaVez(
        Guid id,
        Guid otAnalisisId,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        IAuditoria auditoria,
        TimeProvider reloj,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var orden = await CargarOrdenEditableAsync(id, db, ct);
        if (orden is null) return Results.NotFound();
        if (!orden.Asignaciones.Any(x => x.UsuarioId == usuarioId))
            return ConflictoAsignacion("Primero toma la orden de trabajo para incorporarla a tu bandeja.");
        if (orden.Estado == EstadoOrdenTrabajo.EnviadaAInforme)
            return ConflictoAsignacion("La orden ya fue enviada a informe.");
        var detalle = orden.Analisis.SingleOrDefault(x => x.Id == otAnalisisId);
        if (detalle is null) return Results.NotFound();

        try
        {
            var formulaId = detalle.Resultado.FormulaVersionId ?? await db.CotizacionesLineas
                .Where(l => l.CotizacionId == orden.CotizacionId && l.AnalisisId == detalle.AnalisisId)
                .Select(l => l.FormulaVersionId).FirstOrDefaultAsync(ct);
            var requeridos = await db.FormulasDependencias.CountAsync(d => d.FormulaVersionId == formulaId && d.AnalisisId == detalle.AnalisisId, ct);
            if (requeridos > 0)
            {
                var disponibles = await db.OrdenesTrabajoAnalisis.CountAsync(a => a.OrdenTrabajoId == orden.Id
                    && a.MuestraId == detalle.MuestraId && a.Id != detalle.Id
                    && a.Estado == EstadoOrdenTrabajoAnalisis.Completado
                    && System.Text.RegularExpressions.Regex.IsMatch(a.Resultado.ValorCalculado ?? "", @"^-?\d+([.,]\d+)?$"), ct);
                if (disponibles < requeridos)
                    return Results.Conflict(new { title = $"Esta fórmula requiere {requeridos} resultados de otros análisis. Hay {disponibles} completados; faltan {requeridos - disponibles}. Completa primero los análisis que deseas usar." });
            }
            var ahora = reloj.GetUtcNow().UtcDateTime;
            var cambio = detalle.Tomar(usuarioId, ahora);
            if (cambio)
            {
                var origen = await db.Solicitudes.Include(x => x.Muestras).SingleAsync(x => x.Id == orden.SolicitudId, ct);
                origen.Muestras.Single(x => x.Id == detalle.MuestraId).RegistrarInicioEnsayo(ahora);
                db.Entry(origen).Property(x => x.ActualizadoEn).IsModified = true;
                auditoria.Registrar(new EventoAuditoriaNegocio(
                    "OrdenTrabajoAnalisis",
                    detalle.Id.ToString(),
                    "ANALISIS_OT_TOMADO",
                    "OK",
                    DespuesJson: JsonSerializer.Serialize(new { ordenTrabajoId = orden.Id, usuarioId, tomadoEn = ahora })));
                await db.SaveChangesAsync(ct);
            }
            await transaccion.CommitAsync(ct);
            return Results.Ok(await MapearDetalleAsync(orden, db, ct));
        }
        catch (InvalidOperationException ex)
        {
            return ConflictoAsignacion(ex.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaccion.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            var actual = await CargarOrdenEditableAsync(id, db, ct);
            if (actual is null) return Results.NotFound();
            var detalleActual = actual.Analisis.SingleOrDefault(x => x.Id == otAnalisisId);
            if (detalleActual is null) return Results.NotFound();
            if (detalleActual.AnalistaAsignadoId == usuarioId)
                return Results.Ok(await MapearDetalleAsync(actual, db, ct));
            return Results.Problem(
                statusCode: StatusCodes.Status412PreconditionFailed,
                title: "Otro analista tomó este análisis antes que tú.",
                extensions: new Dictionary<string, object?> { ["codigo"] = "ANALISIS_OCUPADO" });
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException postgres
            && postgres.SqlState == PostgresErrorCodes.SerializationFailure)
        {
            return Results.Problem(statusCode: StatusCodes.Status412PreconditionFailed,
                title: "La asignación cambió mientras tomabas el análisis. Actualiza la orden antes de continuar.",
                extensions: new Dictionary<string, object?> { ["codigo"] = "ANALISIS_ASIGNACION_CAMBIO" });
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.SerializationFailure)
        {
            return Results.Problem(statusCode: StatusCodes.Status412PreconditionFailed,
                title: "La asignación cambió mientras tomabas el análisis. Actualiza la orden antes de continuar.",
                extensions: new Dictionary<string, object?> { ["codigo"] = "ANALISIS_ASIGNACION_CAMBIO" });
        }
    }

    private static async Task<IResult> LiberarAnalisis(
        Guid id,
        Guid otAnalisisId,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var orden = await CargarOrdenEditableAsync(id, db, ct);
        if (orden is null) return Results.NotFound();
        var detalle = orden.Analisis.SingleOrDefault(x => x.Id == otAnalisisId);
        if (detalle is null) return Results.NotFound();

        try
        {
            var cambio = detalle.Liberar(usuarioId);
            if (cambio)
            {
                auditoria.Registrar(new EventoAuditoriaNegocio(
                    "OrdenTrabajoAnalisis",
                    detalle.Id.ToString(),
                    "ANALISIS_OT_LIBERADO",
                    "OK",
                    AntesJson: JsonSerializer.Serialize(new { ordenTrabajoId = orden.Id, usuarioId })));
                await db.SaveChangesAsync(ct);
            }
            return Results.Ok(await MapearDetalleAsync(orden, db, ct));
        }
        catch (InvalidOperationException ex)
        {
            return ConflictoAsignacion(ex.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status412PreconditionFailed,
                title: "La asignación del análisis cambió. Actualiza la orden antes de continuar.",
                extensions: new Dictionary<string, object?> { ["codigo"] = "ANALISIS_ASIGNACION_CAMBIO" });
        }
    }

    private static async Task<IResult> EnviarAInforme(
        Guid id,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        IAuditoria auditoria,
        TimeProvider reloj,
        CancellationToken ct)
    {
        if (!ObtenerUsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var orden = await db.OrdenesTrabajo
            .Include(x => x.Analisis).ThenInclude(x => x.Resultado).ThenInclude(x => x.Campos)
            .Include(x => x.Asignaciones)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (orden is null) return Results.NotFound();
        if (!orden.Asignaciones.Any(x => x.UsuarioId == usuarioId)) return Results.Forbid();
        if (orden.Estado == EstadoOrdenTrabajo.EnviadaAInforme)
            return Results.Ok(await MapearDetalleAsync(orden, db, ct));

        try
        {
            var ahora = reloj.GetUtcNow().UtcDateTime;
            var solicitud = await db.Solicitudes.Include(x => x.Muestras).SingleAsync(x => x.Id == orden.SolicitudId, ct);
            if (solicitud.Muestras.Any(x => x.OtrosOrganolepticos.Any(f => string.IsNullOrWhiteSpace(f.Resultado))))
                throw new InvalidOperationException("Completa los resultados de los parámetros organolépticos seleccionados antes de enviar a informe.");
            orden.EnviarAInforme(usuarioId, ahora);
            foreach (var muestra in solicitud.Muestras) muestra.RegistrarFinEnsayo(ahora);
            db.Entry(solicitud).Property(x => x.ActualizadoEn).IsModified = true;
            solicitud.EnviarAInforme();
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "OrdenTrabajo",
                orden.Id.ToString(),
                "ORDEN_TRABAJO_ENVIADA_A_INFORME",
                "OK",
                DespuesJson: JsonSerializer.Serialize(new
                {
                    orden.Estado,
                    orden.EnviadaAInformePorId,
                    orden.EnviadaAInformeEn,
                })));
            await db.SaveChangesAsync(ct);
            return Results.Ok(await MapearDetalleAsync(orden, db, ct));
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { title = ex.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var actual = await db.OrdenesTrabajo.AsNoTracking()
                .Include(x => x.Analisis).ThenInclude(x => x.Resultado).ThenInclude(x => x.Campos)
                .Include(x => x.Asignaciones)
                .SingleOrDefaultAsync(x => x.Id == id, ct);
            if (actual is null) return Results.NotFound();
            if (actual.Estado == EstadoOrdenTrabajo.EnviadaAInforme)
                return Results.Ok(await MapearDetalleAsync(actual, db, ct));
            return Results.Problem(
                statusCode: StatusCodes.Status412PreconditionFailed,
                title: "La orden fue modificada por otro usuario. Recargue antes de continuar.",
                extensions: new Dictionary<string, object?> { ["codigo"] = "ORDEN_CONFLICTO" });
        }
    }

    private static async Task<OrdenTrabajoRespuesta> MapearDetalleAsync(
        OrdenTrabajo orden,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var usuariosAnalistas = orden.Asignaciones.Select(x => x.UsuarioId)
            .Concat(orden.Analisis.Where(x => x.AnalistaAsignadoId is not null).Select(x => x.AnalistaAsignadoId!.Value))
            .Distinct().ToArray();
        var muestrasActuales = await db.Muestras.AsNoTracking().Where(x => x.SolicitudId == orden.SolicitudId)
            .ToDictionaryAsync(x => x.Id, x => x.Descripcion ?? x.Nombre, ct);
        var (nombres, roles) = await ObtenerIdentidadAnalistasAsync(usuariosAnalistas, db, ct);
        var tiposCaptura = await db.Analisis.AsNoTracking()
            .Where(x => orden.Analisis.Select(a => a.AnalisisId).Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.TieneFormula, ct);
        var idsAnalisis = orden.Analisis.Select(x => x.AnalisisId).Distinct().ToArray();
        var cotizadas = await db.CotizacionesLineas.AsNoTracking()
            .Where(x => x.CotizacionId == orden.CotizacionId && idsAnalisis.Contains(x.AnalisisId) && x.FormulaVersionId != null)
            .ToDictionaryAsync(x => x.AnalisisId, x => x.FormulaVersionId!.Value, ct);
        var formulasCongeladas = orden.Analisis
            .Where(x => x.Resultado.FormulaVersionId is not null)
            .Select(x => x.Resultado.FormulaVersionId!.Value)
            .Concat(cotizadas.Values).Distinct().ToArray();
        var secciones = await db.SolicitudesAnalisis.AsNoTracking()
            .Where(x => x.SolicitudId == orden.SolicitudId && x.MuestraId != null && idsAnalisis.Contains(x.AnalisisId))
            .ToDictionaryAsync(x => new { x.MuestraId, x.AnalisisId }, x => x.Seccion, ct);
        var formulasDisponibles = await db.FormulasVersion.AsNoTracking()
            .Where(x => (idsAnalisis.Contains(x.AnalisisId) && x.Estado == EstadoFormula.Activa && !x.SoloCotizacion)
                || formulasCongeladas.Contains(x.Id))
            .OrderBy(x => x.NumeroVersion)
            .Select(x => new
            {
                x.Id,
                x.AnalisisId,
                x.NumeroVersion,
                x.Estado,
                x.Expresion,
                x.UnidadResultado,
                x.Nombre,
                x.EscalaResultado,
                x.NumeroVariante,
                x.MetodoNorma,
                EsDirecta = x.Expresion == "resultado" && x.Variables.Any()
                    && !x.Constantes.Any() && !x.Dependencias.Any() && !x.CalculosDerivados.Any(),
                SinEntradas = !x.Variables.Any() && !x.Constantes.Any() && !x.Dependencias.Any()
                    && !x.CalculosDerivados.Any() && !x.CasosPrueba.Any(),
            })
            .ToListAsync(ct);
        var versionesFormula = formulasDisponibles.ToDictionary(x => x.Id, x => x.NumeroVersion);
        var variantesPorAnalisis = formulasDisponibles.Where(x => x.Estado == EstadoFormula.Activa)
            .GroupBy(x => x.AnalisisId)
            .ToDictionary(
                x => x.Key,
                x => (IReadOnlyList<VarianteFormulaRespuesta>)x.Select(formula =>
                {
                    var esConstante = formula.SinEntradas && decimal.TryParse(formula.Expresion,
                        System.Globalization.NumberStyles.Number,
                        System.Globalization.CultureInfo.InvariantCulture, out _);
                    return new VarianteFormulaRespuesta(
                        formula.Id,
                        formula.NumeroVersion,
                        formula.EsDirecta
                            ? "resultadoDirecto"
                            : esConstante ? "valorConstante" : "formula",
                        formula.EsDirecta
                            ? $"Resultado directo · {formula.UnidadResultado}"
                            : esConstante
                                ? $"Constante histórica: {formula.Expresion} {formula.UnidadResultado}".Trim()
                                : $"Fórmula V{formula.NumeroVersion}",
                        formula.UnidadResultado,
                        formula.Nombre,
                        formula.Expresion,
                        formula.EscalaResultado,
                        formula.NumeroVariante,
                        formula.MetodoNorma);
                }).ToArray());
        return new OrdenTrabajoRespuesta(
            orden.Id,
            orden.SolicitudId,
            orden.CotizacionId,
            orden.NumeroOrden,
            orden.Estado.ToString(),
            orden.Prioridad.ToString(),
            orden.DocumentoId,
            orden.CreadoEn,
            orden.EnviadaAInformePorId,
            orden.EnviadaAInformeEn,
            CalcularAvance(orden),
            orden.Asignaciones.OrderBy(x => x.CreadoEn)
                .Select(x => new AnalistaAsignadoRespuesta(x.UsuarioId, nombres.GetValueOrDefault(x.UsuarioId, "Analista"), x.CreadoEn, roles.GetValueOrDefault(x.UsuarioId)))
                .ToArray(),
            orden.Analisis.OrderBy(x => x.MuestraNombre).ThenBy(x => OrdenCalculo(x.CodigoAnalisis, x.DescripcionAnalisis)).ThenBy(x => x.CodigoAnalisis)
                .Select(x =>
                {
                    var esFormula = tiposCaptura.GetValueOrDefault(x.AnalisisId);
                    var valor = esFormula
                        ? x.Resultado.ValorCalculado
                        : x.Resultado.Campos.SingleOrDefault(c => c.Clave == "valor")?.Valor;
                    var tieneFormulaCotizada = cotizadas.TryGetValue(x.AnalisisId, out var formulaCotizada);
                    var formulaId = x.Resultado.FormulaVersionId ?? (tieneFormulaCotizada ? formulaCotizada : null);
                    return new OrdenTrabajoAnalisisRespuesta(
                        x.Id, x.MuestraId, muestrasActuales.GetValueOrDefault(x.MuestraId, x.MuestraNombre), x.AnalisisId, x.CodigoAnalisis,
                        x.DescripcionAnalisis, x.MetodoNorma, x.Unidad, x.Estado.ToString(),
                        esFormula ? "formula" : "directa",
                        formulaId,
                        formulaId is Guid versionId
                            ? versionesFormula.GetValueOrDefault(versionId)
                            : null,
                        variantesPorAnalisis.GetValueOrDefault(x.AnalisisId, []),
                        valor,
                        x.Resultado.UnidadResultado ?? x.Unidad,
                        x.Resultado.EditadoEn,
                        secciones.GetValueOrDefault(new { MuestraId = (Guid?)x.MuestraId, x.AnalisisId }),
                        x.AnalistaAsignadoId,
                        x.AnalistaAsignadoId is Guid analistaId ? nombres.GetValueOrDefault(analistaId, "Analista") : null,
                        x.AnalistaAsignadoEn,
                        x.AnalistaAsignadoId is Guid rolUsuarioId ? roles.GetValueOrDefault(rolUsuarioId) : null,
                        tieneFormulaCotizada);
                })
                .ToArray());
    }

    private static int OrdenCalculo(string codigo, string descripcion)
    {
        var clave = codigo.ToUpperInvariant();
        if (clave is "HUMEDAD" or "HUM") return 0;
        if (clave is "PORCENI" or "CENIZAS" or "CEN") return 1;
        if (clave is "PROTEINA" or "PROT") return 2;
        if (clave is "GRASA-TOTAL" or "GRA") return 3;
        if (clave is "FIC" or "FIBC" or "FIBRA") return 4;
        if (clave is "CANOFI" or "CARTOT" or "CARBOHIDRATOS") return 5;
        if (clave is "ENERGIA" or "ENER") return 6;
        if (clave is "SODIO" or "CLSO-VOL" || descripcion.Contains("Sodio", StringComparison.OrdinalIgnoreCase)) return 7;
        return 8;
    }

    private static IQueryable<OrdenTrabajo> ConsultaBandeja(AssayLabDbContext db) =>
        db.OrdenesTrabajo.AsNoTracking().Include(x => x.Analisis).Include(x => x.Asignaciones);

    private static async Task<IReadOnlyList<OrdenTrabajoBandejaRespuesta>> MapearBandejaAsync(
        IReadOnlyList<OrdenTrabajo> ordenes,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var usuariosAnalistas = ordenes.SelectMany(x => x.Asignaciones).Select(x => x.UsuarioId).Distinct().ToArray();
        var (nombres, roles) = await ObtenerIdentidadAnalistasAsync(usuariosAnalistas, db, ct);
        var solicitudes = ordenes.Select(x => x.SolicitudId).Distinct().ToArray();
        var muestras = await db.Muestras.AsNoTracking().Where(x => solicitudes.Contains(x.SolicitudId))
            .Select(x => new { x.SolicitudId, Nombre = x.Descripcion ?? x.Nombre }).ToListAsync(ct);
        return ordenes.Select(orden => new OrdenTrabajoBandejaRespuesta(
            orden.Id,
            orden.NumeroOrden,
            orden.Estado.ToString(),
            orden.Prioridad.ToString(),
            orden.CreadoEn,
            CalcularAvance(orden),
            orden.Analisis.Count,
            orden.Analisis.Count(x => x.Estado == EstadoOrdenTrabajoAnalisis.Completado),
            muestras.Where(x => x.SolicitudId == orden.SolicitudId).Select(x => x.Nombre).Distinct().Order().ToArray(),
            orden.Asignaciones.OrderBy(x => x.CreadoEn)
                .Select(x => new AnalistaAsignadoRespuesta(x.UsuarioId, nombres.GetValueOrDefault(x.UsuarioId, "Analista"), x.CreadoEn, roles.GetValueOrDefault(x.UsuarioId)))
                .ToArray())).ToArray();
    }

    private static async Task<Dictionary<Guid, string>> ObtenerNombresAnalistasAsync(
        IEnumerable<Guid> ids,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var unicos = ids.Distinct().ToArray();
        return unicos.Length == 0
            ? []
            : await db.Users.AsNoTracking().Where(x => unicos.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Nombre, ct);
    }

    private static async Task<(Dictionary<Guid, string> Nombres, Dictionary<Guid, string> Roles)> ObtenerIdentidadAnalistasAsync(
        Guid[] ids, AssayLabDbContext db, CancellationToken ct)
    {
        if (ids.Length == 0) return ([], []);
        var asignaciones = await (from usuario in db.Users.AsNoTracking()
                                  where ids.Contains(usuario.Id)
                                  join ur in db.UserRoles on usuario.Id equals ur.UserId into permisos
                                  from ur in permisos.DefaultIfEmpty()
                                  join rol in db.Roles on ur.RoleId equals rol.Id into roles
                                  from rol in roles.DefaultIfEmpty()
                                  select new { usuario.Id, usuario.Nombre, Rol = rol.Name }).ToListAsync(ct);
        var grupos = asignaciones.GroupBy(x => x.Id).ToArray();
        var nombres = grupos.ToDictionary(g => g.Key, g => g.First().Nombre);
        var porUsuario = grupos.Where(g => g.Any(x => x.Rol is not null)).ToDictionary(g => g.Key,
            g => string.Join(", ", g.Where(x => x.Rol is not null)
                .Select(x => Permisos.InformacionRoles.TryGetValue(x.Rol!, out var informacion)
                    ? informacion.Nombre : x.Rol!).Distinct().OrderBy(x => x)));
        return (nombres, porUsuario);
    }

    private static int CalcularAvance(OrdenTrabajo orden)
    {
        var completados = orden.Analisis.Count(x => x.Estado == EstadoOrdenTrabajoAnalisis.Completado);
        return CalcularAvance(orden.Analisis.Count, completados);
    }

    private static int CalcularAvance(int total, int completados) =>
        total == 0 ? 0 : (int)Math.Round(completados * 100m / total, MidpointRounding.AwayFromZero);

    private static async Task<AsignacionOrdenTrabajoRespuesta> MapearAsignacionAsync(
        AsignacionOrdenTrabajo asignacion,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var nombre = await db.Users.AsNoTracking().Where(x => x.Id == asignacion.UsuarioId)
            .Select(x => x.Nombre).SingleAsync(ct);
        return new AsignacionOrdenTrabajoRespuesta(asignacion.Id, asignacion.OrdenTrabajoId, asignacion.UsuarioId, nombre, asignacion.CreadoEn);
    }

    private static Task<OrdenTrabajo?> CargarOrdenEditableAsync(Guid id, AssayLabDbContext db, CancellationToken ct) =>
        db.OrdenesTrabajo
            .Include(x => x.Analisis).ThenInclude(x => x.Resultado).ThenInclude(x => x.Campos)
            .Include(x => x.Asignaciones)
            .SingleOrDefaultAsync(x => x.Id == id, ct);

    private static IResult ConflictoAsignacion(string mensaje) => Results.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: mensaje,
        extensions: new Dictionary<string, object?> { ["codigo"] = "ANALISIS_NO_DISPONIBLE" });

    private static bool ObtenerUsuarioId(ClaimsPrincipal principal, out Guid usuarioId) => Guid.TryParse(
        principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out usuarioId);

    public sealed record OrdenTrabajoRespuesta(
        Guid Id, Guid SolicitudId, Guid CotizacionId, string NumeroOrden, string Estado,
        string Prioridad, Guid? DocumentoId, DateTime CreadaEn,
        Guid? EnviadaAInformePorId, DateTime? EnviadaAInformeEn, int AvancePorcentaje,
        IReadOnlyList<AnalistaAsignadoRespuesta> AnalistasAsignados,
        IReadOnlyList<OrdenTrabajoAnalisisRespuesta> Analisis);

    public sealed record OrdenTrabajoAnalisisRespuesta(
        Guid Id, Guid MuestraId, string MuestraNombre, Guid AnalisisId, string CodigoAnalisis,
        string DescripcionAnalisis, string? MetodoNorma, string? Unidad, string Estado,
        string TipoCaptura, Guid? FormulaVersionId, int? FormulaVersion,
        IReadOnlyList<VarianteFormulaRespuesta> VariantesFormula, string? ValorResultado,
        string? UnidadResultado, DateTime? ResultadoRegistradoEn, string? Seccion = null,
        Guid? AnalistaAsignadoId = null, string? AnalistaAsignadoNombre = null,
        DateTime? AnalistaAsignadoEn = null, string? AnalistaAsignadoRol = null, bool TieneFormulaCotizada = false);

    public sealed record VarianteFormulaRespuesta(
        Guid Id, int NumeroVersion, string Tipo, string Resumen, string UnidadResultado,
        string? Nombre = null, string? Expresion = null, int? EscalaResultado = null,
        int NumeroVariante = 0, string? MetodoNorma = null);

    public sealed record SeleccionarVarianteRequest(Guid FormulaVersionId, bool ReiniciarMediciones = false);

    public sealed record AnalistaAsignadoRespuesta(Guid UsuarioId, string Nombre, DateTime TomadaEn, string? Rol = null);

    public sealed record FiltrosBandeja(
        string? Buscar, string? Analista, EstadoOrdenTrabajo? Estado, PrioridadOrdenTrabajo? Prioridad,
        DateOnly? Desde, DateOnly? Hasta);

    public sealed record OrdenTrabajoBandejaRespuesta(
        Guid Id, string NumeroOrden, string Estado, string Prioridad, DateTime CreadaEn,
        int AvancePorcentaje, int TotalAnalisis, int AnalisisCompletados,
        IReadOnlyList<string> Muestras, IReadOnlyList<AnalistaAsignadoRespuesta> AnalistasAsignados);

    public sealed record AsignacionOrdenTrabajoRespuesta(
        Guid Id, Guid OrdenTrabajoId, Guid UsuarioId, string NombreAnalista, DateTime TomadaEn);
}
