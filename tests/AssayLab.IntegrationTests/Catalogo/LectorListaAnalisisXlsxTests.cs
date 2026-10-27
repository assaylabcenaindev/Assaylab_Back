using System.IO.Compression;
using System.Text;
using AssayLab.Api.Catalogo;

namespace AssayLab.IntegrationTests.Catalogo;

public sealed class LectorListaAnalisisXlsxTests
{
    [Fact]
    public void LeePreciosYDejaCerosYVaciosPendientes()
    {
        var vista = LectorListaAnalisisXlsx.Leer(CrearLibro());
        Assert.Equal(3, vista.Total);
        Assert.Equal(1, vista.ConPrecioPositivo);
        Assert.Equal(1, vista.PrecioCero);
        Assert.Equal(1, vista.SinPrecio);
        Assert.Equal(12.5m, vista.Filas[0].PrecioSinIva);
        Assert.Null(vista.Filas[1].PrecioSinIva);
        Assert.Null(vista.Filas[2].PrecioSinIva);
        Assert.Contains("Precio cero", vista.Filas[1].Observaciones[0]);
    }

    private static byte[] CrearLibro()
    {
        const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var hoja = $"""
            <worksheet xmlns="{ns}"><sheetData>
            <row r="1"><c r="A1" t="inlineStr"><is><t>Lista</t></is></c></row>
            <row r="2"><c r="B2" t="inlineStr"><is><t>CODIGO</t></is></c><c r="C2" t="inlineStr"><is><t>DESCRIPCIÓN</t></is></c><c r="D2" t="inlineStr"><is><t>V. UNITARIO</t></is></c></row>
            <row r="3"><c r="B3" t="inlineStr"><is><t>A</t></is></c><c r="C3" t="inlineStr"><is><t>Análisis A</t></is></c><c r="D3"><v>12.5</v></c></row>
            <row r="4"><c r="B4" t="inlineStr"><is><t>B</t></is></c><c r="C4" t="inlineStr"><is><t>Análisis B</t></is></c><c r="D4"><v>0</v></c></row>
            <row r="5"><c r="B5" t="inlineStr"><is><t>C</t></is></c><c r="C5" t="inlineStr"><is><t>Análisis C</t></is></c></row>
            </sheetData></worksheet>
            """;
        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, true))
        {
            Escribir(zip, "xl/sharedStrings.xml", $"<sst xmlns=\"{ns}\" />");
            Escribir(zip, "xl/worksheets/sheet1.xml", hoja);
        }
        return memoria.ToArray();
    }

    private static void Escribir(ZipArchive zip, string ruta, string contenido)
    {
        using var flujo = zip.CreateEntry(ruta).Open();
        flujo.Write(Encoding.UTF8.GetBytes(contenido));
    }
}
