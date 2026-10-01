namespace AssayLab.Infrastructure.Auditoria;

/// <summary>Registro append-only de una acción funcional o de un cambio en una entidad auditable.</summary>
public sealed class AuditoriaEvento
{
    private AuditoriaEvento() { }

    private AuditoriaEvento(
        string tipoEntidad,
        string entidadId,
        string accion,
        string resultado,
        string? antesJson,
        string? despuesJson,
        Guid? actorId,
        string? rol,
        string? direccionIp,
        string? idCorrelacion,
        DateTime ocurridoEn)
    {
        Id = Guid.CreateVersion7();
        TipoEntidad = tipoEntidad;
        EntidadId = entidadId;
        Accion = accion;
        Resultado = resultado;
        AntesJson = antesJson;
        DespuesJson = despuesJson;
        ActorId = actorId;
        Rol = rol;
        DireccionIp = direccionIp;
        IdCorrelacion = idCorrelacion;
        OcurridoEn = ocurridoEn;
    }

    public Guid Id { get; private set; }

    public string TipoEntidad { get; private set; } = null!;

    public string EntidadId { get; private set; } = null!;

    public string Accion { get; private set; } = null!;

    public string Resultado { get; private set; } = null!;

    public string? AntesJson { get; private set; }

    public string? DespuesJson { get; private set; }

    public Guid? ActorId { get; private set; }

    public string? Rol { get; private set; }

    public string? DireccionIp { get; private set; }

    public string? IdCorrelacion { get; private set; }

    public DateTime OcurridoEn { get; private set; }

    public static AuditoriaEvento Crear(
        string tipoEntidad,
        string entidadId,
        string accion,
        string resultado,
        string? antesJson,
        string? despuesJson,
        Guid? actorId,
        string? rol,
        string? direccionIp,
        string? idCorrelacion,
        DateTime ocurridoEn)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tipoEntidad);
        ArgumentException.ThrowIfNullOrWhiteSpace(entidadId);
        ArgumentException.ThrowIfNullOrWhiteSpace(accion);
        if (resultado is not ("OK" or "RECHAZADO"))
        {
            throw new ArgumentOutOfRangeException(nameof(resultado), resultado, "El resultado debe ser OK o RECHAZADO.");
        }

        if (ocurridoEn.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("La fecha de auditoría debe estar en UTC.", nameof(ocurridoEn));
        }

        return new AuditoriaEvento(
            tipoEntidad,
            entidadId,
            accion,
            resultado,
            antesJson,
            despuesJson,
            actorId,
            rol,
            direccionIp,
            idCorrelacion,
            ocurridoEn);
    }
}
