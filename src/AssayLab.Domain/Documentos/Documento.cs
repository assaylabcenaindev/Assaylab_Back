using AssayLab.Domain.Common;

namespace AssayLab.Domain.Documentos;

public enum TipoPlantillaDocumento
{
    Cotizacion,
    OrdenTrabajo,
    InformeResultados,
    Solicitud,
}

public enum CategoriaDocumento
{
    Cotizacion,
    OrdenTrabajo,
    InformeResultados,
    VistaPreviaInforme,
    Referencia,
    Solicitud,
}

public enum TipoDocumentoReferencia
{
    Informe,
    HojaCalculo,
    Formato,
    Otro,
}

public sealed class PlantillaDocumento : Entidad
{
    private PlantillaDocumento() { }

    public PlantillaDocumento(
        TipoPlantillaDocumento tipo,
        int numeroVersion,
        string nombre,
        string configuracionJson,
        bool activa = false)
    {
        if (numeroVersion <= 0) throw new ArgumentOutOfRangeException(nameof(numeroVersion));
        Tipo = tipo;
        NumeroVersion = numeroVersion;
        Nombre = Requerido(nombre, nameof(nombre), 200);
        // Tres imágenes PNG/JPEG de hasta 2 MB en Base64 más textos acotados.
        ConfiguracionJson = Requerido(configuracionJson, nameof(configuracionJson), 8_200_000);
        Activa = activa;
    }

    public TipoPlantillaDocumento Tipo { get; private set; }
    public int NumeroVersion { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string ConfiguracionJson { get; private set; } = null!;
    public bool Activa { get; private set; }

    public void Activar() => Activa = true;
    public void Desactivar() => Activa = false;

    private static string Requerido(string? valor, string nombre, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) throw new ArgumentException("El valor es obligatorio.", nombre);
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.", nombre);
        return limpio;
    }
}

public sealed class ArchivoDocumento : Entidad
{
    private ArchivoDocumento() { }

    public ArchivoDocumento(
        CategoriaDocumento categoria,
        string entidadTipo,
        Guid entidadId,
        Guid creadoPor,
        Guid? plantillaDocumentoId,
        string nombre,
        string tipoContenido,
        string rutaRelativa,
        string sha256,
        long tamanoBytes,
        string? origenGeneracionJson = null,
        int revisionDocumento = 1)
    {
        if (entidadId == Guid.Empty) throw new ArgumentException("La entidad propietaria es obligatoria.", nameof(entidadId));
        if (creadoPor == Guid.Empty) throw new ArgumentException("El usuario creador es obligatorio.", nameof(creadoPor));
        if (plantillaDocumentoId == Guid.Empty) throw new ArgumentException("La plantilla indicada no es válida.", nameof(plantillaDocumentoId));
        if (tamanoBytes <= 0) throw new ArgumentOutOfRangeException(nameof(tamanoBytes));
        if (sha256.Length != 64 || sha256.Any(c => !Uri.IsHexDigit(c)))
            throw new ArgumentException("La huella SHA-256 debe contener exactamente 64 caracteres hexadecimales.", nameof(sha256));
        Categoria = categoria;
        EntidadTipo = Requerido(entidadTipo, nameof(entidadTipo), 100);
        EntidadId = entidadId;
        CreadoPor = creadoPor;
        PlantillaDocumentoId = plantillaDocumentoId;
        Nombre = Requerido(nombre, nameof(nombre), 255);
        TipoContenido = Requerido(tipoContenido, nameof(tipoContenido), 100);
        RutaRelativa = Requerido(rutaRelativa, nameof(rutaRelativa), 500);
        Sha256 = Requerido(sha256, nameof(sha256), 64).ToLowerInvariant();
        if (revisionDocumento < 1) throw new ArgumentOutOfRangeException(nameof(revisionDocumento));
        RevisionDocumento = revisionDocumento;
        TamanoBytes = tamanoBytes;
        OrigenGeneracionJson = origenGeneracionJson;
        HuellaOrigen = origenGeneracionJson is null ? null : Convert.ToHexStringLower(
            System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(origenGeneracionJson)));
    }

    public int RevisionDocumento { get; private set; } = 1;
    public string? OrigenGeneracionJson { get; private set; }
    public string? HuellaOrigen { get; private set; }
    public CategoriaDocumento Categoria { get; private set; }
    public string EntidadTipo { get; private set; } = null!;
    public Guid EntidadId { get; private set; }
    public Guid CreadoPor { get; private set; }
    public Guid? PlantillaDocumentoId { get; private set; }
    public PlantillaDocumento? Plantilla { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string TipoContenido { get; private set; } = null!;
    public string RutaRelativa { get; private set; } = null!;
    public string Sha256 { get; private set; } = null!;
    public long TamanoBytes { get; private set; }

    private static string Requerido(string? valor, string nombre, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) throw new ArgumentException("El valor es obligatorio.", nombre);
        var limpio = valor.Trim();
        if (limpio.Length > maximo) throw new ArgumentException($"El valor admite hasta {maximo} caracteres.", nombre);
        return limpio;
    }
}

/// <summary>
/// Registra evidencia documental recibida sin convertirla en un documento emitido
/// ni hacerla visible para cuentas de cliente.
/// </summary>
public sealed class DocumentoReferencia : Entidad
{
    private DocumentoReferencia() { }

    public DocumentoReferencia(
        Guid creadoPor,
        string titulo,
        TipoDocumentoReferencia tipo,
        string? observaciones = null,
        Guid? ordenTrabajoId = null)
    {
        if (creadoPor == Guid.Empty) throw new ArgumentException("El usuario creador es obligatorio.", nameof(creadoPor));
        CreadoPor = creadoPor;
        ActualizarInformacion(titulo, tipo, observaciones, ordenTrabajoId);
    }

    public Guid? ArchivoId { get; private set; }
    public Guid CreadoPor { get; private set; }
    public string Titulo { get; private set; } = null!;
    public TipoDocumentoReferencia Tipo { get; private set; }
    public string? Observaciones { get; private set; }
    public Guid? OrdenTrabajoId { get; private set; }

    public void ActualizarInformacion(string titulo, TipoDocumentoReferencia tipo, string? observaciones, Guid? ordenTrabajoId)
    {
        Titulo = Requerido(titulo, nameof(titulo), 250);
        Tipo = tipo;
        Observaciones = Opcional(observaciones, nameof(observaciones), 2000);
        OrdenTrabajoId = ordenTrabajoId;
    }

    public void AsociarArchivo(Guid archivoId)
    {
        if (archivoId == Guid.Empty) throw new ArgumentException("El archivo es obligatorio.", nameof(archivoId));
        if (ArchivoId is not null) throw new InvalidOperationException("El documento ya tiene un archivo inmutable asociado.");
        ArchivoId = archivoId;
    }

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
