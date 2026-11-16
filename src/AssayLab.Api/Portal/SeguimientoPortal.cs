using AssayLab.Api.Informes;
using AssayLab.Domain.Informes;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Portal;

public sealed record PortalEtapa(string Codigo, string Titulo, string Estado, string Descripcion);
public sealed record PortalAvanceAnalisis(string Estado, int Total, int Completados, int EnCurso, int Porcentaje);
public sealed record PortalInformeEstado(Guid Id, int NumeroVersion, string Estado, bool DocumentoDisponible,
    bool VistaPreviaDisponible, DateTime? EmitidoEn, DateTime ActualizadoEn);
public sealed record PortalSeguimiento(string EtapaActual, string Mensaje, string Responsable,
    bool RequiereAccionCliente, bool Finalizado, DateTime ActualizadoEn,
    IReadOnlyList<PortalEtapa> Etapas, PortalAvanceAnalisis? Analisis, PortalInformeEstado? Informe,
    IReadOnlyList<PortalHito> Hitos);
public sealed record DatosAvancePortal(Guid SolicitudId, DateTime ActualizadoEn, PortalAvanceAnalisis? Analisis,
    bool Pagado, DateTime? PagoEn, DateTime? InicioEn, DateTime? AnalisisEn, PortalInformeEstado? Informe);

/// <summary>Solo agrega estados y cantidades. Nunca proyecta mediciones, fórmulas ni resultados al portal.</summary>
public static class SeguimientoPortal
{
    public const string MarcaVistaPreviaCompartida = "Vista previa enviada al destinatario registrado.";

    internal static IQueryable<Guid> VistasCompartidas(AssayLabDbContext db) =>
        from informe in db.InformesResultados.AsNoTracking()
        where informe.VistaPreviaDocumentoId.HasValue && db.RevisionesInforme.Any(r => r.InformeId == informe.Id
            && (r.Motivo == ServicioInformesResultados.PrefijoVistaPrevia + informe.VistaPreviaDocumentoId.Value.ToString()
                || (r.Motivo == MarcaVistaPreviaCompartida && r.DatosSnapshotJson == informe.DatosSnapshotJson)))
        select informe.Id;

    public static async Task<Dictionary<Guid, DatosAvancePortal>> CargarAsync(
        AssayLabDbContext db, Guid[] solicitudes, CancellationToken ct)
    {
        var ordenes = await db.OrdenesTrabajo.AsNoTracking().Where(x => solicitudes.Contains(x.SolicitudId))
            .Select(x => new
            {
                x.Id,
                x.SolicitudId,
                x.ActualizadoEn,
                Total = x.Analisis.Count,
                Completados = x.Analisis.Count(a => a.Estado == EstadoOrdenTrabajoAnalisis.Completado),
                EnCurso = x.Analisis.Count(a => a.Estado != EstadoOrdenTrabajoAnalisis.Completado
                    && (a.AnalistaAsignadoId != null || a.Resultado.EditadoEn != null)),
                Inicio = x.Asignaciones.Min(a => (DateTime?)a.CreadoEn),
                UltimaReserva = x.Analisis.Max(a => a.AnalistaAsignadoEn),
                UltimaMedicion = x.Analisis.Max(a => a.Resultado.EditadoEn),
            }).ToListAsync(ct);
        var idsOrdenes = ordenes.Select(x => x.Id).ToArray();
        var informes = await db.InformesResultados.AsNoTracking().Where(x => idsOrdenes.Contains(x.OrdenTrabajoId))
            .OrderByDescending(x => x.NumeroVersion)
            .Select(x => new
            {
                x.Id,
                x.OrdenTrabajoId,
                x.NumeroVersion,
                x.Estado,
                x.EmitidoEn,
                x.ActualizadoEn,
                Final = x.Estado == EstadoInformeResultados.Emitido && x.DocumentoFinalId != null,
                Compartida = x.Estado == EstadoInformeResultados.EnRevision && x.VistaPreviaDocumentoId != null
                    && VistasCompartidas(db).Contains(x.Id),
            }).ToListAsync(ct);
        var pagos = await db.RegistrosPago.AsNoTracking().Where(x => solicitudes.Contains(x.SolicitudId))
            .Select(x => new { x.SolicitudId, x.Pagado, x.CreadoEn }).ToDictionaryAsync(x => x.SolicitudId, ct);
        return solicitudes.ToDictionary(id => id, id =>
        {
            var orden = ordenes.FirstOrDefault(x => x.SolicitudId == id);
            var informe = informes.FirstOrDefault(x => x.OrdenTrabajoId == orden?.Id);
            pagos.TryGetValue(id, out var pago);
            var avance = orden is null ? null : new PortalAvanceAnalisis(
                orden.Completados == orden.Total ? "Completado"
                    : orden.EnCurso > 0 || orden.Completados > 0 ? "EnEjecucion"
                    : orden.Inicio is not null ? "EnPreparacion" : "PorEmpezar",
                orden.Total, orden.Completados, orden.EnCurso,
                orden.Total == 0 ? 0 : (int)Math.Round(orden.Completados * 100m / orden.Total, MidpointRounding.AwayFromZero));
            var actualizado = new[] { orden?.ActualizadoEn, orden?.UltimaReserva, orden?.UltimaMedicion, pago?.CreadoEn, informe?.ActualizadoEn }
                .Where(x => x is not null).Max() ?? DateTime.MinValue;
            return new DatosAvancePortal(id, actualizado, avance, pago?.Pagado ?? orden is not null,
                pago?.Pagado == true ? pago.CreadoEn : null, orden?.Inicio,
                orden?.UltimaMedicion, informe is null ? null : new PortalInformeEstado(informe.Id,
                    informe.NumeroVersion, informe.Estado.ToString(), informe.Final, informe.Compartida,
                    informe.EmitidoEn, informe.ActualizadoEn));
        });
    }

    public static PortalSeguimiento Calcular(EstadoSolicitud estado, DateTime actualizado,
        bool cotizacionDisponible, string? decisionCotizacion, DatosAvancePortal datos)
    {
        var cerrada = estado == EstadoSolicitud.CerradaRechazada;
        var solicitudAprobada = cotizacionDisponible || estado is EstadoSolicitud.SolicitudAprobada or EstadoSolicitud.Cotizada or EstadoSolicitud.Aprobada
            or EstadoSolicitud.Pagada or EstadoSolicitud.EnAnalisis or EstadoSolicitud.EnInforme or EstadoSolicitud.Finalizada;
        var cotizacionAprobada = decisionCotizacion == "APROBAR" || estado is EstadoSolicitud.Aprobada or EstadoSolicitud.Pagada
            or EstadoSolicitud.EnAnalisis or EstadoSolicitud.EnInforme or EstadoSolicitud.Finalizada;
        var pagado = datos.Pagado || estado is EstadoSolicitud.Pagada or EstadoSolicitud.EnAnalisis or EstadoSolicitud.EnInforme or EstadoSolicitud.Finalizada;
        var final = datos.Informe?.DocumentoDisponible == true;
        var etapas = new List<PortalEtapa>
        {
            new("solicitud", "Solicitud", solicitudAprobada ? "completada" : cerrada && !cotizacionDisponible ? "rechazada" : "actual",
                solicitudAprobada ? "Aprobada por ti" : estado == EstadoSolicitud.CorreccionSolicitada ? "El laboratorio revisa tus observaciones"
                : estado == EstadoSolicitud.PendienteRevisionCliente ? "Pendiente de tu revisión" : cerrada ? "Solicitud rechazada" : "En preparación por el laboratorio"),
            new("cotizacion", "Cotización", cotizacionAprobada ? "completada" : cerrada && cotizacionDisponible ? "rechazada" : solicitudAprobada ? "actual" : "pendiente",
                cotizacionAprobada ? "Aprobada por ti" : decisionCotizacion == "RECOTIZAR" ? "El laboratorio prepara los cambios solicitados"
                : cerrada && cotizacionDisponible ? "Cotización rechazada" : cotizacionDisponible ? "Pendiente de tu respuesta" : "Pendiente de preparación"),
            new("pago", "Pago", pagado ? "completada" : cotizacionAprobada ? "actual" : "pendiente",
                pagado ? "Pago confirmado por el laboratorio" : cotizacionAprobada ? "Pendiente de confirmación de pago" : "Disponible después de aprobar la cotización"),
            new("analisis", "Análisis", datos.Analisis?.Estado == "Completado" ? "completada" : pagado ? "actual" : "pendiente",
                datos.Analisis is { } a ? a.Estado switch
                {
                    "Completado" => $"{a.Completados} de {a.Total} análisis completados",
                    "EnEjecucion" => $"En ejecución · {a.Completados} de {a.Total} completados",
                    "EnPreparacion" => "Orden tomada por el laboratorio · por empezar los análisis",
                    _ => "Orden disponible · por empezar",
                } : "Se habilitan al confirmar el pago"),
            new("informe", "Informe", final ? "completada" : datos.Analisis?.Estado == "Completado" || datos.Informe is not null ? "actual" : "pendiente",
                final ? "Informe final emitido" : datos.Informe?.Estado switch
                {
                    "CorreccionSolicitada" => "En corrección por el laboratorio",
                    "Autorizado" => "Autorizado · pendiente de emisión final",
                    "Anulado" => "Versión anulada · el laboratorio revisará su reemplazo",
                    "EnRevision" => datos.Informe.VistaPreviaDisponible ? "Vista previa disponible para revisión" : "En revisión técnica",
                    _ => "Se preparará al completar los análisis",
                }),
        };
        if (cerrada) etapas = etapas.Select(x => x.Estado == "pendiente" ? x with { Estado = "detenida" } : x).ToList();
        var actual = final ? etapas[^1] : etapas.FirstOrDefault(x => x.Estado is "actual" or "rechazada") ?? etapas[^1];
        var accion = !cerrada && (estado == EstadoSolicitud.PendienteRevisionCliente
            || (solicitudAprobada && cotizacionDisponible && decisionCotizacion is null && !cotizacionAprobada)
            || datos.Informe?.VistaPreviaDisponible == true);
        var mensaje = cerrada ? "Proceso cerrado. Se conserva su historial."
            : final ? "Tu informe final está listo para descargar y verificar."
            : datos.Informe?.VistaPreviaDisponible == true ? "Revisa la vista previa. Todavía no es un informe final autorizado."
            : actual.Descripcion;
        var hitos = new List<PortalHito>();
        if (datos.PagoEn is { } pagoEn) hitos.Add(new(pagoEn, "Pago confirmado", "El laboratorio confirmó el pago."));
        if (datos.InicioEn is { } inicio) hitos.Add(new(inicio, "Orden tomada por el laboratorio", "Preparación de los análisis solicitados."));
        if (datos.AnalisisEn is { } analisisEn) hitos.Add(new(analisisEn, "Avance de análisis actualizado", etapas[3].Descripcion));
        if (datos.Informe is { } informe) hitos.Add(new(informe.EmitidoEn ?? informe.ActualizadoEn, etapas[4].Descripcion, $"Versión {informe.NumeroVersion}"));
        return new PortalSeguimiento(cerrada ? "Proceso cerrado" : actual.Titulo, mensaje,
            accion ? "Cliente" : final || cerrada ? "Sin acciones pendientes" : "Laboratorio", accion, final,
            actualizado > datos.ActualizadoEn ? actualizado : datos.ActualizadoEn, etapas, datos.Analisis, datos.Informe, hitos);
    }
}
