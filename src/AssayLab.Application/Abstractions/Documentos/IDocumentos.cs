using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.OrdenesTrabajo;

namespace AssayLab.Application.Abstractions.Documentos;

public interface IGeneradorPdfCotizacion
{
    void ValidarConfiguracion(string configuracionJson);
    byte[] Generar(Cotizacion cotizacion, PlantillaDocumento plantilla);
}

public interface IGeneradorPdfOrdenTrabajo
{
    void ValidarConfiguracion(string configuracionJson);
    byte[] Generar(OrdenTrabajo ordenTrabajo, PlantillaDocumento plantilla);
}

public sealed record InformeResultadoFila(
    string Muestra,
    string Parametro,
    string Unidad,
    string Resultado,
    string Metodo,
    string Referencia);

public sealed record InformeResultadosDatos(
    string NumeroInforme,
    DateOnly FechaEmision,
    string Cliente,
    string? DireccionCliente,
    string Muestra,
    string? Descripcion,
    string? Lote,
    string? FechaElaboracion,
    string? FechaVencimiento,
    string? FechaRecepcion,
    string? CondicionRecepcion,
    string? ContenidoDeclarado,
    string? ContenidoEncontrado,
    string? TipoEnvase,
    IReadOnlyList<InformeResultadoFila> Resultados,
    string? Notas,
    string? Comentarios,
    string Responsable,
    string CargoResponsable);

public sealed record OpcionesPdfInformeResultados(
    bool VistaPrevia,
    byte[]? FirmaImagen = null,
    byte[]? QrImagen = null,
    string? CodigoVerificacion = null);

public interface IGeneradorPdfInformeResultados
{
    void ValidarConfiguracion(string configuracionJson);
    byte[] Generar(InformeResultadosDatos datos, PlantillaDocumento plantilla, OpcionesPdfInformeResultados opciones);
}

public interface IAlmacenamientoArchivos
{
    Task GuardarAsync(string rutaRelativa, ReadOnlyMemory<byte> contenido, CancellationToken cancellationToken);
    Task<byte[]> LeerAsync(string rutaRelativa, CancellationToken cancellationToken);
    Task EliminarSiExisteAsync(string rutaRelativa, CancellationToken cancellationToken);
}
