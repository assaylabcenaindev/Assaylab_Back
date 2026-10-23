namespace AssayLab.Infrastructure.Identidad;

public static class Permisos
{
    public const string GestionarUsuarios = "USUARIOS_GESTIONAR";
    public const string ConsultarAuditoria = "AUDITORIA_CONSULTAR";
    public const string PortalPropio = "PORTAL_PROPIO";
    public const string CatalogoGestionar = "CATALOGO_GESTIONAR";
    public const string PreciosGestionar = "PRECIOS_GESTIONAR";
    public const string FormulasGestionar = "FORMULAS_GESTIONAR";
    public const string SolicitudRegistrar = "SOLICITUD_REGISTRAR";
    public const string SolicitudEditar = "SOLICITUD_EDITAR";
    public const string SolicitudConsultar = "SOLICITUD_CONSULTAR";
    public const string CotizacionEmitir = "COTIZACION_EMITIR";
    public const string CotizacionReenviar = "COTIZACION_REENVIAR";
    public const string ProcesosConsultar = "PROCESOS_CONSULTAR";
    public const string PagoRegistrar = "PAGO_REGISTRAR";
    public const string OtBandeja = "OT_BANDEJA";
    public const string ResultadoRegistrar = "RESULTADO_REGISTRAR";
    public const string ResultadoCorregir = "RESULTADO_CORREGIR";
    public const string OtCerrar = "OT_CERRAR";
    public const string CorreosReintentar = "CORREOS_REINTENTAR";
    public const string PlantillasGestionar = "PLANTILLAS_GESTIONAR";
    public const string DocumentosReferenciaGestionar = "DOCUMENTOS_REFERENCIA_GESTIONAR";

    public static readonly string[] Todos =
    [
        GestionarUsuarios, CatalogoGestionar, PreciosGestionar, FormulasGestionar,
        PlantillasGestionar, DocumentosReferenciaGestionar, SolicitudRegistrar, SolicitudEditar, CotizacionEmitir, CorreosReintentar,
        CotizacionReenviar, ProcesosConsultar, PagoRegistrar, OtBandeja, "OT_TOMAR",
        ResultadoRegistrar, ResultadoCorregir, OtCerrar, "INFORME_REVISAR",
        "INFORME_AUTORIZAR", "INFORME_FIRMAR", "VISTA_PREVIA_ENVIAR", ConsultarAuditoria,
        "NOTIFICACIONES_VER", PortalPropio,
    ];

    public static readonly IReadOnlyDictionary<string, string[]> Roles = new Dictionary<string, string[]>
    {
        ["ADMIN"] = Todos,
        ["DIRECCION_TECNICA"] = Todos,
        ["SECRETARIA"] = [SolicitudRegistrar, SolicitudEditar, CotizacionEmitir, CorreosReintentar, CotizacionReenviar, ProcesosConsultar, PagoRegistrar, "VISTA_PREVIA_ENVIAR", "NOTIFICACIONES_VER"],
        ["ANALISTA"] = [OtBandeja, "OT_TOMAR", ResultadoRegistrar, ResultadoCorregir, OtCerrar, "NOTIFICACIONES_VER"],
        ["AUDITOR"] = [ConsultarAuditoria, ProcesosConsultar],
        ["CLIENTE"] = [PortalPropio],
    };
}
