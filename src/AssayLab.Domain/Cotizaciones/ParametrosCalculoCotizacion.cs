namespace AssayLab.Domain.Cotizaciones;

/// <summary>
/// Parámetros monetarios provisionales hasta que la empresa confirme D-06.
/// El descuento es un importe y el impuesto es un porcentaje de la base descontada.
/// </summary>
public sealed record ParametrosCalculoCotizacion(decimal Descuento = 0m, decimal PorcentajeImpuesto = 0m);
