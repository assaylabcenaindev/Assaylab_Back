using System.Text.Json;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
namespace AssayLab.Infrastructure.Documentos;

public sealed record ConfiguracionPlantillaSolicitud(string Lema, string PiePagina,
    string? LogoBase64 = null, string? FirmaBase64 = null, string? SelloBase64 = null);
public sealed class GeneradorPdfSolicitudQuest : IGeneradorPdfSolicitud
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public GeneradorPdfSolicitudQuest() { _ = new GeneradorPdfInformeResultadosQuest(); }
    public void ValidarConfiguracion(string json) => Configuracion(json);
    private static ConfiguracionPlantillaSolicitud Configuracion(string json)
    {
        try
        {
            var c = JsonSerializer.Deserialize<ConfiguracionPlantillaSolicitud>(json, Json) ?? throw new InvalidOperationException("La configuración es obligatoria.");
            if (string.IsNullOrWhiteSpace(c.Lema) || c.Lema.Length > 1500 || string.IsNullOrWhiteSpace(c.PiePagina) || c.PiePagina.Length > 2000)
                throw new InvalidOperationException("Completa el lema institucional y el pie de página dentro de sus límites.");
            _ = RecursosPlantilla.Imagen(c.LogoBase64); _ = RecursosPlantilla.Imagen(c.FirmaBase64); _ = RecursosPlantilla.Imagen(c.SelloBase64);
            return c;
        }
        catch (JsonException ex) { throw new InvalidOperationException("La configuración JSON no es válida.", ex); }
    }
    public byte[] Generar(SolicitudPdfDatos d, PlantillaDocumento plantilla, bool formatoAnterior = false)
    {
        if (plantilla.Tipo != TipoPlantillaDocumento.Solicitud) throw new InvalidOperationException("La plantilla no corresponde a una solicitud.");
        var c = Configuracion(plantilla.ConfiguracionJson);
        var logo = RecursosPlantilla.Imagen(c.LogoBase64) ?? RecursosPlantilla.LogoPredeterminado();
        var firma = RecursosPlantilla.Imagen(c.FirmaBase64); var sello = RecursosPlantilla.Imagen(c.SelloBase64);
        return Document.Create(doc => doc.Page(p =>
        {
            p.Size(PageSizes.A4); p.MarginHorizontal(30); p.MarginVertical(24);
            p.DefaultTextStyle(t => t.FontFamily("Noto Serif").FontSize(8.5f).FontColor(Colors.Black));
            p.Header().Column(col =>
            {
                col.Item().Border(1).Row(row =>
                {
                    row.ConstantItem(120).BorderRight(1).Padding(5).Height(45).Image(logo).FitArea();
                    row.RelativeItem().Padding(6).AlignCenter().AlignMiddle().Text($"SOLICITUD N° {d.NumeroOrden}").FontSize(12).Bold();
                    row.ConstantItem(94).BorderLeft(1).Padding(5).Column(info =>
                    {
                        info.Item().Text($"Revisión {d.Revision:00}"); info.Item().Text($"Fecha Rev.:\n{d.FechaRevision.AddHours(-5):dd/MM/yyyy}");
                    });
                });
                col.Item().PaddingTop(3).Text(c.Lema).FontSize(8).Italic().Bold().FontColor("#00865b").AlignCenter();
            });
            p.Content().PaddingTop(12).Column(col =>
            {
                Seccion(col, "DATOS DE FACTURACIÓN"); Datos(col, d.Facturacion);
                Seccion(col, "DATOS PARA EL INFORME DE RESULTADOS"); Datos(col, d.Informe);
                for (var n = 0; n < d.Muestras.Count; n++)
                {
                    var m = d.Muestras[n]; Seccion(col, $"MUESTRA {n + 1}: {m.Nombre}"); Datos(col, m.Datos);
                    Productos(col, d.Analisis.Where(a => a.MuestraId == m.Id), formatoAnterior);
                }
                var generales = d.Analisis.Where(a => a.MuestraId == null).ToArray();
                if (generales.Length > 0) { if (formatoAnterior) Seccion(col, "ANÁLISIS SOLICITADOS"); Productos(col, generales, formatoAnterior); }
                if (firma is not null || sello is not null) col.Item().PaddingTop(18).ShowEntire().Row(row =>
                {
                    if (firma is not null) row.RelativeItem().Height(72).Image(firma).FitArea();
                    if (sello is not null) row.RelativeItem().Height(72).Image(sello).FitArea();
                });
            });
            p.Footer().PaddingTop(8).Column(col =>
            {
                col.Item().Text(c.PiePagina).FontSize(7).AlignCenter();
                col.Item().AlignRight().Text(t => { t.Span("Página "); t.CurrentPageNumber(); t.Span(" de "); t.TotalPages(); });
            });
        })).WithMetadata(MetadatosPdf.Crear(d.FechaRevision)).GeneratePdf();
    }
    private static void Seccion(ColumnDescriptor c, string titulo) => c.Item().PaddingTop(9).PaddingBottom(4).Text(titulo).Bold().FontColor("#00865b");
    private static void Datos(ColumnDescriptor c, IEnumerable<SolicitudCampoPdf> datos)
    {
        foreach (var d in datos) c.Item().PaddingBottom(2).Text(t => { t.Span(d.Nombre + ": ").Bold(); t.Span(string.IsNullOrWhiteSpace(d.Valor) ? "—" : d.Valor); });
    }
    private static void Productos(ColumnDescriptor c, IEnumerable<SolicitudProductoPdf> datos, bool formatoAnterior)
    {
        var rows = datos.ToArray(); if (rows.Length == 0) return;
        if (!formatoAnterior) Seccion(c, "ANÁLISIS SOLICITADOS POR MUESTRA");
        c.Item().PaddingTop(5).Table(t =>
        {
            t.ColumnsDefinition(x => { if (formatoAnterior) x.ConstantColumn(95); x.RelativeColumn(); });
            t.Header(h =>
            {
                if (formatoAnterior) h.Cell().Border(.5f).Padding(4).Text("Código").Bold();
                h.Cell().Border(.5f).Padding(4).Text("Análisis solicitado").Bold();
            });
            foreach (var a in rows)
            {
                if (formatoAnterior) t.Cell().Border(.5f).Padding(4).Text(a.Codigo);
                t.Cell().Border(.5f).Padding(4).Text(a.Nombre);
            }
        });
    }
}
