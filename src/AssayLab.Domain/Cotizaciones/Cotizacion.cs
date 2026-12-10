using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using AssayLab.Domain.Common;

namespace AssayLab.Domain.Cotizaciones;

public enum EstadoCotizacion
{
    Borrador,
    Emitida,
    Reemplazada,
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
    decimal PrecioUnitario,
    Guid? FormulaVersionId = null,
    string? LimiteCuantificacion = null,
    bool SoloCotizacion = false,
    string? Grupo = null);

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
    public Guid? CotizacionOrigenId { get; private set; }
    public string? MotivoVersion { get; private set; }
    public string? ClaveIdempotenciaNuevaVersion { get; private set; }
    public Guid? DocumentoId { get; private set; }
    public string? DatosDocumentoJson { get; private set; }
    public string? NumeroDocumento { get; private set; }
    public DateTime? DatosModificadosEn { get; private set; }
    [NotMapped]
    public DatosDocumentoCotizacion? DatosDocumento => DatosDocumentoJson is null
        ? null : JsonSerializer.Deserialize<DatosDocumentoCotizacion>(DatosDocumentoJson);
    public ICollection<CotizacionLinea> Lineas { get; } = [];

    public void CompletarDatos(DatosDocumentoCotizacion datos, string numeroDocumento, DateTime ahoraUtc)
    {
        if (Estado != EstadoCotizacion.Borrador)
            throw new InvalidOperationException("Los datos de una cotización emitida son inmutables.");
        if (ahoraUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("La fecha debe usar UTC.");
        var numero = Requerido(numeroDocumento, nameof(numeroDocumento));
        if (numero.Length > 60 || numero.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')))
            throw new ArgumentException("El número documental no es válido.");
        DatosDocumentoJson = JsonSerializer.Serialize(datos.Normalizar());
        NumeroDocumento = numero;
        DatosModificadosEn = ahoraUtc;
    }

    public static Cotizacion CrearNuevaVersion(
        Cotizacion origen,
        int numeroVersion,
        string motivo,
        string claveIdempotencia)
    {
        ArgumentNullException.ThrowIfNull(origen);
        if (origen.Estado != EstadoCotizacion.Emitida)
            throw new InvalidOperationException("Solo una cotización emitida puede originar una nueva versión.");
        if (numeroVersion <= origen.NumeroVersion)
            throw new ArgumentOutOfRangeException(nameof(numeroVersion), "La nueva versión debe ser posterior a la cotización de origen.");

        motivo = Requerido(motivo, nameof(motivo));
        if (motivo.Length > 1000)
            throw new ArgumentException("El motivo admite hasta 1000 caracteres.", nameof(motivo));
        claveIdempotencia = ValidarClaveIdempotencia(claveIdempotencia, nameof(claveIdempotencia));

        var nueva = new Cotizacion(
            origen.SolicitudId,
            origen.NumeroOrden,
            numeroVersion,
            new DatosClienteCotizacion(
                origen.ClienteIdentificacion,
                origen.ClienteRazonSocial,
                origen.ClienteDireccion,
                origen.ClienteTelefono,
                origen.ClienteCelular,
                origen.ClienteEmail),
            origen.Lineas.Select(x => new LineaCotizacionEntrada(
                x.AnalisisId,
                x.Codigo,
                x.Descripcion,
                x.MetodoNorma,
                x.Unidad,
                x.Cantidad,
                x.PrecioUnitario, x.FormulaVersionId, x.LimiteCuantificacion, x.SoloCotizacion, x.Grupo)),
            origen.Descuento,
            origen.PorcentajeImpuesto,
            origen.VigenteHasta,
            origen.Observaciones)
        {
            CotizacionOrigenId = origen.Id,
            MotivoVersion = motivo,
            ClaveIdempotenciaNuevaVersion = claveIdempotencia,
            DatosDocumentoJson = origen.DatosDocumentoJson,
            NumeroDocumento = origen.NumeroDocumento,
            DatosModificadosEn = origen.DatosModificadosEn,
        };

        return nueva;
    }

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
                calculada.Subtotal, entrada.FormulaVersionId, entrada.LimiteCuantificacion,
                entrada.SoloCotizacion, entrada.Grupo, i));
        }

        Subtotal = calculo.Subtotal;
        Descuento = calculo.Descuento;
        PorcentajeImpuesto = porcentajeImpuesto;
        Impuesto = calculo.Impuesto;
        Total = calculo.Total;
        VigenteHasta = vigenteHasta;
        Observaciones = Limpiar(observaciones);
        DatosModificadosEn = DateTime.UtcNow;
    }

    public bool SustituirServicioComercial(Guid analisisOrigenId, LineaCotizacionEntrada reemplazo)
    {
        if (Estado != EstadoCotizacion.Borrador)
            throw new InvalidOperationException("Solo se sustituyen servicios en borradores; las versiones emitidas se conservan.");
        var anterior = Lineas.SingleOrDefault(l => l.AnalisisId == analisisOrigenId);
        if (anterior is null) return false;
        if (!anterior.SoloCotizacion || !reemplazo.SoloCotizacion || reemplazo.FormulaVersionId is null)
            throw new ArgumentException("La sustitución requiere dos servicios comerciales y una fórmula documentada.");
        if (reemplazo.Cantidad != anterior.Cantidad || reemplazo.PrecioUnitario != anterior.PrecioUnitario)
            throw new ArgumentException("La sustitución comercial no cambia cantidades ni importes.");
        if (Lineas.Any(l => l.AnalisisId == reemplazo.AnalisisId && l.Id != anterior.Id))
            throw new InvalidOperationException("El producto de destino ya está agregado; revisa sus cantidades antes de consolidar.");
        var nueva = new CotizacionLinea(Id, reemplazo.AnalisisId, reemplazo.Codigo,
            reemplazo.Descripcion, reemplazo.MetodoNorma, reemplazo.Unidad,
            anterior.Cantidad, anterior.PrecioUnitario, anterior.Subtotal, reemplazo.FormulaVersionId,
            reemplazo.LimiteCuantificacion, true, anterior.Grupo, anterior.Orden);
        Lineas.Remove(anterior);
        Lineas.Add(nueva);
        DatosModificadosEn = DateTime.UtcNow;
        return true;
    }

    public bool Emitir(string claveIdempotencia, Guid emitidaPor, DateTime emitidaEnUtc)
    {
        claveIdempotencia = ValidarClaveIdempotencia(claveIdempotencia, nameof(claveIdempotencia));
        if (emitidaPor == Guid.Empty) throw new ArgumentException("El usuario emisor es obligatorio.", nameof(emitidaPor));

        if (Estado == EstadoCotizacion.Emitida)
        {
            if (string.Equals(ClaveIdempotenciaEmision, claveIdempotencia, StringComparison.Ordinal)) return false;
            throw new InvalidOperationException("La cotización ya fue emitida con otra clave de idempotencia.");
        }

        if (Estado != EstadoCotizacion.Borrador)
            throw new InvalidOperationException("Solo una cotización en borrador puede emitirse.");

        if (Lineas.Count == 0) throw new InvalidOperationException("No se puede emitir una cotización sin líneas.");
        Estado = EstadoCotizacion.Emitida;
        EmitidaPor = emitidaPor;
        EmitidaEn = emitidaEnUtc.Kind == DateTimeKind.Utc ? emitidaEnUtc : emitidaEnUtc.ToUniversalTime();
        ClaveIdempotenciaEmision = claveIdempotencia;
        return true;
    }

    public void MarcarReemplazada()
    {
        if (Estado == EstadoCotizacion.Reemplazada) return;
        if (Estado != EstadoCotizacion.Emitida)
            throw new InvalidOperationException("Solo una cotización emitida puede marcarse como reemplazada.");
        Estado = EstadoCotizacion.Reemplazada;
    }

    public void AsociarDocumento(Guid documentoId)
    {
        if (Estado != EstadoCotizacion.Emitida)
            throw new InvalidOperationException("El documento solo puede asociarse a una cotización emitida.");
        if (documentoId == Guid.Empty)
            throw new ArgumentException("El documento es obligatorio.", nameof(documentoId));
        if (DocumentoId is not null && DocumentoId != documentoId)
            throw new InvalidOperationException("El documento emitido de la cotización es inmutable.");
        DocumentoId = documentoId;
    }

    private static string Requerido(string? valor, string nombre) =>
        string.IsNullOrWhiteSpace(valor) ? throw new ArgumentException("El valor es obligatorio.", nombre) : valor.Trim();

    private static string ValidarClaveIdempotencia(string? valor, string nombre)
    {
        var clave = Requerido(valor, nombre);
        if (clave.Length > 128)
            throw new ArgumentException("La clave de idempotencia admite hasta 128 caracteres.", nombre);
        return clave;
    }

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
        decimal subtotal,
        Guid? formulaVersionId = null,
        string? limiteCuantificacion = null,
        bool soloCotizacion = false,
        string? grupo = null,
        int orden = 0)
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
        FormulaVersionId = formulaVersionId;
        LimiteCuantificacion = Limpiar(limiteCuantificacion);
        SoloCotizacion = soloCotizacion;
        Grupo = Limpiar(grupo);
        Orden = orden;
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
    public Guid? FormulaVersionId { get; private set; }
    public string? LimiteCuantificacion { get; private set; }
    public bool SoloCotizacion { get; private set; }
    public string? Grupo { get; private set; }
    public int Orden { get; private set; }
    public Cotizacion Cotizacion { get; private set; } = null!;

    private static string Requerido(string? valor, string nombre) =>
        string.IsNullOrWhiteSpace(valor) ? throw new ArgumentException("El valor es obligatorio.", nombre) : valor.Trim();

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
