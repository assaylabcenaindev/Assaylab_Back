using AssayLab.Domain.Common;

namespace AssayLab.Domain.Informes;

public enum EstadoInformeResultados
{
    EnRevision,
    CorreccionSolicitada,
    Autorizado,
    Emitido,
    Anulado,
}

[Auditable]
public sealed class InformeResultados : Entidad
{
    private InformeResultados() { }

    public InformeResultados(
        Guid ordenTrabajoId,
        Guid plantillaDocumentoId,
        int numeroVersion,
        string datosSnapshotJson,
        Guid creadoPorId)
    {
        if (ordenTrabajoId == Guid.Empty) throw new ArgumentException("La orden de trabajo es obligatoria.", nameof(ordenTrabajoId));
        if (plantillaDocumentoId == Guid.Empty) throw new ArgumentException("La plantilla es obligatoria.", nameof(plantillaDocumentoId));
        if (numeroVersion <= 0) throw new ArgumentOutOfRangeException(nameof(numeroVersion));
        if (creadoPorId == Guid.Empty) throw new ArgumentException("El usuario creador es obligatorio.", nameof(creadoPorId));
        OrdenTrabajoId = ordenTrabajoId;
        PlantillaDocumentoId = plantillaDocumentoId;
        NumeroVersion = numeroVersion;
        DatosSnapshotJson = Requerido(datosSnapshotJson, nameof(datosSnapshotJson), 100_000);
        CreadoPorId = creadoPorId;
        Estado = EstadoInformeResultados.EnRevision;
    }

    public Guid OrdenTrabajoId { get; private set; }
    public Guid PlantillaDocumentoId { get; private set; }
    public int NumeroVersion { get; private set; }
    public EstadoInformeResultados Estado { get; private set; }
    public string DatosSnapshotJson { get; private set; } = null!;
    public Guid CreadoPorId { get; private set; }
    public Guid? VistaPreviaDocumentoId { get; private set; }
    public Guid? FirmaUsuarioId { get; private set; }
    public Guid? SelloUsuarioId { get; private set; }
    public Guid? AutorizadoPorId { get; private set; }
    public DateTime? AutorizadoEn { get; private set; }
    public Guid? DocumentoFinalId { get; private set; }
    public string? ClaveIdempotenciaEmision { get; private set; }
    public string? QrTokenHash { get; private set; }
    public Guid? EmitidoPorId { get; private set; }
    public DateTime? EmitidoEn { get; private set; }
    public Guid? AnuladoPorId { get; private set; }
    public DateTime? AnuladoEn { get; private set; }
    public string? MotivoAnulacion { get; private set; }

    public void AsociarVistaPrevia(Guid documentoId)
    {
        if (documentoId == Guid.Empty) throw new ArgumentException("El documento es obligatorio.", nameof(documentoId));
        if (VistaPreviaDocumentoId is not null) throw new InvalidOperationException("La vista previa de esta versión ya fue generada.");
        VistaPreviaDocumentoId = documentoId;
    }

    public void ActualizarBorrador(string datosSnapshotJson, Guid documentoVistaPreviaId)
    {
        if (Estado != EstadoInformeResultados.EnRevision)
            throw new InvalidOperationException("Solo se puede completar un informe en revisión.");
        if (documentoVistaPreviaId == Guid.Empty)
            throw new ArgumentException("La vista previa es obligatoria.", nameof(documentoVistaPreviaId));
        DatosSnapshotJson = Requerido(datosSnapshotJson, nameof(datosSnapshotJson), 100_000);
        VistaPreviaDocumentoId = documentoVistaPreviaId;
    }

    public void SolicitarCorreccion()
    {
        if (Estado != EstadoInformeResultados.EnRevision)
            throw new InvalidOperationException("Solo un informe en revisión admite una solicitud de corrección.");
        Estado = EstadoInformeResultados.CorreccionSolicitada;
    }

    public void Autorizar(Guid? firmaUsuarioId, Guid? selloUsuarioId, Guid autorizadoPorId, DateTime ahora)
    {
        if (Estado != EstadoInformeResultados.EnRevision)
            throw new InvalidOperationException("Solo un informe en revisión puede autorizarse.");
        if (firmaUsuarioId.HasValue != selloUsuarioId.HasValue || firmaUsuarioId == Guid.Empty || selloUsuarioId == Guid.Empty)
            throw new ArgumentException("La firma y el sello deben seleccionarse juntos.");
        if (autorizadoPorId == Guid.Empty) throw new ArgumentException("El autorizador es obligatorio.", nameof(autorizadoPorId));
        ValidarUtc(ahora, nameof(ahora));
        FirmaUsuarioId = firmaUsuarioId;
        SelloUsuarioId = selloUsuarioId;
        AutorizadoPorId = autorizadoPorId;
        AutorizadoEn = ahora;
        Estado = EstadoInformeResultados.Autorizado;
    }

    public void Emitir(Guid documentoId, string qrTokenHash, string claveIdempotencia, Guid emitidoPorId, DateTime ahora,
        string? snapshotFinal = null)
    {
        if (Estado != EstadoInformeResultados.Autorizado)
            throw new InvalidOperationException("El informe debe estar autorizado antes de emitirse.");
        if (documentoId == Guid.Empty) throw new ArgumentException("El documento final es obligatorio.", nameof(documentoId));
        if (emitidoPorId == Guid.Empty) throw new ArgumentException("El usuario emisor es obligatorio.", nameof(emitidoPorId));
        ValidarHash(qrTokenHash, nameof(qrTokenHash));
        ValidarUtc(ahora, nameof(ahora));
        // Fecha real y PDF final se fijan en una sola transición; no altera emitidos.
        if (snapshotFinal is not null) DatosSnapshotJson = Requerido(snapshotFinal, nameof(snapshotFinal), 100_000);
        DocumentoFinalId = documentoId;
        QrTokenHash = qrTokenHash.ToLowerInvariant();
        ClaveIdempotenciaEmision = Requerido(claveIdempotencia, nameof(claveIdempotencia), 128);
        EmitidoPorId = emitidoPorId;
        EmitidoEn = ahora;
        Estado = EstadoInformeResultados.Emitido;
    }

    public void Anular(string motivo, Guid anuladoPorId, DateTime ahora)
    {
        if (Estado != EstadoInformeResultados.Emitido)
            throw new InvalidOperationException("Solo un informe emitido puede anularse.");
        if (anuladoPorId == Guid.Empty) throw new ArgumentException("El usuario que anula es obligatorio.", nameof(anuladoPorId));
        ValidarUtc(ahora, nameof(ahora));
        MotivoAnulacion = Requerido(motivo, nameof(motivo), 1000);
        AnuladoPorId = anuladoPorId;
        AnuladoEn = ahora;
        Estado = EstadoInformeResultados.Anulado;
    }

    /// <summary>
    /// Devuelve un informe ya emitido al estado de revisión para completar datos o
    /// anexos. La emisión anterior deja de ser válida: se descarta su documento final
    /// y su código QR, de modo que el informe debe volver a emitirse.
    /// </summary>
    public void Reabrir()
    {
        if (Estado != EstadoInformeResultados.Emitido)
            throw new InvalidOperationException("Solo un informe emitido puede reabrirse para corrección.");
        Estado = EstadoInformeResultados.EnRevision;
        DocumentoFinalId = null;
        ClaveIdempotenciaEmision = null;
        QrTokenHash = null;
        EmitidoPorId = null;
        EmitidoEn = null;
        AutorizadoPorId = null;
        AutorizadoEn = null;
        FirmaUsuarioId = null;
        SelloUsuarioId = null;
        AnuladoPorId = null;
        AnuladoEn = null;
        MotivoAnulacion = null;
    }

    private static void ValidarHash(string valor, string nombre)
    {
        if (valor.Length != 64 || valor.Any(c => !Uri.IsHexDigit(c)))
            throw new ArgumentException("La huella debe contener 64 caracteres hexadecimales.", nombre);
    }

    private static void ValidarUtc(DateTime valor, string nombre)
    {
        if (valor.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.", nombre);
    }

    private static string Requerido(string? valor, string nombre, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) throw new ArgumentException("El valor es obligatorio.", nombre);
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.", nombre);
        return limpio;
    }
}

[Auditable]
public sealed class RevisionInforme : Entidad
{
    private RevisionInforme() { }

    public RevisionInforme(
        Guid informeId,
        EstadoInformeResultados estadoAnterior,
        EstadoInformeResultados estadoNuevo,
        string datosSnapshotJson,
        Guid creadoPorId,
        string? motivo = null)
    {
        if (informeId == Guid.Empty) throw new ArgumentException("El informe es obligatorio.", nameof(informeId));
        if (creadoPorId == Guid.Empty) throw new ArgumentException("El usuario es obligatorio.", nameof(creadoPorId));
        InformeId = informeId;
        EstadoAnterior = estadoAnterior;
        EstadoNuevo = estadoNuevo;
        DatosSnapshotJson = Requerido(datosSnapshotJson, nameof(datosSnapshotJson), 100_000);
        CreadoPorId = creadoPorId;
        Motivo = Opcional(motivo, nameof(motivo), 2000);
    }

    public Guid InformeId { get; private set; }
    public EstadoInformeResultados EstadoAnterior { get; private set; }
    public EstadoInformeResultados EstadoNuevo { get; private set; }
    public string DatosSnapshotJson { get; private set; } = null!;
    public Guid CreadoPorId { get; private set; }
    public string? Motivo { get; private set; }

    private static string Requerido(string? valor, string nombre, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) throw new ArgumentException("El valor es obligatorio.", nombre);
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.", nombre);
        return limpio;
    }

    private static string? Opcional(string? valor, string nombre, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.", nombre);
        return limpio;
    }
}

[Auditable]
public sealed class FirmaUsuario : Entidad
{
    private FirmaUsuario() { }

    public FirmaUsuario(
        Guid usuarioId,
        string nombreArchivo,
        string tipoContenido,
        string rutaRelativa,
        string sha256,
        long tamanoBytes)
    {
        if (usuarioId == Guid.Empty) throw new ArgumentException("El titular es obligatorio.", nameof(usuarioId));
        if (tamanoBytes <= 0) throw new ArgumentOutOfRangeException(nameof(tamanoBytes));
        ValidarHash(sha256, nameof(sha256));
        UsuarioId = usuarioId;
        NombreArchivo = Requerido(nombreArchivo, nameof(nombreArchivo), 255);
        TipoContenido = Requerido(tipoContenido, nameof(tipoContenido), 100);
        RutaRelativa = Requerido(rutaRelativa, nameof(rutaRelativa), 500);
        Sha256 = sha256.ToLowerInvariant();
        TamanoBytes = tamanoBytes;
        Activa = true;
    }

    public Guid UsuarioId { get; private set; }
    public string NombreArchivo { get; private set; } = null!;
    public string TipoContenido { get; private set; } = null!;
    public string RutaRelativa { get; private set; } = null!;
    public string Sha256 { get; private set; } = null!;
    public long TamanoBytes { get; private set; }
    public bool Activa { get; private set; }

    public void Desactivar() => Activa = false;

    private static void ValidarHash(string valor, string nombre)
    {
        if (valor.Length != 64 || valor.Any(c => !Uri.IsHexDigit(c)))
            throw new ArgumentException("La huella debe contener 64 caracteres hexadecimales.", nombre);
    }

    private static string Requerido(string? valor, string nombre, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) throw new ArgumentException("El valor es obligatorio.", nombre);
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.", nombre);
        return limpio;
    }
}

[Auditable]
public sealed class SelloUsuario : Entidad
{
    private SelloUsuario() { }

    public SelloUsuario(
        Guid usuarioId,
        string nombreArchivo,
        string tipoContenido,
        string rutaRelativa,
        string sha256,
        long tamanoBytes)
    {
        if (usuarioId == Guid.Empty) throw new ArgumentException("El titular es obligatorio.", nameof(usuarioId));
        if (tamanoBytes <= 0) throw new ArgumentOutOfRangeException(nameof(tamanoBytes));
        ValidarHash(sha256, nameof(sha256));
        UsuarioId = usuarioId;
        NombreArchivo = Requerido(nombreArchivo, nameof(nombreArchivo), 255);
        TipoContenido = Requerido(tipoContenido, nameof(tipoContenido), 100);
        RutaRelativa = Requerido(rutaRelativa, nameof(rutaRelativa), 500);
        Sha256 = sha256.ToLowerInvariant();
        TamanoBytes = tamanoBytes;
        Activa = true;
    }

    public Guid UsuarioId { get; private set; }
    public string NombreArchivo { get; private set; } = null!;
    public string TipoContenido { get; private set; } = null!;
    public string RutaRelativa { get; private set; } = null!;
    public string Sha256 { get; private set; } = null!;
    public long TamanoBytes { get; private set; }
    public bool Activa { get; private set; }

    public void Desactivar() => Activa = false;

    private static void ValidarHash(string valor, string nombre)
    {
        if (valor.Length != 64 || valor.Any(c => !Uri.IsHexDigit(c)))
            throw new ArgumentException("La huella debe contener 64 caracteres hexadecimales.", nombre);
    }

    private static string Requerido(string? valor, string nombre, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) throw new ArgumentException("El valor es obligatorio.", nombre);
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.", nombre);
        return limpio;
    }
}
