using System.Globalization;
using System.Text.Json;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AssayLab.Infrastructure.Documentos;

public sealed record ConfiguracionPlantillaCotizacion(
    string Organizacion,
    string Titulo,
    string Aviso,
    string ColorPrimario,
    string PiePagina);

public sealed class GeneradorPdfCotizacionQuest : IGeneradorPdfCotizacion
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public GeneradorPdfCotizacionQuest()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = false;
    }

    public byte[] Generar(Cotizacion cotizacion, PlantillaDocumento plantilla)
    {
        ArgumentNullException.ThrowIfNull(cotizacion);
        ArgumentNullException.ThrowIfNull(plantilla);
        if (cotizacion.Estado != EstadoCotizacion.Emitida)
            throw new InvalidOperationException("Solo una cotización emitida puede convertirse en documento.");
        var config = ObtenerConfiguracion(plantilla.ConfiguracionJson);
        var cultura = CultureInfo.GetCultureInfo("es-EC");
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
                        fila.ConstantItem(150).AlignRight().Text(config.Titulo).FontSize(13).SemiBold().FontColor(Colors.White);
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
                            datos.Item().Text($"Orden: {cotizacion.NumeroOrden}").Bold();
                            datos.Item().Text($"Versión: {cotizacion.NumeroVersion}");
                            datos.Item().Text($"Emisión UTC: {cotizacion.EmitidaEn:yyyy-MM-dd HH:mm}");
                        });
                        fila.RelativeItem().AlignRight().Column(datos =>
                        {
                            datos.Item().Text(cotizacion.ClienteRazonSocial).Bold();
                            datos.Item().Text($"Identificación: {cotizacion.ClienteIdentificacion}");
                            if (!string.IsNullOrWhiteSpace(cotizacion.ClienteEmail)) datos.Item().Text(cotizacion.ClienteEmail);
                        });
                    });
                    columna.Item().Table(tabla =>
                    {
                        tabla.ColumnsDefinition(columnas =>
                        {
                            columnas.ConstantColumn(58);
                            columnas.RelativeColumn(3);
                            columnas.RelativeColumn(2);
                            columnas.ConstantColumn(55);
                            columnas.ConstantColumn(70);
                            columnas.ConstantColumn(72);
                        });
                        tabla.Header(encabezado =>
                        {
                            foreach (var texto in new[] { "Código", "Análisis", "Método", "Cantidad", "P. unitario", "Subtotal" })
                                encabezado.Cell().Background(config.ColorPrimario).Padding(6).Text(texto).Bold().FontColor(Colors.White);
                        });
                        foreach (var linea in cotizacion.Lineas.OrderBy(x => x.Codigo, StringComparer.Ordinal))
                        {
                            Celda(tabla, linea.Codigo);
                            Celda(tabla, linea.Descripcion);
                            Celda(tabla, linea.MetodoNorma ?? "-");
                            Celda(tabla, linea.Cantidad.ToString("0.####", cultura));
                            Celda(tabla, linea.PrecioUnitario.ToString("C2", cultura), true);
                            Celda(tabla, linea.Subtotal.ToString("C2", cultura), true);
                        }
                    });
                    columna.Item().AlignRight().Width(230).Column(totales =>
                    {
                        Total(totales, "Subtotal", cotizacion.Subtotal, cultura);
                        Total(totales, "Descuento", cotizacion.Descuento, cultura);
                        Total(totales, $"Impuesto ({cotizacion.PorcentajeImpuesto:0.####} %)", cotizacion.Impuesto, cultura);
                        totales.Item().BorderTop(1).BorderColor(Colors.Grey.Medium).PaddingTop(5).Row(fila =>
                        {
                            fila.RelativeItem().Text("TOTAL").Bold().FontSize(11);
                            fila.RelativeItem().AlignRight().Text(cotizacion.Total.ToString("C2", cultura)).Bold().FontSize(11);
                        });
                    });
                    if (!string.IsNullOrWhiteSpace(cotizacion.Observaciones))
                        columna.Item().Background(Colors.Grey.Lighten3).Padding(8).Text($"Observaciones: {cotizacion.Observaciones}");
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
            TipoPlantillaDocumento.Cotizacion,
            config.Organizacion, config.Titulo, config.Aviso, config.ColorPrimario, config.PiePagina);
    }

    private static ConfiguracionPlantillaCotizacion ObtenerConfiguracion(string configuracionJson)
    {
        try
        {
            var config = JsonSerializer.Deserialize<ConfiguracionPlantillaCotizacion>(configuracionJson, Json)
                ?? throw new InvalidOperationException("La configuración de la plantilla no es válida.");
            Validar(config);
            return config;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("La configuración JSON de la plantilla no es válida.", ex);
        }
    }

    private static void Celda(TableDescriptor tabla, string texto, bool derecha = false)
    {
        var celda = tabla.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5);
        if (derecha) celda.AlignRight().Text(texto);
        else celda.Text(texto);
    }

    private static void Total(ColumnDescriptor columna, string etiqueta, decimal valor, CultureInfo cultura) =>
        columna.Item().PaddingVertical(2).Row(fila =>
        {
            fila.RelativeItem().Text(etiqueta);
            fila.RelativeItem().AlignRight().Text(valor.ToString("C2", cultura));
        });

    private static void Validar(ConfiguracionPlantillaCotizacion config)
    {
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
    }
}
