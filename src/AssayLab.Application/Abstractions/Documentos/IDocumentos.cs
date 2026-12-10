using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.OrdenesTrabajo;

namespace AssayLab.Application.Abstractions.Documentos;

public interface IGeneradorPdfCotizacion
{
    byte[] Generar(CotizacionPdfDatos datos, PlantillaDocumento plantilla, bool vistaPrevia = false);
    void ValidarConfiguracion(string configuracionJson);
    byte[] Generar(Cotizacion cotizacion, PlantillaDocumento plantilla, bool vistaPrevia = false);
}

public interface IGeneradorPdfOrdenTrabajo
{
    void ValidarConfiguracion(string configuracionJson);
    byte[] Generar(OrdenTrabajo ordenTrabajo, PlantillaDocumento plantilla);
    byte[] Generar(OrdenTrabajoPdfDatos datos, PlantillaDocumento plantilla);
}

public sealed record InformeResultadoFila(
    string Muestra,
    string Parametro,
    string Unidad,
    string Resultado,
    string Metodo,
    string Referencia,
    string? Grupo = null,
    string? Observacion = null,
    string? Origen = null);

public sealed record InformeDatoOrganoleptico(string Parametro, string Resultado);

public sealed record InformeAnexoDato(string Etiqueta, string Valor, string? Unidad = null);

public sealed record InformeAnexoNutricionalFila(
    string Etiqueta,
    string Valor,
    string? Unidad = null,
    string? Porcentaje = null);

public sealed record InformeAnexoNutricional(
    string TamanioPorcion,
    string PorcionesPorEnvase,
    string EnergiaUnidad,
    string EnergiaKj,
    string EnergiaValor,
    string EnergiaGrasaUnidad,
    string EnergiaGrasaKj,
    string EnergiaGrasaValor,
    IReadOnlyList<InformeAnexoNutricionalFila> Filas,
    string? Comentarios = null);

public sealed record InformeAnexo(
    string Titulo,
    string? Subtitulo,
    IReadOnlyList<InformeAnexoDato> Datos,
    string? Notas = null,
    InformeAnexoNutricional? Nutricional = null);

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
    string? NotaDescargo = null,
    IReadOnlyList<InformeAnexo>? Anexos = null,
    string? TituloComplementario = null,
    string? VersionFormato = null,
    Guid? FirmaInstitucionalId = null,
    Guid? SelloInstitucionalId = null);

public sealed record OpcionesPdfInformeResultados(
    bool VistaPrevia,
    byte[]? FirmaImagen = null,
    byte[]? SelloImagen = null,
    byte[]? QrImagen = null,
    string? CodigoVerificacion = null,
    bool MostrarLogo = true,
    bool PrevisualizacionFinal = false);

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
