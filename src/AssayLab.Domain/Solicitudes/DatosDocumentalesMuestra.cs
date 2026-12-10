using System.Globalization;
using System.Text.Json;

namespace AssayLab.Domain.Solicitudes;

public sealed record DatosDocumentalesMuestra(
    string? FechaElaboracion = null, string? FechaVencimiento = null, string? FechaRecepcion = null,
    string? FechaHoraToma = null, string? PeriodoEnsayo = null, string? ResponsableToma = null);

public sealed record DatosMuestraVerificados(
    string Matriz, string? Descripcion, string? Lote, string? TipoEnvase,
    string? ContenidoDeclarado, string? ContenidoEncontrado, string? LugarToma,
    string? MuestraTomadaPor, string? TemperaturaRecepcion, string? CondicionesRecepcion,
    DatosDocumentalesMuestra Fechas, OrganolepticosEntrada Organolepticos);

public sealed partial class Muestra
{
    public void RegistrarLlegadaLaboratorio(DateTime ahoraUtc)
    {
        if (FechaRecepcion is not null || !string.IsNullOrWhiteSpace(DatosDocumentales.FechaRecepcion)) return;
        AplicarDatosDocumentales(new(FechaRecepcion: DiaLaboratorio(ahoraUtc).ToString("yyyy-MM-dd")),
            null, null, null, null, null, null);
    }

    public void RegistrarInicioEnsayo(DateTime ahoraUtc)
    {
        if (PeriodoEnsayoInicio is not null || PeriodoEnsayoFin is not null || !string.IsNullOrWhiteSpace(DatosDocumentales.PeriodoEnsayo)) return;
        AplicarDatosDocumentales(new(PeriodoEnsayo: $"Desde {DiaLaboratorio(ahoraUtc):yyyy-MM-dd}"),
            null, null, null, null, null, null);
    }

    public void RegistrarFinEnsayo(DateTime ahoraUtc)
    {
        if (PeriodoEnsayoFin is not null) return;
        // No reinterpretar textos históricos como si fueran fechas automáticas.
        if (PeriodoEnsayoInicio is null && !string.IsNullOrWhiteSpace(DatosDocumentales.PeriodoEnsayo)) return;
        var fin = DiaLaboratorio(ahoraUtc);
        AplicarDatosDocumentales(new(PeriodoEnsayo: FormatearPeriodo(PeriodoEnsayoInicio, fin)),
            null, null, null, null, null, null);
    }

    private static DateOnly DiaLaboratorio(DateTime ahoraUtc)
    {
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.");
        return DateOnly.FromDateTime(ahoraUtc.AddHours(-5));
    }

    public string? DatosDocumentalesJson { get; private set; }
    public DatosDocumentalesMuestra DatosDocumentales => DatosDocumentalesJson is null
        ? new() : JsonSerializer.Deserialize<DatosDocumentalesMuestra>(DatosDocumentalesJson) ?? new();

    internal void VerificarDatosDesdeInforme(DatosMuestraVerificados datos)
    {
        Matriz = Limpiar(datos.Matriz);
        Descripcion = Limpiar(datos.Descripcion);
        Lote = Limpiar(datos.Lote);
        TipoEnvase = Limpiar(datos.TipoEnvase);
        ContenidoDeclarado = Limpiar(datos.ContenidoDeclarado);
        ContenidoEncontrado = Limpiar(datos.ContenidoEncontrado);
        LugarToma = Limpiar(datos.LugarToma);
        MuestraTomadaPor = Limpiar(datos.MuestraTomadaPor);
        TemperaturaRecepcion = Limpiar(datos.TemperaturaRecepcion);
        CondicionesRecepcion = Limpiar(datos.CondicionesRecepcion);
        ActualizarTrazabilidad(new(Id, Organolepticos: datos.Organolepticos, DatosDocumentales: datos.Fechas));
    }

    private void AplicarDatosDocumentales(DatosDocumentalesMuestra? entrada,
        DateOnly? elaboracion, DateOnly? vencimiento, DateOnly? recepcion, DateTime? toma, DateOnly? inicio, DateOnly? fin)
    {
        if (entrada is null && elaboracion is null && vencimiento is null && recepcion is null
            && toma is null && inicio is null && fin is null) return;
        var previos = DatosDocumentales;
        var datos = new DatosDocumentalesMuestra(
            entrada?.FechaElaboracion ?? elaboracion?.ToString("yyyy-MM-dd") ?? previos.FechaElaboracion,
            entrada?.FechaVencimiento ?? vencimiento?.ToString("yyyy-MM-dd") ?? previos.FechaVencimiento,
            entrada?.FechaRecepcion ?? recepcion?.ToString("yyyy-MM-dd") ?? previos.FechaRecepcion,
            entrada?.FechaHoraToma ?? toma?.ToString("yyyy-MM-ddTHH:mm:ss") ?? previos.FechaHoraToma,
            entrada?.PeriodoEnsayo ?? (inicio is not null || fin is not null
                ? FormatearPeriodo(PeriodoEnsayoInicio, PeriodoEnsayoFin) : previos.PeriodoEnsayo),
            entrada?.ResponsableToma ?? previos.ResponsableToma);
        if (new[] { datos.FechaElaboracion, datos.FechaVencimiento, datos.FechaRecepcion, datos.FechaHoraToma, datos.PeriodoEnsayo }
            .Any(v => v?.Length > 100) || datos.ResponsableToma?.Length > 200)
            throw new ArgumentException("Los datos documentales de fechas o responsable exceden la longitud permitida.");
        if (datos.FechaElaboracion is not null) FechaElaboracion = FechaExacta(datos.FechaElaboracion);
        if (datos.FechaVencimiento is not null) FechaVencimiento = FechaExacta(datos.FechaVencimiento);
        if (datos.FechaRecepcion is not null) FechaRecepcion = FechaExacta(datos.FechaRecepcion);
        if (datos.FechaHoraToma is not null)
            FechaHoraToma = DateTime.TryParse(datos.FechaHoraToma, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var fechaHora) ? fechaHora : null;
        if (datos.PeriodoEnsayo is not null)
        {
            var partes = datos.PeriodoEnsayo.Split([" — ", " al ", " a "], StringSplitOptions.None);
            PeriodoEnsayoInicio = partes.Length == 2 ? FechaExacta(partes[0])
                : datos.PeriodoEnsayo.StartsWith("Desde ", StringComparison.Ordinal) ? FechaExacta(datos.PeriodoEnsayo[6..]) : null;
            PeriodoEnsayoFin = partes.Length == 2 ? FechaExacta(partes[1])
                : datos.PeriodoEnsayo.StartsWith("Hasta ", StringComparison.Ordinal) ? FechaExacta(datos.PeriodoEnsayo[6..]) : null;
        }
        if (FechaElaboracion is { } desde && FechaVencimiento is { } hasta && desde > hasta)
            throw new ArgumentException("La fecha de elaboración no puede ser posterior al vencimiento.");
        var mesElaboracion = ClaveCalendario(datos.FechaElaboracion);
        var mesVencimiento = ClaveCalendario(datos.FechaVencimiento);
        if (mesElaboracion is not null && mesVencimiento is not null)
        {
            var precision = Math.Min(mesElaboracion.Length, mesVencimiento.Length);
            if (string.CompareOrdinal(mesElaboracion[..precision], mesVencimiento[..precision]) > 0)
                throw new ArgumentException("La fecha de elaboración no puede ser posterior al vencimiento.");
        }
        if (PeriodoEnsayoInicio is { } primero && PeriodoEnsayoFin is { } ultimo && primero > ultimo)
            throw new ArgumentException("El inicio del ensayo no puede ser posterior a su finalización.");
        DatosDocumentalesJson = JsonSerializer.Serialize(datos);
    }

    private static DateOnly? FechaExacta(string valor) =>
        DateOnly.TryParseExact(valor.Trim(), ["yyyy-MM-dd", "dd-MM-yyyy", "dd/MM/yyyy"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha) ? fecha : null;

    private static string? ClaveCalendario(string? texto)
    {
        if (texto is null) return null;
        if (FechaExacta(texto) is { } fecha) return fecha.ToString("yyyyMMdd");
        if (texto.Length > 10 && texto[10] is 'T' or ' '
            && FechaExacta(texto[..10]) is { } fechaHora) return fechaHora.ToString("yyyyMMdd");
        var mensual = System.Text.RegularExpressions.Regex.Match(texto.Trim(), @"^(\d{2})[-/](\d{4})$");
        if (mensual.Success) return mensual.Groups[2].Value + mensual.Groups[1].Value;
        return System.Text.RegularExpressions.Regex.IsMatch(texto.Trim(), @"^\d{4}-\d{2}$")
            ? texto.Trim().Replace("-", "", StringComparison.Ordinal) : null;
    }

    private static string FormatearPeriodo(DateOnly? inicio, DateOnly? fin) => (inicio, fin) switch
    {
        ({ } i, { } f) => $"{i:yyyy-MM-dd} — {f:yyyy-MM-dd}",
        ({ } i, null) => $"Desde {i:yyyy-MM-dd}",
        (null, { } f) => $"Hasta {f:yyyy-MM-dd}",
        _ => "",
    };
}
