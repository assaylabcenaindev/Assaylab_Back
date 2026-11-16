# T-031 / GS-25 — Causa reproducida del bloqueo al abrir Mis análisis

Estado: corrección local; publicación, CI remoto y despliegue no ejecutados por instrucción del usuario. No modifica registros de laboratorio, fórmulas, migraciones ni credenciales.

## Problema y causa comprobada

Los intentos anteriores acotaron las peticiones y redujeron consultas simultáneas, pero no resolvieron este bloqueo. Se retiró el contador y el mensaje «La conexión tiene un límite de 20 segundos» de la interfaz. Los límites internos de las peticiones siguen siendo controles técnicos, no la solución de esta regresión.

El getter `seccionesOrden` construía grupos con identidad nueva en cada comprobación de Angular. El `ngFor` exterior, sin `trackBy`, destruía y reconstruía las filas. Cuando una fila propia pendiente necesitaba seleccionar una variante, se creaba un `NgModel`; su inicialización programaba otra comprobación, que volvía a destruir el selector y crear otro `NgModel`. El ciclo se repetía antes de que la pantalla pudiera mostrar el detalle.

Se reprodujo con una prueba del componente real, su plantilla y FormsModule en Angular 20 con detección sin Zone.js. Antes de corregir: **25 pruebas correctas y una fallida**, con el error:

```text
NG0103: Infinite change detection while refreshing application views.
```

Los ensayos anteriores con listas vacías o análisis directos no instanciaban ese selector y no cubrían el caso que bloqueaba al usuario. Por eso una respuesta HTTP correcta no bastaba como prueba del funcionamiento de la pantalla.

## Cambio

- Se conservan los grupos mientras no cambia la lista de análisis.
- Cada grupo tiene una clave estable por muestra y sección; `trackBy` conserva los grupos y las filas por ID aun cuando el refresco recibe objetos nuevos.
- El selector mantiene su identidad y selección al actualizar el avance. Los cambios de responsable siguen reflejándose: desaparecen los controles propios cuando corresponde.
- La apertura muestra únicamente «Cargando orden…» y conserva el cierre del diálogo. No expone segundos, límites ni detalles de conexión.
- Se mantienen las restricciones de reserva, selección de variantes y permisos; no se simulan respuestas ni se ocultan errores de servidor.

## Verificación realizada

1. Consulta real de solo lectura con la identidad del usuario exacto indicado por el usuario, obtenida de PostgreSQL, con sus roles y permisos vigentes. Credenciales leídas en memoria desde User Secrets; sin usar su contraseña, sin persistir ni mostrar tokens.
2. Bandejas y detalle a través de `http://127.0.0.1:460/api/v1/ot/…`: HTTP 200. Detalle con doce análisis y un análisis propio pendiente con varias variantes. Lecturas secuenciales y concurrentes del detalle: aproximadamente 1,13 segundos. Ese caso sí activa la condición que faltaba en la regresión anterior.
3. Regresión de identidad del selector: antes fallaba con NG0103; después pasa.
4. Regresión asíncrona con doce análisis, resultados completados y un selector de tres variantes: abre el detalle, termina la carga, conserva la variante elegida tras recibir objetos nuevos y refleja el cambio de responsable sin volver al bucle.
5. Suite frontend completa: **220 pruebas aprobadas**. Compilación de producción y control preventivo de seguridad aprobados; `npm audit --omit=dev --audit-level=high`: cero vulnerabilidades.
6. Frontend HTTP 200 y readiness de API HTTP 200. El módulo JavaScript servido por el servidor local contiene ambas claves de identidad y ya no contiene el contador ni el mensaje técnico.
7. Lectura con claims elevados de un cliente sigue rechazada (403); cancelación HTTP seguida de lectura correcta comprobadas. No se cambiaron permisos ni se utilizó otra cuenta para sustituir el caso reportado.

Comandos reproducibles del frontend:

```powershell
npm run test:ci
npm run build
npm run check:security
npm audit --omit=dev --audit-level=high
```

La suite ejecuta pruebas automatizadas no visuales del componente, sin Playwright, Computer Use ni navegación automatizada de la sesión del usuario. La aceptación visual corresponde al usuario. No se promete disponibilidad indefinida de una conexión externa; esta evidencia identifica y cubre el bucle reproducido en la interfaz.

Base de trabajo: BE `1aad8163b20bc63e3702a841318ee288bdbdccf7` + FE `fa7c2cd1fdf8b958e32dd4330492959264be4e80`, ambos `developer`, más los cambios locales documentados de cotización, portal, guía y esta corrección. No representa un SHA nuevo publicado. Jira GS-25 consultado en modo lectura: Finalizada, sin alterar su estado, fechas ni sprint. La copia frontend de planificación se conserva generada desde el último commit y se regenerará cuando se autorice publicar.
