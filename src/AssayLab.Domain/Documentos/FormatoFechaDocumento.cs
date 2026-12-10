using System.Globalization;

namespace AssayLab.Domain.Documentos;

/// <summary>Presentación única sin cambiar snapshots ni inventar precisión en históricos.</summary>
public static class FormatoFechaDocumento
{
    private static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;

    public static string? Formatear(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return valor;
        var texto = valor.Trim();
        foreach (var separador in new[] { " — ", " al ", " a " })
        {
            var partes = texto.Split(separador, StringSplitOptions.None);
            if (partes.Length == 2)
                return $"{Formatear(partes[0])} — {Formatear(partes[1])}";
        }
        foreach (var prefijo in new[] { "Desde ", "Hasta " })
            if (texto.StartsWith(prefijo, StringComparison.Ordinal))
                return prefijo + Formatear(texto[prefijo.Length..]);

        if (DateOnly.TryParseExact(texto, ["yyyy-MM-dd", "dd-MM-yyyy", "dd/MM/yyyy", "dd.MM.yyyy"],
            Cultura, DateTimeStyles.None, out var fecha))
            return fecha.ToString("dd-MM-yyyy", Cultura);
        // TryParseExact de mes/año necesita un día interno, nunca se incluye en la salida.
        if (DateTime.TryParseExact(texto, ["yyyy-MM", "MM-yyyy", "MM/yyyy"], Cultura,
            DateTimeStyles.None, out var mes))
            return mes.ToString("MM-yyyy", Cultura);
        var formatos = new[] { "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss",
            "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF", "yyyy-MM-dd HH:mm", "dd-MM-yyyy HH:mm",
            "dd/MM/yyyy HH:mm", "dd-MM-yyyy / hh:mm tt" };
        // La toma de muestra es hora civil: conservar su hora, no convertirla según el equipo.
        var sinZona = System.Text.RegularExpressions.Regex.Replace(texto, @"(?:Z|[+-]\d{2}:\d{2})$", "");
        return DateTime.TryParseExact(sinZona, formatos, Cultura, DateTimeStyles.None, out var hora)
            ? hora.ToString("dd-MM-yyyy / hh:mm tt", Cultura).ToLowerInvariant()
            : texto;
    }
}
