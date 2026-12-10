using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.OrdenesTrabajo;

namespace AssayLab.Application.Abstractions.Documentos;

// Sólo valores documentales: sin navegaciones EF ni consultas a datos actuales.
public sealed record LineaCotizacionPdf(Guid AnalisisId, string Codigo, string Descripcion,
    string? MetodoNorma, string? LimiteCuantificacion, decimal Cantidad, decimal PrecioUnitario,
    decimal Subtotal, string? Grupo, int Orden);
public sealed record CotizacionPdfDatos(string NumeroOrden, string? NumeroDocumento, int NumeroVersion,
    EstadoCotizacion Estado, DateTime? EmitidaEn, DateTime? DatosModificadosEn, DateTime ActualizadoEn,
    string ClienteRazonSocial, string? ClienteEmail, string? ClienteTelefono, string? Observaciones,
    DatosDocumentoCotizacion? DatosDocumento, decimal Subtotal, decimal Descuento,
    decimal PorcentajeImpuesto, decimal Impuesto, decimal Total, IReadOnlyList<LineaCotizacionPdf> Lineas)
{
    public static CotizacionPdfDatos Capturar(Cotizacion c) => new(c.NumeroOrden, c.NumeroDocumento,
        c.NumeroVersion, c.Estado, c.EmitidaEn, c.DatosModificadosEn, c.ActualizadoEn,
        c.ClienteRazonSocial, c.ClienteEmail, c.ClienteTelefono, c.Observaciones, c.DatosDocumento,
        c.Subtotal, c.Descuento, c.PorcentajeImpuesto, c.Impuesto, c.Total,
        c.Lineas.Select(l => new LineaCotizacionPdf(l.AnalisisId, l.Codigo, l.Descripcion,
            l.MetodoNorma, l.LimiteCuantificacion, l.Cantidad, l.PrecioUnitario, l.Subtotal, l.Grupo, l.Orden)).ToArray());
}
public sealed record AnalisisOrdenPdf(Guid MuestraId, string MuestraNombre, string CodigoAnalisis,
    string DescripcionAnalisis, string? MetodoNorma, string? Unidad, string Estado);
public sealed record OrdenTrabajoPdfDatos(string NumeroOrden, string Estado, string Prioridad,
    DateTime CreadoEn, IReadOnlyList<AnalisisOrdenPdf> Analisis)
{
    public static OrdenTrabajoPdfDatos Capturar(OrdenTrabajo o) => new(o.NumeroOrden,
        o.Estado.ToString(), o.Prioridad.ToString(), o.CreadoEn,
        o.Analisis.Select(a => new AnalisisOrdenPdf(a.MuestraId, a.MuestraNombre, a.CodigoAnalisis,
            a.DescripcionAnalisis, a.MetodoNorma, a.Unidad, a.Estado.ToString())).ToArray());
}
