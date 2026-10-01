namespace AssayLab.Domain.Cotizaciones;

/// <summary>Dato inmutable de una línea antes de calcular sus importes monetarios.</summary>
public sealed record LineaCotizacion(decimal Cantidad, decimal PrecioUnitario);
