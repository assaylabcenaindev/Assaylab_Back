using System.Text.Json;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.OrdenesTrabajo;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AssayLab.Infrastructure.Documentos;

public sealed record ConfiguracionPlantillaOrdenTrabajo(
    string Organizacion,
    string Titulo,
    string Aviso,
    string ColorPrimario,
    string PiePagina);

public sealed class GeneradorPdfOrdenTrabajoQuest : IGeneradorPdfOrdenTrabajo
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public GeneradorPdfOrdenTrabajoQuest()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = false;
    }

    public byte[] Generar(OrdenTrabajo ordenTrabajo, PlantillaDocumento plantilla)
    {
        ArgumentNullException.ThrowIfNull(ordenTrabajo);
        ArgumentNullException.ThrowIfNull(plantilla);
        if (plantilla.Tipo != TipoPlantillaDocumento.OrdenTrabajo)
            throw new InvalidOperationException("La plantilla no corresponde a una orden de trabajo.");
        if (ordenTrabajo.Analisis.Count == 0)
            throw new InvalidOperationException("La orden de trabajo no contiene análisis.");

        var config = ObtenerConfiguracion(plantilla.ConfiguracionJson);
        var documento = Document.Create(contenedor =>
        {
            contenedor.Page(pagina =>
            {
                pagina.Size(PageSizes.A4);
                pagina.Margin(35);
                pagina.DefaultTextStyle(x => x.FontFamily("Lato").FontSize(9).FontColor(Colors.Grey.Darken3));
                pagina.Header().Column(columna =>
                {
                    columna.Item().Background(config.ColorPrimario).Padding(14).Row(fila =>
                    {
                        fila.RelativeItem().Text(config.Organizacion).FontSize(17).Bold().FontColor(Colors.White);
                        fila.ConstantItem(190).AlignRight().Text(config.Titulo).FontSize(13).SemiBold().FontColor(Colors.White);
                    });
                    columna.Item().PaddingTop(8).Border(1).BorderColor(Colors.Red.Medium).Padding(7)
                        .Text(config.Aviso).Bold().FontColor(Colors.Red.Darken2).AlignCenter();
                });
                pagina.Content().PaddingVertical(18).Column(columna =>
                {
                    columna.Spacing(12);
                    columna.Item().Row(fila =>
                    {
                        fila.RelativeItem().Column(datos =>
                        {
                            datos.Item().Text($"Orden: {ordenTrabajo.NumeroOrden}").Bold().FontSize(12);
                            datos.Item().Text($"Estado inicial: {ordenTrabajo.Estado}");
                        });
                        fila.RelativeItem().AlignRight().Column(datos =>
                        {
                            datos.Item().Text($"Prioridad: {ordenTrabajo.Prioridad}").Bold();
                            datos.Item().Text($"Creación UTC: {ordenTrabajo.CreadoEn:yyyy-MM-dd HH:mm}");
                        });
                    });

                    foreach (var grupo in ordenTrabajo.Analisis
                                 .OrderBy(x => x.MuestraNombre, StringComparer.Ordinal)
                                 .ThenBy(x => x.CodigoAnalisis, StringComparer.Ordinal)
                                 .GroupBy(x => new { x.MuestraId, x.MuestraNombre }))
                    {
                        columna.Item().PaddingTop(4).Text($"Muestra: {grupo.Key.MuestraNombre}").Bold().FontSize(10);
                        columna.Item().Table(tabla =>
                        {
                            tabla.ColumnsDefinition(columnas =>
                            {
                                columnas.ConstantColumn(62);
                                columnas.RelativeColumn(3);
                                columnas.RelativeColumn(2);
                                columnas.ConstantColumn(65);
                                columnas.ConstantColumn(64);
                            });
                            tabla.Header(encabezado =>
                            {
                                foreach (var texto in new[] { "Código", "Análisis", "Método / norma", "Unidad", "Estado" })
                                    encabezado.Cell().Background(config.ColorPrimario).Padding(6).Text(texto).Bold().FontColor(Colors.White);
                            });
                            foreach (var analisis in grupo)
                            {
                                Celda(tabla, analisis.CodigoAnalisis);
                                Celda(tabla, analisis.DescripcionAnalisis);
                                Celda(tabla, analisis.MetodoNorma ?? "-");
                                Celda(tabla, analisis.Unidad ?? "-");
                                Celda(tabla, analisis.Estado.ToString());
                            }
                        });
                    }

                    columna.Item().Background(Colors.Grey.Lighten3).Padding(8)
                        .Text("Orden operativa para el registro y seguimiento de los análisis solicitados.");
                });
                pagina.Footer().Row(fila =>
                {
                    fila.RelativeItem().Text(config.PiePagina).FontSize(8).FontColor(Colors.Grey.Medium);
                    fila.ConstantItem(90).AlignRight().Text(x =>
                    {
                        x.Span("Página ");
                        x.CurrentPageNumber();
                        x.Span(" de ");
                        x.TotalPages();
                    });
                });
            });
        });
        return documento.GeneratePdf();
    }

    public void ValidarConfiguracion(string configuracionJson) => ObtenerConfiguracion(configuracionJson);

    public byte[] GenerarVistaPrevia(string configuracionJson)
    {
        var config = ObtenerConfiguracion(configuracionJson);
        return VistaPreviaDocumentoQuest.Generar(
            TipoPlantillaDocumento.OrdenTrabajo,
            config.Organizacion, config.Titulo, config.Aviso, config.ColorPrimario, config.PiePagina);
    }

    private static ConfiguracionPlantillaOrdenTrabajo ObtenerConfiguracion(string configuracionJson)
    {
        try
        {
            var config = JsonSerializer.Deserialize<ConfiguracionPlantillaOrdenTrabajo>(configuracionJson, Json)
                ?? throw new InvalidOperationException("La configuración de la plantilla no es válida.");
            if (string.IsNullOrWhiteSpace(config.Organizacion)
                || string.IsNullOrWhiteSpace(config.Titulo)
                || string.IsNullOrWhiteSpace(config.Aviso)
                || string.IsNullOrWhiteSpace(config.ColorPrimario)
                || string.IsNullOrWhiteSpace(config.PiePagina))
                throw new InvalidOperationException("La plantilla tiene campos obligatorios vacíos.");
            if (!config.ColorPrimario.StartsWith('#')
                || config.ColorPrimario.Length is not (4 or 7)
                || config.ColorPrimario[1..].Any(c => !Uri.IsHexDigit(c)))
                throw new InvalidOperationException("El color primario debe usar notación hexadecimal.");
            return config;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("La configuración JSON de la plantilla no es válida.", ex);
        }
    }

    private static void Celda(TableDescriptor tabla, string texto) =>
        tabla.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(texto);
}
