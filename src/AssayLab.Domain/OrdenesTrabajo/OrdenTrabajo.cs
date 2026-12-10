using AssayLab.Domain.Common;
using AssayLab.Domain.Resultados;

namespace AssayLab.Domain.OrdenesTrabajo;

public enum EstadoOrdenTrabajo
{
    Pendiente,
    EnProceso,
    Completada,
    EnviadaAInforme,
}

public enum EstadoOrdenTrabajoAnalisis
{
    Pendiente,
    EnProceso,
    Completado,
}

public enum PrioridadOrdenTrabajo
{
    Normal,
    Urgente,
}

public sealed record AnalisisOrdenTrabajoEntrada(
    Guid MuestraId,
    string MuestraNombre,
    Guid AnalisisId,
    string CodigoAnalisis,
    string DescripcionAnalisis,
    string? MetodoNorma,
    string? Unidad);

[Auditable]
public sealed class OrdenTrabajo : Entidad
{
    private OrdenTrabajo() { }

    public OrdenTrabajo(
        Guid solicitudId,
        Guid cotizacionId,
        string numeroOrden,
        IEnumerable<AnalisisOrdenTrabajoEntrada> analisis,
        PrioridadOrdenTrabajo prioridad = PrioridadOrdenTrabajo.Normal)
    {
        if (solicitudId == Guid.Empty) throw new ArgumentException("La solicitud es obligatoria.", nameof(solicitudId));
        if (cotizacionId == Guid.Empty) throw new ArgumentException("La cotización aprobada es obligatoria.", nameof(cotizacionId));
        SolicitudId = solicitudId;
        CotizacionId = cotizacionId;
        NumeroOrden = Requerido(numeroOrden, nameof(numeroOrden));
        Estado = EstadoOrdenTrabajo.Pendiente;
        Prioridad = prioridad;

        ArgumentNullException.ThrowIfNull(analisis);
        var entradas = analisis.ToArray();
        if (entradas.Length == 0)
            throw new ArgumentException("La orden de trabajo debe contener al menos un análisis.", nameof(analisis));
        if (entradas.Any(x => x.MuestraId == Guid.Empty || x.AnalisisId == Guid.Empty))
            throw new ArgumentException("Cada detalle requiere una muestra y un análisis.", nameof(analisis));
        if (entradas.Select(x => new { x.MuestraId, x.AnalisisId }).Distinct().Count() != entradas.Length)
            throw new ArgumentException("No se permite repetir un análisis para la misma muestra.", nameof(analisis));

        foreach (var entrada in entradas)
            Analisis.Add(new OrdenTrabajoAnalisis(Id, entrada));
    }

    public Guid SolicitudId { get; private set; }
    public Guid CotizacionId { get; private set; }
    public string NumeroOrden { get; private set; } = null!;
    public EstadoOrdenTrabajo Estado { get; private set; }
    public PrioridadOrdenTrabajo Prioridad { get; private set; }
    public Guid? DocumentoId { get; private set; }
    public Guid? EnviadaAInformePorId { get; private set; }
    public DateTime? EnviadaAInformeEn { get; private set; }
    public ICollection<OrdenTrabajoAnalisis> Analisis { get; } = [];
    public ICollection<AsignacionOrdenTrabajo> Asignaciones { get; } = [];

    public void AsociarDocumento(Guid documentoId)
    {
        if (documentoId == Guid.Empty) throw new ArgumentException("El documento es obligatorio.", nameof(documentoId));
        if (DocumentoId is not null && DocumentoId != documentoId)
            throw new InvalidOperationException("La orden de trabajo ya tiene un documento asociado.");
        DocumentoId = documentoId;
    }

    public bool AsignarAnalista(Guid usuarioId)
    {
        if (usuarioId == Guid.Empty) throw new ArgumentException("El analista es obligatorio.", nameof(usuarioId));
        if (Asignaciones.Any(x => x.UsuarioId == usuarioId)) return false;
        if (Estado is EstadoOrdenTrabajo.Completada or EstadoOrdenTrabajo.EnviadaAInforme)
            throw new InvalidOperationException("La orden ya no admite nuevos analistas.");
        Asignaciones.Add(new AsignacionOrdenTrabajo(Id, usuarioId));
        return true;
    }

    public AsignacionOrdenTrabajo? DejarAnalista(Guid usuarioId)
    {
        if (usuarioId == Guid.Empty) throw new ArgumentException("El analista es obligatorio.", nameof(usuarioId));
        var asignacion = Asignaciones.SingleOrDefault(x => x.UsuarioId == usuarioId);
        if (asignacion is null) return null;
        var reservados = Analisis.Count(x => x.AnalistaAsignadoId == usuarioId);
        if (reservados > 0)
            throw new InvalidOperationException($"Tienes {reservados} análisis asignado(s) en esta orden. Libera primero cada análisis; los completados no se pueden liberar.");
        Asignaciones.Remove(asignacion);
        return asignacion;
    }

    public void IniciarAnalisis(Guid ordenTrabajoAnalisisId)
    {
        if (Estado is EstadoOrdenTrabajo.Completada or EstadoOrdenTrabajo.EnviadaAInforme)
            throw new InvalidOperationException("La orden ya no admite captura de resultados.");
        var analisis = Analisis.SingleOrDefault(x => x.Id == ordenTrabajoAnalisisId)
            ?? throw new ArgumentException("El análisis no pertenece a la orden.", nameof(ordenTrabajoAnalisisId));
        analisis.Iniciar();
        if (Estado == EstadoOrdenTrabajo.Pendiente) Estado = EstadoOrdenTrabajo.EnProceso;
    }

    public void CompletarAnalisis(Guid ordenTrabajoAnalisisId)
    {
        if (Estado == EstadoOrdenTrabajo.EnviadaAInforme)
            throw new InvalidOperationException("La orden ya fue enviada a informe.");
        var analisis = Analisis.SingleOrDefault(x => x.Id == ordenTrabajoAnalisisId)
            ?? throw new ArgumentException("El análisis no pertenece a la orden.", nameof(ordenTrabajoAnalisisId));
        analisis.Completar();
        Estado = Analisis.All(x => x.Estado == EstadoOrdenTrabajoAnalisis.Completado)
            ? EstadoOrdenTrabajo.Completada
            : EstadoOrdenTrabajo.EnProceso;
    }

    public bool EnviarAInforme(Guid usuarioId, DateTime ahoraUtc)
    {
        if (Estado == EstadoOrdenTrabajo.EnviadaAInforme) return false;
        if (Estado != EstadoOrdenTrabajo.Completada
            || Analisis.Count == 0
            || Analisis.Any(x => x.Estado != EstadoOrdenTrabajoAnalisis.Completado))
            throw new InvalidOperationException("La orden conserva análisis pendientes y no se puede enviar a informe.");
        if (usuarioId == Guid.Empty) throw new ArgumentException("El usuario de cierre es obligatorio.", nameof(usuarioId));
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahoraUtc));
        Estado = EstadoOrdenTrabajo.EnviadaAInforme;
        EnviadaAInformePorId = usuarioId;
        EnviadaAInformeEn = ahoraUtc;
        return true;
    }

    public void ReabrirParaCorreccion()
    {
        if (Estado != EstadoOrdenTrabajo.EnviadaAInforme)
            throw new InvalidOperationException("Solo una orden enviada a informe puede reabrirse para corrección.");
        Estado = EstadoOrdenTrabajo.Completada;
    }

    private static string Requerido(string? valor, string nombre) =>
        string.IsNullOrWhiteSpace(valor) ? throw new ArgumentException("El valor es obligatorio.", nombre) : valor.Trim();
}

[Auditable]
public sealed class AsignacionOrdenTrabajo : Entidad
{
    private AsignacionOrdenTrabajo() { }

    internal AsignacionOrdenTrabajo(Guid ordenTrabajoId, Guid usuarioId)
    {
        if (ordenTrabajoId == Guid.Empty) throw new ArgumentException("La orden de trabajo es obligatoria.", nameof(ordenTrabajoId));
        if (usuarioId == Guid.Empty) throw new ArgumentException("El analista es obligatorio.", nameof(usuarioId));
        OrdenTrabajoId = ordenTrabajoId;
        UsuarioId = usuarioId;
    }

    public Guid OrdenTrabajoId { get; private set; }
    public Guid UsuarioId { get; private set; }
    public OrdenTrabajo OrdenTrabajo { get; private set; } = null!;
}

[Auditable]
public sealed class OrdenTrabajoAnalisis : Entidad
{
    private OrdenTrabajoAnalisis() { }

    internal OrdenTrabajoAnalisis(Guid ordenTrabajoId, AnalisisOrdenTrabajoEntrada entrada)
    {
        OrdenTrabajoId = ordenTrabajoId;
        MuestraId = entrada.MuestraId;
        // Puede identificarse al recibir/completar la OT; no inventar una descripción.
        MuestraNombre = entrada.MuestraNombre?.Trim() ?? "";
        AnalisisId = entrada.AnalisisId;
        CodigoAnalisis = Requerido(entrada.CodigoAnalisis, nameof(entrada.CodigoAnalisis));
        DescripcionAnalisis = Requerido(entrada.DescripcionAnalisis, nameof(entrada.DescripcionAnalisis));
        MetodoNorma = Limpiar(entrada.MetodoNorma);
        Unidad = Limpiar(entrada.Unidad);
        Estado = EstadoOrdenTrabajoAnalisis.Pendiente;
        Resultado = new ResultadoAnalisis(Id);
    }

    public Guid OrdenTrabajoId { get; private set; }
    public Guid MuestraId { get; private set; }
    public string MuestraNombre { get; private set; } = null!;
    public Guid AnalisisId { get; private set; }
    public string CodigoAnalisis { get; private set; } = null!;
    public string DescripcionAnalisis { get; private set; } = null!;
    public string? MetodoNorma { get; private set; }
    public string? Unidad { get; private set; }
    public EstadoOrdenTrabajoAnalisis Estado { get; private set; }
    public Guid? AnalistaAsignadoId { get; private set; }
    public DateTime? AnalistaAsignadoEn { get; private set; }
    public OrdenTrabajo OrdenTrabajo { get; private set; } = null!;
    public ResultadoAnalisis Resultado { get; private set; } = null!;

    public bool CambiarDescripcion(string? descripcion)
    {
        if (string.IsNullOrWhiteSpace(descripcion)) return false;
        var limpia = descripcion.Trim();
        if (limpia.Length > 250) limpia = limpia[..250];
        if (string.Equals(DescripcionAnalisis, limpia, StringComparison.Ordinal)) return false;
        DescripcionAnalisis = limpia;
        return true;
    }

    public bool Tomar(Guid usuarioId, DateTime ahoraUtc)
    {
        if (usuarioId == Guid.Empty) throw new ArgumentException("El analista es obligatorio.", nameof(usuarioId));
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahoraUtc));
        if (Estado == EstadoOrdenTrabajoAnalisis.Completado)
            throw new InvalidOperationException("El análisis ya está completado y no se puede tomar.");
        if (AnalistaAsignadoId == usuarioId) return false;
        if (AnalistaAsignadoId is not null)
            throw new InvalidOperationException("Otro analista ya está trabajando en este análisis.");
        AnalistaAsignadoId = usuarioId;
        AnalistaAsignadoEn = ahoraUtc;
        return true;
    }

    public bool Liberar(Guid usuarioId)
    {
        if (usuarioId == Guid.Empty) throw new ArgumentException("El analista es obligatorio.", nameof(usuarioId));
        if (Estado == EstadoOrdenTrabajoAnalisis.Completado)
            throw new InvalidOperationException("Un análisis completado conserva al analista responsable y no se puede liberar.");
        if (AnalistaAsignadoId is null) return false;
        if (AnalistaAsignadoId != usuarioId)
            throw new InvalidOperationException("Solo el analista que tomó el análisis puede liberarlo.");
        AnalistaAsignadoId = null;
        AnalistaAsignadoEn = null;
        return true;
    }

    internal void Iniciar()
    {
        if (Estado == EstadoOrdenTrabajoAnalisis.Pendiente)
            Estado = EstadoOrdenTrabajoAnalisis.EnProceso;
    }

    internal void Completar() => Estado = EstadoOrdenTrabajoAnalisis.Completado;

    private static string Requerido(string? valor, string nombre) =>
        string.IsNullOrWhiteSpace(valor) ? throw new ArgumentException("El valor es obligatorio.", nombre) : valor.Trim();
    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
