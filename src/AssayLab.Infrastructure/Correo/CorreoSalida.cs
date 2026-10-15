using AssayLab.Domain.Common;

namespace AssayLab.Infrastructure.Correo;

public enum EstadoCorreoSalida
{
    Pendiente,
    Procesando,
    Reintento,
    Enviado,
    Fallido,
}

public sealed class CorreoSalida : Entidad
{
    public Guid PlantillaCorreoId { get; private set; }
    public PlantillaCorreo Plantilla { get; private set; } = null!;
    public string Destinatario { get; private set; } = null!;
    public string ContenidoProtegido { get; private set; } = null!;
    public string ClaveIdempotencia { get; private set; } = null!;
    public EstadoCorreoSalida Estado { get; private set; }
    public int Intentos { get; private set; }
    public int MaximoIntentos { get; private set; }
    public DateTime ProximoIntentoEn { get; private set; }
    public DateTime? BloqueadoHasta { get; private set; }
    public Guid? IdBloqueo { get; private set; }
    public string? IdProveedor { get; private set; }
    public string? UltimoError { get; private set; }
    public DateTime? EnviadoEn { get; private set; }

    private CorreoSalida() { }

    public CorreoSalida(
        Guid plantillaCorreoId,
        string destinatario,
        string contenidoProtegido,
        string claveIdempotencia,
        DateTime ahora,
        int maximoIntentos)
    {
        if (plantillaCorreoId == Guid.Empty) throw new ArgumentException("La plantilla es obligatoria.", nameof(plantillaCorreoId));
        ArgumentException.ThrowIfNullOrWhiteSpace(destinatario);
        ArgumentException.ThrowIfNullOrWhiteSpace(contenidoProtegido);
        ArgumentException.ThrowIfNullOrWhiteSpace(claveIdempotencia);
        if (ahora.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahora));
        if (maximoIntentos <= 0) throw new ArgumentOutOfRangeException(nameof(maximoIntentos));
        PlantillaCorreoId = plantillaCorreoId;
        Destinatario = destinatario.Trim().ToLowerInvariant();
        ContenidoProtegido = contenidoProtegido;
        ClaveIdempotencia = claveIdempotencia.Trim();
        ProximoIntentoEn = ahora;
        MaximoIntentos = maximoIntentos;
        Estado = EstadoCorreoSalida.Pendiente;
    }

    public Guid Reclamar(DateTime ahora, TimeSpan duracionLease)
    {
        if (ahora.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nameof(ahora));
        var recuperablePorLease = Estado == EstadoCorreoSalida.Procesando
            && (BloqueadoHasta is null || BloqueadoHasta <= ahora);
        if ((!recuperablePorLease && Estado is not (EstadoCorreoSalida.Pendiente or EstadoCorreoSalida.Reintento))
            || ProximoIntentoEn > ahora
            || BloqueadoHasta > ahora)
            throw new InvalidOperationException("El correo no está disponible para procesamiento.");
        Estado = EstadoCorreoSalida.Procesando;
        Intentos++;
        IdBloqueo = Guid.CreateVersion7();
        BloqueadoHasta = ahora.Add(duracionLease);
        return IdBloqueo.Value;
    }

    public void MarcarEnviado(Guid idBloqueo, string idProveedor, DateTime ahora)
    {
        ValidarLease(idBloqueo, ahora);
        ArgumentException.ThrowIfNullOrWhiteSpace(idProveedor);
        Estado = EstadoCorreoSalida.Enviado;
        IdProveedor = idProveedor;
        EnviadoEn = ahora;
        UltimoError = null;
        LiberarLease();
    }

    public bool RegistrarFallo(Guid idBloqueo, string errorSeguro, DateTime ahora, TimeSpan demora)
    {
        ValidarLease(idBloqueo, ahora);
        ArgumentException.ThrowIfNullOrWhiteSpace(errorSeguro);
        UltimoError = errorSeguro.Length <= 200 ? errorSeguro : errorSeguro[..200];
        var definitivo = Intentos >= MaximoIntentos;
        Estado = definitivo ? EstadoCorreoSalida.Fallido : EstadoCorreoSalida.Reintento;
        ProximoIntentoEn = definitivo ? ahora : ahora.Add(demora);
        LiberarLease();
        return definitivo;
    }

    public void SolicitarReintentoManual(DateTime ahora)
    {
        if (Estado != EstadoCorreoSalida.Fallido)
            throw new InvalidOperationException("Solo un correo fallido admite reintento manual.");
        Estado = EstadoCorreoSalida.Pendiente;
        Intentos = 0;
        ProximoIntentoEn = ahora;
        UltimoError = null;
        LiberarLease();
    }

    private void ValidarLease(Guid idBloqueo, DateTime ahora)
    {
        if (Estado != EstadoCorreoSalida.Procesando || IdBloqueo != idBloqueo || BloqueadoHasta < ahora)
            throw new InvalidOperationException("El lease del correo no es válido.");
    }

    private void LiberarLease()
    {
        IdBloqueo = null;
        BloqueadoHasta = null;
    }
}
