namespace AssayLab.Domain.Cotizaciones;

/// <summary>
/// Calcula importes de cotización sin depender de persistencia ni de reglas tributarias externas.
/// Hasta resolver D-06, descuento e impuesto tienen valor predeterminado cero.
/// </summary>
public static class CalculadorCotizacion
{
    public const int DecimalesMoneda = 2;

    public static ResultadoCalculoCotizacion Calcular(
        IEnumerable<LineaCotizacion> lineas,
        ParametrosCalculoCotizacion? parametros = null)
    {
        ArgumentNullException.ThrowIfNull(lineas);
        parametros ??= new ParametrosCalculoCotizacion();

        var lineasCalculadas = lineas.Select(CalcularLinea).ToArray();
        if (lineasCalculadas.Length == 0)
        {
            throw new ArgumentException("La cotización debe contener al menos una línea.", nameof(lineas));
        }

        var subtotal = Redondear(lineasCalculadas.Sum(linea => linea.Subtotal));
        if (parametros.Descuento < 0m || parametros.Descuento > subtotal)
        {
            throw new ArgumentOutOfRangeException(
                "descuento",
                parametros.Descuento,
                "El descuento debe estar entre cero y el subtotal.");
        }

        var descuento = Redondear(parametros.Descuento);
        if (descuento > subtotal)
        {
            throw new ArgumentOutOfRangeException(
                "descuento",
                parametros.Descuento,
                "El descuento redondeado no puede superar el subtotal.");
        }

        if (parametros.PorcentajeImpuesto is < 0m or > 100m)
        {
            throw new ArgumentOutOfRangeException(
                "porcentajeImpuesto",
                parametros.PorcentajeImpuesto,
                "El porcentaje de impuesto debe estar entre cero y cien.");
        }

        var impuesto = Redondear((subtotal - descuento) * parametros.PorcentajeImpuesto / 100m);
        var total = Redondear(subtotal - descuento + impuesto);
        return new ResultadoCalculoCotizacion(
            Array.AsReadOnly(lineasCalculadas),
            subtotal,
            descuento,
            impuesto,
            total);
    }

    private static LineaCotizacionCalculada CalcularLinea(LineaCotizacion? linea)
    {
        if (linea is null)
        {
            throw new ArgumentException("La cotización no puede contener líneas nulas.", "lineas");
        }

        if (linea.Cantidad <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                "cantidad",
                linea.Cantidad,
                "La cantidad debe ser mayor que cero.");
        }

        if (linea.PrecioUnitario < 0m)
        {
            throw new ArgumentOutOfRangeException(
                "precioUnitario",
                linea.PrecioUnitario,
                "El importe unitario no puede ser negativo.");
        }

        return new LineaCotizacionCalculada(linea.Cantidad, linea.PrecioUnitario, Redondear(linea.Cantidad * linea.PrecioUnitario));
    }

    private static decimal Redondear(decimal importe) =>
        decimal.Round(importe, DecimalesMoneda, MidpointRounding.AwayFromZero);
}
