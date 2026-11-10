using System.Text;
using AssayLab.Infrastructure.Auditoria;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Auditoria;

public static class EndpointsAuditoria
{
    private static readonly IReadOnlyDictionary<string, string[]> EntidadesPorTema =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["seguridad"] = ["Identidad", "Usuario", "TokenActualizacion", "TokenRecuperacionClave"],
            ["comercial"] = ["Cliente", "Solicitud", "SolicitudAnalisis", "RevisionSolicitudCliente", "Cotizacion", "CotizacionLinea", "RegistroPago", "RespuestaCotizacionCliente"],
            ["laboratorio"] = ["OrdenTrabajo", "OrdenTrabajoAnalisis", "AsignacionOrdenTrabajo", "ResultadoAnalisis", "ResultadoCampo", "CorreccionResultado"],
            ["informes"] = ["InformeResultados", "RevisionInforme", "InformeHistorico", "RevisionInformeHistorico", "FirmaUsuario", "SelloUsuario", "ArchivoDocumento", "DocumentoReferencia", "PlantillaDocumento"],
            ["configuracion"] = ["CasoEstudio", "Analisis", "CasoEstudioAnalisis", "ListaPrecio", "PrecioAnalisis", "FormulaVersion", "FormulaVariable", "FormulaConstante", "FormulaDependencia", "FormulaCalculoDerivado", "CasoPruebaFormula"],
            ["comunicaciones"] = ["CorreoSalida", "Notificacion", "NotificacionInterna", "NotificacionDestinatario", "CuentaPortal", "CuentaPortalCliente", "TokenActivacionPortal"],
        };

    public static IEndpointRouteBuilder MapearAuditoria(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/auditoria")
            .WithTags("Auditoría")
            .RequireAuthorization(Permisos.ConsultarAuditoria);

        grupo.MapGet("", Consultar)
            .WithName("ConsultarAuditoria")
            .WithSummary("Consulta la trazabilidad inmutable mediante filtros y paginación.");
        grupo.MapGet("/opciones", ObtenerOpciones)
            .WithName("ObtenerOpcionesAuditoria")
            .WithSummary("Obtiene usuarios, acciones y entidades disponibles en la trazabilidad.");
        grupo.MapGet("/exportar", Exportar)
            .WithName("ExportarAuditoria")
            .WithSummary("Exporta en CSV el resultado completo de los filtros aplicados.");
        return app;
    }

    private static async Task<IResult> Consultar(
        [AsParameters] FiltrosAuditoria filtros,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var error = Validar(filtros);
        if (error is not null) return error;

        var consulta = await ConstruirConsultaAsync(db, filtros, ct);
        var total = await consulta.CountAsync(ct);
        var pagina = Math.Max(1, filtros.Pagina);
        var porPagina = Math.Clamp(filtros.PorPagina, 1, 100);
        var eventos = await consulta
            .OrderByDescending(x => x.OcurridoEn)
            .ThenByDescending(x => x.Id)
            .Skip((pagina - 1) * porPagina)
            .Take(porPagina)
            .ToListAsync(ct);
        var actores = await ObtenerActoresAsync(db, eventos.Select(x => x.ActorId), ct);
        var items = eventos.Select(x => Mapear(x, actores)).ToArray();
        var resumen = new ResumenAuditoria(
            total,
            await consulta.CountAsync(x => x.Resultado == "OK", ct),
            await consulta.CountAsync(x => x.Resultado == "RECHAZADO", ct),
            await consulta.Where(x => x.ActorId != null).Select(x => x.ActorId).Distinct().CountAsync(ct),
            total == 0 ? null : await consulta.MaxAsync(x => x.OcurridoEn, ct));

        return Results.Ok(new PaginaAuditoria(items, total, pagina, porPagina,
            Math.Max(1, (int)Math.Ceiling(total / (double)porPagina)), resumen));
    }

    private static async Task<IResult> ObtenerOpciones(AssayLabDbContext db, CancellationToken ct)
    {
        var usuarios = await db.Users.AsNoTracking().OrderBy(x => x.Nombre)
            .Select(x => new OpcionUsuarioAuditoria(x.Id, x.Nombre, x.Email ?? string.Empty))
            .ToListAsync(ct);
        var acciones = await db.AuditoriaEventos.AsNoTracking().Select(x => x.Accion).Distinct().OrderBy(x => x).ToListAsync(ct);
        var entidades = await db.AuditoriaEventos.AsNoTracking().Select(x => x.TipoEntidad).Distinct().OrderBy(x => x).ToListAsync(ct);
        var roles = await db.AuditoriaEventos.AsNoTracking().Where(x => x.Rol != null).Select(x => x.Rol!).Distinct().OrderBy(x => x).ToListAsync(ct);
        var temas = EntidadesPorTema.Keys.Select(x => new OpcionTemaAuditoria(x, EtiquetaTema(x))).ToArray();
        return Results.Ok(new OpcionesAuditoria(usuarios, acciones, entidades, roles, temas));
    }

    private static async Task<IResult> Exportar(
        [AsParameters] FiltrosAuditoria filtros,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var error = Validar(filtros);
        if (error is not null) return error;

        var consulta = await ConstruirConsultaAsync(db, filtros, ct);
        var total = await consulta.CountAsync(ct);
        if (total > 50_000)
            return Results.UnprocessableEntity(new { title = "La exportación supera 50.000 eventos.", detail = "Reduce el rango de fechas o aplica más filtros." });

        var eventos = await consulta.OrderByDescending(x => x.OcurridoEn).ThenByDescending(x => x.Id).ToListAsync(ct);
        var actores = await ObtenerActoresAsync(db, eventos.Select(x => x.ActorId), ct);
        var csv = new StringBuilder("Fecha UTC,Tema,Usuario,Correo,Rol,Acción,Entidad,Identificador,Resultado,IP,Correlación,Antes,Después\r\n");
        foreach (var evento in eventos)
        {
            actores.TryGetValue(evento.ActorId ?? Guid.Empty, out var actor);
            csv.AppendLine(string.Join(',', new[]
            {
                evento.OcurridoEn.ToString("O"), EtiquetaTema(ObtenerTema(evento.TipoEntidad)), actor?.Nombre,
                actor?.Email, evento.Rol, evento.Accion, evento.TipoEntidad, evento.EntidadId, evento.Resultado,
                evento.DireccionIp, evento.IdCorrelacion, evento.AntesJson, evento.DespuesJson,
            }.Select(EscaparCsv)));
        }

        return Results.File(Encoding.UTF8.GetBytes("\uFEFF" + csv), "text/csv; charset=utf-8",
            $"auditoria-assaylab-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv");
    }

    private static IResult? Validar(FiltrosAuditoria filtros)
    {
        if (filtros.Pagina < 1 || filtros.PorPagina is < 1 or > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["paginacion"] = ["La página inicia en 1 y admite entre 1 y 100 registros."] });
        if (filtros.Desde is not null && filtros.Hasta is not null && filtros.Desde > filtros.Hasta)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["fechas"] = ["La fecha inicial no puede ser posterior a la final."] });
        if (!string.IsNullOrWhiteSpace(filtros.Resultado) && filtros.Resultado is not ("OK" or "RECHAZADO"))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["resultado"] = ["El resultado debe ser OK o RECHAZADO."] });
        if (!string.IsNullOrWhiteSpace(filtros.Tema) && !EntidadesPorTema.ContainsKey(filtros.Tema))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["tema"] = ["El tema indicado no existe."] });
        return null;
    }

    private static async Task<IQueryable<AuditoriaEvento>> ConstruirConsultaAsync(
        AssayLabDbContext db,
        FiltrosAuditoria filtros,
        CancellationToken ct)
    {
        var consulta = db.AuditoriaEventos.AsNoTracking().AsQueryable();
        if (filtros.Desde is { } desde)
        {
            var inicio = DateTime.SpecifyKind(desde.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            consulta = consulta.Where(x => x.OcurridoEn >= inicio);
        }
        if (filtros.Hasta is { } hasta)
        {
            var finExclusivo = DateTime.SpecifyKind(hasta.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            consulta = consulta.Where(x => x.OcurridoEn < finExclusivo);
        }
        if (!string.IsNullOrWhiteSpace(filtros.Accion)) consulta = consulta.Where(x => x.Accion == filtros.Accion.Trim());
        if (!string.IsNullOrWhiteSpace(filtros.Entidad)) consulta = consulta.Where(x => x.TipoEntidad == filtros.Entidad.Trim());
        if (!string.IsNullOrWhiteSpace(filtros.EntidadId)) consulta = consulta.Where(x => x.EntidadId == filtros.EntidadId.Trim());
        if (!string.IsNullOrWhiteSpace(filtros.Resultado)) consulta = consulta.Where(x => x.Resultado == filtros.Resultado);
        if (!string.IsNullOrWhiteSpace(filtros.Rol)) consulta = consulta.Where(x => x.Rol == filtros.Rol.Trim());
        if (!string.IsNullOrWhiteSpace(filtros.Correlacion))
        {
            var correlacion = $"%{filtros.Correlacion.Trim()}%";
            consulta = consulta.Where(x => x.IdCorrelacion != null && EF.Functions.ILike(x.IdCorrelacion, correlacion));
        }
        if (!string.IsNullOrWhiteSpace(filtros.Busqueda))
        {
            var texto = $"%{filtros.Busqueda.Trim()}%";
            consulta = consulta.Where(x => EF.Functions.ILike(x.Accion, texto)
                || EF.Functions.ILike(x.TipoEntidad, texto)
                || EF.Functions.ILike(x.EntidadId, texto)
                || (x.IdCorrelacion != null && EF.Functions.ILike(x.IdCorrelacion, texto)));
        }
        if (!string.IsNullOrWhiteSpace(filtros.Usuario))
        {
            var termino = filtros.Usuario.Trim();
            var patron = $"%{termino}%";
            var ids = await db.Users.AsNoTracking()
                .Where(x => EF.Functions.ILike(x.Nombre, patron) || (x.Email != null && EF.Functions.ILike(x.Email, patron)))
                .Select(x => x.Id).ToListAsync(ct);
            if (Guid.TryParse(termino, out var id)) ids.Add(id);
            ids = ids.Distinct().ToList();
            consulta = consulta.Where(x => x.ActorId != null && ids.Contains(x.ActorId.Value));
        }
        if (!string.IsNullOrWhiteSpace(filtros.NumeroOrden))
        {
            var idsProceso = await ObtenerIdsProcesoAsync(db, filtros.NumeroOrden.Trim(), ct);
            consulta = consulta.Where(x => idsProceso.Contains(x.EntidadId));
        }
        if (!string.IsNullOrWhiteSpace(filtros.Tema))
        {
            var entidades = EntidadesPorTema[filtros.Tema];
            consulta = consulta.Where(x => entidades.Contains(x.TipoEntidad));
        }
        return consulta;
    }

    private static async Task<List<string>> ObtenerIdsProcesoAsync(AssayLabDbContext db, string numeroOrden, CancellationToken ct)
    {
        var patron = $"%{numeroOrden}%";
        var solicitudes = await db.Solicitudes.AsNoTracking().Where(x => EF.Functions.ILike(x.NumeroOrden, patron)).Select(x => x.Id).Take(200).ToListAsync(ct);
        var cotizaciones = await db.Cotizaciones.AsNoTracking().Where(x => solicitudes.Contains(x.SolicitudId) || EF.Functions.ILike(x.NumeroOrden, patron)).Select(x => x.Id).Take(500).ToListAsync(ct);
        var ordenes = await db.OrdenesTrabajo.AsNoTracking().Where(x => solicitudes.Contains(x.SolicitudId) || EF.Functions.ILike(x.NumeroOrden, patron)).Select(x => x.Id).Take(200).ToListAsync(ct);
        var detalles = await db.OrdenesTrabajoAnalisis.AsNoTracking().Where(x => ordenes.Contains(x.OrdenTrabajoId)).Select(x => x.Id).ToListAsync(ct);
        var resultados = await db.ResultadosAnalisis.AsNoTracking().Where(x => detalles.Contains(x.OrdenTrabajoAnalisisId)).Select(x => x.Id).ToListAsync(ct);
        var campos = await db.ResultadosCampos.AsNoTracking().Where(x => resultados.Contains(x.ResultadoAnalisisId)).Select(x => x.Id).ToListAsync(ct);
        var correcciones = await db.CorreccionesResultado.AsNoTracking().Where(x => resultados.Contains(x.ResultadoAnalisisId)).Select(x => x.Id).ToListAsync(ct);
        var pagos = await db.RegistrosPago.AsNoTracking().Where(x => solicitudes.Contains(x.SolicitudId)).Select(x => x.Id).ToListAsync(ct);
        var informes = await db.InformesResultados.AsNoTracking().Where(x => ordenes.Contains(x.OrdenTrabajoId)).Select(x => x.Id).ToListAsync(ct);
        var revisiones = await db.RevisionesInforme.AsNoTracking().Where(x => informes.Contains(x.InformeId)).Select(x => x.Id).ToListAsync(ct);
        return solicitudes.Concat(cotizaciones).Concat(ordenes).Concat(detalles).Concat(resultados).Concat(campos)
            .Concat(correcciones).Concat(pagos).Concat(informes).Concat(revisiones)
            .Select(x => x.ToString()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static async Task<Dictionary<Guid, ActorAuditoria>> ObtenerActoresAsync(
        AssayLabDbContext db,
        IEnumerable<Guid?> actorIds,
        CancellationToken ct)
    {
        var ids = actorIds.Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToArray();
        return await db.Users.AsNoTracking().Where(x => ids.Contains(x.Id))
            .Select(x => new ActorAuditoria(x.Id, x.Nombre, x.Email ?? string.Empty))
            .ToDictionaryAsync(x => x.Id, ct);
    }

    private static EventoAuditoriaRespuesta Mapear(AuditoriaEvento evento, IReadOnlyDictionary<Guid, ActorAuditoria> actores)
    {
        actores.TryGetValue(evento.ActorId ?? Guid.Empty, out var actor);
        var tema = ObtenerTema(evento.TipoEntidad);
        return new EventoAuditoriaRespuesta(evento.Id, evento.OcurridoEn, tema, EtiquetaTema(tema), evento.ActorId,
            actor?.Nombre ?? (evento.ActorId is null ? "Sistema / acceso anónimo" : "Usuario eliminado"), actor?.Email,
            evento.Rol, evento.Accion, evento.TipoEntidad, evento.EntidadId, evento.Resultado, evento.DireccionIp,
            evento.IdCorrelacion, evento.AntesJson, evento.DespuesJson);
    }

    private static string ObtenerTema(string entidad) => EntidadesPorTema.FirstOrDefault(x => x.Value.Contains(entidad, StringComparer.OrdinalIgnoreCase)).Key ?? "sistema";
    private static string EtiquetaTema(string tema) => tema.ToLowerInvariant() switch
    {
        "seguridad" => "Seguridad y usuarios",
        "comercial" => "Solicitudes, cotizaciones y pagos",
        "laboratorio" => "Operación del laboratorio",
        "informes" => "Informes y documentos",
        "configuracion" => "Catálogo, precios y fórmulas",
        "comunicaciones" => "Correos, portal y notificaciones",
        _ => "Sistema",
    };

    private static string EscaparCsv(string? valor) => $"\"{(valor ?? string.Empty).Replace("\"", "\"\"")}\"";
}

public sealed record FiltrosAuditoria(
    int Pagina = 1,
    int PorPagina = 20,
    string? Busqueda = null,
    string? Usuario = null,
    string? Accion = null,
    string? Entidad = null,
    string? EntidadId = null,
    string? NumeroOrden = null,
    string? Resultado = null,
    string? Rol = null,
    string? Tema = null,
    string? Correlacion = null,
    DateOnly? Desde = null,
    DateOnly? Hasta = null);

public sealed record EventoAuditoriaRespuesta(
    Guid Id, DateTime OcurridoEn, string Tema, string TemaEtiqueta, Guid? ActorId, string ActorNombre,
    string? ActorEmail, string? Rol, string Accion, string TipoEntidad, string EntidadId, string Resultado,
    string? DireccionIp, string? IdCorrelacion, string? AntesJson, string? DespuesJson);
public sealed record ResumenAuditoria(int Total, int Exitosos, int Rechazados, int Actores, DateTime? UltimoEvento);
public sealed record PaginaAuditoria(IReadOnlyCollection<EventoAuditoriaRespuesta> Items, int Total, int Pagina, int PorPagina, int TotalPaginas, ResumenAuditoria Resumen);
public sealed record OpcionUsuarioAuditoria(Guid Id, string Nombre, string Email);
public sealed record OpcionTemaAuditoria(string Codigo, string Nombre);
public sealed record OpcionesAuditoria(IReadOnlyCollection<OpcionUsuarioAuditoria> Usuarios, IReadOnlyCollection<string> Acciones, IReadOnlyCollection<string> Entidades, IReadOnlyCollection<string> Roles, IReadOnlyCollection<OpcionTemaAuditoria> Temas);
internal sealed record ActorAuditoria(Guid Id, string Nombre, string Email);
