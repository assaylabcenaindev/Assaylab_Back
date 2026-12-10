using System.IO.Compression;
using System.Text;
using AssayLab.Api.Catalogo;

namespace AssayLab.IntegrationTests.Catalogo;

public sealed class LectorListaAnalisisXlsxTests
{
    [Fact]
    public void LeePreciosYConvierteVaciosEnCeroCotizable()
    {
        var vista = LectorListaAnalisisXlsx.Leer(CrearLibro());
        Assert.False(vista.EsListaAdjunta);
        Assert.Equal(3, vista.Total);
        Assert.Equal(1, vista.ConPrecioPositivo);
        Assert.Equal(2, vista.PrecioCero);
        Assert.Equal(0, vista.SinPrecio);
        Assert.Equal(12.5m, vista.Filas[0].PrecioSinIva);
        Assert.Equal(0, vista.Filas[1].PrecioSinIva);
        Assert.Equal(0, vista.Filas[2].PrecioSinIva);
        Assert.Empty(vista.Filas[1].Observaciones);
        Assert.Contains("Valor vacío", vista.Filas[2].Observaciones[0]);
    }

    [Fact]
    public void RechazaArchivosQueNoConservanLasTresColumnasDeLaPlantilla()
    {
        var error = Assert.Throws<ArgumentException>(() =>
            LectorListaAnalisisXlsx.Leer(CrearLibro("PRECIO CON IVA")));

        Assert.Contains("plantilla oficial", error.Message);
    }

    [Fact]
    public void ListaAdjuntaSeparaCodigosCorrigeDuplicadosYAplicaPreciosDe4474()
    {
        const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var hoja = $"""
            <worksheet xmlns="{ns}"><sheetData>
            <row r="2"><c r="B2" t="inlineStr"><is><t>CODIGO</t></is></c><c r="C2" t="inlineStr"><is><t>DESCRIPCIÓN</t></is></c><c r="D2" t="inlineStr"><is><t>V. UNITARIO</t></is></c></row>
            <row r="3"><c r="B3" t="inlineStr"><is><t>SoCuant,SoCuant,S</t></is></c><c r="C3" t="inlineStr"><is><t>Sodio Cuantitativo</t></is></c><c r="D3"><v>25</v></c></row>
            <row r="4"><c r="B4" t="inlineStr"><is><t>Cebase</t></is></c><c r="C4" t="inlineStr"><is><t>Ceniza en Base Seca</t></is></c><c r="D4"><v>2</v></c></row>
            <row r="5"><c r="B5" t="inlineStr"><is><t>NiCuan</t></is></c><c r="C5" t="inlineStr"><is><t>Niquel Cuantitativo</t></is></c><c r="D5"><v>32</v></c></row>
            <row r="6"><c r="B6" t="inlineStr"><is><t>Grasa Tot</t></is></c><c r="C6" t="inlineStr"><is><t>Grasa Total</t></is></c><c r="D6"><v>17</v></c></row>
            <row r="7"><c r="B7" t="inlineStr"><is><t>Vac</t></is></c><c r="C7" t="inlineStr"><is><t>Vacío</t></is></c></row>
            </sheetData></worksheet>
            """;
        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, true))
        {
            Escribir(zip, "xl/sharedStrings.xml", $"<sst xmlns=\"{ns}\" />");
            Escribir(zip, "xl/workbook.xml", $"<workbook xmlns=\"{ns}\"><sheets><sheet name=\"Lista de Analisis LAb\" sheetId=\"1\" /></sheets></workbook>");
            Escribir(zip, "xl/worksheets/sheet1.xml", hoja);
        }
        var vista = LectorListaAnalisisXlsx.Leer(memoria.ToArray());
        Assert.True(vista.EsListaAdjunta);
        Assert.Equal(6, vista.Total);
        Assert.Equal(9m, vista.Filas.Single(x => x.Codigo == "Cebase").PrecioSinIva);
        Assert.Equal(0m, vista.Filas.Single(x => x.Codigo == "Grasa Tot").PrecioSinIva);
        Assert.Equal(0m, vista.Filas.Single(x => x.Codigo == "Vac").PrecioSinIva);
        Assert.Contains(vista.Filas, x => x.Codigo == "NiqCuan");
        Assert.Single(vista.Filas, x => x.Codigo == "SoCuant");
        Assert.Contains(vista.Filas, x => x.Codigo == "S");
    }

    private static byte[] CrearLibro(string encabezadoPrecio = "Valor unitario sin IVA")
    {
        const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var hoja = $"""
            <worksheet xmlns="{ns}"><sheetData>
            <row r="1"><c r="A1" t="inlineStr"><is><t>Código</t></is></c><c r="B1" t="inlineStr"><is><t>Descripción</t></is></c><c r="C1" t="inlineStr"><is><t>{encabezadoPrecio}</t></is></c></row>
            <row r="2"><c r="A2" t="inlineStr"><is><t>A</t></is></c><c r="B2" t="inlineStr"><is><t>Análisis A</t></is></c><c r="C2"><v>12.5</v></c></row>
            <row r="3"><c r="A3" t="inlineStr"><is><t>B</t></is></c><c r="B3" t="inlineStr"><is><t>Análisis B</t></is></c><c r="C3"><v>0</v></c></row>
            <row r="4"><c r="A4" t="inlineStr"><is><t>C</t></is></c><c r="B4" t="inlineStr"><is><t>Análisis C</t></is></c></row>
            </sheetData></worksheet>
            """;
        var libro = $"""
            <workbook xmlns="{ns}"><sheets><sheet name="Lista AssayLab" sheetId="1" /></sheets></workbook>
            """;
        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, true))
        {
            Escribir(zip, "xl/sharedStrings.xml", $"<sst xmlns=\"{ns}\" />");
            Escribir(zip, "xl/workbook.xml", libro);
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
