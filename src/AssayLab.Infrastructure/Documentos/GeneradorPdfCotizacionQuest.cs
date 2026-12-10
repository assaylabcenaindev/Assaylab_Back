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
    string PiePagina,
    string CodigoFormato = "PGG04-F01",
    string Lema = "SOMOS SOPORTE EXTERNO DE ASEGURAMIENTO DE LA CALIDAD EMPRESARIAL DESDE 1996",
    string Ciudad = "Quito",
    string? TerminosCondiciones = null,
    string? DatosPago = null,
    string? ProcesoQuejas = null,
    string? CapacidadServicio = null,
    string? RecepcionEntrega = null,
    string? LogoBase64 = null,
    string? FirmaBase64 = null,
    string? SelloBase64 = null);

public sealed class GeneradorPdfCotizacionQuest : IGeneradorPdfCotizacion
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public GeneradorPdfCotizacionQuest()
    {
        // Registra las tipografías embebidas; no depende de fuentes instaladas.
        _ = new GeneradorPdfInformeResultadosQuest();
    }

    public byte[] Generar(Cotizacion cotizacion, PlantillaDocumento plantilla, bool vistaPrevia = false)
        => Generar(CotizacionPdfDatos.Capturar(cotizacion), plantilla, vistaPrevia);

    public byte[] Generar(CotizacionPdfDatos cotizacion, PlantillaDocumento plantilla, bool vistaPrevia = false)
    {
        if (plantilla.Tipo != TipoPlantillaDocumento.Cotizacion)
            throw new InvalidOperationException("La plantilla no corresponde a una cotización.");
        if (!vistaPrevia && cotizacion.Estado != EstadoCotizacion.Emitida)
            throw new InvalidOperationException("Solo una cotización emitida puede convertirse en documento.");
        var config = ObtenerConfiguracion(plantilla.ConfiguracionJson);
        var cultura = CultureInfo.GetCultureInfo("es-EC");
        var datos = cotizacion.DatosDocumento ?? new(cotizacion.ClienteRazonSocial, null,
            cotizacion.ClienteEmail, cotizacion.ClienteTelefono, cotizacion.Observaciones);
        var pendientes = datos.PreciosPendientes?.ToHashSet() ?? [];
        if (!vistaPrevia && pendientes.Count > 0)
            throw new InvalidOperationException("No se puede emitir una cotización con precios pendientes.");
        var numero = cotizacion.NumeroDocumento ?? cotizacion.NumeroOrden;
        var fecha = Ecuador(vistaPrevia ? DateTime.UtcNow : cotizacion.EmitidaEn!.Value);
        var revision = Ecuador(cotizacion.DatosModificadosEn ?? cotizacion.ActualizadoEn);
        var logo = RecursosPlantilla.Imagen(config.LogoBase64) ?? RecursosPlantilla.LogoPredeterminado();
        var firma = RecursosPlantilla.Imagen(config.FirmaBase64);
        var sello = RecursosPlantilla.Imagen(config.SelloBase64);

        return Document.Create(documento => documento.Page(pagina =>
        {
            pagina.Size(PageSizes.A4);
            pagina.MarginHorizontal(30);
            pagina.MarginVertical(24);
            pagina.DefaultTextStyle(s => s.FontFamily("Noto Serif").FontSize(8.5f).FontColor(Colors.Black));
            pagina.Header().Column(c =>
            {
                c.Item().Border(1).Row(r =>
                {
                    r.ConstantItem(120).BorderRight(1).Padding(5).Height(45).Image(logo).FitArea();
                    r.RelativeItem().Padding(6).AlignCenter().Column(t =>
                    {
                        t.Item().Text($"{config.Titulo} N° {numero}").FontSize(12).Bold().AlignCenter();
                        t.Item().Text(config.CodigoFormato).Bold().AlignCenter();
                    });
                    r.ConstantItem(94).BorderLeft(1).Padding(5).Column(t =>
                    {
                        t.Item().Text($"Revisión {cotizacion.NumeroVersion:00}");
                        t.Item().Text($"Fecha Rev.:\n{revision:dd/MM/yyyy}");
                    });
                });
                c.Item().PaddingTop(3).Text(config.Lema).FontSize(8).Italic().Bold()
                    .FontColor(config.ColorPrimario).AlignCenter();
                if (vistaPrevia)
                    c.Item().PaddingTop(3).Text("VISTA PREVIA INTERNA — NO EMITIDA NI ENVIADA").FontSize(8)
                        .Bold().FontColor(Colors.Red.Darken2).AlignCenter();
                else if (!string.IsNullOrWhiteSpace(config.Aviso))
                    c.Item().Text(config.Aviso).FontSize(8).FontColor(Colors.Red.Darken2).AlignCenter();
            });
            pagina.Content().PaddingVertical(10).Column(c =>
            {
                c.Spacing(6);
                c.Item().Text($"{config.Ciudad}, {fecha.ToString("dd-MM-yyyy", cultura)}");
                c.Item().Text("Sres.:");
                c.Item().Text(datos.Titulo).Bold().FontColor(Colors.Red.Darken2).FontSize(10);
                Linea(c, "Atención a", datos.Destinatario);
                c.Item().Row(r =>
                {
                    if (!string.IsNullOrWhiteSpace(datos.Email)) r.RelativeItem().Text($"e-mail: {datos.Email}");
                    if (!string.IsNullOrWhiteSpace(datos.Telefono)) r.RelativeItem().Text($"Telf. SA: {datos.Telefono}");
                });
                Texto(c, datos.Introduccion);
                if (pendientes.Count > 0)
                    c.Item().Text("PRECIOS PENDIENTES DE CONFIRMACIÓN — LOS IMPORTES NO SON UNA OFERTA VÁLIDA PARA EMISIÓN.")
                        .Bold().FontColor(Colors.Red.Darken2);
                c.Item().Table(t =>
                {
                    t.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(22); cols.RelativeColumn(2.3f); cols.RelativeColumn(2.7f);
                        cols.RelativeColumn(1.25f); cols.RelativeColumn(1.05f);
                        cols.RelativeColumn(1.1f); cols.RelativeColumn(1.1f);
                    });
                    t.Header(h =>
                    {
                        foreach (var s in new[] { "N°", "Parámetro", "Método", "Límite cuantificación", "Cantidad", "Precio unitario", "Precio Total" })
                            h.Cell().Border(0.5f).Padding(4).Text(s).FontSize(8).Bold();
                    });
                    var indice = 0;
                    var grupos = cotizacion.Lineas.OrderBy(l => l.Orden).ThenBy(l => l.Codigo)
                        .GroupBy(l => l.Grupo ?? (EsMetal(l.Codigo, l.Descripcion) ? "METALES PESADOS" : "ANÁLISIS PARA TABLA NUTRICIONAL"));
                    foreach (var grupo in grupos)
                    {
                        t.Cell().Border(.5f).Padding(3).Text((++indice).ToString(cultura));
                        t.Cell().ColumnSpan(6).Border(.5f).Padding(3).Text(grupo.Key).Bold().FontColor(config.ColorPrimario);
                        foreach (var l in grupo)
                        {
                            Celda(t, (++indice).ToString(cultura));
                            Celda(t, l.Descripcion);
                            Celda(t, l.MetodoNorma ?? "Pendiente de seleccionar fórmula");
                            Celda(t, string.IsNullOrWhiteSpace(l.LimiteCuantificacion) ? "N/A" : l.LimiteCuantificacion);
                            Celda(t, l.Cantidad.ToString("0.####", cultura));
                            Celda(t, pendientes.Contains(l.AnalisisId) ? "POR CONFIRMAR" : l.PrecioUnitario.ToString("N2", cultura), true);
                            Celda(t, pendientes.Contains(l.AnalisisId) ? "POR CONFIRMAR" : l.Subtotal.ToString("N2", cultura), true);
                        }
                    }
                    if (pendientes.Count == 0)
                    {
                        Total(t, "SUBTOTAL", cotizacion.Subtotal, cultura);
                        Total(t, "DESCUENTO", cotizacion.Descuento, cultura);
                        Total(t, $"IVA {cotizacion.PorcentajeImpuesto:0.####}%", cotizacion.Impuesto, cultura);
                        Total(t, "TOTAL", cotizacion.Total, cultura);
                    }
                    else
                    {
                        t.Cell().ColumnSpan(6).Border(.5f).Padding(3).Text("TOTAL").Bold();
                        Celda(t, "POR CONFIRMAR", true);
                    }
                });
                Linea(c, "NOTA", datos.Nota);
                Texto(c, config.CapacidadServicio);
                Texto(c, config.RecepcionEntrega);
                Linea(c, "TIEMPO DE ENTREGA DE RESULTADOS", datos.TiempoEntrega);
                Linea(c, "FORMA DE PAGO", datos.FormaPago);
                Linea(c, "VALIDEZ DE LA OFERTA", datos.ValidezOferta);
                Linea(c, "INFORMACIÓN SOBRE MUESTRAS", datos.InformacionMuestras);
                if (!string.IsNullOrWhiteSpace(config.TerminosCondiciones) || !string.IsNullOrWhiteSpace(config.DatosPago)
                    || !string.IsNullOrWhiteSpace(config.ProcesoQuejas) || firma is not null || sello is not null)
                {
                    c.Item().PageBreak();
                    c.Item().DefaultTextStyle(s => s.FontSize(8).LineHeight(1.1f)).Column(legales =>
                    {
                        legales.Spacing(3);
                        Bloque(legales, "TÉRMINOS Y CONDICIONES", config.TerminosCondiciones);
                        Bloque(legales, "DATOS DE PAGO", config.DatosPago);
                        if (!string.IsNullOrWhiteSpace(config.ProcesoQuejas))
                            legales.Item().EnsureSpace(50).Text("A CONTINUACIÓN SE MUESTRA EL...").Bold().Italic();
                        Bloque(legales, "Proceso de Tratamiento de Quejas Por Actividades Relativas al Proceso de Ensayos Analíticos", config.ProcesoQuejas);
                        if (firma is not null || sello is not null)
                            legales.Item().ShowEntire().PaddingTop(8).Row(r =>
                            {
                                if (firma is not null) r.RelativeItem().Height(65).Image(firma).FitArea();
                                if (sello is not null) r.RelativeItem().Height(65).Image(sello).FitArea();
                            });
                    });
                }
            });
            pagina.Footer().Row(r =>
            {
                r.RelativeItem().AlignCenter().Text(config.PiePagina).FontSize(7);
                r.ConstantItem(20).AlignRight().Text(t => t.CurrentPageNumber());
            });
        })).WithMetadata(MetadatosPdf.Crear(cotizacion.EmitidaEn ?? cotizacion.ActualizadoEn)).GeneratePdf();
    }

    public void ValidarConfiguracion(string configuracionJson) => ObtenerConfiguracion(configuracionJson);
    public static bool EsMetal(string codigo, string nombre) =>
        codigo.Contains("ARSEN", StringComparison.OrdinalIgnoreCase)
        || codigo.Contains("PLOMO", StringComparison.OrdinalIgnoreCase)
        || nombre.Contains("Arsénico", StringComparison.OrdinalIgnoreCase)
        || nombre.Contains("Arsenico", StringComparison.OrdinalIgnoreCase)
        || nombre.Contains("Plomo", StringComparison.OrdinalIgnoreCase);
    private static DateTime Ecuador(DateTime utc) => utc.ToUniversalTime().AddHours(-5);
    private static void Texto(ColumnDescriptor c, string? texto)
    {
        if (!string.IsNullOrWhiteSpace(texto)) c.Item().Text(texto);
    }
    private static void Linea(ColumnDescriptor c, string etiqueta, string? texto)
    {
        if (!string.IsNullOrWhiteSpace(texto)) c.Item().Text($"{etiqueta}: {texto}");
    }
    private static void Bloque(ColumnDescriptor c, string titulo, string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return;
        c.Item().EnsureSpace(40).Text(titulo).Bold().FontSize(10);
        c.Item().Text(texto);
    }
    private static void Celda(TableDescriptor t, string valor, bool derecha = false)
    {
        var cell = t.Cell().Border(.5f).Padding(3);
        if (derecha) cell.AlignRight().Text(valor); else cell.Text(valor);
    }
    private static void Total(TableDescriptor t, string etiqueta, decimal valor, CultureInfo cultura)
    {
        t.Cell().ColumnSpan(6).Border(.5f).Padding(3).Text(etiqueta).Bold();
        Celda(t, valor.ToString("N2", cultura), true);
    }
    private static ConfiguracionPlantillaCotizacion ObtenerConfiguracion(string json)
    {
        try
        {
            if (json.Length > 8_200_000) throw new InvalidOperationException("La plantilla excede el tamaño permitido.");
            var config = JsonSerializer.Deserialize<ConfiguracionPlantillaCotizacion>(json, Json)
                ?? throw new InvalidOperationException("La configuración de la plantilla no es válida.");
            if (string.IsNullOrWhiteSpace(config.Organizacion) || string.IsNullOrWhiteSpace(config.Titulo)
                || string.IsNullOrWhiteSpace(config.PiePagina) || string.IsNullOrWhiteSpace(config.CodigoFormato))
                throw new InvalidOperationException("Completa organización, título, código de formato y pie de página.");
            if (config.ColorPrimario is null || !config.ColorPrimario.StartsWith('#')
                || config.ColorPrimario.Length is not (4 or 7) || config.ColorPrimario[1..].Any(c => !Uri.IsHexDigit(c)))
                throw new InvalidOperationException("El color primario debe usar notación hexadecimal.");
            if (config.Titulo.Length > 200 || config.CodigoFormato.Length > 100
                || config.PiePagina.Length > 1500 || config.Lema.Length > 1000 || config.Ciudad.Length > 100)
                throw new InvalidOperationException("Título, código, ciudad, lema o pie de página exceden su tamaño permitido.");
            foreach (var imagen in new[] { config.LogoBase64, config.FirmaBase64, config.SelloBase64 }) _ = RecursosPlantilla.Imagen(imagen);
            foreach (var texto in new[] { config.TerminosCondiciones, config.DatosPago, config.ProcesoQuejas,
                config.Lema, config.PiePagina, config.RecepcionEntrega, config.CapacidadServicio })
                if (texto?.Length > 20_000) throw new InvalidOperationException("Cada bloque de texto admite hasta 20000 caracteres.");
            return config;
        }
        catch (JsonException ex) { throw new InvalidOperationException("La configuración JSON no es válida.", ex); }
    }
}
