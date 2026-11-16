# T-031 — Espera de apertura, permisos y refresco de órdenes

Fecha: 2026-11-13. Jira GS-25. Base publicada BE@1aad8163b20bc63e3702a841318ee288bdbdccf7 + FE@fa7c2cd1fdf8b958e32dd4330492959264be4e80, ramas developer. Trabajo local acumulado sin confirmar: este cambio conserva las ampliaciones de cotización, portal y guía del cliente.

## Diagnóstico y alcance

El usuario reportó otra apertura detenida en «Abriendo orden…». Las lecturas diagnósticas de su orden con un analista asignado respondieron HTTP 200, con doce análisis, tanto secuencialmente como al competir con las bandejas. Por ello no se afirma haber reproducido un bloqueo continuo ni una única causa del clic reportado.

Los registros sí mostraban un corte Npgsql/SocketException 10054; el rastro observado correspondía al lector de correo de salida, por lo que no prueba por sí solo que la consulta del detalle fallase en ese instante. La revisión encontró dos brechas: la autorización consultaba la base sin cancelación propia antes de comenzar el límite de la lectura; el refresco consultaba tres bandejas y el detalle simultáneamente cada ocho segundos por sesión. El cambio reduce esa presión y hace recuperables las esperas.

## Comportamiento resultante

- Autorización: usuario existente, bloqueo de acceso y roles vigentes se leen de PostgreSQL, no de permisos antiguos del token. Cada intento abre un contexto nuevo; ambas consultas reciben RequestAborted. Presupuesto total de seis segundos. Si se agota la conexión, el manejador produce un fallo transitorio que se responde como 503; no se convierte en 401 ni en cierre de sesión.
- Las reglas de bloqueo conservan LockoutEnabled y LockoutEnd. Los permisos se resuelven desde la matriz actual y admiten las alternativas existentes. Las regresiones PostgreSQL de usuario deshabilitado y rol degradado se adaptaron a la nueva inyección y quedaron compiladas.
- Bandejas/detalle: presupuesto total de doce segundos con un contexto nuevo por intento y hasta tres intentos ante cortes transitorios. La espera entre intentos respeta la cancelación; errores de datos no se reintentan. No se extienden estos cambios a reintentar escrituras indiscriminadamente.
- Frontend: la apertura cancela bandejas/refrescos pendientes, espera una sola respuesta y termina como máximo a los veinte segundos. Muestra tiempo transcurrido y Cancelar apertura. Una lectura vacía o fallida ofrece Reintentar y Cerrar; no reinicia sola la apertura. Una petición anterior no modifica la apertura siguiente.
- Refresco: cada quince segundos, solo se consulta el detalle abierto o la pestaña de bandeja visible. Las otras pestañas conservan sus últimos contadores y se consultan al seleccionarlas; Actualizar recarga las bandejas. Se pausa cuando la pestaña del navegador está oculta y se espacian fallos repetidos a quince, treinta y sesenta segundos. Un error conserva el contenido anterior y muestra el aviso de información pendiente de actualizar.
- Las lecturas usan errores locales para evitar avisos globales duplicados. Los permisos y el estado se vuelven a validar al efectuar las acciones sobre una orden o análisis.

## Comprobaciones

1. Frontend: 218 pruebas aprobadas. Nuevas regresiones: apertura prioritaria frente a bandejas pendientes, consulta exclusiva del detalle, lectura vacía, contador y finalización a veinte segundos sin reinicio automático, preservación de datos y pausa de reintentos ante fallo. Se conservan las pruebas de cambio de orden, respuesta tardía, cierre y reintento.
2. Backend: 95 unitarias y 17 verificaciones locales aprobadas (once de contrato y seis de lectura/cancelación/permisos). Cubren contexto nuevo tras corte, ausencia de reintento ante error de datos, cancelación antes/durante la lectura y restricciones de roles actuales. No se ejecuta Docker ni la suite completa PostgreSQL aislada; esta queda para CI cuando se autorice publicar.
3. Formato dotnet, Release backend (cero errores/advertencias), build Angular y seguridad preventiva frontend aprobados. Sin migraciones ni cambios de fórmulas, reservas de análisis, resultados, cuentas o documentos para producir evidencia.
4. Lecturas reales por el proxy 460 con credencial efímera en memoria de un analista ya asignado: bandejas y detalle HTTP 200, doce análisis. Se ensayaron lecturas secuenciales y concurrentes. Una comprobación posterior midió aproximadamente 0,5-1,6 segundos secuencial y hasta 3,3 segundos con competencia; son observaciones de esta sesión, no tiempos garantizados.
5. Un token diagnóstico con claims elevados, pero correspondiente a un usuario con rol actual CLIENTE, recibió HTTP 403 al intentar acceder a la orden. No se alteraron roles. La cancelación HTTP de una apertura y la siguiente consulta satisfactoria comprueban que se puede volver a abrir sin modificar la orden.
6. API reiniciada en 5587 con configuración Development y frontend en 460. Durante el arranque se descartó una consulta temprana al proxy antes de que la API estuviera lista; las verificaciones se repitieron tras el arranque. No se presenta esa respuesta temprana como un defecto reproducido del detalle.

## Límites y publicación

Los cortes externos de Supabase o de la red siguen siendo posibles. La corrección establece presupuestos, cancelación, menor carga de consultas y recuperación visible; no promete disponibilidad absoluta de un proveedor externo. No se interrumpió deliberadamente Supabase ni se mataron conexiones del servidor para simular una caída.

Sin navegador automatizado por instrucción del usuario: comprobaciones de componentes, HTTP y registros; revisión visual interactiva a cargo del usuario. Sin commit, push ni deploy. La reserva y documentación quedan locales; la copia generada de planificación frontend se sincronizará cuando se autorice publicar. No se toca main ni se modifican fechas o sprints de Jira.
