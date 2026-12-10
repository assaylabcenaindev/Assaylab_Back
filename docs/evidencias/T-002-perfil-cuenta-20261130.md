# Actualización de cuentas y perfil propio — 2026-11-30, solo local

## Reglas implementadas

- Administración puede actualizar nombre y correo de las cuentas que su
  permiso efectivo le permite administrar. La gestión operativa y los límites
  de delegación siguen vigentes; no se otorga acceso administrativo nuevo.
- Todos los usuarios autenticados disponen de **Mi perfil**. Portal incluye
  su enlace propio; la cabecera interna enlaza el mismo módulo compartido.
  Se pueden cambiar nombre, correo y, opcionalmente, contraseña.
- El perfil propio exige la contraseña actual. Los fallos se auditan sin
  credenciales y cuentan para el bloqueo Identity. No se aceptan cambios de
  roles, permisos ni del ID desde este contrato.
- Un cambio de correo actualiza `Email`, `UserName` y sus valores normalizados
  sobre la **misma cuenta**. No crea otra cuenta ni fusiona usuarios.
  Correos duplicados y validaciones fallidas revierten la operación.
- Cambiar el correo no acredita posesión del nuevo buzón: se conserva el acceso
  solicitado, pero `EmailConfirmed` queda falso. No se implementa ni se simula
  un circuito de confirmación por correo en esta ampliación.
- Cambiar correo o contraseña renueva el sello de seguridad y revoca los
  refresh activos. Los JWT llevan una huella `sv` del sello, comprobada por el
  servidor en las siguientes solicitudes. Los accesos anteriores no siguen
  funcionando hasta que expire el JWT.
- Los tokens de recuperación y activación anteriores se invalidan. El perfil
  propio elimina la cookie de renovación, limpia el acceso en memoria y dirige
  al login con un aviso para usar las nuevas credenciales. No se pone el
  correo ni la contraseña en la URL ni en almacenamiento del navegador.
- Cambiar únicamente el nombre actualiza la vista de cuenta sin obligar a
  reingresar. No cambia la contraseña. El flujo existente de cambio obligatorio
  de contraseña también exige un nuevo ingreso al terminar.
- Login, refresh, actualización de credenciales, recuperación y activación
  toman primero el bloqueo de usuario cuando corresponde, para coordinar la
  renovación con la revocación. Una respuesta de refresh tardía no restaura
  una sesión ya cerrada en el frontend.

## Continuidad y separación histórica

El portal conserva `UsuarioId`, `CuentaPortal.Id` y `CuentaPortalCliente`; no
se reasignan procesos por coincidencia de un correo nuevo. El acceso a los
procesos continúa mediante esos IDs, incluidas sus versiones previas.

`ContactoVigenteCliente` proyecta nombre/correo actuales desde la cuenta
vinculada. El directorio de selección y las nuevas solicitudes usan ese
contacto. La ficha de origen, solicitudes previas, cotizaciones, snapshots,
documentos, resultados y revisiones no se actualizan por editar el perfil.
Las búsquedas de solicitudes consideran el nombre registrado en su snapshot.

Las nuevas comunicaciones de un proceso vinculado resuelven el correo vigente
de la cuenta; el nombre/correo impresos en documentos anteriores permanecen
como estaban. No se reescribe el destinatario de correos ya guardados ni se
reenvían correos por editar el perfil. Si una activación pendiente perdió su
token por el cambio, se requiere solicitar un nuevo envío del proceso.

La preparación del portal consulta primero el vínculo por ID, no crea otra
cuenta desde el correo antiguo de una solicitud/cotización y mantiene las
restricciones de perfiles del portal.

## Contratos y archivos principales

- `PUT /api/v1/auth/perfil`:
  `{ nombre, email, claveActual, nuevaClave? }` →
  `{ usuario, requiereReingreso }`.
- `PUT /api/v1/usuarios/{id}` incorpora `email` opcional para conservar
  compatibilidad con consumidores anteriores.
- Identity/`SecurityStamp` y las tablas existentes bastan: **sin migración**.
- Backend: `Identidad/ServicioPerfil.cs`, `EndpointsPerfil.cs`,
  `VigenciaSesionMiddleware.cs`, `ServicioSesion.cs`, endpoints de identidad y
  proyección de contacto del portal.
- Frontend: `modules/mi-perfil`, administración de usuarios, `AuthService`,
  login, cambio de contraseña y enlaces de las dos cabeceras.

## Verificación y alcance

Base integrada: `BE@b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
`FE@8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, más cambios locales anteriores y
esta ampliación. No es QA independiente de un SHA publicado. Parte de los logs
tiene fecha UTC 2026-12-01; fecha local Ecuador 2026-11-30.

- Debug sin errores ni advertencias; 110 unitarias y 94 pruebas seleccionadas
  de perfil, permisos, auditoría, SQL, OpenAPI y documentos aprobadas.
- Release y verificación de formato aprobados; contrato OpenAPI regenerado y
  cotejado sin modo de actualización.
- Frontend: 285 pruebas aprobadas, build y control preventivo correctos.
- PostgreSQL real, dentro de una transacción compartida de prueba: seis roles,
  mismo ID, búsquedas por correo antiguo/nuevo, contraseña antigua/nueva,
  sello de seguridad, middleware rechazando el JWT anterior con 401 y
  aceptando el actual, refresh revocados y roles sin escalado.
- Caso sintético de cliente: cuenta/vínculo conservados, contacto vigente
  resuelto, activación antigua invalidada y snapshot de la solicitud/ficha de
  origen intactos.
- Rollback confirmado desde un contexto nuevo: sin cuentas, clientes,
  solicitudes, portal, refresh ni eventos sintéticos persistidos.
- El ejecutor privado no aplica migraciones, no inicia workers, no envía
  correos y recibe conexión/credenciales únicamente en memoria.
- API Release local en 5800: perfil anónimo rechazado con 401; validación de
  nombre inválido con contraseña actual correcta rechazada con 400, sin
  modificar la cuenta ni invalidar su sesión. Directorio de clientes real,
  contrato de perfil/correo y consulta de los diez informes comprobados.
- Integridad posterior: **859 filas de negocio sin cambios**, los **40 archivos**
  verificados por SHA-256 y la bandeja de diez informes idéntica a su control
  anterior. Sin emisión, autorización, versiones nuevas ni correos.

La prueba de cambio exitoso usa PostgreSQL y middleware reales dentro de una
transacción revertida. El smoke HTTP de la API operativa solo realiza lecturas
y un intento inválido con rollback: no se cambió el correo, el nombre ni la
contraseña de ninguna cuenta real para probar la funcionalidad.

Las tres regresiones nuevas `PerfilHttpTests` están compiladas, pero siguen
**pendientes de Docker/Testcontainers**. El servicio Docker local está detenido
y no hay CLI disponible en el entorno de ejecución. No se presentan como
aprobadas ni se ejecutan sus migraciones contra la base operativa.
También quedan pendientes aceptación visual, revisión institucional y
despliegue remoto autorizado. No se automatizó navegación.

Sin commit/push ni cambios de Jira. La planificación frontend continúa
correspondiendo al último commit publicado: su sincronizador exige publicación.
No se modifica el documento de tesis. `PENDIENTE_DESPLIEGUE`.
