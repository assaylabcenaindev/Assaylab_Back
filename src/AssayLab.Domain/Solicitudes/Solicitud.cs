using System.Text.Json;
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
    public void VerificarDatosDesdeInforme(string cliente, string? direccion, DatosMuestraVerificados datos,
        bool revisarProcesoFinalizado = false)
    {
        if (Estado != EstadoSolicitud.EnInforme && !(revisarProcesoFinalizado && Estado == EstadoSolicitud.Finalizada))
            throw new InvalidOperationException("La solicitud debe estar en la etapa de informe para verificar sus datos.");
        if (Muestras.Count != 1)
            throw new InvalidOperationException("Este informe agrupa varias muestras. Corrige su trazabilidad individual en la solicitud u orden de trabajo.");
        AplicarDatosInforme(new(cliente, direccion, InformeDestinatario, InformeIdentificacion, InformeTelefono, InformeEmail));
        Muestras.Single().VerificarDatosDesdeInforme(datos);
    }
    public void VerificarContactoDesdeCotizacion(string titulo, string? destinatario, string? email, string? telefono)
    {
        if (Estado is EstadoSolicitud.Finalizada or EstadoSolicitud.CerradaRechazada)
            throw new InvalidOperationException("Un proceso cerrado no admite sincronización de contacto desde cotización.");
        AplicarDatosInforme(new(titulo, InformeDireccion, destinatario, InformeIdentificacion, telefono, email));
    }
    public void VerificarAnalisisDesdeCotizacion(IReadOnlyCollection<Guid> ids)
    {
        if (Estado is not (EstadoSolicitud.SolicitudAprobada or EstadoSolicitud.Cotizada))
            throw new InvalidOperationException("Los análisis de un proceso avanzado no se modifican desde cotización.");
        var nuevos = ids.Except(AnalisisSolicitados.Select(a => a.AnalisisId)).ToArray();
        if (nuevos.Length > 0 && Muestras.Count != 1)
            throw new InvalidOperationException("Asigna los productos nuevos a su muestra en la solicitud antes de cotizar un proceso con varias muestras.");
        foreach (var anterior in AnalisisSolicitados.Where(a => !ids.Contains(a.AnalisisId)).ToArray())
            AnalisisSolicitados.Remove(anterior);
        foreach (var id in nuevos) AnalisisSolicitados.Add(new SolicitudAnalisis(Id, id, Muestras.Single().Id));
    }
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
            var muestrasActualizadas = new List<(MuestraEntrada Entrada, Muestra Muestra)>();
            var idsConservados = entradas.Where(x => x.Id.HasValue).Select(x => x.Id!.Value).ToHashSet();
            foreach (var analisisEliminado in AnalisisSolicitados
                         .Where(x => x.MuestraId is { } muestraId && !idsConservados.Contains(muestraId)).ToList())
                AnalisisSolicitados.Remove(analisisEliminado);
            foreach (var eliminada in Muestras.Where(x => !idsConservados.Contains(x.Id)).ToList()) Muestras.Remove(eliminada);
            foreach (var entrada in entradas)
            {
                if (entrada.Id is { } id)
                {
                    var existente = Muestras.SingleOrDefault(x => x.Id == id)
                        ?? throw new ArgumentException("La muestra indicada no pertenece a la solicitud.", nameof(muestras));
                    existente.Actualizar(entrada);
                    muestrasActualizadas.Add((entrada, existente));
                }
                else
                {
                    var nueva = new Muestra(Id, entrada);
                    Muestras.Add(nueva);
                    muestrasActualizadas.Add((entrada, nueva));
                }
            }

            if (entradas.Any(x => x.AnalisisIds is not null || x.SeccionesAnalisis is not null))
            {
                AnalisisSolicitados.Clear();
                foreach (var (entrada, muestra) in muestrasActualizadas)
                {
                    var grupos = entrada.SeccionesAnalisis ?? [];
                    var asignados = new HashSet<Guid>();
                    for (var orden = 0; orden < grupos.Count; orden++)
                    {
                        var grupo = grupos[orden];
                        if (string.IsNullOrWhiteSpace(grupo.Nombre) || grupo.Nombre.Trim().Length > 120)
                            throw new ArgumentException("El título de la sección debe tener entre 1 y 120 caracteres.", nameof(muestras));
                        foreach (var analisisId in grupo.AnalisisIds.Distinct())
                        {
                            if (!asignados.Add(analisisId))
                                throw new ArgumentException("Un análisis solo puede estar en una sección por muestra.", nameof(muestras));
                            AnalisisSolicitados.Add(new SolicitudAnalisis(Id, analisisId, muestra.Id, grupo.Nombre.Trim(), orden));
                        }
                    }
                    foreach (var analisisId in (entrada.AnalisisIds ?? []).Distinct())
                        if (asignados.Add(analisisId))
                            AnalisisSolicitados.Add(new SolicitudAnalisis(Id, analisisId, muestra.Id));
                }
            }
        }
        if (muestras?.Any(x => x.AnalisisIds is not null || x.SeccionesAnalisis is not null) != true && analisis is not null)
        {
            AnalisisSolicitados.Clear();
            foreach (var id in analisis.Distinct()) AnalisisSolicitados.Add(new SolicitudAnalisis(Id, id));
        }
        Estado = EstadoSolicitud.Incompleta;
    }
    public IReadOnlyList<string> Faltantes()
    {
        var faltantes = new List<string>();
        if (string.IsNullOrWhiteSpace(FacturacionRazonSocial)) faltantes.Add("cliente.razonSocial");
        if (string.IsNullOrWhiteSpace(FacturacionIdentificacion)) faltantes.Add("cliente.identificacion");
        if (string.IsNullOrWhiteSpace(FacturacionEmail)) faltantes.Add("cliente.email");
        if (string.IsNullOrWhiteSpace(FacturacionDireccion)) faltantes.Add("cliente.direccion");
        if (string.IsNullOrWhiteSpace(InformeRazonSocial)) faltantes.Add("datosInforme.razonSocial");
        if (string.IsNullOrWhiteSpace(InformeDestinatario)) faltantes.Add("datosInforme.destinatario");
        if (string.IsNullOrWhiteSpace(InformeIdentificacion)) faltantes.Add("datosInforme.identificacion");
        if (string.IsNullOrWhiteSpace(InformeEmail)) faltantes.Add("datosInforme.email");
        if (string.IsNullOrWhiteSpace(InformeDireccion)) faltantes.Add("datosInforme.direccion");
        // El alcance lo definen los análisis seleccionados; no se solicita un tipo general.
        if (FormaEntregaInforme is null) faltantes.Add("entrega.formaInforme");
        if (Muestras.Count == 0) faltantes.Add("muestras");
        foreach (var muestra in Muestras)
        {
            var prefijo = $"muestras.{muestra.Id}";
            // La matriz validada permite completar identificación y descripción en OT.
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
        var analisisGlobales = AnalisisSolicitados.Any(x => x.MuestraId is null);
        if (AnalisisSolicitados.Count == 0) faltantes.Add("analisis");
        else if (!analisisGlobales)
        {
            foreach (var muestra in Muestras.Where(m => !AnalisisSolicitados.Any(a => a.MuestraId == m.Id)))
                faltantes.Add($"muestras.{muestra.Id}.analisis");
        }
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

    public void ActualizarTrazabilidad(IEnumerable<MuestraTrazabilidadEntrada> entradas)
    {
        if (Estado is not (EstadoSolicitud.SolicitudAprobada or EstadoSolicitud.Cotizada
            or EstadoSolicitud.Aprobada or EstadoSolicitud.Pagada or EstadoSolicitud.EnAnalisis
            or EstadoSolicitud.EnInforme))
            throw new InvalidOperationException("La trazabilidad operativa se completa después de que el cliente aprueba la solicitud y antes de finalizar el informe.");
        foreach (var entrada in entradas)
        {
            var muestra = Muestras.SingleOrDefault(x => x.Id == entrada.MuestraId)
                ?? throw new ArgumentException("La muestra indicada no pertenece a la solicitud.", nameof(entradas));
            muestra.ActualizarTrazabilidad(entrada);
        }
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

    public void IniciarAnalisis()
    {
        if (Estado == EstadoSolicitud.EnAnalisis) return;
        if (Estado != EstadoSolicitud.Pagada)
            throw new InvalidOperationException("El análisis solo puede iniciar después de confirmar el pago.");
        Estado = EstadoSolicitud.EnAnalisis;
    }

    public void EnviarAInforme()
    {
        if (Estado == EstadoSolicitud.EnInforme) return;
        if (Estado is not (EstadoSolicitud.Pagada or EstadoSolicitud.EnAnalisis))
            throw new InvalidOperationException("El proceso no está listo para revisión del informe.");
        Estado = EstadoSolicitud.EnInforme;
    }

    public void Finalizar()
    {
        if (Estado == EstadoSolicitud.Finalizada) return;
        if (Estado != EstadoSolicitud.EnInforme)
            throw new InvalidOperationException("Solo un proceso en informe puede finalizarse.");
        Estado = EstadoSolicitud.Finalizada;
    }

    /// <summary>
    /// Devuelve un proceso finalizado al estado de informe cuando el informe
    /// emitido se reabre para corregir datos o anexos.
    /// </summary>
    public void ReabrirParaInforme()
    {
        if (Estado == EstadoSolicitud.EnInforme) return;
        if (Estado != EstadoSolicitud.Finalizada)
            throw new InvalidOperationException("Solo un proceso finalizado puede volver a informe.");
        Estado = EstadoSolicitud.EnInforme;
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
    OrganolepticosEntrada? Organolepticos = null,
    IReadOnlyList<Guid>? AnalisisIds = null,
    IReadOnlyList<SeccionAnalisisEntrada>? SeccionesAnalisis = null,
    DatosDocumentalesMuestra? DatosDocumentales = null);

public sealed record SeccionAnalisisEntrada(string Nombre, IReadOnlyList<Guid> AnalisisIds);

public sealed record OrganolepticosEntrada(
    string? Color = null,
    string? Olor = null,
    string? Sabor = null,
    string? Textura = null,
    string? Aspecto = null,
    string? Estado = null,
    string? Apariencia = null,
    IReadOnlyList<OrganolepticoAdicional>? Otros = null);

public sealed record OrganolepticoAdicional(string Parametro, string Resultado);

public sealed record MuestraTrazabilidadEntrada(
    Guid MuestraId,
    DateOnly? FechaRecepcion = null,
    DateOnly? PeriodoEnsayoInicio = null,
    DateOnly? PeriodoEnsayoFin = null,
    string? CondicionesRecepcion = null,
    string? TemperaturaRecepcion = null,
    string? ContenidoEncontrado = null,
    string? TipoEnvase = null,
    OrganolepticosEntrada? Organolepticos = null,
    bool ConfirmarRecepcion = false,
    string? Descripcion = null,
    string? Lote = null,
    DateOnly? FechaElaboracion = null,
    DateOnly? FechaVencimiento = null,
    DateTime? FechaHoraToma = null,
    string? LugarToma = null,
    string? MuestraTomadaPor = null,
    string? ContenidoDeclarado = null,
    DatosDocumentalesMuestra? DatosDocumentales = null,
    string? Matriz = null);

[Auditable]
public sealed partial class Muestra : Entidad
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
    public string? OtrosOrganolepticosJson { get; private set; }
    public IReadOnlyList<OrganolepticoAdicional> OtrosOrganolepticos =>
        OtrosOrganolepticosJson is null ? [] : JsonSerializer.Deserialize<OrganolepticoAdicional[]>(OtrosOrganolepticosJson) ?? [];
    public Solicitud Solicitud { get; private set; } = null!;
    public void Actualizar(MuestraEntrada entrada) => Aplicar(entrada, preservarOmitidos: true);

    public void ActualizarTrazabilidad(MuestraTrazabilidadEntrada entrada)
    {
        if (entrada.Matriz is not null) Matriz = Limpiar(entrada.Matriz);
        var inicio = entrada.PeriodoEnsayoInicio ?? PeriodoEnsayoInicio;
        var fin = entrada.PeriodoEnsayoFin ?? PeriodoEnsayoFin;
        if (inicio is not null && fin is not null && inicio > fin)
            throw new ArgumentException("El inicio del ensayo no puede ser posterior a su finalización.", nameof(entrada));
        var elaboracion = entrada.FechaElaboracion ?? FechaElaboracion;
        var vencimiento = entrada.FechaVencimiento ?? FechaVencimiento;
        if (elaboracion is not null && vencimiento is not null && elaboracion > vencimiento)
            throw new ArgumentException("La fecha de elaboración no puede ser posterior al vencimiento.", nameof(entrada));
        if (entrada.Descripcion is not null) Descripcion = Limpiar(entrada.Descripcion);
        if (entrada.Lote is not null) Lote = Limpiar(entrada.Lote);
        if (entrada.FechaElaboracion is not null) FechaElaboracion = entrada.FechaElaboracion;
        if (entrada.FechaVencimiento is not null) FechaVencimiento = entrada.FechaVencimiento;
        if (entrada.FechaHoraToma is not null) FechaHoraToma = entrada.FechaHoraToma;
        if (entrada.LugarToma is not null) LugarToma = Limpiar(entrada.LugarToma);
        if (entrada.MuestraTomadaPor is not null) MuestraTomadaPor = Limpiar(entrada.MuestraTomadaPor);
        if (entrada.ContenidoDeclarado is not null) ContenidoDeclarado = Limpiar(entrada.ContenidoDeclarado);
        if (entrada.FechaRecepcion is not null) FechaRecepcion = entrada.FechaRecepcion;
        if (entrada.PeriodoEnsayoInicio is not null) PeriodoEnsayoInicio = entrada.PeriodoEnsayoInicio;
        if (entrada.PeriodoEnsayoFin is not null) PeriodoEnsayoFin = entrada.PeriodoEnsayoFin;
        if (entrada.CondicionesRecepcion is not null) CondicionesRecepcion = Limpiar(entrada.CondicionesRecepcion);
        if (entrada.TemperaturaRecepcion is not null) TemperaturaRecepcion = Limpiar(entrada.TemperaturaRecepcion);
        if (entrada.ContenidoEncontrado is not null) ContenidoEncontrado = Limpiar(entrada.ContenidoEncontrado);
        if (entrada.TipoEnvase is not null) TipoEnvase = Limpiar(entrada.TipoEnvase);
        if (entrada.Organolepticos is { } organolepticos)
        {
            AplicarOtrosOrganolepticos(organolepticos);
            if (organolepticos.Color is not null) Color = Limpiar(organolepticos.Color);
            if (organolepticos.Olor is not null) Olor = Limpiar(organolepticos.Olor);
            if (organolepticos.Sabor is not null) Sabor = Limpiar(organolepticos.Sabor);
            if (organolepticos.Textura is not null) Textura = Limpiar(organolepticos.Textura);
            if (organolepticos.Aspecto is not null) Aspecto = Limpiar(organolepticos.Aspecto);
            if (organolepticos.Estado is not null) EstadoOrganoleptico = Limpiar(organolepticos.Estado);
            if (organolepticos.Apariencia is not null) Apariencia = Limpiar(organolepticos.Apariencia);
        }
        AplicarDatosDocumentales(entrada.DatosDocumentales, entrada.FechaElaboracion, entrada.FechaVencimiento,
            entrada.FechaRecepcion, entrada.FechaHoraToma, entrada.PeriodoEnsayoInicio, entrada.PeriodoEnsayoFin);
    }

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
            AplicarOtrosOrganolepticos(organolepticos);
            if (!preservarOmitidos || organolepticos.Color is not null) Color = Limpiar(organolepticos.Color);
            if (!preservarOmitidos || organolepticos.Olor is not null) Olor = Limpiar(organolepticos.Olor);
            if (!preservarOmitidos || organolepticos.Sabor is not null) Sabor = Limpiar(organolepticos.Sabor);
            if (!preservarOmitidos || organolepticos.Textura is not null) Textura = Limpiar(organolepticos.Textura);
            if (!preservarOmitidos || organolepticos.Aspecto is not null) Aspecto = Limpiar(organolepticos.Aspecto);
            if (!preservarOmitidos || organolepticos.Estado is not null) EstadoOrganoleptico = Limpiar(organolepticos.Estado);
            if (!preservarOmitidos || organolepticos.Apariencia is not null) Apariencia = Limpiar(organolepticos.Apariencia);
        }
        AplicarDatosDocumentales(entrada.DatosDocumentales, entrada.FechaElaboracion, entrada.FechaVencimiento,
            entrada.FechaRecepcion, entrada.FechaHoraToma, entrada.PeriodoEnsayoInicio, entrada.PeriodoEnsayoFin);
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

    private void AplicarOtrosOrganolepticos(OrganolepticosEntrada entrada)
    {
        var otros = entrada.Otros ?? OtrosOrganolepticos;
        if (otros.Count > 30 || otros.Any(f => f is null || string.IsNullOrWhiteSpace(f.Parametro)
            || f.Parametro.Trim().Length > 100 || f.Resultado is null || f.Resultado.Trim().Length > 200))
            throw new ArgumentException("Completa los parámetros organolépticos (nombre hasta 100 caracteres y resultado hasta 200).");
        var nombres = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (otros.Any(f => !nombres.Add(f.Parametro.Trim())))
            throw new ArgumentException("No se pueden repetir parámetros organolépticos.");
        var conocidos = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["Color"] = entrada.Color ?? Color,
            ["Olor"] = entrada.Olor ?? Olor,
            ["Sabor"] = entrada.Sabor ?? Sabor,
            ["Textura"] = entrada.Textura ?? Textura,
            ["Aspecto"] = entrada.Aspecto ?? Aspecto,
            ["Estado"] = entrada.Estado ?? EstadoOrganoleptico,
            ["Apariencia"] = entrada.Apariencia ?? Apariencia,
        };
        if (otros.Any(f => conocidos.TryGetValue(f.Parametro.Trim(), out var valor)
            && !string.IsNullOrWhiteSpace(valor)))
            throw new ArgumentException("No se pueden repetir parámetros organolépticos.");
        if (otros.Count + conocidos.Values.Count(v => !string.IsNullOrWhiteSpace(v)) > 30)
            throw new ArgumentException("Solo se permiten hasta 30 características organolépticas por muestra.");
        if (entrada.Otros is not null)
            OtrosOrganolepticosJson = JsonSerializer.Serialize(otros.Select(f => new OrganolepticoAdicional(
                f.Parametro.Trim(), f.Resultado.Trim())));
    }

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}

[Auditable]
public sealed class SolicitudAnalisis : Entidad
{
    private SolicitudAnalisis() { }
    public SolicitudAnalisis(Guid solicitudId, Guid analisisId, Guid? muestraId = null, string? seccion = null, int ordenSeccion = 0) { SolicitudId = solicitudId; AnalisisId = analisisId; MuestraId = muestraId; Seccion = seccion; OrdenSeccion = ordenSeccion; }
    public Guid SolicitudId { get; private set; }
    public Guid AnalisisId { get; private set; }
    public Guid? MuestraId { get; private set; }
    public string? Seccion { get; private set; }
    public int OrdenSeccion { get; private set; }
    public Solicitud Solicitud { get; private set; } = null!;
}
