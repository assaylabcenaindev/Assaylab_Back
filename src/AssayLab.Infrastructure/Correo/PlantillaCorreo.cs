using AssayLab.Domain.Common;

namespace AssayLab.Infrastructure.Correo;

public enum TipoPlantillaCorreo
{
    Activacion,
    ConfiguracionUsuario,
    RevisionSolicitud,
    Cotizacion,
    Recotizacion,
    VistaPrevia,
    InformeFinal,
    RecuperacionClave,
}

public sealed class PlantillaCorreo : Entidad
{
    public TipoPlantillaCorreo Tipo { get; private set; }
    public int NumeroVersion { get; private set; }
    public string Asunto { get; private set; } = null!;
    public string CuerpoTexto { get; private set; } = null!;
    public bool Activa { get; private set; }

    private PlantillaCorreo() { }

    public PlantillaCorreo(
        TipoPlantillaCorreo tipo,
        int numeroVersion,
        string asunto,
        string cuerpoTexto,
        bool activa = true)
    {
        if (numeroVersion <= 0) throw new ArgumentOutOfRangeException(nameof(numeroVersion));
        ArgumentException.ThrowIfNullOrWhiteSpace(asunto);
        ArgumentException.ThrowIfNullOrWhiteSpace(cuerpoTexto);
        Tipo = tipo;
        NumeroVersion = numeroVersion;
        Asunto = asunto.Trim();
        CuerpoTexto = cuerpoTexto.Trim();
        Activa = activa;
    }
}
