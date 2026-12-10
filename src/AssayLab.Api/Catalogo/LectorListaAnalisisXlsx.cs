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
    IReadOnlyList<FilaListaAnalisis> Filas, bool EsListaAdjunta = false);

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
        if (hojas.Length != 1)
            throw new ArgumentException("El Excel debe contener una sola hoja de análisis.");
        var listaAdjunta = (string?)hojas[0].Attribute("name") == "Lista de Analisis LAb";
        if (!listaAdjunta && (string?)hojas[0].Attribute("name") != "Lista AssayLab")
            throw new ArgumentException("Usa la plantilla oficial descargada desde AssayLab o la Lista de Analisis LAb.");
        var hoja = LeerXml(zip, "xl/worksheets/sheet1.xml");
        var filas = hoja.Descendants(Ns + "sheetData").Elements(Ns + "row").ToArray();
        if (filas.Length is < 1 or > 501)
            throw new ArgumentException("La hoja no tiene un número de filas admisible.");
        var encabezado = filas.SingleOrDefault(x => (int?)x.Attribute("r") == (listaAdjunta ? 2 : 1))
            ?? throw new ArgumentException("Falta la fila de encabezados.");
        var titulos = Celdas(encabezado, cadenas);
        var columnaCodigo = listaAdjunta ? "B" : "A";
        var columnaNombre = listaAdjunta ? "C" : "B";
        var columnaPrecio = listaAdjunta ? "D" : "C";
        if (Normalizar(titulos.GetValueOrDefault(columnaCodigo, "")) != "CODIGO"
            || Normalizar(titulos.GetValueOrDefault(columnaNombre, "")) != "DESCRIPCION"
            || Normalizar(titulos.GetValueOrDefault(columnaPrecio, "")) != (listaAdjunta ? "VUNITARIO" : "VALORUNITARIOSINIVA")
            || (!listaAdjunta && TieneContenidoFueraDePlantilla(encabezado)))
            throw new ArgumentException("El Excel no corresponde a la plantilla oficial. Debe conservar exactamente las columnas Código, Descripción y Valor unitario sin IVA.");

        var preliminares = new List<(int Fila, string CodigoVisible, string Codigo, string Nombre, decimal Precio, bool Vacio)>();
        foreach (var fila in filas)
        {
            var numero = (int?)fila.Attribute("r") ?? 0;
            if (numero < (listaAdjunta ? 3 : 2)) continue;
            if (!listaAdjunta && TieneContenidoFueraDePlantilla(fila))
                throw new ArgumentException($"La fila {numero} contiene datos fuera de las tres columnas permitidas.");
            var celdas = Celdas(fila, cadenas);
            var codigo = celdas.GetValueOrDefault(columnaCodigo, "").Trim();
            var nombre = celdas.GetValueOrDefault(columnaNombre, "").Trim();
            var valor = celdas.GetValueOrDefault(columnaPrecio, "").Trim();
            if (codigo.Length == 0 && nombre.Length == 0 && valor.Length == 0) continue;
            if (codigo.Length == 0 || nombre.Length is 0 or > 200)
                throw new ArgumentException($"La fila {numero} tiene un código o nombre inválido.");
            var precio = 0m;
            if (valor.Length > 0)
            {
                if (!decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var numeroPrecio)
                    || numeroPrecio < 0 || decimal.Round(numeroPrecio, 4) != numeroPrecio)
                    throw new ArgumentException($"La fila {numero} tiene un precio inválido.");
                precio = numeroPrecio;
            }
            foreach (var codigoOriginal in codigo.Split(',', StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var codigoIndividual = listaAdjunta ? CorregirCodigoAdjunto(codigoOriginal, nombre) : codigoOriginal;
                if (codigoIndividual.Length is 0 or > 50)
                    throw new ArgumentException($"La fila {numero} contiene un código inválido.");
                preliminares.Add((numero, codigo, codigoIndividual, nombre,
                    listaAdjunta ? PrecioPreferente4474(codigoIndividual) ?? precio : precio, valor.Length == 0));
            }
        }
        if (preliminares.Count == 0) throw new ArgumentException("La lista no contiene análisis.");
        var salida = preliminares.Select(x =>
        {
            var observaciones = new List<string>();
            if (x.Vacio) observaciones.Add("Valor vacío importado como cero.");
            var repetidas = preliminares.Where(y => string.Equals(y.Codigo, x.Codigo, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (repetidas.Length > 1)
                observaciones.Add($"Código repetido en filas {string.Join(", ", repetidas.Select(y => y.Fila).Distinct())}; debe resolverse antes de importar.");
            return new FilaListaAnalisis(x.Fila, x.CodigoVisible, x.Codigo, x.Nombre, x.Precio, observaciones);
        }).ToArray();
        return new VistaListaAnalisis(Convert.ToHexStringLower(SHA256.HashData(contenido)), salida.Length,
            salida.Count(x => x.PrecioSinIva is > 0), 0,
            salida.Count(x => x.PrecioSinIva == 0), salida, listaAdjunta);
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
            if (columna is not ("A" or "B" or "C" or "D")) continue;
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

    private static decimal? PrecioPreferente4474(string codigo) => codigo switch
    {
        "Cebase" => 9m,
        "Prot" => 18m,
        "Hum" => 10m,
        "TN" => 5m,
        "Col(Bib)" => 0m,
        "AzT" => 28m,
        "Grasa Tot" => 0m,
        "AGBib" => 0m,
        "Sodio" => 25m,
        "FiC" => 16m,
        "CaNoFi" => 0m,
        "ArCuant" => 40m,
        "PlCuan" => 35m,
        _ => null,
    };

    private static string CorregirCodigoAdjunto(string codigo, string nombre) =>
        (codigo, Normalizar(nombre)) switch
        {
            ("NiCuan", "NITRATOCUANTITATIVO") => "NitCuan",
            ("NiCuan", "NIQUELCUANTITATIVO") => "NiqCuan",
            ("DeNeuAlca", "DENSIDAD") => "Den",
            _ => codigo,
        };
}
