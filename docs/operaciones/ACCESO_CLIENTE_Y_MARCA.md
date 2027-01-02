# Acceso del cliente y marca de la plataforma

Estado de esta entrega: **desplegada en staging y producción**, verificada el 2027-01-02.
Par funcional: BE@db65a4c7250fea97c275417065b20e7bd656b45c + FE@77ae764013cf7c2891a9a3c6dc1ef666f5416085.

## Pantalla compartida de acceso

La pantalla de inicio de sesión atiende a clientes y administrativos. Solo
presenta «Ingresa con tu correo y contraseña» antes del formulario. La explicación
extensa sobre la primera solicitud/cotización se retiró por solicitud del usuario
el 2027-01-02; la ayuda de primera activación corresponde al correo y a su pantalla
específica. Se conservan los mensajes de validación y los avisos de seguridad
cuando corresponden. No se altera el acceso, la recuperación ni el retorno.

## Primera invitación

El laboratorio registra el correo del cliente. Al enviar una solicitud a revisión
o emitir una cotización, el servidor crea o reutiliza una cuenta con rol CLIENTE
y el vínculo del cliente con su portal. Una cuenta nueva permanece bloqueada
hasta que su titular abre la invitación y define su propia contraseña.

El usuario de acceso es el correo que recibe la invitación. No se genera ni se
envía una contraseña por correo. La invitación dura 24 horas por defecto, es de
un solo uso y su token se guarda como huella. Activar no inicia sesión por sí
mismo. La plataforma conserva un retorno local al expediente para el siguiente
inicio de sesión; elimina el token de la URL visible y rechaza retornos externos.

Una cuenta CLIENTE activa se reutiliza. No se sustituye su contraseña. Los correos
de usuarios internos no se convierten en cuentas de cliente. La consulta y el PDF
de cotización siguen protegidos por cuenta y pertenencia al cliente; compartir
un enlace no convierte un expediente en público.

## Invitación perdida o vencida

La plataforma añade **Reenviar acceso del cliente** en las bandejas comerciales,
visible para quien tenga COTIZACION_REENVIAR. Usa:

`POST /api/v1/procesos/{numeroOrden}/reenviar-acceso`

Requiere Idempotency-Key. Si la cuenta está pendiente, encola otra activación en
una transacción junto con la auditoría. Repetir la misma clave no duplica correo
ni evento. Si el cliente ya activó su cuenta, informa que puede iniciar sesión o
usar recuperación de contraseña. No reinicia su clave ni le envía otra activación.

Esta acción no modifica precios, documentos, versiones ni decisiones comerciales.
**Preparar reenvío** conserva su regla de nueva revisión comercial. Las nuevas
solicitudes/cotizaciones también renuevan automáticamente una invitación vencida
de una cuenta pendiente, reutilizando una invitación válida cuando ya existe.

El SMTP mantiene su política por ambiente: staging solo permite destinatarios
controlados. Las pruebas de esta entrega usaron exclusivamente destinatarios controlados.

## Documentos y auditoría

La vista previa de revisión se genera con MostrarLogo=false, sin firma ni QR de
emisión. El PDF final y su firma, sello, QR y huella no cambian. Los PDF históricos
ya emitidos permanecen inmutables; esta corrección no los sustituye.

CUENTA_PORTAL_ACTIVACION_REENVIADA registra expediente, solicitud y correo de
salida por identificador, sin clave ni token. La operación usa bloqueo de fila y
transacción; la cuenta activada concurrentemente se comprueba nuevamente antes
de encolar. La auditoría comercial mantiene las acciones y el antes/después de
datos según sus permisos. Un rechazo de autorización previsto no es un fallo de
carga. Las pruebas no garantizan ausencia de fallos futuros de red o servidor.

## Logo, enlaces y buscadores

La plataforma publica un icono del monograma institucional y una tarjeta PNG del
logo CENAIN AssayLab. Retira el favicon genérico y el antiguo recurso de otra
marca. Las rutas de los recursos cambian para evitar la caché del icono anterior.

Open Graph y Twitter Card se entregan en el HTML original de Nginx, sin depender
de ejecutar Angular. La imagen, título y URL compartidos son institucionales y
genéricos: no contienen identidad de cliente, resultados ni tokens de acceso.
La miniatura final y su caché las decide cada aplicación receptora.

La entrada pública de plataforma.assaylabcenain.com.ec tiene título, descripción,
canonical, datos estructurados WebSite/Organization, favicon y sitemap de una
sola URL. Solo / y /login sin parámetros son indexables en ese host. Staging,
otros hosts y rutas privadas reciben noindex,nofollow en HTML y X-Robots-Tag.
El sitemap no incluye expedientes ni enlaces de activación; staging no publica
sitemap. No se cambia la página institucional assaylabcenain.com.ec.

Esto prepara el SEO técnico del acceso público, sin prometer posición en Google.
Google debe rastrear los cambios; Search Console y la aceptación real de las
miniaturas en aplicaciones son verificaciones externas posteriores al despliegue.

Referencias: [Open Graph](https://ogp.me/),
[favicon en Google](https://developers.google.com/search/docs/appearance/favicon-in-search),
[control de indexación](https://developers.google.com/search/docs/crawling-indexing/control-what-you-share).

## Publicación autorizada

Orden confirmado por el usuario: developer de ambos repositorios → CI → staging
y comprobación HTTP/correo → promoción a main → CI → producción y comprobación.
No se crean ramas adicionales. Esta entrega no cambia el esquema ni requiere
migraciones. La reserva y la planificación se actualizaron antes de integrar. La evidencia
registra los SHA funcionales; el cierre posterior es únicamente documental.

El bloqueo de escritura del 31/12/2026 fue resuelto con una credencial regenerada
por el usuario y validada en la cuenta propietaria. Las credenciales permanecen
fuera de Git. La publicación y los workflows se verificaron por SHA, junto con la salud
y las comprobaciones HTTP de ambos ambientes; constan en la evidencia enlazada.

Verificación operativa: [despliegue y límites](../evidencias/T-053/2026-12-31-marca-acceso-auditoria.md).
