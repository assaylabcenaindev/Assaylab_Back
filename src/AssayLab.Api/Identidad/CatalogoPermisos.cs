using System.Globalization;
using System.Text;
using AssayLab.Infrastructure.Identidad;

namespace AssayLab.Api.Identidad;

public sealed record DefinicionPermiso(string Codigo, string Nombre, string Descripcion, bool Sensible = false,
    string[]? Requiere = null);
public sealed record SeccionPermisos(string Codigo, string Nombre, DefinicionPermiso[] Permisos);

public static class CatalogoPermisos
{
    public static readonly SeccionPermisos[] Secciones =
    [
        new("usuarios", "Usuarios y roles", [
            new(Permisos.GestionarUsuarios, "Administrar usuarios y crear roles", "Asigna responsabilidades, crea perfiles de acceso y retira cuentas. No permite delegar permisos que no posee.", true),
            new(Permisos.GestionarUsuariosOperativos, "Gestionar cuentas operativas", "Crea y administra únicamente cuentas con los roles institucionales Analista y Cliente."),
        ]),
        new("solicitudes", "Solicitudes y muestras", [
            new(Permisos.SolicitudRegistrar, "Crear solicitudes", "Registra clientes, muestras y análisis solicitados."),
            new(Permisos.SolicitudEditar, "Editar solicitudes", "Actualiza solicitudes dentro de las etapas permitidas."),
            new(Permisos.MuestraTrazabilidadEditar, "Completar trazabilidad de muestras", "Verifica datos de muestra y procedencia sin modificar resultados ni facturación."),
        ]),
        new("cotizaciones", "Cotizaciones", [
            new(Permisos.CotizacionEmitir, "Preparar y emitir cotizaciones", "Gestiona líneas, condiciones y documentos de cotización."),
            new(Permisos.CotizacionReenviar, "Reenviar cotizaciones", "Reenvía la comunicación de cotización desde el seguimiento.", Requiere: [Permisos.ProcesosConsultar]),
        ]),
        new("procesos", "Seguimiento de procesos", [
            new(Permisos.ProcesosConsultar, "Consultar seguimiento", "Consulta el avance comercial y operativo de los procesos."),
        ]),
        new("pagos", "Pagos", [
            new(Permisos.PagoRegistrar, "Registrar pagos", "Registra evidencias y confirmaciones de pago.", Requiere: [Permisos.ProcesosConsultar]),
        ]),
        new("ordenes", "Órdenes de trabajo", [
            new(Permisos.OtBandeja, "Consultar órdenes", "Accede a las bandejas de trabajo según las asignaciones y el alcance del perfil."),
            new(Permisos.OtTomar, "Tomar análisis", "Reserva análisis disponibles para su ejecución.", Requiere: [Permisos.OtBandeja]),
            new(Permisos.OtCerrar, "Cerrar técnicamente órdenes", "Completa el cierre técnico cuando los resultados están listos.", Requiere: [Permisos.OtBandeja]),
        ]),
        new("resultados", "Resultados y correcciones", [
            new(Permisos.ResultadoRegistrar, "Registrar resultados", "Captura mediciones y resultados de los análisis asignados.", Requiere: [Permisos.OtBandeja]),
            new(Permisos.ResultadoCorregir, "Corregir resultados de otros analistas", "Permite correcciones justificadas dentro del flujo técnico autorizado.", true, [Permisos.OtBandeja, Permisos.ResultadoRegistrar]),
        ]),
        new("informes", "Informes", [
            new(Permisos.InformeRevisar, "Revisar informes", "Verifica datos, complementos y vistas previas; no equivale a autorizar una emisión."),
            new(Permisos.InformeAutorizar, "Autorizar y emitir informes", "Responsabilidad técnica sensible: requiere designación y competencia documentadas por el laboratorio.", true, [Permisos.InformeRevisar]),
            new(Permisos.InformeFirmar, "Gestionar y aplicar firma y sello", "Accede a imágenes institucionales y a las funciones de firma. Requiere autorización institucional.", true, [Permisos.InformeRevisar]),
            new(Permisos.VistaPreviaEnviar, "Compartir vistas previas", "Envía la revisión documental al cliente.", Requiere: [Permisos.InformeRevisar]),
        ]),
        new("documentos", "Documentos y plantillas", [
            new(Permisos.PlantillasGestionar, "Administrar plantillas", "Gestiona las plantillas de documentos."),
            new(Permisos.DocumentosReferenciaGestionar, "Gestionar documentos de referencia", "Carga y verifica fuentes históricas sin convertirlas en informes emitidos."),
        ]),
        new("catalogo", "Catálogo de análisis", [
            new(Permisos.CatalogoGestionar, "Administrar catálogo", "Gestiona análisis, casos de estudio y sus asociaciones."),
        ]),
        new("precios", "Listas de precios", [
            new(Permisos.PreciosGestionar, "Administrar precios", "Gestiona listas y valores de los análisis."),
        ]),
        new("formulas", "Fórmulas y variantes", [
            new(Permisos.FormulasGestionar, "Administrar fórmulas", "Versiona fórmulas, variables, constantes y variantes de cálculo.", true),
        ]),
        new("correos", "Correos y notificaciones", [
            new(Permisos.CorreosReintentar, "Reintentar correos", "Consulta incidencias de envío y solicita nuevos intentos controlados."),
            new("NOTIFICACIONES_VER", "Consultar notificaciones", "Consulta las notificaciones vinculadas a su cuenta."),
        ]),
        new("auditoria", "Auditoría", [
            new(Permisos.ConsultarAuditoria, "Consultar y exportar auditoría", "Lee eventos, compara cambios y exporta evidencia. No modifica ni elimina el historial."),
        ]),
        new("portal", "Portal del cliente", [
            new(Permisos.PortalPropio, "Acceder al portal propio", "Complementa el perfil Cliente: conserva también el rol CLIENTE y la cuenta de portal vinculada. No da acceso a procesos ajenos."),
        ]),
    ];

    public static DefinicionPermiso[] Todos => Secciones.SelectMany(x => x.Permisos).ToArray();

    public static (string Codigo, string Nombre, string Proposito, string[] Permisos) Validar(CrearRolEntrada entrada)
    {
        var nombre = entrada.Nombre?.Trim() ?? string.Empty;
        if (nombre.Length is < 3 or > 80 || nombre.Any(char.IsControl))
            throw new ArgumentException("El nombre del rol debe tener entre 3 y 80 caracteres y no contener saltos de línea.");
        nombre = string.Join(' ', nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var baseCodigo = new string(nombre.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .Select(c => char.IsLetterOrDigit(c) ? char.ToUpperInvariant(c) : '_').ToArray()).Trim('_');
        if (baseCodigo.Length == 0 || Permisos.Roles.ContainsKey(baseCodigo)
            || Permisos.InformacionRoles.Values.Any(x => string.Equals(x.Nombre, nombre, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Utiliza un nombre diferente de los roles institucionales existentes.");
        var permisos = entrada.Permisos?.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray() ?? [];
        if (permisos.Length == 0 || permisos.Length > Permisos.Todos.Length
            || permisos.Any(x => !Permisos.Todos.Contains(x, StringComparer.Ordinal)))
            throw new ArgumentException("Selecciona al menos un permiso válido del catálogo.");
        var faltantes = Todos.Where(x => permisos.Contains(x.Codigo))
            .SelectMany(x => x.Requiere ?? []).Where(x => !permisos.Contains(x)).Distinct().ToArray();
        if (faltantes.Length > 0)
            throw new ArgumentException("También debes seleccionar los permisos necesarios: "
                + string.Join(", ", Todos.Where(x => faltantes.Contains(x.Codigo)).Select(x => x.Nombre)) + ".");
        var proposito = entrada.Proposito?.Trim() ?? string.Empty;
        if (proposito.Length > 400) throw new ArgumentException("La descripción del rol admite hasta 400 caracteres.");
        return ("ROL_" + baseCodigo, nombre,
            proposito.Length == 0 ? "Perfil personalizado con los permisos seleccionados por el responsable de accesos." : proposito,
            permisos);
    }
}
