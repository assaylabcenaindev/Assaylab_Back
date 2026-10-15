using AssayLab.Domain.Common;

namespace AssayLab.Domain.Cotizaciones;

public enum EstadoCotizacion
{
    Borrador,
    Emitida,
}

public sealed record DatosClienteCotizacion(
    string Identificacion,
    string RazonSocial,
    string? Direccion,
    string? Telefono,
    string? Celular,
    string? Email);

public sealed record LineaCotizacionEntrada(
    Guid AnalisisId,
    string Codigo,
    string Descripcion,
    string? MetodoNorma,
    string? Unidad,
    decimal Cantidad,
    decimal PrecioUnitario);

[Auditable]
public sealed class Cotizacion : Entidad
{
    private Cotizacion() { }

    public Cotizacion(
        Guid solicitudId,
        string numeroOrden,
        int numeroVersion,
        DatosClienteCotizacion cliente,
        IEnumerable<LineaCotizacionEntrada> lineas,
        decimal descuento = 0m,
        decimal porcentajeImpuesto = 0m,
        DateOnly? vigenteHasta = null,
        string? observaciones = null)
    {
        if (solicitudId == Guid.Empty) throw new ArgumentException("La solicitud es obligatoria.", nameof(solicitudId));
        if (numeroVersion <= 0) throw new ArgumentOutOfRangeException(nameof(numeroVersion));

        SolicitudId = solicitudId;
        NumeroOrden = Requerido(numeroOrden, nameof(numeroOrden));
        NumeroVersion = numeroVersion;
        ClienteIdentificacion = Requerido(cliente.Identificacion, nameof(cliente));
        ClienteRazonSocial = Requerido(cliente.RazonSocial, nameof(cliente));
        ClienteDireccion = Limpiar(cliente.Direccion);
        ClienteTelefono = Limpiar(cliente.Telefono);
        ClienteCelular = Limpiar(cliente.Celular);
        ClienteEmail = Limpiar(cliente.Email);
        Estado = EstadoCotizacion.Borrador;
        Actualizar(lineas, descuento, porcentajeImpuesto, vigenteHasta, observaciones);
    }

    public Guid SolicitudId { get; private set; }
    public string NumeroOrden { get; private set; } = null!;
    public int NumeroVersion { get; private set; }
    public EstadoCotizacion Estado { get; private set; }
    public string ClienteIdentificacion { get; private set; } = null!;
    public string ClienteRazonSocial { get; private set; } = null!;
    public string? ClienteDireccion { get; private set; }
    public string? ClienteTelefono { get; private set; }
    public string? ClienteCelular { get; private set; }
    public string? ClienteEmail { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal Descuento { get; private set; }
    public decimal PorcentajeImpuesto { get; private set; }
    public decimal Impuesto { get; private set; }
    public decimal Total { get; private set; }
    public DateOnly? VigenteHasta { get; private set; }
    public string? Observaciones { get; private set; }
    public DateTime? EmitidaEn { get; private set; }
    public Guid? EmitidaPor { get; private set; }
    public string? ClaveIdempotenciaEmision { get; private set; }
    public ICollection<CotizacionLinea> Lineas { get; } = [];

    public void Actualizar(
        IEnumerable<LineaCotizacionEntrada> lineas,
        decimal descuento,
        decimal porcentajeImpuesto,
        DateOnly? vigenteHasta,
        string? observaciones)
    {
        if (Estado != EstadoCotizacion.Borrador)
            throw new InvalidOperationException("Una cotización emitida es inmutable.");

        ArgumentNullException.ThrowIfNull(lineas);
        var entradas = lineas.ToArray();
        if (entradas.Select(x => x.AnalisisId).Distinct().Count() != entradas.Length)
            throw new ArgumentException("No se permite repetir un análisis en la cotización.", nameof(lineas));

        var calculo = CalculadorCotizacion.Calcular(
            entradas.Select(x => new LineaCotizacion(x.Cantidad, x.PrecioUnitario)),
            new ParametrosCalculoCotizacion(descuento, porcentajeImpuesto));

        Lineas.Clear();
        for (var i = 0; i < entradas.Length; i++)
        {
            var entrada = entradas[i];
            var calculada = calculo.Lineas[i];
            Lineas.Add(new CotizacionLinea(
                Id,
                entrada.AnalisisId,
                entrada.Codigo,
                entrada.Descripcion,
                entrada.MetodoNorma,
                entrada.Unidad,
                calculada.Cantidad,
                calculada.PrecioUnitario,
                calculada.Subtotal));
        }

        Subtotal = calculo.Subtotal;
        Descuento = calculo.Descuento;
        PorcentajeImpuesto = porcentajeImpuesto;
        Impuesto = calculo.Impuesto;
        Total = calculo.Total;
        VigenteHasta = vigenteHasta;
        Observaciones = Limpiar(observaciones);
    }

    public bool Emitir(string claveIdempotencia, Guid emitidaPor, DateTime emitidaEnUtc)
    {
        claveIdempotencia = Requerido(claveIdempotencia, nameof(claveIdempotencia));
        if (claveIdempotencia.Length > 128)
            throw new ArgumentException("La clave de idempotencia admite hasta 128 caracteres.", nameof(claveIdempotencia));
        if (emitidaPor == Guid.Empty) throw new ArgumentException("El usuario emisor es obligatorio.", nameof(emitidaPor));

        if (Estado == EstadoCotizacion.Emitida)
        {
            if (string.Equals(ClaveIdempotenciaEmision, claveIdempotencia, StringComparison.Ordinal)) return false;
            throw new InvalidOperationException("La cotización ya fue emitida con otra clave de idempotencia.");
        }

        if (Lineas.Count == 0) throw new InvalidOperationException("No se puede emitir una cotización sin líneas.");
        Estado = EstadoCotizacion.Emitida;
        EmitidaPor = emitidaPor;
        EmitidaEn = emitidaEnUtc.Kind == DateTimeKind.Utc ? emitidaEnUtc : emitidaEnUtc.ToUniversalTime();
        ClaveIdempotenciaEmision = claveIdempotencia;
        return true;
    }

    private static string Requerido(string? valor, string nombre) =>
        string.IsNullOrWhiteSpace(valor) ? throw new ArgumentException("El valor es obligatorio.", nombre) : valor.Trim();

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}

[Auditable]
public sealed class CotizacionLinea : Entidad
{
    private CotizacionLinea() { }

    public CotizacionLinea(
        Guid cotizacionId,
        Guid analisisId,
        string codigo,
        string descripcion,
        string? metodoNorma,
        string? unidad,
        decimal cantidad,
        decimal precioUnitario,
        decimal subtotal)
    {
        if (cotizacionId == Guid.Empty || analisisId == Guid.Empty)
            throw new ArgumentException("La cotización y el análisis son obligatorios.");
        CotizacionId = cotizacionId;
        AnalisisId = analisisId;
        Codigo = Requerido(codigo, nameof(codigo));
        Descripcion = Requerido(descripcion, nameof(descripcion));
        MetodoNorma = Limpiar(metodoNorma);
        Unidad = Limpiar(unidad);
        Cantidad = cantidad;
        PrecioUnitario = precioUnitario;
        Subtotal = subtotal;
    }

    public Guid CotizacionId { get; private set; }
    public Guid AnalisisId { get; private set; }
    public string Codigo { get; private set; } = null!;
    public string Descripcion { get; private set; } = null!;
    public string? MetodoNorma { get; private set; }
    public string? Unidad { get; private set; }
    public decimal Cantidad { get; private set; }
    public decimal PrecioUnitario { get; private set; }
    public decimal Subtotal { get; private set; }
    public Cotizacion Cotizacion { get; private set; } = null!;

    private static string Requerido(string? valor, string nombre) =>
        string.IsNullOrWhiteSpace(valor) ? throw new ArgumentException("El valor es obligatorio.", nombre) : valor.Trim();

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
