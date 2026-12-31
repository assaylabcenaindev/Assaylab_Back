using System.Net;
using AssayLab.Infrastructure.Correo;

namespace AssayLab.Api.Correo;

internal static class PlantillasCorreoHtml
{
    public static string CrearTexto(
        TipoPlantillaCorreo tipo,
        IReadOnlyDictionary<string, string> variables,
        string textoPredeterminado)
        => tipo switch
        {
            TipoPlantillaCorreo.Activacion => TextoActivacion(variables),
            TipoPlantillaCorreo.ConfiguracionUsuario => TextoConfiguracionUsuario(variables),
            TipoPlantillaCorreo.RevisionSolicitud => TextoRevisionSolicitud(variables),
            TipoPlantillaCorreo.Cotizacion => TextoCotizacion(variables, esNuevaVersion: false),
            TipoPlantillaCorreo.Recotizacion => TextoCotizacion(variables, esNuevaVersion: true),
            TipoPlantillaCorreo.VistaPrevia => TextoDocumento(variables, esFinal: false),
            TipoPlantillaCorreo.InformeFinal => TextoDocumento(variables, esFinal: true),
            TipoPlantillaCorreo.RecuperacionClave => TextoRecuperacion(variables),
            _ => textoPredeterminado,
        };

    public static string? Crear(
        TipoPlantillaCorreo tipo,
        IReadOnlyDictionary<string, string> variables)
        => tipo switch
        {
            TipoPlantillaCorreo.Activacion => Activacion(variables),
            TipoPlantillaCorreo.ConfiguracionUsuario => ConfiguracionUsuario(variables),
            TipoPlantillaCorreo.RevisionSolicitud => RevisionSolicitud(variables),
            TipoPlantillaCorreo.Cotizacion => Cotizacion(variables, esNuevaVersion: false),
            TipoPlantillaCorreo.Recotizacion => Cotizacion(variables, esNuevaVersion: true),
            TipoPlantillaCorreo.VistaPrevia => Documento(variables, esFinal: false),
            TipoPlantillaCorreo.InformeFinal => Documento(variables, esFinal: true),
            TipoPlantillaCorreo.RecuperacionClave => RecuperacionClave(variables),
            _ => null,
        };

    private static string Activacion(IReadOnlyDictionary<string, string> variables)
    {
        var cliente = Valor(variables, "clienteNombre", "Cliente");
        var numeroOrden = Valor(variables, "numeroOrden", "");
        var enlace = Url(variables, "enlace");
        var portal = Url(variables, "portalUrl");
        var manual = Url(variables, "manualUrl");
        var vigencia = Valor(variables, "vigenciaHoras", "24");
        var proceso = string.IsNullOrWhiteSpace(numeroOrden)
            ? ""
            : $" para el proceso <strong>{numeroOrden}</strong>";

        return Diseno(
            "Activa tu cuenta en AssayLab",
            $"Hola, {cliente}",
            $"El Laboratorio CENAIN AssayLab creó tu acceso al portal{proceso}. Para proteger tu información, debes definir tu propia contraseña mediante el botón de activación.",
            "Activar mi cuenta",
            enlace,
            $"Este enlace es personal, de un solo uso y estará vigente durante {vigencia} horas.",
            "Con tu cuenta podrás",
            [
                "Revisar tu solicitud de análisis, aprobarla o solicitar correcciones.",
                "Consultar solicitud, cotización, pago, análisis e informe en un mismo proceso.",
                "Ver el porcentaje de análisis completados y quién debe realizar el siguiente paso.",
                "Revisar una vista previa compartida y descargar y verificar el informe final. La guía ilustrada explica cada etapa.",
            ],
            portal,
            manual,
            "AssayLab nunca envía contraseñas por correo. No reenvíes este enlace de activación.");
    }

    private static string Cotizacion(
        IReadOnlyDictionary<string, string> variables,
        bool esNuevaVersion)
    {
        var cliente = Valor(variables, "clienteNombre", "Cliente");
        var numeroOrden = Valor(variables, "numeroOrden", "tu proceso");
        var version = Valor(variables, "version", "");
        var portal = Url(variables, "portalUrl");
        var manual = Url(variables, "manualUrl");
        var titulo = esNuevaVersion ? "Nueva versión de tu cotización" : "Tu cotización está disponible";
        var detalleVersion = string.IsNullOrWhiteSpace(version) ? "" : $" (versión {version})";
        var introduccion = esNuevaVersion
            ? $"Ya está disponible una nueva versión de la cotización del proceso <strong>{numeroOrden}</strong>{detalleVersion}. Revisa los cambios antes de registrar tu decisión."
            : $"La cotización del proceso <strong>{numeroOrden}</strong>{detalleVersion} está lista para tu revisión en el portal cliente.";

        return Diseno(
            titulo,
            $"Hola, {cliente}",
            introduccion,
            "Revisar cotización",
            portal,
            "Ingresa con el correo donde recibiste este mensaje y tu contraseña. Si es tu primer acceso, abre antes el correo «Activa tu acceso a AssayLab» y elige tu contraseña. Si el enlace venció o no llegó, solicita al laboratorio el reenvío de tu acceso.",
            "Desde el portal puedes",
            [
                "Consultar y descargar la cotización vigente.",
                "Aprobarla, rechazarla o solicitar una corrección dejando una observación.",
                "Ver el historial de versiones sin perder las decisiones anteriores.",
                "Seguir el estado de tus análisis y descargar el informe final cuando esté publicado.",
            ],
            portal,
            manual,
            "Si no reconoces este proceso, no abras los enlaces y comunícate directamente con el laboratorio.");
    }

    private static string RevisionSolicitud(IReadOnlyDictionary<string, string> variables)
    {
        var cliente = Valor(variables, "clienteNombre", "Cliente");
        var numeroOrden = Valor(variables, "numeroOrden", "tu proceso");
        var revision = Valor(variables, "version", "1");
        var portal = Url(variables, "portalUrl");
        var manual = Url(variables, "manualUrl");
        return Diseno(
            "Revisa tu solicitud de análisis",
            $"Hola, {cliente}",
            $"La revisión {revision} de la solicitud <strong>{numeroOrden}</strong> está disponible. Confirma que las muestras, análisis y datos registrados sean correctos antes de que el laboratorio prepare la cotización.",
            "Revisar solicitud",
            portal,
            "Si es tu primer acceso, abre antes el correo «Activa tu acceso a AssayLab» y elige tu contraseña. Luego ingresa con el correo donde recibiste este mensaje para aprobar la solicitud o pedir cambios. Si el enlace venció o no llegó, solicita al laboratorio el reenvío de tu acceso.",
            "Antes de responder",
            [
                "Comprueba los datos de la empresa y del informe.",
                "Verifica las muestras y los análisis solicitados.",
                "Si falta algo, solicita una corrección e indica exactamente qué debe cambiarse.",
                "La cotización se preparará únicamente después de tu aprobación.",
                "Consulta la guía ilustrada para conocer tus acciones, los avisos y el seguimiento hasta el informe final.",
            ],
            portal,
            manual,
            "Si no reconoces esta solicitud, recházala desde el portal y comunícate directamente con el laboratorio.");
    }

    private static string RecuperacionClave(IReadOnlyDictionary<string, string> variables)
    {
        var nombre = Valor(variables, "nombreUsuario", "Usuario");
        return Diseno(
            "Restablece tu contraseña",
            $"Hola, {nombre}",
            "Recibimos una solicitud para cambiar la contraseña de tu cuenta AssayLab.",
            "Crear una contraseña nueva",
            Url(variables, "enlace"),
            "El enlace es personal y de un solo uso.",
            "Recomendaciones de seguridad",
            [
                "Usa una contraseña única que no emplees en otros servicios.",
                "No compartas este mensaje ni el enlace de recuperación.",
                "Si no solicitaste el cambio, ignora este correo; tu contraseña actual seguirá vigente.",
            ],
            null,
            null,
            "AssayLab nunca te solicitará la contraseña por correo o por teléfono.");
    }

    private static string ConfiguracionUsuario(IReadOnlyDictionary<string, string> variables)
    {
        var nombre = Valor(variables, "nombreUsuario", "Usuario");
        return Diseno(
            "Verifica tu usuario y crea tu contraseña",
            $"Hola, {nombre}",
            "Se creó un usuario para ti en AssayLab. Para verificar tu acceso y proteger la cuenta, define tu propia contraseña desde el siguiente botón.",
            "Verificar usuario y crear contraseña",
            Url(variables, "enlace"),
            "El enlace es personal, de un solo uso y reemplaza cualquier contraseña temporal.",
            "Para comenzar de forma segura",
            [
                "Crea una contraseña única que no utilices en otros servicios.",
                "No compartas este mensaje ni el enlace de verificación.",
                "Cuando termines, podrás ingresar a AssayLab con tu correo y la contraseña que elegiste.",
            ],
            null,
            null,
            "AssayLab nunca envía contraseñas por correo. Si no esperabas la creación de este usuario, ignora el mensaje y comunícate con el laboratorio.");
    }

    private static string Documento(
        IReadOnlyDictionary<string, string> variables,
        bool esFinal)
    {
        var cliente = Valor(variables, "clienteNombre", "Cliente");
        var orden = Valor(variables, "numeroOrden", "tu proceso");
        var portal = Url(variables, "portalUrl");
        var manual = Url(variables, "manualUrl");
        var archivo = Valor(variables, "archivoNombre", "informe.pdf");
        return Diseno(
            esFinal ? "Tu informe final está disponible" : "Vista previa de tu informe",
            $"Hola, {cliente}",
            esFinal
                ? $"El laboratorio completó y emitió el informe final del proceso <strong>{orden}</strong>. Encontrarás el documento <strong>{archivo}</strong> adjunto a este mensaje."
                : $"Adjuntamos la vista previa del informe correspondiente al proceso <strong>{orden}</strong> para tu revisión antes de la emisión final.",
            "Consultar proceso",
            portal,
            esFinal
                ? "El PDF adjunto es el documento final emitido por el laboratorio."
                : "El PDF adjunto es una vista previa y todavía puede requerir revisión.",
            esFinal ? "Qué puedes hacer ahora" : "Antes de la emisión final",
            esFinal
                ? [
                    "Descargar y conservar el informe final adjunto.",
                    "Consultar el estado y el historial del proceso en el portal.",
                    "Verificar que el documento corresponda a tus muestras y análisis.",
                    "Escanear el QR de sus páginas y comparar tu PDF con el original registrado, sin subirlo al servidor.",
                ]
                : [
                    "Revisa la identificación del cliente, las muestras y los análisis incluidos.",
                    "Comprueba que la información presentada corresponda al proceso solicitado.",
                    "Abre Tu informe de resultados en el portal y usa Enviar observaciones al laboratorio si necesitas un cambio.",
                ],
            portal,
            manual,
            esFinal
                ? "Conserva el informe en un lugar seguro. Verifica siempre que el remitente corresponda al Laboratorio CENAIN AssayLab."
                : "La vista previa no sustituye al informe final firmado y emitido por el laboratorio.");
    }

    private static string TextoActivacion(IReadOnlyDictionary<string, string> variables)
    {
        var cliente = ValorTexto(variables, "clienteNombre", "Cliente");
        var numeroOrden = ValorTexto(variables, "numeroOrden", "");
        var proceso = string.IsNullOrWhiteSpace(numeroOrden) ? "" : $" para el proceso {numeroOrden}";
        return $"""
            Hola, {cliente}.

            El Laboratorio CENAIN AssayLab creó tu acceso al portal{proceso}.

            ACTIVA TU CUENTA
            {UrlTexto(variables, "enlace")}

            Este enlace es personal, de un solo uso y estará vigente durante {ValorTexto(variables, "vigenciaHoras", "24")} horas.

            Con tu cuenta podrás revisar la solicitud de análisis y responder cotizaciones. Sigue las etapas solicitud, cotización, pago, análisis e informe; consulta el porcentaje completado y quién debe actuar. Podrás revisar la vista previa compartida y descargar y verificar el informe final.

            La guía ilustrada explica cada etapa, las decisiones y los avisos que puedes recibir.

            Portal cliente: {UrlTexto(variables, "portalUrl")}
            Guía de uso: {UrlTexto(variables, "manualUrl")}

            Seguridad: AssayLab nunca envía contraseñas por correo. No reenvíes este enlace de activación.
            """;
    }

    private static string TextoCotizacion(IReadOnlyDictionary<string, string> variables, bool esNuevaVersion)
    {
        var cliente = ValorTexto(variables, "clienteNombre", "Cliente");
        var orden = ValorTexto(variables, "numeroOrden", "tu proceso");
        var version = ValorTexto(variables, "version", "");
        var titulo = esNuevaVersion ? "NUEVA VERSIÓN DE COTIZACIÓN" : "COTIZACIÓN DISPONIBLE";
        return $"""
            Hola, {cliente}.

            {titulo}
            Proceso: {orden}
            Versión: {version}

            Revisa la cotización desde el portal:
            {UrlTexto(variables, "portalUrl")}

            Si es tu primer acceso, abre antes el correo «Activa tu acceso a AssayLab» y elige tu contraseña. Ingresa con el correo donde recibiste este mensaje. Si el enlace venció o no llegó, solicita al laboratorio el reenvío de tu acceso.

            Podrás descargarla, aprobarla, rechazarla o solicitar una corrección. Desde el mismo portal podrás seguir el estado de tus análisis y descargar el informe final cuando esté publicado.

            Guía de uso: {UrlTexto(variables, "manualUrl")}

            Si no reconoces este proceso, no abras los enlaces y comunícate directamente con el laboratorio.
            """;
    }

    private static string TextoRevisionSolicitud(IReadOnlyDictionary<string, string> variables)
        => $"""
            Hola, {ValorTexto(variables, "clienteNombre", "Cliente")}.

            REVISA TU SOLICITUD DE ANÁLISIS
            Proceso: {ValorTexto(variables, "numeroOrden", "tu proceso")}
            Revisión: {ValorTexto(variables, "version", "1")}

            Revisa las muestras, los análisis y los datos registrados desde el portal:
            {UrlTexto(variables, "portalUrl")}

            Si es tu primer acceso, abre antes el correo «Activa tu acceso a AssayLab» y elige tu contraseña. Ingresa con el correo donde recibiste este mensaje. Si el enlace venció o no llegó, solicita al laboratorio el reenvío de tu acceso.

            Puedes aprobar la solicitud, pedir una corrección con comentarios o rechazar el proceso. La cotización se preparará únicamente después de tu aprobación.

            La guía ilustrada explica tus acciones y el seguimiento de solicitud, cotización, pago, análisis e informe.

            Guía de uso: {UrlTexto(variables, "manualUrl")}
            """;

    private static string TextoRecuperacion(IReadOnlyDictionary<string, string> variables)
        => $"""
            Hola, {ValorTexto(variables, "nombreUsuario", "Usuario")}.

            Recibimos una solicitud para cambiar la contraseña de tu cuenta AssayLab.

            Crea una contraseña nueva desde este enlace personal y de un solo uso:
            {UrlTexto(variables, "enlace")}

            Si no solicitaste el cambio, ignora este correo; tu contraseña actual seguirá vigente.
            """;

    private static string TextoConfiguracionUsuario(IReadOnlyDictionary<string, string> variables)
        => $"""
            Hola, {ValorTexto(variables, "nombreUsuario", "Usuario")}.

            Se creó un usuario para ti en AssayLab. Verifica tu acceso y crea tu propia contraseña desde este enlace personal y de un solo uso:
            {UrlTexto(variables, "enlace")}

            AssayLab nunca envía contraseñas por correo. Si no esperabas la creación de este usuario, ignora el mensaje y comunícate con el laboratorio.
            """;

    private static string TextoDocumento(
        IReadOnlyDictionary<string, string> variables,
        bool esFinal)
    {
        var cliente = ValorTexto(variables, "clienteNombre", "Cliente");
        var orden = ValorTexto(variables, "numeroOrden", "tu proceso");
        var archivo = ValorTexto(variables, "archivoNombre", "informe.pdf");
        var estado = esFinal ? "INFORME FINAL DISPONIBLE" : "VISTA PREVIA DEL INFORME";
        var detalle = esFinal
            ? $"El documento final {archivo} está adjunto a este mensaje."
            : $"La vista previa {archivo} está adjunta para revisión antes de la emisión final.";
        return $"""
            Hola, {cliente}.

            {estado}
            Proceso: {orden}

            {detalle}

            {(esFinal ? "Escanea el QR y compara tu PDF con el original registrado, sin subirlo al servidor." : "Si necesitas cambios, usa Enviar observaciones al laboratorio en Tu informe de resultados del portal.")}

            Consulta el proceso en el portal:
            {UrlTexto(variables, "portalUrl")}

            Guía de uso:
            {UrlTexto(variables, "manualUrl")}

            {(esFinal ? "Conserva el informe en un lugar seguro." : "Esta vista previa no sustituye al informe final firmado y emitido por el laboratorio.")}
            """;
    }

    private static string Diseno(
        string preencabezado,
        string saludo,
        string introduccion,
        string textoBoton,
        string enlaceBoton,
        string notaBoton,
        string tituloLista,
        IReadOnlyList<string> elementos,
        string? portal,
        string? manual,
        string seguridad)
    {
        var lista = string.Join("", elementos.Select(x => $"""
            <tr>
              <td style="padding:0 10px 12px 0;color:#44ad33;font-size:18px;line-height:24px;vertical-align:top;">&#10003;</td>
              <td style="padding:0 0 12px;color:#35415a;font-size:15px;line-height:23px;vertical-align:top;">{x}</td>
            </tr>
            """));
        var enlaces = CrearEnlaces(portal, manual);

        return $$"""
            <!doctype html>
            <html lang="es">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width,initial-scale=1">
              <title>{{preencabezado}}</title>
            </head>
            <body style="margin:0;padding:0;background:#f6fbf5;font-family:Arial,Helvetica,sans-serif;color:#263047;">
              <div style="display:none;max-height:0;overflow:hidden;opacity:0;color:transparent;">{{preencabezado}}</div>
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="width:100%;background:#f6fbf5;">
                <tr>
                  <td align="center" style="padding:28px 12px;">
                    <table role="presentation" width="620" cellspacing="0" cellpadding="0" border="0" style="width:100%;max-width:620px;background:#ffffff;border:1px solid #b9dfb3;border-radius:18px;overflow:hidden;box-shadow:0 8px 30px rgba(35,111,36,.12);">
                      <tr>
                        <td align="center" style="padding:26px 24px 20px;background:#ffffff;border-bottom:5px solid #44ad33;">
                          <img src="cid:assaylab-logo" width="214" alt="Laboratorio CENAIN AssayLab Cía. Ltda." style="display:block;width:214px;max-width:100%;height:auto;border:0;">
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:36px 42px 16px;">
                          <h1 style="margin:0 0 18px;color:#44ad33;font-size:28px;line-height:35px;font-weight:700;">{{preencabezado}}</h1>
                          <p style="margin:0 0 16px;color:#263047;font-size:17px;line-height:26px;font-weight:700;">{{saludo}}</p>
                          <p style="margin:0;color:#536079;font-size:16px;line-height:25px;">{{introduccion}}</p>
                        </td>
                      </tr>
                      <tr>
                        <td align="center" style="padding:18px 42px 10px;">
                          <a href="{{enlaceBoton}}" style="display:inline-block;background:#44ad33;color:#ffffff;text-decoration:none;font-size:17px;line-height:21px;font-weight:700;padding:15px 28px;border-radius:9px;">{{textoBoton}}</a>
                          <p style="margin:13px 0 0;color:#78839a;font-size:13px;line-height:20px;">{{notaBoton}}</p>
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:26px 42px 12px;">
                          <div style="height:1px;background:#b9dfb3;margin-bottom:24px;"></div>
                          <h2 style="margin:0 0 18px;color:#263047;font-size:19px;line-height:26px;">{{tituloLista}}</h2>
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0">{{lista}}</table>
                        </td>
                      </tr>
                      {{enlaces}}
                      <tr>
                        <td style="padding:20px 42px 30px;">
                          <div style="background:#eaf7e8;border-left:4px solid #44ad33;border-radius:8px;padding:15px 17px;color:#536079;font-size:13px;line-height:20px;">
                            <strong style="color:#46516a;">Seguridad:</strong> {{seguridad}}
                          </div>
                        </td>
                      </tr>
                      <tr>
                        <td align="center" style="padding:20px 28px;background:#263047;color:#ffffff;font-size:12px;line-height:19px;">
                          <strong>Laboratorio CENAIN AssayLab Cía. Ltda.</strong><br>
                          Este es un mensaje automático del sistema de gestión del laboratorio.
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }

    private static string CrearEnlaces(string? portal, string? manual)
    {
        if (string.IsNullOrWhiteSpace(portal) && string.IsNullOrWhiteSpace(manual)) return "";
        var separador = !string.IsNullOrWhiteSpace(portal) && !string.IsNullOrWhiteSpace(manual)
            ? "&nbsp;&nbsp;&middot;&nbsp;&nbsp;"
            : "";
        var enlacePortal = string.IsNullOrWhiteSpace(portal)
            ? ""
            : $"<a href=\"{portal}\" style=\"color:#44ad33;text-decoration:underline;font-weight:700;\">Abrir portal cliente</a>";
        var enlaceManual = string.IsNullOrWhiteSpace(manual)
            ? ""
            : $"<a href=\"{manual}\" style=\"color:#44ad33;text-decoration:underline;font-weight:700;\">Consultar guía de uso</a>";
        return $"""
            <tr>
              <td align="center" style="padding:5px 42px 10px;color:#44ad33;font-size:14px;line-height:22px;">
                {enlacePortal}{separador}{enlaceManual}
              </td>
            </tr>
            """;
    }

    private static string Valor(
        IReadOnlyDictionary<string, string> variables,
        string clave,
        string valorPredeterminado)
        => variables.TryGetValue(clave, out var valor) && !string.IsNullOrWhiteSpace(valor)
            ? WebUtility.HtmlEncode(valor)
            : valorPredeterminado;

    private static string ValorTexto(
        IReadOnlyDictionary<string, string> variables,
        string clave,
        string valorPredeterminado)
        => variables.TryGetValue(clave, out var valor) && !string.IsNullOrWhiteSpace(valor)
            ? valor.Replace('\r', ' ').Replace('\n', ' ').Trim()
            : valorPredeterminado;

    private static string Url(IReadOnlyDictionary<string, string> variables, string clave)
        => variables.TryGetValue(clave, out var valor) && Uri.TryCreate(valor, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                ? WebUtility.HtmlEncode(uri.AbsoluteUri)
                : throw new InvalidOperationException($"La URL '{clave}' de la plantilla de correo no es válida.");

    private static string UrlTexto(IReadOnlyDictionary<string, string> variables, string clave)
        => variables.TryGetValue(clave, out var valor) && Uri.TryCreate(valor, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                ? uri.AbsoluteUri
                : throw new InvalidOperationException($"La URL '{clave}' de la plantilla de correo no es válida.");
}
