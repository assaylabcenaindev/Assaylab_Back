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
            ["seguridad"] = ["Identidad", "Usuario", "Rol", "RolAssayLab", "PermisoRol", "TokenActualizacion", "TokenRecuperacionClave"],
            ["comercial"] = ["Cliente", "Solicitud", "SecuenciaOrden", "Muestra", "SolicitudAnalisis", "RevisionSolicitudCliente", "Cotizacion", "CotizacionLinea", "RegistroPago", "RespuestaCotizacionCliente"],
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
            .Produces<PaginaAuditoria>()
            .WithName("ConsultarAuditoria")
            .WithSummary("Consulta la trazabilidad inmutable mediante filtros y paginación.");
        grupo.MapGet("/opciones", ObtenerOpciones)
            .Produces<OpcionesAuditoria>()
            .WithName("ObtenerOpcionesAuditoria")
            .WithSummary("Obtiene usuarios, acciones y entidades disponibles en la trazabilidad.");
        grupo.MapGet("/exportar", Exportar)
            .WithName("ExportarAuditoria")
            .WithSummary("Exporta en CSV el resultado completo de los filtros aplicados.");
        grupo.MapGet("/eventos", ListarEventos).Produces<PaginaEventosAuditoria>().WithName("ListarEventosAuditoria");
        grupo.MapGet("/eventos/{id:guid}", ObtenerEvento).Produces<EventoAuditoriaRespuesta>()
            .Produces(StatusCodes.Status404NotFound).WithName("ObtenerEventoAuditoria");
        grupo.MapGet("/resumen", Resumir).Produces<ResumenAuditoria>().WithName("ResumirAuditoria");
        grupo.MapGet("/filtros", ObtenerFiltros).Produces<OpcionesAuditoria>().WithName("ObtenerFiltrosAuditoria");
        return app;
    }

    private static async Task<IResult> ListarEventos(
        [AsParameters] FiltrosAuditoria filtros, DateTimeOffset? cursorFecha, Guid? cursorId,
        AssayLabDbContext db, CancellationToken ct)
    {
        if (Validar(filtros) is { } error) return error;
        if (cursorFecha.HasValue != cursorId.HasValue)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["cursor"] = ["El cursor requiere fecha e identificador."] });

        var consulta = ConstruirConsulta(db, filtros);
        if (cursorFecha is { } fecha && cursorId is { } id)
        {
            var instante = fecha.UtcDateTime;
            consulta = consulta.Where(x => EF.Functions.LessThan(
                ValueTuple.Create(x.OcurridoEn, x.Id), ValueTuple.Create(instante, id)));
        }

        var filas = await (from evento in consulta
                           join usuario in db.Users.AsNoTracking() on evento.ActorId equals (Guid?)usuario.Id into usuarios
                           from usuario in usuarios.DefaultIfEmpty()
                           orderby evento.OcurridoEn descending, evento.Id descending
                           select new
                           {
                               evento.Id,
                               evento.OcurridoEn,
                               evento.ActorId,
                               evento.Rol,
                               evento.Accion,
                               evento.TipoEntidad,
                               evento.EntidadId,
                               evento.Resultado,
                               evento.IdCorrelacion,
                               Nombre = usuario == null ? null : usuario.Nombre,
                               Email = usuario == null ? null : usuario.Email,
                           }).Take(21).ToListAsync(ct);

        var items = filas.Take(20).Select(x =>
        {
            var tema = ObtenerTema(x.TipoEntidad);
            return Enriquecer(new EventoAuditoriaRespuesta(x.Id, x.OcurridoEn, tema, EtiquetaTema(tema), x.ActorId,
                 x.Nombre ?? NombreActorAusente(x.ActorId), x.Email, x.Rol, x.Accion, x.TipoEntidad,
                x.EntidadId, x.Resultado, null, x.IdCorrelacion, null, null), conDetalle: false);
        }).ToArray();
        var siguiente = filas.Count > 20 ? new CursorAuditoria(items[^1].OcurridoEn, items[^1].Id) : null;
        return Results.Ok(new PaginaEventosAuditoria(items, siguiente));
    }

    private static async Task<IResult> ObtenerEvento(Guid id, AssayLabDbContext db, CancellationToken ct)
    {
        var evento = await db.AuditoriaEventos.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (evento is null) return Results.NotFound();
        return Results.Ok(Mapear(evento, await ObtenerActoresAsync(db, [evento.ActorId], ct)));
    }

    private static async Task<IResult> Resumir([AsParameters] FiltrosAuditoria filtros, AssayLabDbContext db, CancellationToken ct)
    {
        if (Validar(filtros) is { } error) return error;
        var resumen = await ConstruirConsulta(db, filtros).GroupBy(_ => 1)
            .Select(g => new ResumenAuditoria(g.Count(), g.Count(x => x.Resultado == "OK"),
                g.Count(x => x.Resultado == "RECHAZADO"), g.Select(x => x.ActorId).Distinct().Count(x => x != null),
                g.Max(x => (DateTime?)x.OcurridoEn)))
            .SingleOrDefaultAsync(ct);
        return Results.Ok(resumen ?? new ResumenAuditoria(0, 0, 0, 0, null));
    }

    private static async Task<IResult> ObtenerFiltros(AssayLabDbContext db, CancellationToken ct)
    {
        var eventos = db.AuditoriaEventos.AsNoTracking();
        var acciones = await eventos.Select(x => x.Accion).Distinct().OrderBy(x => x).ToListAsync(ct);
        var entidades = await eventos.Select(x => x.TipoEntidad).Distinct().OrderBy(x => x).ToListAsync(ct);
        var roles = SepararRoles(await eventos.Where(x => x.Rol != null).Select(x => x.Rol!).Distinct().ToListAsync(ct));
        return Results.Ok(Opciones([], acciones, entidades, roles, []));
    }

    private static async Task<IResult> Consultar(
        [AsParameters] FiltrosAuditoria filtros,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var error = Validar(filtros);
        if (error is not null) return error;

        var consulta = ConstruirConsulta(db, filtros);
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
        var roles = SepararRoles(await db.AuditoriaEventos.AsNoTracking().Where(x => x.Rol != null).Select(x => x.Rol!).Distinct().ToListAsync(ct));
        var temas = EntidadesPorTema.Keys.Select(x => new OpcionTemaAuditoria(x, EtiquetaTema(x))).ToArray();
        return Results.Ok(Opciones(usuarios, acciones, entidades, roles, temas));
    }

    private static async Task<IResult> Exportar(
        [AsParameters] FiltrosAuditoria filtros,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        var error = Validar(filtros);
        if (error is not null) return error;

        var consulta = ConstruirConsulta(db, filtros);
        var total = await consulta.CountAsync(ct);
        if (total > 50_000)
            return Results.UnprocessableEntity(new { title = "La exportación supera 50.000 eventos.", detail = "Reduce el rango de fechas o aplica más filtros." });

        var eventos = await consulta.OrderByDescending(x => x.OcurridoEn).ThenByDescending(x => x.Id).ToListAsync(ct);
        var actores = await ObtenerActoresAsync(db, eventos.Select(x => x.ActorId), ct);
        var csv = new StringBuilder("Fecha UTC,Módulo,Tipo de registro,Operación,Usuario,Correo,Roles al actuar,Acción,Entidad,Identificador,Resultado,IP,Correlación,Antes protegido,Después protegido\r\n");
        foreach (var evento in eventos)
        {
            actores.TryGetValue(evento.ActorId ?? Guid.Empty, out var actor);
            csv.AppendLine(string.Join(',', new[]
            {
                evento.OcurridoEn.ToString("O"), CatalogoAuditoria.Modulo(evento.TipoEntidad).Nombre,
                CatalogoAuditoria.NombreTipoRegistro(CatalogoAuditoria.TipoRegistro(evento.Accion)),
                CatalogoAuditoria.NombreOperacion(CatalogoAuditoria.Operacion(evento.Accion)),
                actor?.Nombre ?? NombreActorAusente(evento.ActorId), actor?.Email, evento.Rol, evento.Accion,
                evento.TipoEntidad, evento.EntidadId, evento.Resultado, evento.DireccionIp, evento.IdCorrelacion,
                DetalleCambiosAuditoria.Proteger(evento.AntesJson), DetalleCambiosAuditoria.Proteger(evento.DespuesJson),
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
        if (!string.IsNullOrWhiteSpace(filtros.Modulo) && !CatalogoAuditoria.Modulos.Any(x => x.Codigo == filtros.Modulo))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["modulo"] = ["El módulo indicado no existe."] });
        if (!string.IsNullOrWhiteSpace(filtros.Operacion) && filtros.Operacion != "otras"
            && !CatalogoAuditoria.Operaciones.Any(x => x.Codigo == filtros.Operacion))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["operacion"] = ["La operación indicada no existe."] });
        if (!string.IsNullOrWhiteSpace(filtros.TipoRegistro) && filtros.TipoRegistro is not ("accion" or "cambio"))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["tipoRegistro"] = ["Selecciona acciones del proceso, cambios de datos o todos."] });
        if (filtros.DesfaseMinutos is < -840 or > 840
            || filtros.Desde?.Year is < 1900 or > 9998 || filtros.Hasta?.Year is < 1900 or > 9998)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["fechas"] = ["Revisa las fechas y el huso horario indicados."] });
        if (new[] { filtros.Busqueda, filtros.Usuario, filtros.Accion, filtros.Entidad, filtros.EntidadId,
                filtros.NumeroOrden, filtros.Rol, filtros.Correlacion }.Any(x => x?.Length > 250))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["filtros"] = ["Cada texto de búsqueda admite hasta 250 caracteres."] });
        return null;
    }

    internal static IQueryable<AuditoriaEvento> ConstruirConsulta(AssayLabDbContext db, FiltrosAuditoria filtros)
    {
        IQueryable<AuditoriaEvento> consulta = db.AuditoriaEventos.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filtros.Busqueda))
        {
            var termino = filtros.Busqueda.Trim();
            var patron = PatronLiteral(termino);
            var accion = PatronLiteral(termino.Replace(' ', '_'));
            // JSONB se convierte a texto solo para la búsqueda explícita; todos los valores son parámetros.
            consulta = db.AuditoriaEventos.FromSqlInterpolated($"""
                SELECT e.* FROM assaylab.auditoria_evento e
                WHERE e.accion ILIKE {patron} OR e.accion ILIKE {accion}
                   OR e.tipo_entidad ILIKE {patron} OR e.entidad_id ILIKE {patron}
                   OR e.id_correlacion ILIKE {patron} OR e.rol ILIKE {patron}
                   OR e.antes_json::text ILIKE {patron} OR e.despues_json::text ILIKE {patron}
                   OR EXISTS (SELECT 1 FROM assaylab.usuario u WHERE u.id = e.actor_id
                       AND (u.nombre ILIKE {patron} OR u.email ILIKE {patron}))
                """).AsNoTracking();
        }
        if (filtros.Desde is { } desde)
        {
            var inicio = DateTime.SpecifyKind(desde.ToDateTime(TimeOnly.MinValue).AddMinutes(-filtros.DesfaseMinutos), DateTimeKind.Utc);
            consulta = consulta.Where(x => x.OcurridoEn >= inicio);
        }
        if (filtros.Hasta is { } hasta)
        {
            var finExclusivo = DateTime.SpecifyKind(hasta.AddDays(1).ToDateTime(TimeOnly.MinValue).AddMinutes(-filtros.DesfaseMinutos), DateTimeKind.Utc);
            consulta = consulta.Where(x => x.OcurridoEn < finExclusivo);
        }
        if (!string.IsNullOrWhiteSpace(filtros.Accion)) consulta = consulta.Where(x => x.Accion == filtros.Accion.Trim());
        if (!string.IsNullOrWhiteSpace(filtros.Entidad)) consulta = consulta.Where(x => x.TipoEntidad == filtros.Entidad.Trim());
        if (!string.IsNullOrWhiteSpace(filtros.EntidadId)) consulta = consulta.Where(x => x.EntidadId == filtros.EntidadId.Trim());
        if (!string.IsNullOrWhiteSpace(filtros.Resultado)) consulta = consulta.Where(x => x.Resultado == filtros.Resultado);
        if (!string.IsNullOrWhiteSpace(filtros.Rol))
        {
            var rol = "," + filtros.Rol.Trim() + ",";
            consulta = consulta.Where(x => x.Rol != null && ("," + x.Rol + ",").Contains(rol));
        }
        if (!string.IsNullOrWhiteSpace(filtros.Correlacion))
        {
            var correlacion = PatronLiteral(filtros.Correlacion.Trim());
            consulta = consulta.Where(x => x.IdCorrelacion != null && EF.Functions.ILike(x.IdCorrelacion, correlacion));
        }
        if (!string.IsNullOrWhiteSpace(filtros.Usuario))
        {
            var termino = filtros.Usuario.Trim();
            var patron = PatronLiteral(termino);
            var ids = db.Users.AsNoTracking()
                .Where(x => EF.Functions.ILike(x.Nombre, patron) || (x.Email != null && EF.Functions.ILike(x.Email, patron)))
                .Select(x => x.Id);
            Guid? id = Guid.TryParse(termino, out var encontrado) ? encontrado : null;
            consulta = consulta.Where(x => x.ActorId != null && (x.ActorId == id || ids.Contains(x.ActorId.Value)));
        }
        if (!string.IsNullOrWhiteSpace(filtros.NumeroOrden))
        {
            var termino = filtros.NumeroOrden.Trim();
            var patron = $"%{termino}%";
            var idsProceso = ObtenerIdsProceso(db, termino).Select(x => x.ToString());
            consulta = consulta.Where(x => idsProceso.Contains(x.EntidadId)
                || (x.TipoEntidad == "SecuenciaOrden" && EF.Functions.ILike(x.EntidadId, patron)));
        }
        if (!string.IsNullOrWhiteSpace(filtros.Tema))
        {
            var entidades = EntidadesPorTema[filtros.Tema];
            consulta = consulta.Where(x => entidades.Contains(x.TipoEntidad));
        }
        if (!string.IsNullOrWhiteSpace(filtros.Modulo))
        {
            var modulo = CatalogoAuditoria.Modulos.Single(x => x.Codigo == filtros.Modulo);
            var entidades = modulo.Codigo == "sistema"
                ? CatalogoAuditoria.Modulos.SelectMany(x => x.Entidades).ToArray() : modulo.Entidades;
            consulta = modulo.Codigo == "sistema"
                ? consulta.Where(x => !entidades.Contains(x.TipoEntidad)) : consulta.Where(x => entidades.Contains(x.TipoEntidad));
        }
        if (!string.IsNullOrWhiteSpace(filtros.Operacion))
            consulta = consulta.Where(CatalogoAuditoria.FiltroOperacion(filtros.Operacion));
        if (filtros.TipoRegistro == "cambio")
            consulta = consulta.Where(x => CatalogoAuditoria.AccionesCambio.Contains(x.Accion));
        else if (filtros.TipoRegistro == "accion")
            consulta = consulta.Where(x => !CatalogoAuditoria.AccionesCambio.Contains(x.Accion));
        return consulta;
    }

    private static IQueryable<Guid> ObtenerIdsProceso(AssayLabDbContext db, string numeroOrden)
    {
        var patron = PatronLiteral(numeroOrden);
        var informesNumerados = db.InformesResultados.FromSqlInterpolated($"""
            SELECT * FROM assaylab.informe_resultados WHERE datos_snapshot_json ->> 'numeroInforme' ILIKE {patron}
            """).Select(x => x.OrdenTrabajoId);
        var solicitudes = db.Solicitudes.Where(x => EF.Functions.ILike(x.NumeroOrden, patron)
            || db.OrdenesTrabajo.Any(ot => ot.SolicitudId == x.Id && informesNumerados.Contains(ot.Id))).Select(x => x.Id);
        var cotizaciones = db.Cotizaciones.Where(x => solicitudes.Contains(x.SolicitudId) || EF.Functions.ILike(x.NumeroOrden, patron)).Select(x => x.Id);
        var ordenes = db.OrdenesTrabajo.Where(x => solicitudes.Contains(x.SolicitudId) || EF.Functions.ILike(x.NumeroOrden, patron))
            .Select(x => x.Id).Concat(informesNumerados);
        var detalles = db.OrdenesTrabajoAnalisis.Where(x => ordenes.Contains(x.OrdenTrabajoId)).Select(x => x.Id);
        var resultados = db.ResultadosAnalisis.Where(x => detalles.Contains(x.OrdenTrabajoAnalisisId)).Select(x => x.Id);
        var campos = db.ResultadosCampos.Where(x => resultados.Contains(x.ResultadoAnalisisId)).Select(x => x.Id);
        var correcciones = db.CorreccionesResultado.Where(x => resultados.Contains(x.ResultadoAnalisisId)).Select(x => x.Id);
        var pagos = db.RegistrosPago.Where(x => solicitudes.Contains(x.SolicitudId)).Select(x => x.Id);
        var informes = db.InformesResultados.Where(x => ordenes.Contains(x.OrdenTrabajoId)).Select(x => x.Id);
        var revisiones = db.RevisionesInforme.Where(x => informes.Contains(x.InformeId)).Select(x => x.Id);
        var asignaciones = db.AsignacionesOrdenTrabajo.Where(x => ordenes.Contains(x.OrdenTrabajoId)).Select(x => x.Id);
        var analisisSolicitados = db.SolicitudesAnalisis.Where(x => solicitudes.Contains(x.SolicitudId)).Select(x => x.Id);
        var lineas = db.CotizacionesLineas.Where(x => cotizaciones.Contains(x.CotizacionId)).Select(x => x.Id);
        var muestras = db.Muestras.Where(x => solicitudes.Contains(x.SolicitudId)).Select(x => x.Id);
        var proceso = solicitudes.Concat(cotizaciones).Concat(ordenes).Concat(detalles).Concat(resultados).Concat(campos)
             .Concat(correcciones).Concat(pagos).Concat(informes).Concat(revisiones)
            .Concat(asignaciones).Concat(analisisSolicitados).Concat(lineas).Concat(muestras);
        var archivos = db.ArchivosDocumento.Where(x => proceso.Contains(x.EntidadId)).Select(x => x.Id);
        var referencias = db.DocumentosReferencia.Where(x => x.OrdenTrabajoId != null && ordenes.Contains(x.OrdenTrabajoId.Value)).Select(x => x.Id);
        return proceso.Concat(archivos).Concat(referencias);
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
        return Enriquecer(new EventoAuditoriaRespuesta(evento.Id, evento.OcurridoEn, tema, EtiquetaTema(tema), evento.ActorId,
            actor?.Nombre ?? NombreActorAusente(evento.ActorId), actor?.Email,
            evento.Rol, evento.Accion, evento.TipoEntidad, evento.EntidadId, evento.Resultado, evento.DireccionIp,
            evento.IdCorrelacion, evento.AntesJson, evento.DespuesJson), conDetalle: true);
    }

    private static EventoAuditoriaRespuesta Enriquecer(EventoAuditoriaRespuesta evento, bool conDetalle)
    {
        var modulo = CatalogoAuditoria.Modulo(evento.TipoEntidad);
        var operacion = CatalogoAuditoria.Operacion(evento.Accion);
        var tipo = CatalogoAuditoria.TipoRegistro(evento.Accion);
        var comparacion = conDetalle ? DetalleCambiosAuditoria.Construir(evento.AntesJson, evento.DespuesJson, evento.Accion) : null;
        return evento with
        {
            Modulo = modulo.Codigo,
            ModuloEtiqueta = modulo.Nombre,
            Operacion = operacion,
            OperacionEtiqueta = CatalogoAuditoria.NombreOperacion(operacion),
            TipoRegistro = tipo,
            TipoRegistroEtiqueta = CatalogoAuditoria.NombreTipoRegistro(tipo),
            AccionEtiqueta = CatalogoAuditoria.NombreAccion(evento.Accion),
            EntidadEtiqueta = CatalogoAuditoria.Etiqueta(evento.TipoEntidad),
            AntesJson = comparacion?.AntesJson,
            DespuesJson = comparacion?.DespuesJson,
            Cambios = comparacion?.Cambios,
            Advertencias = comparacion?.Advertencias.Append("El nombre y correo se consultan en el directorio actual. La identidad original se conserva mediante el ID de actor y los roles registrados en el evento.").ToArray(),
            Motivo = comparacion?.Motivo,
        };
    }

    private static string[] SepararRoles(IEnumerable<string> roles) =>
        roles.SelectMany(x => x.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

    private static OpcionesAuditoria Opciones(IReadOnlyCollection<OpcionUsuarioAuditoria> usuarios,
        IReadOnlyCollection<string> acciones, IReadOnlyCollection<string> entidades, IReadOnlyCollection<string> roles,
        IReadOnlyCollection<OpcionTemaAuditoria> temas) =>
        new(usuarios, acciones, entidades, roles, temas,
            CatalogoAuditoria.Modulos.Select(x => new OpcionTemaAuditoria(x.Codigo, x.Nombre)).ToArray(),
            CatalogoAuditoria.Operaciones.Select(x => new OpcionTemaAuditoria(x.Codigo, x.Nombre))
                .Append(new("otras", "Otras acciones del proceso")).ToArray());

    private static string PatronLiteral(string valor) =>
        "%" + valor.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

    private static string NombreActorAusente(Guid? actorId) =>
        actorId is null ? "Sistema / acceso anónimo" : "Usuario eliminado";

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

    private static string EscaparCsv(string? valor)
    {
        var seguro = valor ?? string.Empty;
        if (seguro.TrimStart().StartsWith('=') || seguro.TrimStart().StartsWith('+')
            || seguro.TrimStart().StartsWith('-') || seguro.TrimStart().StartsWith('@'))
            seguro = "'" + seguro;
        return $"\"{seguro.Replace("\"", "\"\"")}\"";
    }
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
    DateOnly? Hasta = null,
    string? Modulo = null,
    string? Operacion = null,
    string? TipoRegistro = null,
    int DesfaseMinutos = 0);

public sealed record EventoAuditoriaRespuesta(
    Guid Id, DateTime OcurridoEn, string Tema, string TemaEtiqueta, Guid? ActorId, string ActorNombre,
    string? ActorEmail, string? Rol, string Accion, string TipoEntidad, string EntidadId, string Resultado,
    string? DireccionIp, string? IdCorrelacion, string? AntesJson, string? DespuesJson,
    string? Modulo = null, string? ModuloEtiqueta = null, string? Operacion = null, string? OperacionEtiqueta = null,
    string? TipoRegistro = null, string? TipoRegistroEtiqueta = null, string? AccionEtiqueta = null,
    string? EntidadEtiqueta = null, IReadOnlyCollection<CambioCampoAuditoria>? Cambios = null,
    IReadOnlyCollection<string>? Advertencias = null, string? Motivo = null);
public sealed record ResumenAuditoria(int Total, int Exitosos, int Rechazados, int Actores, DateTime? UltimoEvento);
public sealed record CursorAuditoria(DateTime OcurridoEn, Guid Id);
public sealed record PaginaEventosAuditoria(IReadOnlyCollection<EventoAuditoriaRespuesta> Items, CursorAuditoria? Siguiente);
public sealed record PaginaAuditoria(IReadOnlyCollection<EventoAuditoriaRespuesta> Items, int Total, int Pagina, int PorPagina, int TotalPaginas, ResumenAuditoria Resumen);
public sealed record OpcionUsuarioAuditoria(Guid Id, string Nombre, string Email);
public sealed record OpcionTemaAuditoria(string Codigo, string Nombre);
public sealed record OpcionesAuditoria(IReadOnlyCollection<OpcionUsuarioAuditoria> Usuarios, IReadOnlyCollection<string> Acciones, IReadOnlyCollection<string> Entidades, IReadOnlyCollection<string> Roles, IReadOnlyCollection<OpcionTemaAuditoria> Temas,
    IReadOnlyCollection<OpcionTemaAuditoria>? Modulos = null, IReadOnlyCollection<OpcionTemaAuditoria>? Operaciones = null);
internal sealed record ActorAuditoria(Guid Id, string Nombre, string Email);
