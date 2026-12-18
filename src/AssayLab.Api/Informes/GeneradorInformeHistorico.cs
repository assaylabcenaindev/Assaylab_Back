using System.Text.Json;
using AssayLab.Application.Abstractions.Documentos;

namespace AssayLab.Api.Informes;

internal static class GeneradorInformeHistorico
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    internal static InformeResultadosDatos Preparar(
        string numero, DateOnly fecha, string cliente, string? direccion, string muestra,
        string transcripcion, InformeResultadosDatos? expediente)
    {
        var fuente = JsonSerializer.Deserialize<Transcripcion>(transcripcion, Json);
        var datos = fuente?.Datos;
        var muestraOriginal = datos?.Muestra;
        var nombreMuestra = muestraOriginal?.Descripcion ?? expediente?.Muestra ?? muestra;
        var filas = fuente?.Resultados ?? datos?.Filas;
        var resultados = filas?.Where(fila => !string.IsNullOrWhiteSpace(fila.Parametro)
                && !string.IsNullOrWhiteSpace(fila.Valor))
            .Select(fila => new InformeResultadoFila(nombreMuestra, fila.Parametro, fila.Unidad ?? "",
                fila.Valor, fila.Metodo ?? "", fila.Referencia ?? "", fila.Grupo)).ToArray();
        if (resultados is not { Length: > 0 })
            throw new InvalidOperationException("El informe histórico no contiene resultados para generar el PDF.");

        var organolepticos = muestraOriginal?.Organolepticos?
            .Where(dato => !string.IsNullOrWhiteSpace(dato.Value))
            .Select(dato => new InformeDatoOrganoleptico(
                char.ToUpperInvariant(dato.Key[0]) + dato.Key[1..], dato.Value)).ToArray();
        var periodo = string.Join(" al ", new[] { muestraOriginal?.PeriodoEnsayoInicio, muestraOriginal?.PeriodoEnsayoFin }
            .Where(valor => !string.IsNullOrWhiteSpace(valor)).Select(Fecha));
        return new InformeResultadosDatos(
            numero, fecha, datos?.Cliente ?? expediente?.Cliente ?? cliente,
            datos?.Direccion ?? expediente?.DireccionCliente ?? direccion, nombreMuestra,
            muestraOriginal?.Descripcion ?? expediente?.Descripcion,
            muestraOriginal?.Lote ?? expediente?.Lote,
            Fecha(muestraOriginal?.FechaElaboracion) ?? expediente?.FechaElaboracion,
            Fecha(muestraOriginal?.FechaVencimiento) ?? expediente?.FechaVencimiento,
            Fecha(muestraOriginal?.FechaRecepcion) ?? expediente?.FechaRecepcion,
            expediente?.CondicionRecepcion,
            muestraOriginal?.ContenidoDeclarado ?? muestraOriginal?.Cantidad ?? expediente?.ContenidoDeclarado,
            muestraOriginal?.ContenidoEncontrado ?? expediente?.ContenidoEncontrado,
            muestraOriginal?.TipoEnvase ?? expediente?.TipoEnvase,
            resultados, datos?.Notas ?? expediente?.Notas, datos?.Comentarios ?? expediente?.Comentarios,
            expediente?.Responsable ?? "", expediente?.CargoResponsable ?? "",
            FechaHoraTomaMuestra: datos?.FechaToma ?? expediente?.FechaHoraTomaMuestra,
            LugarTomaMuestra: muestraOriginal?.LugarToma ?? expediente?.LugarTomaMuestra,
            ResponsableToma: datos?.Responsable ?? expediente?.ResponsableToma,
            MuestraTomadaPor: muestraOriginal?.MuestraTomadaPor ?? expediente?.MuestraTomadaPor,
            PeriodoEnsayo: periodo.Length > 0 ? periodo : expediente?.PeriodoEnsayo,
            TemperaturaRecepcion: muestraOriginal?.TemperaturaRecepcion ?? expediente?.TemperaturaRecepcion,
            Organolepticos: organolepticos ?? expediente?.Organolepticos,
            Equivalencias: datos?.Equivalencias ?? expediente?.Equivalencias,
            NotaDescargo: datos?.NotaDescargo ?? expediente?.NotaDescargo,
            Anexos: datos?.Anexos ?? expediente?.Anexos,
            TituloComplementario: datos?.SubtituloInforme ?? expediente?.TituloComplementario);
    }

    private static string? Fecha(string? valor) =>
        DateOnly.TryParseExact(valor, "yyyy-MM-dd", out var fecha) ? fecha.ToString("dd-MM-yyyy") : valor;

    private sealed record Transcripcion(DatosOriginales? Datos, Fila[]? Resultados);
    private sealed record Fila(string Parametro, string Valor, string? Unidad, string? Metodo,
        string? Referencia, string? Grupo);
    private sealed record DatosOriginales(string? Cliente, string? Direccion, string? FechaToma,
        string? Responsable, string? Equivalencias, string? Notas, string? NotaDescargo,
        string? Comentarios, string? SubtituloInforme, MuestraOriginal? Muestra,
        Fila[]? Filas, InformeAnexo[]? Anexos);
    private sealed record MuestraOriginal(string? Descripcion, string? Lote, string? FechaElaboracion,
        string? FechaVencimiento, string? FechaRecepcion, string? TipoEnvase, string? Cantidad,
        string? ContenidoDeclarado, string? ContenidoEncontrado, string? LugarToma, string? MuestraTomadaPor,
        string? PeriodoEnsayoInicio, string? PeriodoEnsayoFin, string? TemperaturaRecepcion,
        Dictionary<string, string>? Organolepticos);
}
