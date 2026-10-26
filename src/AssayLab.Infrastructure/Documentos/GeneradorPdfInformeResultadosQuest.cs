using System.Text.Json;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AssayLab.Infrastructure.Documentos;

public sealed record ConfiguracionPlantillaInformeResultados(
    string Organizacion,
    string Titulo,
    string Subtitulo,
    string ColorPrimario,
    string PiePagina,
    string Responsable,
    string CargoResponsable);

public sealed class GeneradorPdfInformeResultadosQuest : IGeneradorPdfInformeResultados
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public GeneradorPdfInformeResultadosQuest()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = false;
    }

    public byte[] Generar(
        InformeResultadosDatos datos,
        PlantillaDocumento plantilla,
        OpcionesPdfInformeResultados opciones)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(plantilla);
        ArgumentNullException.ThrowIfNull(opciones);
        if (plantilla.Tipo != TipoPlantillaDocumento.InformeResultados)
            throw new InvalidOperationException("La plantilla no corresponde a un informe de resultados.");
        if (datos.Resultados.Count == 0)
            throw new InvalidOperationException("El informe no contiene resultados.");

        var config = ObtenerConfiguracion(plantilla.ConfiguracionJson);
        var documento = Document.Create(contenedor =>
        {
            contenedor.Page(pagina =>
            {
                pagina.Size(PageSizes.A4);
                pagina.MarginHorizontal(34);
                pagina.MarginVertical(28);
                pagina.DefaultTextStyle(x => x.FontFamily("Lato").FontSize(8.5f).FontColor(Colors.Grey.Darken4));
                pagina.Header().Column(columna =>
                {
                    if (opciones.VistaPrevia)
                    {
                        columna.Item().Background(Colors.Grey.Lighten3).Padding(7).AlignCenter()
                            .Text("VISTA PREVIA TÉCNICA — SIN MEMBRETE").Bold().FontColor(Colors.Grey.Darken2);
                    }
                    else
                    {
                        columna.Item().Row(fila =>
                        {
                            fila.RelativeItem().Column(izquierda =>
                            {
                                izquierda.Item().Text(config.Organizacion).FontSize(15).Bold().FontColor(config.ColorPrimario);
                                izquierda.Item().Text(config.Subtitulo).FontSize(8).FontColor(Colors.Grey.Darken1);
                            });
                            fila.ConstantItem(170).AlignRight().Column(derecha =>
                            {
                                derecha.Item().Text(config.Titulo).FontSize(13).Bold();
                                derecha.Item().Text($"N° {datos.NumeroInforme}").FontSize(11).Bold();
                            });
                        });
                        columna.Item().PaddingTop(6).LineHorizontal(1.5f).LineColor(config.ColorPrimario);
                    }
                });
                pagina.Content().PaddingVertical(12).Column(columna =>
                {
                    columna.Spacing(9);
                    columna.Item().AlignCenter().Text("INFORME DE RESULTADOS").FontSize(14).Bold();
                    columna.Item().Table(tabla =>
                    {
                        tabla.ColumnsDefinition(columnas => { columnas.RelativeColumn(2); columnas.RelativeColumn(3); });
                        Dato(tabla, "Fecha de emisión del informe", datos.FechaEmision.ToString("dd-MM-yyyy"));
                        Dato(tabla, "Cliente", datos.Cliente);
                        Dato(tabla, "Dirección del cliente", datos.DireccionCliente);
                        Dato(tabla, "Muestra", datos.Muestra);
                        Dato(tabla, "Descripción", datos.Descripcion);
                        Dato(tabla, "Lote / identificación", datos.Lote);
                        Dato(tabla, "Fecha de elaboración", datos.FechaElaboracion);
                        Dato(tabla, "Fecha de vencimiento", datos.FechaVencimiento);
                        Dato(tabla, "Fecha de recepción", datos.FechaRecepcion);
                        Dato(tabla, "Condiciones de recepción", datos.CondicionRecepcion);
                        Dato(tabla, "Contenido declarado", datos.ContenidoDeclarado);
                        Dato(tabla, "Contenido encontrado", datos.ContenidoEncontrado);
                        Dato(tabla, "Tipo de envase", datos.TipoEnvase);
                    });

                    columna.Item().PaddingTop(3).AlignCenter().Text("RESULTADOS").FontSize(11).Bold();
                    columna.Item().Table(tabla =>
                    {
                        tabla.ColumnsDefinition(columnas =>
                        {
                            columnas.RelativeColumn(1.7f);
                            columnas.ConstantColumn(62);
                            columnas.ConstantColumn(72);
                            columnas.RelativeColumn(2.4f);
                            columnas.RelativeColumn(1.2f);
                        });
                        tabla.Header(encabezado =>
                        {
                            foreach (var texto in new[] { "PARÁMETRO", "UNIDAD", "RESULTADO", "MÉTODO", "VALORES DE REFERENCIA" })
                                encabezado.Cell().Background(config.ColorPrimario).Padding(5).AlignCenter()
                                    .Text(texto).Bold().FontColor(Colors.White).FontSize(7.5f);
                        });
                        foreach (var grupo in datos.Resultados.GroupBy(x => x.Muestra, StringComparer.Ordinal))
                        {
                            if (datos.Resultados.Select(x => x.Muestra).Distinct(StringComparer.Ordinal).Count() > 1)
                                tabla.Cell().ColumnSpan(5).Background(Colors.Grey.Lighten3).Padding(4)
                                    .Text($"Muestra: {grupo.Key}").Bold();
                            foreach (var resultado in grupo)
                            {
                                Celda(tabla, resultado.Parametro);
                                Celda(tabla, resultado.Unidad);
                                Celda(tabla, resultado.Resultado, true);
                                Celda(tabla, resultado.Metodo);
                                Celda(tabla, resultado.Referencia);
                            }
                        }
                    });

                    columna.Item().Text($"EQUIVALENCIAS: {Equivalencias(datos.Resultados)}").FontSize(7.5f);
                    columna.Item().Text($"NOTAS: {Valor(datos.Notas)}");
                    columna.Item().Text($"COMENTARIOS: {Valor(datos.Comentarios)}");
                    columna.Item().Text("Los resultados se refieren únicamente a las muestras analizadas.").Italic();
                    if (opciones.VistaPrevia)
                    {
                        columna.Item().PaddingTop(6).Background(Colors.Grey.Lighten3).Padding(6)
                            .Text("Documento para revisión técnica. No está autorizado para emisión.").Italic();
                    }
                    else
                    {
                        columna.Item().PaddingTop(5).Row(fila =>
                        {
                            fila.RelativeItem().Column(firma =>
                            {
                                firma.Item().Text("RESPONSABLE:").Bold();
                                if (opciones.FirmaImagen is { Length: > 0 })
                                    firma.Item().PaddingTop(4).Width(190).Height(48).Image(opciones.FirmaImagen).FitArea();
                                else
                                    firma.Item().PaddingTop(18).Width(230).LineHorizontal(1);
                                firma.Item().Text(string.IsNullOrWhiteSpace(datos.Responsable) ? config.Responsable : datos.Responsable).Bold();
                                firma.Item().Text(string.IsNullOrWhiteSpace(datos.CargoResponsable) ? config.CargoResponsable : datos.CargoResponsable);
                            });
                            if (opciones.QrImagen is { Length: > 0 })
                            {
                                fila.ConstantItem(105).AlignRight().Column(qr =>
                                {
                                    qr.Item().Width(88).Height(88).Image(opciones.QrImagen).FitArea();
                                    qr.Item().PaddingTop(2).AlignCenter().Text("Verificar informe").FontSize(6.5f).Bold();
                                    if (!string.IsNullOrWhiteSpace(opciones.CodigoVerificacion))
                                        qr.Item().AlignCenter().Text(opciones.CodigoVerificacion).FontSize(5.5f);
                                });
                            }
                        });
                    }
                });
                pagina.Footer().Column(columna =>
                {
                    columna.Item().LineHorizontal(1).LineColor(opciones.VistaPrevia ? Colors.Grey.Lighten1 : config.ColorPrimario);
                    columna.Item().PaddingTop(4).Row(fila =>
                    {
                        fila.RelativeItem().Text(opciones.VistaPrevia
                            ? "Vista previa de revisión técnica sin membrete institucional."
                            : config.PiePagina).FontSize(7).FontColor(Colors.Grey.Medium);
                        fila.ConstantItem(90).DefaultTextStyle(x => x.FontSize(7)).AlignRight().Text(x =>
                        {
                            x.Span("Página "); x.CurrentPageNumber(); x.Span(" de "); x.TotalPages();
                        });
                    });
                });
            });
        });
        return documento.GeneratePdf();
    }

    public void ValidarConfiguracion(string configuracionJson) => ObtenerConfiguracion(configuracionJson);

    private static ConfiguracionPlantillaInformeResultados ObtenerConfiguracion(string configuracionJson)
    {
        try
        {
            var config = JsonSerializer.Deserialize<ConfiguracionPlantillaInformeResultados>(configuracionJson, Json)
                ?? throw new InvalidOperationException("La configuración de la plantilla no es válida.");
            if (new[] { config.Organizacion, config.Titulo, config.Subtitulo, config.ColorPrimario, config.PiePagina, config.Responsable, config.CargoResponsable }.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException("La plantilla tiene campos obligatorios vacíos.");
            if (!config.ColorPrimario.StartsWith('#') || config.ColorPrimario.Length is not (4 or 7)
                || config.ColorPrimario[1..].Any(c => !Uri.IsHexDigit(c)))
                throw new InvalidOperationException("El color primario debe usar notación hexadecimal.");
            return config;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("La configuración JSON de la plantilla no es válida.", ex);
        }
    }

    private static void Dato(TableDescriptor tabla, string etiqueta, string? valor)
    {
        tabla.Cell().PaddingVertical(1).Text(etiqueta.ToUpperInvariant()).SemiBold();
        tabla.Cell().PaddingVertical(1).Text(Valor(valor));
    }

    private static void Celda(TableDescriptor tabla, string texto, bool centrar = false)
    {
        var celda = tabla.Cell().BorderBottom(0.7f).BorderColor(Colors.Grey.Lighten2).Padding(4);
        if (centrar) celda.AlignCenter().Text(texto);
        else celda.Text(texto);
    }

    private static string Valor(string? valor) => string.IsNullOrWhiteSpace(valor) ? "No consta" : valor.Trim();

    private static string Equivalencias(IEnumerable<InformeResultadoFila> filas) => string.Join(", ", filas
        .Select(x => x.Unidad.Trim())
        .Where(x => x.Length > 0 && x != "-")
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Order(StringComparer.OrdinalIgnoreCase));
}
