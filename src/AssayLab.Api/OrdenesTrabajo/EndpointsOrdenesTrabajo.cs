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
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AssayLab.Api.OrdenesTrabajo;

public static class EndpointsOrdenesTrabajo
{
    public static IEndpointRouteBuilder MapearOrdenesTrabajo(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/ot")
            .RequireAuthorization(Permisos.OtBandeja)
            .WithTags("Órdenes de trabajo");

        grupo.MapGet("/bandeja-general", BandejaGeneral)
            .WithName("ListarBandejaGeneralOrdenesTrabajo")
            .WithSummary("Lista las órdenes que aún no fueron enviadas a informe y su avance.")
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

        grupo.MapPost("/{id:guid}/tomar", Tomar)
            .WithName("TomarOrdenTrabajo")
            .WithSummary("Agrega una orden a la bandeja personal sin retirarla de la bandeja general.")
            .Produces<AsignacionOrdenTrabajoRespuesta>(200)
            .Produces<AsignacionOrdenTrabajoRespuesta>(201)
            .Produces(401)
            .Produces(403)
            .Produces(404)
            .Produces(409);

        grupo.MapPost("/{id:guid}/dejar", Dejar)
            .RequireAuthorization("OT_TOMAR")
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
        return app;
    }

    private static Task<IResult> BandejaGeneral(IServiceScopeFactory scopes, CancellationToken ct) =>
        ConsultarAsync(scopes, BandejaGeneralUnaVez, ct);

    private static async Task<IResult> BandejaGeneralUnaVez(AssayLabDbContext db, CancellationToken ct)
    {
        var ordenes = await ConsultaBandeja(db)
            .Where(x => x.Estado != EstadoOrdenTrabajo.EnviadaAInforme)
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

        var consulta = ConsultaBandeja(db).Where(x => x.Asignaciones.Any(a => a.UsuarioId == usuarioId));
        consulta = filtro == "editables"
            ? consulta.Where(x => x.Estado != EstadoOrdenTrabajo.Completada && x.Estado != EstadoOrdenTrabajo.EnviadaAInforme)
            : consulta.Where(x => x.Estado == EstadoOrdenTrabajo.Completada || x.Estado == EstadoOrdenTrabajo.EnviadaAInforme);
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
        limite.CancelAfter(TimeSpan.FromSeconds(20));
        try
        {
            return await ReintentoPostgreSql.EjecutarAsync(async () =>
            {
                limite.Token.ThrowIfCancellationRequested();
                await using var scope = scopes.CreateAsyncScope();
                return await consulta(scope.ServiceProvider.GetRequiredService<AssayLabDbContext>(), limite.Token);
            });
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

        var formula = await db.FormulasVersion.AsNoTracking()
            .Include(x => x.Variables)
            .Include(x => x.Constantes)
            .Include(x => x.Dependencias)
            .Include(x => x.CalculosDerivados)
            .Include(x => x.CasosPrueba)
            .SingleOrDefaultAsync(x => x.Id == solicitud.FormulaVersionId
                && x.AnalisisId == detalle.AnalisisId
                && x.Estado == EstadoFormula.Activa, ct);
        if (formula is null)
            return Results.Conflict(new { title = "La variante seleccionada ya no está activa para este análisis." });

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
            var ahora = reloj.GetUtcNow().UtcDateTime;
            var cambio = detalle.Tomar(usuarioId, ahora);
            if (cambio)
            {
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
            orden.EnviarAInforme(usuarioId, ahora);
            var solicitud = await db.Solicitudes.SingleAsync(x => x.Id == orden.SolicitudId, ct);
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
        var nombres = await ObtenerNombresAnalistasAsync(usuariosAnalistas, db, ct);
        var roles = await ObtenerRolesAnalistasAsync(usuariosAnalistas, db, ct);
        var tiposCaptura = await db.Analisis.AsNoTracking()
            .Where(x => orden.Analisis.Select(a => a.AnalisisId).Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.TieneFormula, ct);
        var formulasCongeladas = orden.Analisis
            .Where(x => x.Resultado.FormulaVersionId is not null)
            .Select(x => x.Resultado.FormulaVersionId!.Value)
            .ToArray();
        var idsAnalisis = orden.Analisis.Select(x => x.AnalisisId).Distinct().ToArray();
        var secciones = await db.SolicitudesAnalisis.AsNoTracking()
            .Where(x => x.SolicitudId == orden.SolicitudId && x.MuestraId != null)
            .ToDictionaryAsync(x => new { x.MuestraId, x.AnalisisId }, x => x.Seccion, ct);
        var formulasDisponibles = await db.FormulasVersion.AsNoTracking()
            .Where(x => idsAnalisis.Contains(x.AnalisisId) && x.Estado == EstadoFormula.Activa)
            .OrderBy(x => x.NumeroVersion)
            .Select(x => new
            {
                x.Id,
                x.AnalisisId,
                x.NumeroVersion,
                x.Expresion,
                x.UnidadResultado,
                EsDirecta = x.Expresion == "resultado" && x.Variables.Any()
                    && !x.Constantes.Any() && !x.Dependencias.Any() && !x.CalculosDerivados.Any(),
                SinEntradas = !x.Variables.Any() && !x.Constantes.Any() && !x.Dependencias.Any()
                    && !x.CalculosDerivados.Any() && !x.CasosPrueba.Any(),
            })
            .ToListAsync(ct);
        var versionesFormula = await db.FormulasVersion.AsNoTracking()
            .Where(x => formulasCongeladas.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.NumeroVersion, ct);
        var variantesPorAnalisis = formulasDisponibles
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
                        formula.UnidadResultado);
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
                    return new OrdenTrabajoAnalisisRespuesta(
                        x.Id, x.MuestraId, x.MuestraNombre, x.AnalisisId, x.CodigoAnalisis,
                        x.DescripcionAnalisis, x.MetodoNorma, x.Unidad, x.Estado.ToString(),
                        esFormula ? "formula" : "directa",
                        x.Resultado.FormulaVersionId,
                        x.Resultado.FormulaVersionId is Guid formulaId
                            ? versionesFormula.GetValueOrDefault(formulaId)
                            : null,
                        variantesPorAnalisis.GetValueOrDefault(x.AnalisisId, []),
                        valor,
                        x.Resultado.UnidadResultado ?? x.Unidad,
                        x.Resultado.EditadoEn,
                        secciones.GetValueOrDefault(new { MuestraId = (Guid?)x.MuestraId, x.AnalisisId }),
                        x.AnalistaAsignadoId,
                        x.AnalistaAsignadoId is Guid analistaId ? nombres.GetValueOrDefault(analistaId, "Analista") : null,
                        x.AnalistaAsignadoEn,
                        x.AnalistaAsignadoId is Guid rolUsuarioId ? roles.GetValueOrDefault(rolUsuarioId) : null);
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
        var nombres = await ObtenerNombresAnalistasAsync(usuariosAnalistas, db, ct);
        var roles = await ObtenerRolesAnalistasAsync(usuariosAnalistas, db, ct);
        return ordenes.Select(orden => new OrdenTrabajoBandejaRespuesta(
            orden.Id,
            orden.NumeroOrden,
            orden.Estado.ToString(),
            orden.Prioridad.ToString(),
            orden.CreadoEn,
            CalcularAvance(orden),
            orden.Analisis.Count,
            orden.Analisis.Count(x => x.Estado == EstadoOrdenTrabajoAnalisis.Completado),
            orden.Analisis.Select(x => x.MuestraNombre).Distinct().Order().ToArray(),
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

    private static async Task<Dictionary<Guid, string>> ObtenerRolesAnalistasAsync(
        IEnumerable<Guid> ids,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var unicos = ids.Distinct().ToArray();
        if (unicos.Length == 0) return [];

        var asignaciones = await (
            from usuarioRol in db.UserRoles.AsNoTracking()
            join rol in db.Roles.AsNoTracking() on usuarioRol.RoleId equals rol.Id
            where unicos.Contains(usuarioRol.UserId)
            select new { usuarioRol.UserId, rol.Name }).ToListAsync(ct);

        return asignaciones.GroupBy(x => x.UserId).ToDictionary(
            grupo => grupo.Key,
            grupo => string.Join(", ", grupo.Where(x => x.Name is not null)
                .Select(x => Permisos.InformacionRoles.TryGetValue(x.Name!, out var informacion)
                    ? informacion.Nombre : x.Name!)
                .Distinct().OrderBy(x => x)));
    }

    private static int CalcularAvance(OrdenTrabajo orden)
    {
        if (orden.Analisis.Count == 0) return 0;
        var completados = orden.Analisis.Count(x => x.Estado == EstadoOrdenTrabajoAnalisis.Completado);
        return (int)Math.Round(completados * 100m / orden.Analisis.Count, MidpointRounding.AwayFromZero);
    }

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
        DateTime? AnalistaAsignadoEn = null, string? AnalistaAsignadoRol = null);

    public sealed record VarianteFormulaRespuesta(
        Guid Id, int NumeroVersion, string Tipo, string Resumen, string UnidadResultado);

    public sealed record SeleccionarVarianteRequest(Guid FormulaVersionId, bool ReiniciarMediciones = false);

    public sealed record AnalistaAsignadoRespuesta(Guid UsuarioId, string Nombre, DateTime TomadaEn, string? Rol = null);

    public sealed record OrdenTrabajoBandejaRespuesta(
        Guid Id, string NumeroOrden, string Estado, string Prioridad, DateTime CreadaEn,
        int AvancePorcentaje, int TotalAnalisis, int AnalisisCompletados,
        IReadOnlyList<string> Muestras, IReadOnlyList<AnalistaAsignadoRespuesta> AnalistasAsignados);

    public sealed record AsignacionOrdenTrabajoRespuesta(
        Guid Id, Guid OrdenTrabajoId, Guid UsuarioId, string NombreAnalista, DateTime TomadaEn);
}
