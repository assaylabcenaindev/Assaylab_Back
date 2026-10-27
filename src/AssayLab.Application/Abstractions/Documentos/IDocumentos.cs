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
    string Referencia,
    string? Grupo = null);

public sealed record InformeDatoOrganoleptico(string Parametro, string Resultado);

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
    string CargoResponsable,
    string? FechaHoraTomaMuestra = null,
    string? LugarTomaMuestra = null,
    string? ResponsableToma = null,
    string? MuestraTomadaPor = null,
    string? PeriodoEnsayo = null,
    string? TemperaturaRecepcion = null,
    IReadOnlyList<InformeDatoOrganoleptico>? Organolepticos = null,
    string? Equivalencias = null,
    string? NotaDescargo = null);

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
