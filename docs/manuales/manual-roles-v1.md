# Manual de usuario por rol

Versión 1.0 · 2026-12-17 · GS-48 / GS-49. Fuentes: rutas de Angular y `Permisos.Roles` del backend. Los roles personalizados pueden tener permisos diferentes; Administración debe consultar la definición vigente de cada rol.

## Acceso y acciones comunes

Abra el enlace HTTPS del ambiente que le entregó el operador e ingrese con el correo de su cuenta y su clave. Si la aplicación exige cambiar la clave inicial, complete ese cambio. Desde Mi perfil puede revisar sus datos y las opciones permitidas. Al terminar, cierre la sesión; no comparta claves, cookies ni enlaces de activación.

Las notificaciones internas conducen al expediente relacionado si su cuenta conserva permiso. Un aviso de sesión vencida requiere ingresar nuevamente. Un rechazo por permisos se consulta con Administración. Si se informa un conflicto de versión, vuelva a cargar el registro, compare los cambios y repita la operación: no sobrescriba información de otro usuario.

| Rol base | Entrada principal | Operación permitida |
| --- | --- | --- |
| ADMIN | Administración y módulos internos | Gestionar usuarios/permisos, configuración, operación comercial/técnica y emisión. |
| DIRECCION_TECNICA | Órdenes, fórmulas e informes | Supervisar resultados, corregir, revisar, autorizar y emitir; consultar auditoría. |
| SECRETARIA | Solicitud y Cotización/seguimiento | Atención comercial, catálogo/precios, pagos y cuentas operativas permitidas. |
| ANALISTA | Órdenes de analista | Tomar trabajo, completar trazabilidad, registrar resultados y cerrar análisis. |
| AUDITOR | Auditoría | Consultar y exportar trazabilidad, sin modificar el expediente. |
| CLIENTE | Portal / Mis procesos | Revisar y responder sus expedientes y descargar sus informes. |

## Administración

En Administración → Usuarios, cree o edite la cuenta, elija el rol conforme a la responsabilidad y compruebe su estado. Dar acceso a un módulo no debe confundirse con asignar una tarea de laboratorio. La retirada del acceso y la eliminación definitiva son acciones distintas; revise sus consecuencias antes de confirmarlas. Secretaría solo gestiona cuentas operativas admitidas; no sustituye las atribuciones de Administración.

En **Catálogo y precios**, la sección **Lista laboratorio de productos sin IVA** reúne los análisis y sus precios unitarios. Registre e importe todos los precios sin IVA. El impuesto se aplica al generar la cotización.

En Fórmulas, seleccione análisis y variante, cree una versión, complete variables, constantes y cálculos, simule y valide antes de activar. Una versión nueva conserva la variante elegida y su historial. Una fórmula provisional no debe presentarse como validada por el laboratorio.

En Plantillas institucionales seleccione Solicitud, Cotización, Orden de trabajo o Informe. Complete textos e imágenes, revise la vista previa y active la versión correcta. Informe permite colecciones de firmas y elección al emitir; las restricciones para reemplazar o retirar imágenes conservan los documentos históricos. Una carga fallida conserva la imagen anterior. No emplee fotografías de firmas ajenas sin autorización de su titular.

## Secretaría: solicitud, cotización y pago

1. Abra Solicitud, complete el cliente y el contacto, las muestras, sus datos y los análisis. Revise los pasos antes de generar la solicitud. El expediente queda asociado a su número de orden.
2. En Cotización, prepare el borrador correspondiente, revise líneas, precios, descuentos, impuestos y datos del documento. Use la vista previa antes de emitir.
3. Emita la cotización cuando esté completa. Una cotización emitida no se edita como borrador; una modificación de alcance exige una nueva versión y su motivo.
4. Consulte Seguimiento o Finalizadas para revisar el estado y las decisiones del cliente. El reenvío de correo no equivale a una aprobación.
5. Después de comprobar externamente el pago, registre fecha, referencia y observación. La cotización debe estar aprobada. Confirmar Pagado genera una única OT; una vez creada, no se vuelve a Pendiente de pago por esa acción.
6. Consulte la OT y sus avances. Los resultados, las fórmulas y la autorización del informe corresponden a los roles técnicos.

Si se repite un envío por un corte de red, revise el expediente antes de generar otra operación. El servidor aplica controles de idempotencia y versión, pero una acción comercial nueva sigue siendo responsabilidad del usuario. Consulte la bandeja de correo para distinguir encolado, fallo y reintento; en la VPS actual el envío externo aún está deshabilitado.

## Analista: trabajo y resultados

Abra Órdenes de analista, revise las bandejas y seleccione el análisis disponible. Tome el trabajo de acuerdo con la asignación permitida. Complete la trazabilidad de la muestra y abra el formulario de resultados: la variante y versión de fórmula utilizadas forman parte de su origen.

Introduzca las variables solicitadas, compruebe unidades y resultados calculados y guarde antes de completar el análisis. Cierre técnicamente el trabajo cuando todos sus datos estén completos. Un resultado ya completado solo se corrige por el circuito autorizado y con motivo. El analista puede corregir sus propios resultados conforme a los controles vigentes; los de otro analista requieren Administración o Dirección Técnica.

El rol no permite ver precios ni administrar cotizaciones, usuarios o fórmulas; tampoco autorizar informes ni consultar la auditoría general. Un error de captura se informa y corrige con trazabilidad, sin sustituir registros por fuera del sistema.

## Dirección Técnica: revisión y emisión

Revise las órdenes y sus resultados, resuelva correcciones justificadas y compruebe que la orden pueda pasar a Informe. En Informes revise datos del expediente, muestra, método, unidad, resultado, referencias y observaciones. La sincronización con el origen y su hash permiten identificar cambios pendientes de incorporar.

Prepare la vista previa y gestione la revisión del cliente cuando corresponda. Antes de autorizar, compruebe la plantilla activa, los textos y las imágenes institucionales. Al emitir, elija explícitamente la firma cuando exista más de una y verifique el sello requerido. La emisión conserva el origen, su hash y el documento final; el QR lleva al verificador público. Una corrección posterior exige anulación/versionado y motivo conforme al flujo, sin editar silenciosamente un informe emitido.

La firma y el sello son recursos privados. Solo los usuarios autorizados pueden gestionarlos; el portal de verificación no debe exponer imágenes de firma descargables ni resultados privados. La verificación desde un teléfono y la aceptación de un formato oficial se registran como comprobaciones manuales separadas.

## Auditor

Abra Auditoría, filtre por fechas, entidad, acción o usuario conforme a las opciones disponibles y consulte los cambios antes/después. Exporte solo la evidencia necesaria y guárdela en una ubicación autorizada. El perfil AUDITOR no modifica datos ni permite operar solicitudes, resultados, firmas o usuarios. Una observación detectada se comunica al responsable del proceso; no se corrige desde auditoría.

## Cliente

La [guía del portal v2](manual-cliente-v2.md) y su [PDF](manual-cliente-v2.pdf) desarrollan el recorrido completo. Active la cuenta con el enlace personal recibido, establezca la clave y abra Mis procesos. Cada expediente muestra sus solicitudes, cotizaciones, decisiones y progreso. Revise la información antes de aprobar o pedir cambios; responder una cotización no registra un pago bancario automático.

Consulte Mis informes para descargar los documentos finales que le correspondan. El QR y la página de verificación permiten comprobar la referencia e integridad pública permitida; no autorizan el acceso al expediente de otro cliente. Si el correo está deshabilitado, solicite al laboratorio la resolución del acceso; no reutilice enlaces de otra persona.

## Incidencias frecuentes

| Situación | Acción |
| --- | --- |
| Cuenta bloqueada o clave incorrecta | No repita intentos indefinidamente; use recuperación o contacte a Administración. |
| No aparece una opción | Compruebe su rol y solicite revisión de permisos. |
| Conflicto de versión | Recargue y revise los cambios antes de reintentar. |
| Falta una imagen al emitir | Configure y seleccione firma/sello en el módulo autorizado; no omita la validación. |
| Correo encolado sin recepción | Consulte el estado de salida y la habilitación SMTP del ambiente. |
| PDF emitido incorrecto | Siga anulación/nueva versión con motivo; preserve el documento original. |

Para soporte entregue número de expediente, hora aproximada, acción y mensaje mostrado. No adjunte contraseñas, tokens ni documentos reales en tickets públicos.
