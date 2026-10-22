using AssayLab.Domain.Documentos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AssayLab.Infrastructure.Documentos;

internal static class VistaPreviaDocumentoQuest
{
    public static byte[] Generar(
        TipoPlantillaDocumento tipo,
        string organizacion,
        string titulo,
        string aviso,
        string colorPrimario,
        string piePagina)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = false;
        var esCotizacion = tipo == TipoPlantillaDocumento.Cotizacion;
        return Document.Create(documento => documento.Page(pagina =>
        {
            pagina.Size(PageSizes.A4);
            pagina.Margin(35);
            pagina.DefaultTextStyle(x => x.FontFamily("Lato").FontSize(9).FontColor(Colors.Grey.Darken3));
            pagina.Header().Column(columna =>
            {
                columna.Item().Background(colorPrimario).Padding(14).Row(fila =>
                {
                    fila.RelativeItem().Text(organizacion).FontSize(17).Bold().FontColor(Colors.White);
                    fila.ConstantItem(190).AlignRight().Text(titulo).FontSize(13).SemiBold().FontColor(Colors.White);
                });
                columna.Item().PaddingTop(8).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(7)
                    .Text(aviso).Bold().FontColor(Colors.Grey.Darken2).AlignCenter();
            });
            pagina.Content().PaddingVertical(18).Column(columna =>
            {
                columna.Spacing(12);
                columna.Item().Row(fila =>
                {
                    fila.RelativeItem().Column(datos =>
                    {
                        datos.Item().Text("Orden: AL-2026-00001").Bold().FontSize(11);
                        datos.Item().Text(esCotizacion ? "Versión: 1" : "Estado: Creada");
                    });
                    fila.RelativeItem().AlignRight().Column(datos =>
                    {
                        datos.Item().Text(esCotizacion ? "Cliente de ejemplo" : "Prioridad: Normal").Bold();
                        datos.Item().Text(esCotizacion ? "Identificación: 0000000000" : "Fecha: 2026-10-22");
                    });
                });
                if (!esCotizacion) columna.Item().Text("Muestra: Producto alimenticio").Bold().FontSize(10);
                columna.Item().Table(tabla =>
                {
                    tabla.ColumnsDefinition(columnas =>
                    {
                        columnas.ConstantColumn(62);
                        columnas.RelativeColumn(3);
                        columnas.RelativeColumn(2);
                        columnas.ConstantColumn(72);
                        columnas.ConstantColumn(72);
                    });
                    var encabezados = esCotizacion
                        ? new[] { "Código", "Análisis", "Método", "P. unitario", "Subtotal" }
                        : new[] { "Código", "Análisis", "Método", "Unidad", "Estado" };
                    tabla.Header(encabezado =>
                    {
                        foreach (var texto in encabezados)
                            encabezado.Cell().Background(colorPrimario).Padding(6).Text(texto).Bold().FontColor(Colors.White);
                    });
                    foreach (var celda in esCotizacion
                                 ? new[] { "SODIO", "Sodio", "NTE INEN 163", "$ 10,00", "$ 10,00" }
                                 : new[] { "SODIO", "Sodio", "NTE INEN 163", "mg/100 g", "Pendiente" })
                        tabla.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text(celda);
                });
                if (esCotizacion)
                    columna.Item().AlignRight().Width(230).BorderTop(1).BorderColor(Colors.Grey.Medium).PaddingTop(6)
                        .Row(fila =>
                        {
                            fila.RelativeItem().Text("TOTAL").Bold().FontSize(11);
                            fila.RelativeItem().AlignRight().Text("$ 10,00").Bold().FontSize(11);
                        });
                columna.Item().Background(Colors.Grey.Lighten3).Padding(8)
                    .Text("Los datos mostrados sirven únicamente para revisar la presentación. El documento emitido usa la información real del proceso.");
            });
            pagina.Footer().Row(fila =>
            {
                fila.RelativeItem().Text(piePagina).FontSize(8).FontColor(Colors.Grey.Medium);
                fila.ConstantItem(90).AlignRight().Text("Página 1 de 1").FontSize(8);
            });
        })).GeneratePdf();
    }
}
