using System.Linq.Expressions;
using System.Text.RegularExpressions;
using AssayLab.Infrastructure.Auditoria;

namespace AssayLab.Api.Auditoria;

public sealed record ModuloAuditoria(string Codigo, string Nombre, string[] Entidades);
public sealed record OperacionAuditoria(string Codigo, string Nombre, Expression<Func<AuditoriaEvento, bool>> Predicado);

public static class CatalogoAuditoria
{
    public static readonly ModuloAuditoria[] Modulos =
    [
        new("accesos", "Sesiones y accesos", ["Identidad", "TokenActualizacion", "TokenRecuperacionClave"]),
        new("usuarios", "Usuarios", ["Usuario", "UsuarioAssayLab"]),
        new("roles", "Roles y permisos", ["Rol", "RolAssayLab", "PermisoRol"]),
        new("clientes", "Clientes", ["Cliente"]),
        new("solicitudes", "Solicitudes y muestras", ["Solicitud", "SecuenciaOrden", "Muestra", "SolicitudAnalisis", "RevisionSolicitudCliente"]),
        new("cotizaciones", "Cotizaciones", ["Cotizacion", "CotizacionLinea", "RespuestaCotizacionCliente"]),
        new("pagos", "Pagos", ["RegistroPago"]),
        new("ordenes", "Órdenes y asignaciones", ["OrdenTrabajo", "OrdenTrabajoAnalisis", "AsignacionOrdenTrabajo"]),
        new("resultados", "Resultados y mediciones", ["ResultadoAnalisis", "ResultadoCampo"]),
        new("correcciones", "Correcciones de resultados", ["CorreccionResultado"]),
        new("informes", "Informes y revisión", ["InformeResultados", "RevisionInforme"]),
        new("historicos", "Informes históricos", ["InformeHistorico", "RevisionInformeHistorico"]),
        new("firmas", "Firma y sello", ["FirmaUsuario", "SelloUsuario"]),
        new("documentos", "Documentos y plantillas", ["ArchivoDocumento", "DocumentoReferencia", "PlantillaDocumento"]),
        new("catalogo", "Catálogo de análisis", ["CasoEstudio", "Analisis", "CasoEstudioAnalisis"]),
        new("precios", "Listas de precios", ["ListaPrecio", "PrecioAnalisis"]),
        new("formulas", "Fórmulas y variantes", ["FormulaVersion", "FormulaVariable", "FormulaConstante", "FormulaDependencia", "FormulaCalculoDerivado", "CasoPruebaFormula"]),
        new("correos", "Correos", ["CorreoSalida"]),
        new("notificaciones", "Notificaciones", ["Notificacion", "NotificacionInterna", "NotificacionDestinatario"]),
        new("portal", "Portal y cuentas de cliente", ["CuentaPortal", "CuentaPortalCliente", "TokenActivacionPortal"]),
        new("sistema", "Otros eventos del sistema", []),
    ];

    public static readonly string[] AccionesCambio = ["CREACION", "MODIFICACION", "ELIMINACION"];
    public static readonly OperacionAuditoria[] Operaciones =
    [
        new("creacion", "Creaciones y registros", x => x.Accion == "CREACION" || x.Accion.EndsWith("_CREADO")
            || x.Accion.EndsWith("_CREADA") || x.Accion.EndsWith("_REGISTRADO") || x.Accion.EndsWith("_REGISTRADA")
            || x.Accion.EndsWith("_GENERADA") || x.Accion.EndsWith("_GENERADO")),
        new("modificacion", "Ediciones, modificaciones y correcciones", x => x.Accion == "MODIFICACION"
            || x.Accion.Contains("ACTUALIZAD") || x.Accion.Contains("CORREGID") || x.Accion.Contains("CORRECCION")
            || x.Accion.Contains("EDITAD") || x.Accion.Contains("CAMBIAD") || x.Accion.Contains("DESHABILITAD")
            || x.Accion == "CAMBIO_CLAVE"),
        new("eliminacion", "Eliminaciones", x => x.Accion == "ELIMINACION" || x.Accion.Contains("ELIMINAD") || x.Accion.Contains("BORRAD")),
        new("decision", "Aprobaciones y autorizaciones", x => x.Accion.Contains("AUTORIZAD") || x.Accion.Contains("APROBAD")
            || x.Accion.Contains("RECHAZAD") || x.Accion.Contains("ACEPTAD") || x.Accion.Contains("ANULAD")),
        new("emision", "Emisiones y firma", x => x.Accion == "EMISION" || x.Accion.Contains("EMITID")
            || x.Accion.Contains("FIRMAD") || x.Accion.Contains("SELLAD")),
        new("envio", "Envíos y reenvíos", x => x.Accion.Contains("ENVIAD") || x.Accion.Contains("REENVIAD") || x.Accion.Contains("REINTENT")),
        new("descarga", "Descargas y exportaciones", x => x.Accion.Contains("DESCARG") || x.Accion.Contains("EXPORT")),
        new("consulta", "Consultas y verificaciones", x => x.Accion.Contains("CONSULT") || x.Accion.Contains("VERIFIC")),
        new("acceso", "Inicio, renovación y cierre de sesión", x => x.Accion.StartsWith("LOGIN") || x.Accion.StartsWith("LOGOUT")
            || x.Accion.StartsWith("REFRESH") || x.Accion.Contains("ACCESO_DENEGADO")),
        new("flujo", "Asignaciones, avances y cierres", x => x.Accion.Contains("RESERV") || x.Accion.Contains("ASIGNAD")
            || x.Accion.Contains("COMPLETAD") || x.Accion.Contains("CERRAD") || x.Accion.Contains("AVANCE")
            || x.Accion.Contains("INICIAD") || x.Accion.Contains("LIBERAD")),
    ];
    private static readonly (string Codigo, Func<string, bool> Prueba)[] Clasificadores =
        Operaciones.Select(x => (x.Codigo, CompilarAccion(x.Predicado))).ToArray();

    public static ModuloAuditoria Modulo(string entidad) =>
        Modulos.FirstOrDefault(x => x.Entidades.Contains(entidad, StringComparer.Ordinal)) ?? Modulos[^1];

    public static string Operacion(string accion) =>
        Clasificadores.FirstOrDefault(x => x.Prueba(accion)).Codigo ?? "otras";

    public static Expression<Func<AuditoriaEvento, bool>> FiltroOperacion(string codigo)
    {
        var parametro = Expression.Parameter(typeof(AuditoriaEvento), "evento");
        Expression excluidos = Expression.Constant(false);
        foreach (var operacion in Operaciones)
        {
            var cuerpo = new SustituirParametro(operacion.Predicado.Parameters[0], parametro).Visit(operacion.Predicado.Body)!;
            if (operacion.Codigo == codigo)
                return Expression.Lambda<Func<AuditoriaEvento, bool>>(Expression.AndAlso(cuerpo, Expression.Not(excluidos)), parametro);
            excluidos = Expression.OrElse(excluidos, cuerpo);
        }
        return Expression.Lambda<Func<AuditoriaEvento, bool>>(Expression.Not(excluidos), parametro);
    }

    private static Func<string, bool> CompilarAccion(Expression<Func<AuditoriaEvento, bool>> predicado)
    {
        var accion = Expression.Parameter(typeof(string), "accion");
        var cuerpo = new SustituirAccion(accion).Visit(predicado.Body)!;
        return Expression.Lambda<Func<string, bool>>(cuerpo, accion).Compile();
    }

    private sealed class SustituirParametro(ParameterExpression original, ParameterExpression destino) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == original ? destino : base.VisitParameter(node);
    }

    private sealed class SustituirAccion(ParameterExpression accion) : ExpressionVisitor
    {
        protected override Expression VisitMember(MemberExpression node) =>
            node.Member.Name == nameof(AuditoriaEvento.Accion) ? accion : base.VisitMember(node);
    }

    public static string NombreOperacion(string codigo) =>
        Operaciones.FirstOrDefault(x => x.Codigo == codigo)?.Nombre ?? "Otras acciones del proceso";

    public static string TipoRegistro(string accion) => AccionesCambio.Contains(accion) ? "cambio" : "accion";
    public static string NombreTipoRegistro(string tipo) => tipo == "cambio" ? "Cambio de datos" : "Acción del proceso";

    public static string Etiqueta(string valor) =>
        Regex.Replace(valor.Replace('_', ' '), "(?<=[a-záéíóúñ])(?=[A-ZÁÉÍÓÚÑ])", " ");

    public static string NombreAccion(string accion)
    {
        var texto = Etiqueta(accion).ToLowerInvariant().Replace(" ot ", " orden de trabajo ").Replace("pdf", "PDF");
        foreach (var par in new[] { ("creacion", "creación"), ("modificacion", "modificación"), ("eliminacion", "eliminación"),
            ("cotizacion", "cotización"), ("analisis", "análisis"), ("autorizacion", "autorización"),
            ("revision", "revisión"), ("correccion", "corrección"), ("notificacion", "notificación") })
            texto = texto.Replace(par.Item1, par.Item2, StringComparison.Ordinal);
        if (texto.StartsWith("ot ", StringComparison.Ordinal)) texto = "orden de trabajo " + texto[3..];
        return texto.Length == 0 ? texto : char.ToUpperInvariant(texto[0]) + texto[1..];
    }
}
