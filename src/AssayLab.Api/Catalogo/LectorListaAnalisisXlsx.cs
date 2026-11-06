using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace AssayLab.Api.Catalogo;

public sealed record FilaListaAnalisis(
    int Fila, string CodigoVisible, string Codigo, string Nombre,
    decimal? PrecioSinIva, IReadOnlyList<string> Observaciones);

public sealed record VistaListaAnalisis(
    string Sha256, int Total, int ConPrecioPositivo, int SinPrecio, int PrecioCero,
    IReadOnlyList<FilaListaAnalisis> Filas);

public static class LectorListaAnalisisXlsx
{
    private static readonly XNamespace Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    public static VistaListaAnalisis Leer(byte[] contenido)
    {
        if (contenido.Length is 0 or > 3_000_000)
            throw new ArgumentException("El archivo Excel debe tener entre 1 byte y 3 MB.");
        using var memoria = new MemoryStream(contenido);
        using var zip = new ZipArchive(memoria, ZipArchiveMode.Read);
        if (zip.Entries.Sum(x => x.Length) > 15_000_000)
            throw new ArgumentException("El archivo Excel descomprimido es demasiado grande.");
        var cadenas = LeerXml(zip, "xl/sharedStrings.xml")
            .Descendants(Ns + "si")
            .Select(x => string.Concat(x.Descendants(Ns + "t").Select(t => t.Value)))
            .ToArray();
        var libro = LeerXml(zip, "xl/workbook.xml");
        var hojas = libro.Descendants(Ns + "sheet").ToArray();
        if (hojas.Length != 1 || (string?)hojas[0].Attribute("name") != "Lista AssayLab")
            throw new ArgumentException("Usa la plantilla oficial descargada desde AssayLab sin cambiar el nombre de la hoja.");
        var hoja = LeerXml(zip, "xl/worksheets/sheet1.xml");
        var filas = hoja.Descendants(Ns + "sheetData").Elements(Ns + "row").ToArray();
        if (filas.Length is < 1 or > 501)
            throw new ArgumentException("La hoja no tiene un número de filas admisible.");
        var encabezado = filas.SingleOrDefault(x => (int?)x.Attribute("r") == 1)
            ?? throw new ArgumentException("Falta la fila de encabezados.");
        var titulos = Celdas(encabezado, cadenas);
        if (Normalizar(titulos.GetValueOrDefault("A", "")) != "CODIGO"
            || Normalizar(titulos.GetValueOrDefault("B", "")) != "DESCRIPCION"
            || Normalizar(titulos.GetValueOrDefault("C", "")) != "VALORUNITARIOSINIVA"
            || TieneContenidoFueraDePlantilla(encabezado))
            throw new ArgumentException("El Excel no corresponde a la plantilla oficial. Debe conservar exactamente las columnas Código, Descripción y Valor unitario sin IVA.");

        var preliminares = new List<(int Fila, string Codigo, string Nombre, decimal? Precio, bool Cero)>();
        foreach (var fila in filas)
        {
            var numero = (int?)fila.Attribute("r") ?? 0;
            if (numero < 2) continue;
            if (TieneContenidoFueraDePlantilla(fila))
                throw new ArgumentException($"La fila {numero} contiene datos fuera de las tres columnas permitidas.");
            var celdas = Celdas(fila, cadenas);
            var codigo = celdas.GetValueOrDefault("A", "").Trim();
            var nombre = celdas.GetValueOrDefault("B", "").Trim();
            var valor = celdas.GetValueOrDefault("C", "").Trim();
            if (codigo.Length == 0 && nombre.Length == 0 && valor.Length == 0) continue;
            if (codigo.Length is 0 or > 50 || nombre.Length is 0 or > 200)
                throw new ArgumentException($"La fila {numero} tiene un código o nombre inválido.");
            decimal? precio = null;
            if (valor.Length > 0)
            {
                if (!decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var numeroPrecio)
                    || numeroPrecio < 0 || decimal.Round(numeroPrecio, 4) != numeroPrecio)
                    throw new ArgumentException($"La fila {numero} tiene un precio inválido.");
                precio = numeroPrecio;
            }
            preliminares.Add((numero, codigo, nombre, precio, precio == 0));
        }
        if (preliminares.Count == 0) throw new ArgumentException("La lista no contiene análisis.");
        var repetidos = preliminares.GroupBy(x => x.Codigo, StringComparer.OrdinalIgnoreCase)
            .Where(x => x.Count() > 1).Select(x => x.Key).ToArray();
        if (repetidos.Length > 0)
            throw new ArgumentException($"La plantilla contiene códigos duplicados: {string.Join(", ", repetidos.Take(5))}.");
        var salida = preliminares.Select(x =>
        {
            var observaciones = new List<string>();
            if (x.Precio is null) observaciones.Add("Sin precio.");
            else if (x.Cero) observaciones.Add("Precio cero; confirmar si es cotizable.");
            return new FilaListaAnalisis(x.Fila, x.Codigo, x.Codigo, x.Nombre,
                x.Precio is > 0 ? x.Precio : null, observaciones);
        }).ToArray();
        return new VistaListaAnalisis(Convert.ToHexStringLower(SHA256.HashData(contenido)), salida.Length,
            salida.Count(x => x.PrecioSinIva is > 0), preliminares.Count(x => x.Precio is null),
            preliminares.Count(x => x.Cero), salida);
    }

    public static string Normalizar(string valor)
    {
        var normal = valor.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normal.Length);
        foreach (var c in normal)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c))
                sb.Append(char.ToUpperInvariant(c));
        return sb.ToString();
    }

    private static XDocument LeerXml(ZipArchive zip, string ruta)
    {
        var entrada = zip.GetEntry(ruta) ?? throw new ArgumentException($"El archivo Excel no contiene {ruta}.");
        if (entrada.Length > 10_000_000) throw new ArgumentException("La hoja Excel es demasiado grande.");
        using var flujo = entrada.Open();
        using var lector = XmlReader.Create(flujo, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 10_000_000,
        });
        return XDocument.Load(lector);
    }

    private static Dictionary<string, string> Celdas(XElement fila, string[] cadenas)
    {
        var resultado = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var celda in fila.Elements(Ns + "c"))
        {
            var referencia = (string?)celda.Attribute("r") ?? string.Empty;
            var columna = new string(referencia.TakeWhile(char.IsLetter).ToArray());
            if (columna is not ("A" or "B" or "C")) continue;
            if (celda.Element(Ns + "f") is not null)
                throw new ArgumentException($"La celda {referencia} usa una fórmula; se requiere el valor original.");
            var valor = celda.Element(Ns + "v")?.Value ?? string.Concat(celda.Descendants(Ns + "t").Select(x => x.Value));
            if ((string?)celda.Attribute("t") == "s")
            {
                if (!int.TryParse(valor, out var indice) || indice < 0 || indice >= cadenas.Length)
                    throw new ArgumentException($"La celda {referencia} contiene un índice de texto inválido.");
                valor = cadenas[indice];
            }
            resultado[columna] = valor;
        }
        return resultado;
    }

    private static bool TieneContenidoFueraDePlantilla(XElement fila) => fila.Elements(Ns + "c").Any(celda =>
    {
        var referencia = (string?)celda.Attribute("r") ?? string.Empty;
        var columna = new string(referencia.TakeWhile(char.IsLetter).ToArray());
        if (columna is "A" or "B" or "C") return false;
        return celda.Element(Ns + "f") is not null
            || !string.IsNullOrWhiteSpace(celda.Element(Ns + "v")?.Value)
            || celda.Descendants(Ns + "t").Any(x => !string.IsNullOrWhiteSpace(x.Value));
    });
}
