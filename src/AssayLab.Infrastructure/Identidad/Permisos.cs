namespace AssayLab.Infrastructure.Identidad;

public static class Permisos
{
    public const string GestionarUsuarios = "USUARIOS_GESTIONAR";
    public const string ConsultarAuditoria = "AUDITORIA_CONSULTAR";
    public const string PortalPropio = "PORTAL_PROPIO";

    public static readonly string[] Todos =
    [
        GestionarUsuarios, "CATALOGO_GESTIONAR", "PRECIOS_GESTIONAR", "FORMULAS_GESTIONAR",
        "PLANTILLAS_GESTIONAR", "SOLICITUD_REGISTRAR", "SOLICITUD_EDITAR", "COTIZACION_EMITIR",
        "COTIZACION_REENVIAR", "PROCESOS_CONSULTAR", "PAGO_REGISTRAR", "OT_BANDEJA", "OT_TOMAR",
        "RESULTADO_REGISTRAR", "RESULTADO_CORREGIR", "OT_CERRAR", "INFORME_REVISAR",
        "INFORME_AUTORIZAR", "INFORME_FIRMAR", "VISTA_PREVIA_ENVIAR", ConsultarAuditoria,
        "NOTIFICACIONES_VER", PortalPropio,
    ];

    public static readonly IReadOnlyDictionary<string, string[]> Roles = new Dictionary<string, string[]>
    {
        ["ADMIN"] = Todos,
        ["DIRECCION_TECNICA"] = Todos,
        ["SECRETARIA"] = ["SOLICITUD_REGISTRAR", "SOLICITUD_EDITAR", "COTIZACION_EMITIR", "COTIZACION_REENVIAR", "PROCESOS_CONSULTAR", "PAGO_REGISTRAR", "VISTA_PREVIA_ENVIAR", "NOTIFICACIONES_VER"],
        ["ANALISTA"] = ["OT_BANDEJA", "OT_TOMAR", "RESULTADO_REGISTRAR", "RESULTADO_CORREGIR", "OT_CERRAR", "NOTIFICACIONES_VER"],
        ["AUDITOR"] = [ConsultarAuditoria, "PROCESOS_CONSULTAR"],
        ["CLIENTE"] = [PortalPropio],
    };
}
