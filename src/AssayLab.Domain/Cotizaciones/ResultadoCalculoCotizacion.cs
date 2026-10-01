namespace AssayLab.Domain.Cotizaciones;

/// <summary>Línea calculada con su subtotal monetario ya redondeado.</summary>
public sealed record LineaCotizacionCalculada(decimal Cantidad, decimal PrecioUnitario, decimal Subtotal);

/// <summary>Resultado inmutable de una cotización; todos sus importes usan dos decimales.</summary>
public sealed record ResultadoCalculoCotizacion(
    IReadOnlyList<LineaCotizacionCalculada> Lineas,
    decimal Subtotal,
    decimal Descuento,
    decimal Impuesto,
    decimal Total);
