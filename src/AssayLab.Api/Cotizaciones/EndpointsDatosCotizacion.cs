using System.Data;
using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Cotizaciones;

public static partial class EndpointsCotizaciones
{
    private static async Task<IResult> PlanPreparacionOficial(AssayLabDbContext db, CancellationToken ct)
    {
        var ids = await db.InformesResultados.AsNoTracking()
            .Where(i => i.Estado == AssayLab.Domain.Informes.EstadoInformeResultados.EnRevision
                && i.NumeroVersion == db.InformesResultados.Where(v => v.OrdenTrabajoId == i.OrdenTrabajoId).Max(v => v.NumeroVersion))
            .Join(db.OrdenesTrabajo, i => i.OrdenTrabajoId, o => o.Id, (i, o) => o.CotizacionId)
            .Distinct().Take(50).ToArrayAsync(ct);
        return Results.Ok(await db.Cotizaciones.AsNoTracking().Where(c => ids.Contains(c.Id) && c.Estado == EstadoCotizacion.Emitida)
            .Select(c => new PreparacionOficialEntrada(c.Id, c.Version)).ToListAsync(ct));
    }
    private static async Task<IResult> PrepararCotizacionesOficiales(PrepararOficialRequest request,
        System.Security.Claims.ClaimsPrincipal principal, ServicioPreparacionCotizacionesOficiales servicio, CancellationToken ct)
    {
        if (request.Cotizaciones is null) return ProblemaValidacion("Selecciona las cotizaciones que se van a preparar.");
        if (!Guid.TryParse(principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst("sub")?.Value, out var responsableId)) return Results.Unauthorized();
        try { return Results.Ok(await servicio.PrepararAsync(request.Cotizaciones, responsableId, request.Motivo, ct)); }
        catch (ArgumentException ex) { return ProblemaValidacion(ex.Message); }
        catch (InvalidOperationException ex) { return Results.Conflict(new { title = ex.Message }); }
        catch (Exception ex) when (EsConflictoPersistencia(ex))
        { return Results.Conflict(new { title = "Otra sesión modificó los expedientes. Recarga antes de preparar." }); }
    }
    public sealed record PrepararOficialRequest(IReadOnlyList<PreparacionOficialEntrada> Cotizaciones, string Motivo);

    private static async Task<IResult> PrepararTablaNutricional(AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct)
    {
        const string codigo = ProductoTablaNutricional.Codigo;
        const string nombre = ProductoTablaNutricional.Nombre;
        const string metodo = ProductoTablaNutricional.Metodo;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var analisis = await db.Analisis.SingleOrDefaultAsync(a => a.Codigo == codigo, ct);
        if (analisis is not null && analisis.Nombre != nombre)
            return Results.Conflict(new { title = "El código TN ya pertenece a otro producto. No se modificó el catálogo." });
        if (analisis is { Activo: false })
            return Results.Conflict(new { title = "TN está retirado. Reactívalo explícitamente en el catálogo antes de prepararlo." });
        var lista = await db.ListasPrecio.SingleOrDefaultAsync(l => l.Activa, ct);
        if (lista is null) return Results.Conflict(new { title = "Activa una lista de precios antes de preparar el servicio." });
        var nuevo = analisis is null;
        if (nuevo)
        {
            analisis = new Analisis(codigo, nombre, TipoAnalisis.Fisicoquimico, metodo, "N/A",
                "Servicio documental exclusivo de cotización", true, TipoOrigenResultado.Formula);
            db.Analisis.Add(analisis);
        }
        var precio = await db.PreciosAnalisis.SingleOrDefaultAsync(p => p.AnalisisId == analisis!.Id && p.ListaPrecioId == lista.Id, ct);
        if (precio is not null && precio.Precio != 5m)
            return Results.Conflict(new { title = "TN tiene otro precio vigente; revísalo en Catálogo y precios. No se cambió automáticamente." });
        if (precio is null) db.PreciosAnalisis.Add(new PrecioAnalisis(lista.Id, analisis!.Id, 5m));
        var formula = await db.FormulasVersion.SingleOrDefaultAsync(f => f.AnalisisId == analisis!.Id && f.Estado == EstadoFormula.Activa && f.SoloCotizacion, ct);
        if (formula is null)
        {
            var version = (await db.FormulasVersion.Where(f => f.AnalisisId == analisis!.Id).MaxAsync(f => (int?)f.NumeroVersion, ct) ?? 0) + 1;
            formula = ProductoTablaNutricional.CrearFormula(analisis!.Id, version, DateTime.UtcNow);
            db.FormulasVersion.Add(formula);
        }
        if (!analisis!.TieneFormula)
            analisis.Actualizar(analisis.Nombre, analisis.Tipo, analisis.MetodoNorma,
                analisis.Unidad, analisis.Referencia, true, TipoOrigenResultado.Formula);
        if (nuevo || precio is null || db.Entry(formula).State == EntityState.Added)
            auditoria.Registrar(new EventoAuditoriaNegocio("Analisis", analisis!.Id.ToString(), "SERVICIO_COTIZACION_PREPARADO", "OK",
                DespuesJson: JsonSerializer.Serialize(new { codigo, nombre, PrecioSinIva = 5m, SoloCotizacion = true })));
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.Ok(new { AnalisisId = analisis!.Id, FormulaVersionId = formula.Id, Codigo = codigo, PrecioSinIva = 5m, SoloCotizacion = true });
        }
        catch (Exception ex) when (EsConflictoPersistencia(ex))
        { return Results.Conflict(new { title = "Otra sesión preparó el servicio. Recarga el catálogo antes de continuar." }); }
    }

    private static DatosDocumentoCotizacion DatosDesdeSolicitud(Solicitud s) => new(
        s.InformeRazonSocial ?? s.FacturacionRazonSocial ?? "Destinatario",
        s.InformeDestinatario, s.InformeEmail, s.InformeTelefono,
        Nota: "(d) Ensayos subcontratados a laboratorio acreditado evaluado internamente.",
        FormaPago: "60% a la recepción de muestras, 40% a la entrega de resultados",
        ValidezOferta: "60 días",
        TiempoEntrega: "Se entregarán en 15 días laborables.");

    private static async Task<string> NumeroDocumental(Guid solicitudId, string numeroInterno, AssayLabDbContext db, CancellationToken ct)
    {
        var snapshot = await (from informe in db.InformesResultados.AsNoTracking()
                              join orden in db.OrdenesTrabajo on informe.OrdenTrabajoId equals orden.Id
                              where orden.SolicitudId == solicitudId
                              orderby informe.NumeroVersion descending
                              select informe.DatosSnapshotJson).FirstOrDefaultAsync(ct);
        if (snapshot is null) return numeroInterno;
        using var json = JsonDocument.Parse(snapshot);
        return json.RootElement.TryGetProperty("numeroInforme", out var numero) && !string.IsNullOrWhiteSpace(numero.GetString())
            ? numero.GetString()! : numeroInterno;
    }

    private static async Task<IResult> FormulasDisponibles(Guid analisisId, Guid? incluirVersionId,
        AssayLabDbContext db, CancellationToken ct) =>
        Results.Ok(await ConsultarFormulasParaCotizacion(analisisId, incluirVersionId, db, ct));

    public static async Task<IReadOnlyList<FormulaCotizacionRespuesta>> ConsultarFormulasParaCotizacion(
        Guid analisisId, Guid? incluirVersionId, AssayLabDbContext db, CancellationToken ct)
    {
        var filas = await db.FormulasVersion.AsNoTracking()
            .Where(f => f.AnalisisId == analisisId
                && (f.Estado == EstadoFormula.Activa || f.Id == incluirVersionId))
            .OrderBy(f => f.NumeroVariante).ThenByDescending(f => f.NumeroVersion)
            .Select(f => new
            {
                f.Id,
                f.AnalisisId,
                f.Nombre,
                f.NumeroVersion,
                f.NumeroVariante,
                f.MetodoNorma,
                f.LimiteCuantificacion,
                f.UnidadResultado,
                f.SoloCotizacion,
                f.Expresion,
                f.Estado,
                Variables = f.Variables.Count,
                Constantes = f.Constantes.Count,
                Dependencias = f.Dependencias.Count,
                Calculos = f.CalculosDerivados.Count,
                Casos = f.CasosPrueba.Count,
            }).ToListAsync(ct);
        return filas.Select(f => new FormulaCotizacionRespuesta(
            f.Id, f.AnalisisId, f.Nombre, f.NumeroVersion, f.MetodoNorma,
            f.LimiteCuantificacion, f.UnidadResultado, f.SoloCotizacion,
            ClasificarFormulaCotizacion(f.Expresion, f.Variables, f.Constantes, f.Dependencias, f.Calculos, f.Casos),
            f.Expresion, f.Estado == EstadoFormula.Activa, f.NumeroVariante)).ToArray();
    }

    public static TipoConfiguracionFormula ClasificarFormulaCotizacion(string expresion, int variables,
        int constantes, int dependencias, int calculos, int casos)
    {
        if (expresion == "resultado" && variables > 0 && constantes == 0 && dependencias == 0 && calculos == 0)
            return TipoConfiguracionFormula.ResultadoDirecto;
        if (variables == 0 && constantes == 0 && dependencias == 0 && calculos == 0 && casos == 0
            && decimal.TryParse(expresion, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out _))
            return TipoConfiguracionFormula.ValorConstante;
        return TipoConfiguracionFormula.Formula;
    }

    private static async Task<IResult> ObtenerDatosDocumento(Guid id, AssayLabDbContext db, CancellationToken ct)
    {
        var c = await db.Cotizaciones.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);
        if (c is null) return Results.NotFound();
        var s = await db.Solicitudes.AsNoTracking().SingleAsync(s => s.Id == c.SolicitudId, ct);
        return Results.Ok(new DatosCotizacionRespuesta(c.DatosDocumento ?? DatosDesdeSolicitud(s),
            await NumeroDocumental(s.Id, s.NumeroOrden, db, ct), c.Version, s.Version,
            c.Estado == EstadoCotizacion.Borrador,
            s.Estado is not (EstadoSolicitud.Finalizada or EstadoSolicitud.CerradaRechazada), c.DatosModificadosEn));
    }

    private static async Task<IResult> GuardarDatosDocumento(Guid id, GuardarDatosCotizacionRequest request,
        HttpRequest http, AssayLabDbContext db, IAuditoria auditoria, IAuthorizationService autorizacion, CancellationToken ct)
    {
        if (request.Datos is null || string.IsNullOrWhiteSpace(request.Motivo) || request.Motivo.Length > 1000)
            return ProblemaValidacion("Los datos y un motivo de hasta 1000 caracteres son obligatorios.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var c = await db.Cotizaciones.SingleOrDefaultAsync(c => c.Id == id, ct);
        if (c is null) return Results.NotFound();
        if (!TryIfMatch(http, c.Version, out var error)) return error!;
        if (c.Estado != EstadoCotizacion.Borrador)
            return Results.Conflict(new { title = "Crea una nueva versión para corregir los datos; el documento emitido se conserva." });
        var s = await db.Solicitudes.SingleAsync(s => s.Id == c.SolicitudId, ct);
        if (s.Version != request.VersionSolicitud) return Results.StatusCode(412);
        try
        {
            var datos = request.Datos.Normalizar() with { PreciosPendientes = c.DatosDocumento?.PreciosPendientes };
            var antes = JsonSerializer.Serialize(new { Datos = c.DatosDocumento, s.InformeRazonSocial, s.InformeDestinatario, s.InformeEmail, s.InformeTelefono });
            if (request.SincronizarSolicitud)
            {
                if (!(await autorizacion.AuthorizeAsync(http.HttpContext.User, null,
                    AssayLab.Infrastructure.Identidad.Permisos.SolicitudEditar)).Succeeded)
                    return Results.Forbid();
                s.VerificarContactoDesdeCotizacion(datos.Titulo, datos.Destinatario, datos.Email, datos.Telefono);
            }
            c.CompletarDatos(datos, await NumeroDocumental(s.Id, s.NumeroOrden, db, ct), DateTime.UtcNow);
            auditoria.Registrar(new EventoAuditoriaNegocio("Cotizacion", c.Id.ToString(),
                "DATOS_COTIZACION_VERIFICADOS", "OK", antes,
                JsonSerializer.Serialize(new { Datos = datos, request.Motivo, request.SincronizarSolicitud, SolicitudId = s.Id })));
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.Ok(new DatosCotizacionRespuesta(datos, c.NumeroDocumento!, c.Version, s.Version, true,
                s.Estado is not (EstadoSolicitud.Finalizada or EstadoSolicitud.CerradaRechazada), c.DatosModificadosEn));
        }
        catch (ArgumentException ex) { return ProblemaValidacion(ex.Message); }
        catch (InvalidOperationException ex) { return Results.Conflict(new { title = ex.Message }); }
        catch (DbUpdateConcurrencyException) { return Results.StatusCode(412); }
        catch (Exception ex) when (EsConflictoPersistencia(ex))
        { return Results.Conflict(new { title = "Otra sesión cambió los datos. Recarga antes de guardar." }); }
    }

    private static async Task<IResult> VistaPrevia(Guid id, AssayLabDbContext db, IGeneradorPdfCotizacion generador,
        HttpResponse response, CancellationToken ct)
    {
        var c = await ConsultaCompleta(db).AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);
        if (c is null) return Results.NotFound();
        var plantilla = await db.PlantillasDocumento.AsNoTracking()
            .SingleOrDefaultAsync(p => p.Tipo == TipoPlantillaDocumento.Cotizacion && p.Activa, ct);
        if (plantilla is null) return Results.Conflict(new { title = "Configura una plantilla activa de cotización." });
        response.Headers.CacheControl = "no-store";
        response.Headers["X-Content-Type-Options"] = "nosniff";
        try { return Results.File(generador.Generar(c, plantilla, vistaPrevia: true), "application/pdf"); }
        catch (InvalidOperationException ex) { return Results.Conflict(new { title = ex.Message }); }
    }

    public sealed record FormulaCotizacionRespuesta(Guid Id, Guid AnalisisId, string? Nombre, int NumeroVersion,
        string? MetodoNorma, string? LimiteCuantificacion, string UnidadResultado, bool SoloCotizacion,
        TipoConfiguracionFormula TipoConfiguracion, string Expresion, bool Activa, int NumeroVariante = 0);
    public sealed record GuardarDatosCotizacionRequest(DatosDocumentoCotizacion Datos, uint VersionSolicitud, bool SincronizarSolicitud, string Motivo);
    public sealed record DatosCotizacionRespuesta(DatosDocumentoCotizacion Datos, string NumeroDocumento,
        uint Version, uint VersionSolicitud, bool Editable, bool PuedeSincronizarSolicitud, DateTime? DatosModificadosEn = null);
}
