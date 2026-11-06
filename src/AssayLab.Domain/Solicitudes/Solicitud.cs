using AssayLab.Domain.Common;
using AssayLab.Domain.Portal;

namespace AssayLab.Domain.Solicitudes;

public enum EstadoSolicitud
{
    Borrador,
    Incompleta,
    Completa,
    PendienteRevisionCliente,
    CorreccionSolicitada,
    SolicitudAprobada,
    Cotizada,
    Aprobada,
    Pagada,
    EnAnalisis,
    EnInforme,
    Finalizada,
    CerradaRechazada,
}
public enum FormaEntregaInforme { Fisico, Digital, FisicoYDigital }
public enum ConservacionMuestra { Ambiente, Refrigeracion, Congelacion }
public enum TipoSuperficie { Viva, Inerte }

[Auditable]
public sealed class Cliente : Entidad
{
    private Cliente() { }
    public Cliente(string identificacion, string razonSocial, string? email = null, string? telefono = null, string? direccion = null, string? celular = null, bool identificacionSimulada = false)
    { Identificacion = Normalizar(identificacion); RazonSocial = Requerido(razonSocial, nameof(razonSocial)); Email = Limpiar(email); Telefono = Limpiar(telefono); Direccion = Limpiar(direccion); Celular = Limpiar(celular); IdentificacionSimulada = identificacionSimulada; }
    public string Identificacion { get; private set; } = null!;
    public string RazonSocial { get; private set; } = null!;
    public string? Email { get; private set; }
    public string? Telefono { get; private set; }
    public string? Direccion { get; private set; }
    public string? Celular { get; private set; }
    public bool IdentificacionSimulada { get; private set; }
    public ICollection<Solicitud> Solicitudes { get; } = [];
    public void Actualizar(string razonSocial, string? email, string? telefono, string? direccion, string? celular = null) { RazonSocial = Requerido(razonSocial, nameof(razonSocial)); Email = Limpiar(email); Telefono = Limpiar(telefono); Direccion = Limpiar(direccion); Celular = Limpiar(celular); }
    public static string Normalizar(string valor) { var v = valor?.Trim().Replace("-", "", StringComparison.Ordinal) ?? ""; if (v.Length is < 10 or > 13 || !v.All(char.IsDigit)) throw new ArgumentException("La identificación debe contener entre 10 y 13 dígitos.", nameof(valor)); return v; }
    private static string Requerido(string valor, string nombre) => string.IsNullOrWhiteSpace(valor) ? throw new ArgumentException("El valor es obligatorio.", nombre) : valor.Trim();
    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}

[Auditable]
public sealed class Solicitud : Entidad
{
    private Solicitud() { }
    public Solicitud(Cliente cliente, string? tipoServicio = null, Guid? casoEstudioId = null)
    {
        Cliente = cliente;
        ClienteId = cliente.Id;
        TipoServicio = Limpiar(tipoServicio);
        CasoEstudioId = casoEstudioId;
        Estado = EstadoSolicitud.Borrador;
        AplicarFacturacion(new DatosFacturacionEntrada(cliente.RazonSocial, cliente.Direccion, cliente.Identificacion, cliente.Telefono, cliente.Celular, cliente.Email));
    }
    public Guid ClienteId { get; private set; }
    public Cliente Cliente { get; private set; } = null!;
    public string NumeroOrden { get; private set; } = null!;
    public int AnioOrden { get; private set; }
    public int SecuenciaOrden { get; private set; }
    public EstadoSolicitud Estado { get; private set; }
    public string? TipoServicio { get; private set; }
    public Guid? CasoEstudioId { get; private set; }
    public string? FacturacionRazonSocial { get; private set; }
    public string? FacturacionDireccion { get; private set; }
    public string? FacturacionIdentificacion { get; private set; }
    public string? FacturacionTelefono { get; private set; }
    public string? FacturacionCelular { get; private set; }
    public string? FacturacionEmail { get; private set; }
    public string? InformeRazonSocial { get; private set; }
    public string? InformeDireccion { get; private set; }
    public string? InformeDestinatario { get; private set; }
    public string? InformeIdentificacion { get; private set; }
    public string? InformeTelefono { get; private set; }
    public string? InformeEmail { get; private set; }
    public string? NumeroOfertaServicios { get; private set; }
    public FormaEntregaInforme? FormaEntregaInforme { get; private set; }
    public string? EntregadoPor { get; private set; }
    public string? RecibidoPor { get; private set; }
    public DateOnly? FechaEnvio { get; private set; }
    public DateOnly? FechaRecepcion { get; private set; }
    public ICollection<Muestra> Muestras { get; } = [];
    public ICollection<SolicitudAnalisis> AnalisisSolicitados { get; } = [];
    public ICollection<RevisionSolicitudCliente> RevisionesCliente { get; } = [];
    public void AsignarNumero(int anio, int secuencia, string numero) { if (!string.IsNullOrWhiteSpace(NumeroOrden)) throw new InvalidOperationException("El número de orden es inmutable."); AnioOrden = anio; SecuenciaOrden = secuencia; NumeroOrden = numero; }
    public void Actualizar(
        string? tipoServicio,
        Guid? casoEstudioId,
        IEnumerable<MuestraEntrada>? muestras,
        IEnumerable<Guid>? analisis,
        DatosFacturacionEntrada? facturacion = null,
        DatosInformeEntrada? datosInforme = null,
        EntregaSolicitudEntrada? entrega = null,
        string? numeroOfertaServicios = null)
    {
        if (Estado is not (EstadoSolicitud.Borrador or EstadoSolicitud.Incompleta or EstadoSolicitud.Completa or EstadoSolicitud.CorreccionSolicitada))
            throw new InvalidOperationException("La solicitud no admite edición en su estado actual.");
        if (tipoServicio is not null) TipoServicio = Limpiar(tipoServicio);
        CasoEstudioId = casoEstudioId;
        if (facturacion is not null) AplicarFacturacion(facturacion);
        if (datosInforme is not null) AplicarDatosInforme(datosInforme);
        if (entrega is not null) AplicarEntrega(entrega);
        if (numeroOfertaServicios is not null) NumeroOfertaServicios = Limpiar(numeroOfertaServicios);
        if (muestras is not null)
        {
            var entradas = muestras.ToList();
            var idsConservados = entradas.Where(x => x.Id.HasValue).Select(x => x.Id!.Value).ToHashSet();
            foreach (var eliminada in Muestras.Where(x => !idsConservados.Contains(x.Id)).ToList()) Muestras.Remove(eliminada);
            foreach (var entrada in entradas)
            {
                if (entrada.Id is { } id)
                {
                    var existente = Muestras.SingleOrDefault(x => x.Id == id)
                        ?? throw new ArgumentException("La muestra indicada no pertenece a la solicitud.", nameof(muestras));
                    existente.Actualizar(entrada);
                }
                else Muestras.Add(new Muestra(Id, entrada));
            }
        }
        if (analisis is not null) { AnalisisSolicitados.Clear(); foreach (var id in analisis.Distinct()) AnalisisSolicitados.Add(new SolicitudAnalisis(Id, id)); }
        Estado = EstadoSolicitud.Incompleta;
    }
    public IReadOnlyList<string> Faltantes()
    {
        var faltantes = new List<string>();
        if (string.IsNullOrWhiteSpace(FacturacionRazonSocial)) faltantes.Add("cliente.razonSocial");
        if (Muestras.Count == 0) faltantes.Add("muestras");
        foreach (var muestra in Muestras)
        {
            var prefijo = $"muestras.{muestra.Id}";
            if (string.IsNullOrWhiteSpace(muestra.Nombre)) faltantes.Add($"{prefijo}.nombre");
            if (muestra.AplicaInformacionSanitariaNutricional)
            {
                if (string.IsNullOrWhiteSpace(muestra.TipoEmpaque)) faltantes.Add($"{prefijo}.informacionSanitariaNutricional.tipoEmpaque");
                if (string.IsNullOrWhiteSpace(muestra.TamanosPresentacion)) faltantes.Add($"{prefijo}.informacionSanitariaNutricional.tamanosPresentacion");
                if (string.IsNullOrWhiteSpace(muestra.TiempoVidaUtil)) faltantes.Add($"{prefijo}.informacionSanitariaNutricional.tiempoVidaUtil");
                if (string.IsNullOrWhiteSpace(muestra.TamanoPorcion)) faltantes.Add($"{prefijo}.informacionSanitariaNutricional.tamanoPorcion");
            }
            if (muestra.AplicaSuperficie)
            {
                if (string.IsNullOrWhiteSpace(muestra.DescripcionSuperficie)) faltantes.Add($"{prefijo}.superficie.descripcion");
                if (muestra.TipoSuperficie is null) faltantes.Add($"{prefijo}.superficie.tipo");
                if (string.IsNullOrWhiteSpace(muestra.DimensionAreaMuestreada)) faltantes.Add($"{prefijo}.superficie.dimensionAreaMuestreada");
                if (string.IsNullOrWhiteSpace(muestra.Diluciones)) faltantes.Add($"{prefijo}.superficie.diluciones");
            }
            if (muestra.AplicaValidacionDesinfectante && string.IsNullOrWhiteSpace(muestra.TiemposAccion))
                faltantes.Add($"{prefijo}.validacionDesinfectante.tiemposAccion");
        }
        if (AnalisisSolicitados.Count == 0) faltantes.Add("analisis");
        return faltantes;
    }
    public bool Validar()
    {
        if (Estado is not (EstadoSolicitud.Borrador or EstadoSolicitud.Incompleta or EstadoSolicitud.Completa or EstadoSolicitud.CorreccionSolicitada))
            throw new InvalidOperationException("La solicitud no admite validación en su estado actual.");
        var f = Faltantes();
        Estado = f.Count == 0 ? EstadoSolicitud.Completa : EstadoSolicitud.Incompleta;
        return f.Count == 0;
    }

    public void EnviarARevisionCliente()
    {
        if (Estado != EstadoSolicitud.Completa)
            throw new InvalidOperationException("Solo una solicitud completa puede enviarse al cliente para revisión.");
        Estado = EstadoSolicitud.PendienteRevisionCliente;
    }

    public void RegistrarDecisionSolicitud(DecisionSolicitudCliente decision)
    {
        if (Estado != EstadoSolicitud.PendienteRevisionCliente)
            throw new InvalidOperationException("La solicitud no está pendiente de respuesta del cliente.");
        Estado = decision switch
        {
            DecisionSolicitudCliente.Aprobar => EstadoSolicitud.SolicitudAprobada,
            DecisionSolicitudCliente.Corregir => EstadoSolicitud.CorreccionSolicitada,
            DecisionSolicitudCliente.Rechazar => EstadoSolicitud.CerradaRechazada,
            _ => throw new ArgumentOutOfRangeException(nameof(decision)),
        };
    }
    public void MarcarCotizada()
    {
        if (Estado == EstadoSolicitud.Cotizada) return;
        if (Estado is not (EstadoSolicitud.Completa or EstadoSolicitud.SolicitudAprobada))
            throw new InvalidOperationException("Solo una solicitud aprobada puede marcarse como cotizada.");
        Estado = EstadoSolicitud.Cotizada;
    }

    public void AprobarCotizacion()
    {
        if (Estado != EstadoSolicitud.Cotizada)
            throw new InvalidOperationException("Solo una solicitud cotizada puede aprobarse.");
        Estado = EstadoSolicitud.Aprobada;
    }

    public void RechazarCotizacion()
    {
        if (Estado != EstadoSolicitud.Cotizada)
            throw new InvalidOperationException("Solo una solicitud cotizada puede rechazarse.");
        Estado = EstadoSolicitud.CerradaRechazada;
    }

    public void RegistrarPago(bool pagado)
    {
        if (Estado is not (EstadoSolicitud.Aprobada or EstadoSolicitud.Pagada))
            throw new InvalidOperationException("Solo un proceso con cotización aprobada puede registrar el pago.");
        Estado = pagado ? EstadoSolicitud.Pagada : EstadoSolicitud.Aprobada;
    }

    private void AplicarFacturacion(DatosFacturacionEntrada datos)
    {
        FacturacionRazonSocial = Limpiar(datos.RazonSocial);
        FacturacionDireccion = Limpiar(datos.Direccion);
        FacturacionIdentificacion = Limpiar(datos.Identificacion);
        FacturacionTelefono = Limpiar(datos.Telefono);
        FacturacionCelular = Limpiar(datos.Celular);
        FacturacionEmail = Limpiar(datos.Email);
    }

    private void AplicarDatosInforme(DatosInformeEntrada datos)
    {
        InformeRazonSocial = Limpiar(datos.RazonSocial);
        InformeDireccion = Limpiar(datos.Direccion);
        InformeDestinatario = Limpiar(datos.Destinatario);
        InformeIdentificacion = Limpiar(datos.Identificacion);
        InformeTelefono = Limpiar(datos.Telefono);
        InformeEmail = Limpiar(datos.Email);
    }

    private void AplicarEntrega(EntregaSolicitudEntrada datos)
    {
        FormaEntregaInforme = datos.FormaInforme;
        EntregadoPor = Limpiar(datos.EntregadoPor);
        RecibidoPor = Limpiar(datos.RecibidoPor);
        FechaEnvio = datos.FechaEnvio;
        FechaRecepcion = datos.FechaRecepcion;
    }

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}

public sealed record DatosFacturacionEntrada(string? RazonSocial, string? Direccion, string? Identificacion, string? Telefono, string? Celular, string? Email);
public sealed record DatosInformeEntrada(string? RazonSocial, string? Direccion, string? Destinatario, string? Identificacion, string? Telefono, string? Email);
public sealed record EntregaSolicitudEntrada(FormaEntregaInforme? FormaInforme, string? EntregadoPor, string? RecibidoPor, DateOnly? FechaEnvio, DateOnly? FechaRecepcion);
public sealed record InformacionSanitariaNutricionalEntrada(bool Aplica = false, string? TipoEmpaque = null, string? TamanosPresentacion = null, string? TiempoVidaUtil = null, string? TamanoPorcion = null);
public sealed record SuperficieEntrada(bool Aplica = false, string? Descripcion = null, TipoSuperficie? Tipo = null, string? DimensionAreaMuestreada = null, string? Diluciones = null);
public sealed record ValidacionDesinfectanteEntrada(bool Aplica = false, string? TiemposAccion = null);
public sealed record MuestraEntrada(
    string Nombre,
    string? Matriz = null,
    string? Cantidad = null,
    string? Observaciones = null,
    Guid? Id = null,
    string? Marca = null,
    string? Lote = null,
    DateOnly? FechaElaboracion = null,
    DateOnly? FechaVencimiento = null,
    ConservacionMuestra? Conservacion = null,
    InformacionSanitariaNutricionalEntrada? InformacionSanitariaNutricional = null,
    SuperficieEntrada? Superficie = null,
    ValidacionDesinfectanteEntrada? ValidacionDesinfectante = null,
    string? Descripcion = null,
    DateTime? FechaHoraToma = null,
    string? LugarToma = null,
    string? MuestraTomadaPor = null,
    DateOnly? FechaRecepcion = null,
    DateOnly? PeriodoEnsayoInicio = null,
    DateOnly? PeriodoEnsayoFin = null,
    string? CondicionesRecepcion = null,
    string? TemperaturaRecepcion = null,
    string? ContenidoDeclarado = null,
    string? ContenidoEncontrado = null,
    string? TipoEnvase = null,
    OrganolepticosEntrada? Organolepticos = null);

public sealed record OrganolepticosEntrada(
    string? Color = null,
    string? Olor = null,
    string? Sabor = null,
    string? Textura = null,
    string? Aspecto = null,
    string? Estado = null,
    string? Apariencia = null);

[Auditable]
public sealed class Muestra : Entidad
{
    private Muestra() { }
    public Muestra(Guid solicitudId, MuestraEntrada entrada) { SolicitudId = solicitudId; Aplicar(entrada, preservarOmitidos: false); }
    public Guid SolicitudId { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string? Matriz { get; private set; }
    public string? Cantidad { get; private set; }
    public string? Observaciones { get; private set; }
    public string? Marca { get; private set; }
    public string? Lote { get; private set; }
    public DateOnly? FechaElaboracion { get; private set; }
    public DateOnly? FechaVencimiento { get; private set; }
    public ConservacionMuestra? Conservacion { get; private set; }
    public bool AplicaInformacionSanitariaNutricional { get; private set; }
    public string? TipoEmpaque { get; private set; }
    public string? TamanosPresentacion { get; private set; }
    public string? TiempoVidaUtil { get; private set; }
    public string? TamanoPorcion { get; private set; }
    public bool AplicaSuperficie { get; private set; }
    public string? DescripcionSuperficie { get; private set; }
    public TipoSuperficie? TipoSuperficie { get; private set; }
    public string? DimensionAreaMuestreada { get; private set; }
    public string? Diluciones { get; private set; }
    public bool AplicaValidacionDesinfectante { get; private set; }
    public string? TiemposAccion { get; private set; }
    public string? Descripcion { get; private set; }
    public DateTime? FechaHoraToma { get; private set; }
    public string? LugarToma { get; private set; }
    public string? MuestraTomadaPor { get; private set; }
    public DateOnly? FechaRecepcion { get; private set; }
    public DateOnly? PeriodoEnsayoInicio { get; private set; }
    public DateOnly? PeriodoEnsayoFin { get; private set; }
    public string? CondicionesRecepcion { get; private set; }
    public string? TemperaturaRecepcion { get; private set; }
    public string? ContenidoDeclarado { get; private set; }
    public string? ContenidoEncontrado { get; private set; }
    public string? TipoEnvase { get; private set; }
    public string? Color { get; private set; }
    public string? Olor { get; private set; }
    public string? Sabor { get; private set; }
    public string? Textura { get; private set; }
    public string? Aspecto { get; private set; }
    public string? EstadoOrganoleptico { get; private set; }
    public string? Apariencia { get; private set; }
    public Solicitud Solicitud { get; private set; } = null!;
    public void Actualizar(MuestraEntrada entrada) => Aplicar(entrada, preservarOmitidos: true);

    private void Aplicar(MuestraEntrada entrada, bool preservarOmitidos)
    {
        var fechaElaboracion = preservarOmitidos && entrada.FechaElaboracion is null ? FechaElaboracion : entrada.FechaElaboracion;
        var fechaVencimiento = preservarOmitidos && entrada.FechaVencimiento is null ? FechaVencimiento : entrada.FechaVencimiento;
        if (fechaElaboracion is not null && fechaVencimiento is not null && fechaElaboracion > fechaVencimiento)
            throw new ArgumentException("La fecha de elaboración no puede ser posterior al vencimiento.", nameof(entrada));
        if (entrada.PeriodoEnsayoInicio is not null && entrada.PeriodoEnsayoFin is not null && entrada.PeriodoEnsayoInicio > entrada.PeriodoEnsayoFin)
            throw new ArgumentException("El inicio del ensayo no puede ser posterior a su finalización.", nameof(entrada));
        Nombre = entrada.Nombre?.Trim() ?? "";
        Matriz = Limpiar(entrada.Matriz);
        Cantidad = Limpiar(entrada.Cantidad);
        Observaciones = Limpiar(entrada.Observaciones);
        if (!preservarOmitidos || entrada.Marca is not null) Marca = Limpiar(entrada.Marca);
        if (!preservarOmitidos || entrada.Lote is not null) Lote = Limpiar(entrada.Lote);
        if (!preservarOmitidos || entrada.FechaElaboracion is not null) FechaElaboracion = entrada.FechaElaboracion;
        if (!preservarOmitidos || entrada.FechaVencimiento is not null) FechaVencimiento = entrada.FechaVencimiento;
        if (!preservarOmitidos || entrada.Conservacion is not null) Conservacion = entrada.Conservacion;
        if (!preservarOmitidos || entrada.Descripcion is not null) Descripcion = Limpiar(entrada.Descripcion);
        if (!preservarOmitidos || entrada.FechaHoraToma is not null) FechaHoraToma = entrada.FechaHoraToma;
        if (!preservarOmitidos || entrada.LugarToma is not null) LugarToma = Limpiar(entrada.LugarToma);
        if (!preservarOmitidos || entrada.MuestraTomadaPor is not null) MuestraTomadaPor = Limpiar(entrada.MuestraTomadaPor);
        if (!preservarOmitidos || entrada.FechaRecepcion is not null) FechaRecepcion = entrada.FechaRecepcion;
        if (!preservarOmitidos || entrada.PeriodoEnsayoInicio is not null) PeriodoEnsayoInicio = entrada.PeriodoEnsayoInicio;
        if (!preservarOmitidos || entrada.PeriodoEnsayoFin is not null) PeriodoEnsayoFin = entrada.PeriodoEnsayoFin;
        if (!preservarOmitidos || entrada.CondicionesRecepcion is not null) CondicionesRecepcion = Limpiar(entrada.CondicionesRecepcion);
        if (!preservarOmitidos || entrada.TemperaturaRecepcion is not null) TemperaturaRecepcion = Limpiar(entrada.TemperaturaRecepcion);
        if (!preservarOmitidos || entrada.ContenidoDeclarado is not null) ContenidoDeclarado = Limpiar(entrada.ContenidoDeclarado);
        if (!preservarOmitidos || entrada.ContenidoEncontrado is not null) ContenidoEncontrado = Limpiar(entrada.ContenidoEncontrado);
        if (!preservarOmitidos || entrada.TipoEnvase is not null) TipoEnvase = Limpiar(entrada.TipoEnvase);
        if (entrada.Organolepticos is { } organolepticos)
        {
            if (!preservarOmitidos || organolepticos.Color is not null) Color = Limpiar(organolepticos.Color);
            if (!preservarOmitidos || organolepticos.Olor is not null) Olor = Limpiar(organolepticos.Olor);
            if (!preservarOmitidos || organolepticos.Sabor is not null) Sabor = Limpiar(organolepticos.Sabor);
            if (!preservarOmitidos || organolepticos.Textura is not null) Textura = Limpiar(organolepticos.Textura);
            if (!preservarOmitidos || organolepticos.Aspecto is not null) Aspecto = Limpiar(organolepticos.Aspecto);
            if (!preservarOmitidos || organolepticos.Estado is not null) EstadoOrganoleptico = Limpiar(organolepticos.Estado);
            if (!preservarOmitidos || organolepticos.Apariencia is not null) Apariencia = Limpiar(organolepticos.Apariencia);
        }
        var sanitaria = entrada.InformacionSanitariaNutricional;
        if (sanitaria is not null)
        {
            AplicaInformacionSanitariaNutricional = sanitaria.Aplica;
            if (!preservarOmitidos || sanitaria.TipoEmpaque is not null) TipoEmpaque = Limpiar(sanitaria.TipoEmpaque);
            if (!preservarOmitidos || sanitaria.TamanosPresentacion is not null) TamanosPresentacion = Limpiar(sanitaria.TamanosPresentacion);
            if (!preservarOmitidos || sanitaria.TiempoVidaUtil is not null) TiempoVidaUtil = Limpiar(sanitaria.TiempoVidaUtil);
            if (!preservarOmitidos || sanitaria.TamanoPorcion is not null) TamanoPorcion = Limpiar(sanitaria.TamanoPorcion);
        }
        var superficie = entrada.Superficie;
        if (superficie is not null)
        {
            AplicaSuperficie = superficie.Aplica;
            if (!preservarOmitidos || superficie.Descripcion is not null) DescripcionSuperficie = Limpiar(superficie.Descripcion);
            if (!preservarOmitidos || superficie.Tipo is not null) TipoSuperficie = superficie.Tipo;
            if (!preservarOmitidos || superficie.DimensionAreaMuestreada is not null) DimensionAreaMuestreada = Limpiar(superficie.DimensionAreaMuestreada);
            if (!preservarOmitidos || superficie.Diluciones is not null) Diluciones = Limpiar(superficie.Diluciones);
        }
        var desinfectante = entrada.ValidacionDesinfectante;
        if (desinfectante is not null)
        {
            AplicaValidacionDesinfectante = desinfectante.Aplica;
            if (!preservarOmitidos || desinfectante.TiemposAccion is not null) TiemposAccion = Limpiar(desinfectante.TiemposAccion);
        }
    }

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}

[Auditable]
public sealed class SolicitudAnalisis : Entidad
{
    private SolicitudAnalisis() { }
    public SolicitudAnalisis(Guid solicitudId, Guid analisisId, Guid? muestraId = null) { SolicitudId = solicitudId; AnalisisId = analisisId; MuestraId = muestraId; }
    public Guid SolicitudId { get; private set; }
    public Guid AnalisisId { get; private set; }
    public Guid? MuestraId { get; private set; }
    public Solicitud Solicitud { get; private set; } = null!;
}
