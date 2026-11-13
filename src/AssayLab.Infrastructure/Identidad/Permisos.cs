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
    public const string MuestraTrazabilidadEditar = "MUESTRA_TRAZABILIDAD_EDITAR";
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
    public const string InformeRevisar = "INFORME_REVISAR";
    public const string InformeAutorizar = "INFORME_AUTORIZAR";
    public const string InformeFirmar = "INFORME_FIRMAR";
    public const string VistaPreviaEnviar = "VISTA_PREVIA_ENVIAR";

    public static readonly string[] Todos =
    [
        GestionarUsuarios, CatalogoGestionar, PreciosGestionar, FormulasGestionar,
        PlantillasGestionar, DocumentosReferenciaGestionar, SolicitudRegistrar, SolicitudEditar, MuestraTrazabilidadEditar, CotizacionEmitir, CorreosReintentar,
        CotizacionReenviar, ProcesosConsultar, PagoRegistrar, OtBandeja, "OT_TOMAR",
        ResultadoRegistrar, ResultadoCorregir, OtCerrar, InformeRevisar,
        InformeAutorizar, InformeFirmar, VistaPreviaEnviar, ConsultarAuditoria,
        "NOTIFICACIONES_VER", PortalPropio,
    ];

    public static readonly IReadOnlyDictionary<string, string[]> Roles = new Dictionary<string, string[]>
    {
        ["ADMIN"] = Todos.Except([InformeAutorizar, InformeFirmar], StringComparer.Ordinal).ToArray(),
        ["DIRECCION_TECNICA"] = Todos,
        ["SECRETARIA"] = [SolicitudRegistrar, SolicitudEditar, MuestraTrazabilidadEditar, CotizacionEmitir, CorreosReintentar, CotizacionReenviar, ProcesosConsultar, PagoRegistrar, VistaPreviaEnviar, "NOTIFICACIONES_VER"],
        ["ANALISTA"] = [MuestraTrazabilidadEditar, OtBandeja, "OT_TOMAR", ResultadoRegistrar, OtCerrar, "NOTIFICACIONES_VER"],
        ["AUDITOR"] = [ConsultarAuditoria, ProcesosConsultar],
        ["CLIENTE"] = [PortalPropio],
    };

    public static readonly IReadOnlyDictionary<string, InformacionRol> InformacionRoles =
        new Dictionary<string, InformacionRol>
        {
            ["ADMIN"] = new(
                "Administrador",
                "Administra la plataforma y sus configuraciones sin sustituir la responsabilidad técnica del laboratorio.",
                ["Gestionar usuarios y accesos", "Administrar catálogo, precios y fórmulas", "Gestionar solicitudes, cotizaciones, pagos y órdenes", "Revisar informes y consultar toda la auditoría"],
                ["No puede registrar ni aplicar firma o sello institucional", "No puede autorizar el informe final en nombre de Dirección Técnica"]),
            ["DIRECCION_TECNICA"] = new(
                "Dirección Técnica",
                "Responsable técnico y gerencial con acceso integral y responsabilidad exclusiva sobre la aprobación institucional.",
                ["Revisar y autorizar informes finales", "Registrar y aplicar su propia firma y sello", "Administrar configuraciones técnicas y usuarios", "Consultar la trazabilidad completa; todas sus acciones quedan auditadas"],
                ["No puede utilizar la firma o el sello de otra persona", "No puede alterar documentos finales ya emitidos; debe anular y versionar"]),
            ["SECRETARIA"] = new(
                "Secretaría",
                "Opera el flujo comercial y de atención al cliente sin intervenir en resultados técnicos.",
                ["Crear y corregir solicitudes", "Registrar la recepción física y trazabilidad de las muestras", "Preparar, emitir y reenviar cotizaciones", "Registrar pagos y consultar procesos", "Enviar vistas previas autorizadas para revisión"],
                ["No administra usuarios, catálogo, precios ni fórmulas", "No registra resultados ni firma, sella o autoriza informes", "No consulta la auditoría general"]),
            ["ANALISTA"] = new(
                "Analista",
                "Ejecuta el trabajo de laboratorio asignado y registra resultados con trazabilidad.",
                ["Consultar y tomar órdenes de trabajo", "Completar la trazabilidad técnica de las muestras", "Registrar resultados y consultar los análisis completados", "Corregir con motivo los resultados que completó personalmente", "Completar análisis y cerrar técnicamente la orden", "Ver notificaciones relacionadas con sus órdenes"],
                ["No corrige los resultados completados por otros analistas; esa acción corresponde a Administración o Dirección Técnica", "No ve precios ni administra cotizaciones", "No administra usuarios o fórmulas", "No firma, sella, autoriza informes ni consulta auditoría general"]),
            ["AUDITOR"] = new(
                "Auditor",
                "Perfil independiente de solo lectura para supervisar procesos y trazabilidad.",
                ["Consultar el historial de auditoría", "Filtrar, revisar antes/después y exportar evidencia", "Consultar el estado de procesos"],
                ["No crea, modifica, aprueba ni elimina información", "No accede a firmas, sellos ni operaciones administrativas"]),
            ["CLIENTE"] = new(
                "Cliente",
                "Accede únicamente a su portal y a la información vinculada con su cuenta.",
                ["Revisar sus solicitudes y cotizaciones", "Responder decisiones solicitadas", "Consultar y descargar sus informes finales"],
                ["No accede a módulos internos", "No puede ver procesos, precios, resultados o auditoría de otros clientes"]),
        };
}

public sealed record InformacionRol(string Nombre, string Proposito, string[] Puede, string[] NoPuede);
