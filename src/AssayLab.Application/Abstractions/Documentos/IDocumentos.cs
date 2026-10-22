using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.OrdenesTrabajo;

namespace AssayLab.Application.Abstractions.Documentos;

public interface IGeneradorPdfCotizacion
{
    void ValidarConfiguracion(string configuracionJson);
    byte[] GenerarVistaPrevia(string configuracionJson);
    byte[] Generar(Cotizacion cotizacion, PlantillaDocumento plantilla);
}

public interface IGeneradorPdfOrdenTrabajo
{
    void ValidarConfiguracion(string configuracionJson);
    byte[] GenerarVistaPrevia(string configuracionJson);
    byte[] Generar(OrdenTrabajo ordenTrabajo, PlantillaDocumento plantilla);
}

public interface IAlmacenamientoArchivos
{
    Task GuardarAsync(string rutaRelativa, ReadOnlyMemory<byte> contenido, CancellationToken cancellationToken);
    Task<byte[]> LeerAsync(string rutaRelativa, CancellationToken cancellationToken);
    Task EliminarSiExisteAsync(string rutaRelativa, CancellationToken cancellationToken);
}
