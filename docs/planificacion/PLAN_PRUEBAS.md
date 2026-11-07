# Plan de pruebas

Alineado con S03 §5 (pruebas por sprint, criterios de cierre de release) y con la plantilla de S03 §6.3 (estrategia, trazabilidad requisito → prueba → evidencia, casos críticos, resultados por iteración, evidencia en CI).

## 1. Estados de una prueba

`DEFINIDA` (existe en este plan) → `IMPLEMENTADA` (existe código o guion) → `EJECUTADA` → `APROBADA` | `FALLIDA` | `BLOQUEADA` (no pudo ejecutarse; indicar causa).
Nunca se registra `APROBADA` sin salida de ejecución guardada como evidencia. Compilar no es probar; no tener pruebas no es aprobar.

Al 2026-09-29 UTC todas las pruebas de §6 están `DEFINIDA`. Única ejecución real: línea base del frontend (§3).

## 2. Niveles

| Nivel | Herramienta | Qué cubre | Cuándo |
|---|---|---|---|
| U — Unitaria BE | xUnit | Dominio: máquinas de estado, cálculo de cotización, evaluador de fórmulas, numeración, reglas de permisos | Cada cambio del módulo; pre-merge en CI |
| I — Integración BE | xUnit + Testcontainers PostgreSQL | Repositorios, migraciones, transacciones, concurrencia, restricciones únicas, auditoría append-only | Cada cambio que toca persistencia; pre-merge |
| A — API/contrato | xUnit + `WebApplicationFactory` | Endpoints, códigos HTTP, ProblemDetails, autorización por rol (matriz), idempotencia, ETag | Cada cambio de endpoint o permiso; pre-merge |
| UF — Unitaria FE | Karma + Jasmine | Servicios, guardas por rol, formularios y validaciones | Cada cambio FE; pre-merge |
| E — Extremo a extremo | Playwright (propuesta) contra BE + FE + PostgreSQL | Flujos de usuario completos | Cierre de cada release (MVP n) y regresión completa |
| M — Manual guiada | Guion + capturas | Usabilidad, documentos PDF, correos reales, compatibilidad de navegadores | Cierre de release y UAT |
| O — Operación | Scripts + guion | Servicios VPS, persistencia, respaldo/restauración y reversión | Solo fase final (T-055*) |

## 3. Línea base registrada

| Fecha UTC | Repo @ commit | Comando | Resultado |
|---|---|---|---|
| 2026-09-29 | R-FE @ `0f2e00e` | `npm ci` | OK |
| 2026-09-29 | R-FE @ `0f2e00e` | `npx ng build` | OK |
| 2026-09-29 | R-FE @ `0f2e00e` | `npx ng test --watch=false --browsers=ChromeHeadless` | 2 ejecutadas: 1 aprobada, **1 fallida** (`App should render title`, DEF-06, preexistente) |
| 2026-09-29 | R-BE @ `151723e` | — | Sin código ni pruebas |

Todo agente ejecuta la línea base de lo que va a tocar **antes** de cambiarlo y registra los fallos preexistentes en su entrega; no los mezcla con fallos nuevos.

## 4. Política de regresión

| Tipo de cambio | Pruebas mínimas |
|---|---|
| Trivial (texto, estilo, documentación) | Build + pruebas del archivo/módulo tocado |
| Lógica de un módulo | U + I + A del módulo |
| Contrato de API | A del módulo + UF de los servicios FE consumidores + E del flujo afectado |
| Permisos o autenticación | PR-ACC-03 completa (matriz) + E de login por rol |
| Esquema / migración | I completa + migración desde la base anterior con datos + E del flujo afectado |
| Componente compartido (FE `shared/`, BE `Infrastructure`) | Suites de todos los módulos que lo usan |
| Cierre de release (MVP n) | Todas las U/I/A/UF + E de los flujos de ese release y anteriores |
| Candidata a producción | Todo lo anterior en el entorno contenerizado de staging + PR-OPS-* |

## 5. Evidencia requerida

Cada prueba ejecutada deja: comando o guion, commit(s) probados (BE y FE si aplica), fecha UTC, entorno, salida resumida (conteos) y ubicación del reporte completo (artefacto de CI o archivo en `docs/evidencias/<tarea>/` del repo correspondiente). Las capturas no deben contener datos personales reales ni secretos.

## 6. Catálogo de pruebas

Nivel: ver §2. Todas `DEFINIDA`.

### Acceso
| ID | Nivel | Caso | Resultado esperado |
|---|---|---|---|
| PR-ACC-01 | A, E | Acceso sin token a cada endpoint protegido y a cada ruta FE | 401 / redirección a login |
| PR-ACC-02 | A | Crear usuario por rol; asignar y quitar rol | Solo `USUARIOS_GESTIONAR`; auditado |
| PR-ACC-03 | A | Matriz rol × endpoint de ARQUITECTURA §7 (casos permitidos y denegados) | Permitidos 2xx, denegados 403; 100 % de endpoints críticos cubiertos |
| PR-ACC-04 | A | Deshabilitar usuario; intento de eliminarlo | Login rechazado; no existe eliminación física |
| PR-ACC-05 | A, E | Cambio de clave, recuperación, cambio obligatorio en primer ingreso | Flujo completo; token de recuperación de un uso |
| PR-ACC-06 | UF, E | Menú y pantalla inicial por rol | Cada rol ve solo sus opciones |

### Solicitud
| ID | Nivel | Caso | Resultado esperado |
|---|---|---|---|
| PR-SOL-01 | A, E | Registrar solicitud con todos los bloques de S09 incluidos los condicionales | Persistida completa; lectura idéntica |
| PR-SOL-02 | UF, E | Elegir caso de estudio y marcar análisis | Solo análisis del caso; selección guardada |
| PR-SOL-03 | U, A | Solicitud sin datos mínimos intenta pasar a cotización | Estado `INCOMPLETA`; 422 con campos faltantes |
| PR-SOL-04 | I | 50 creaciones concurrentes de solicitudes | Números de orden únicos, consecutivos, sin huecos por transacción confirmada |

### Cotización
| ID | Nivel | Caso | Resultado esperado |
|---|---|---|---|
| PR-COT-01 | A, E | Generar cotización desde solicitud completa agregando ítems | Líneas y total correctos |
| PR-COT-02 | I | Cambiar precio después de emitir | La cotización emitida no cambia; la nueva usa el precio nuevo |
| PR-COT-03 | U | Cálculo de subtotal, descuento, impuesto y redondeo (D-06) | Valores exactos con `decimal` |
| PR-COT-04 | I, A | Recotización | Nueva versión; anterior `REEMPLAZADA` e intacta (hash del PDF igual) |
| PR-COT-05 | U | Transiciones inválidas de estado | Rechazadas por el dominio |
| PR-COT-06 | A, E | Reenviar desde Procesos | Correo con cotización y manual, sin contraseña ni token de activación |

### Portal
| ID | Nivel | Caso | Resultado esperado |
|---|---|---|---|
| PR-POR-01 | I, A | Primera emisión para un correo nuevo; segunda emisión para el mismo correo | Se crea una sola cuenta CLIENTE |
| PR-POR-02 | A, S | Primer correo; activar; repetir enlace; enlace vencido; correos posteriores | Primero: enlace de un solo uso + manual + cotización; activación permite definir clave una vez; reutilizado/vencido se rechaza; siguientes sin enlace ni contraseña |
| PR-POR-03 | A, E | Aprobar; rechazo definitivo; recotizar sin comentario; recotizar con comentario | Estados correctos; recotizar sin comentario → 422 |
| PR-POR-04 | A | Decisión del cliente | Evento en auditoría y notificación interna |
| PR-POR-05 | A | Cliente A intenta ver proceso o documento del cliente B | 403/404 sin filtrar existencia |
| PR-POR-06 | A, E | Descarga del informe final | Solo propietario; SHA-256 del archivo coincide |

### Procesos, notificaciones y correo
| ID | Nivel | Caso | Resultado esperado |
|---|---|---|---|
| PR-PRO-01 | A, E | Búsqueda por nombre parcial, RUC/CI exacto y número de orden | Resultados correctos con estado |
| PR-NOT-01 | A, UF | Cada evento de D-26 | Notificación al rol/usuario correcto; marcar leída |
| PR-MAIL-01 | I | Worker de bandeja de salida con proveedor falso | Envío único por clave de idempotencia |
| PR-MAIL-02 | I | Proveedor falla N veces | Reintentos con retroceso; `FALLIDO` + notificación; reintento manual posible |
| PR-MAIL-03 | M | Envío real por Brevo en staging desde el remitente corporativo | Dominio autenticado; DKIM/DMARC válidos en cabeceras; recepción y trazabilidad comprobadas sin enviar a clientes reales |

### Pago y órdenes de trabajo
| ID | Nivel | Caso | Resultado esperado |
|---|---|---|---|
| PR-PAG-01 | A | Registrar pago en cotización no aprobada | Rechazado |
| PR-OT-01 | I, A | Pago = Sí | Se crea exactamente una OT con el mismo número de orden |
| PR-OT-02 | I | Doble envío concurrente de "pagado" | Una sola OT (restricción única + idempotencia) |
| PR-OT-03 | A, E | Bandeja general con dos analistas | Ambos ven la OT y su avance |
| PR-OT-04 | A, E | "¿Agregar a tu bandeja?" Sí / No | Sí: aparece en personal y sigue en general; No: sin cambios |
| PR-OT-05 | A, E | Segundo analista toma la misma OT | Ambos pueden editar; auditoría por usuario |
| PR-OT-06 | A | OT completada | Sale de la general; figura como completada en la personal |

### Resultados
| ID | Nivel | Caso | Resultado esperado |
|---|---|---|---|
| PR-RES-01 | A, E | Guardar avance parcial, cerrar sesión, volver | Datos intactos |
| PR-RES-02 | U | Evaluador de fórmulas con los casos de los 10 informes de referencia (D-05) | Resultados iguales a los históricos con la precisión del laboratorio |
| PR-RES-03 | A, E | Campo sin fórmula | Valor literal llega al informe |
| PR-RES-04 | I | Dos analistas editan el mismo resultado | El segundo recibe 409/412; nada se pierde; auditoría antes/después |
| PR-RES-05 | A | Corrección sin motivo / con motivo | 422 / guardada con historial |
| PR-RES-06 | A | Enviar a informe con análisis pendientes | Rechazado |
| PR-RES-07 | I | Nueva versión de fórmula | Resultados previos conservan la versión usada |
| PR-RES-08 | E | Cambio de usuario a mitad de la OT | Sin pérdida de datos (REQ-RNF-04) |

### Informes y documentos
| ID | Nivel | Caso | Resultado esperado |
|---|---|---|---|
| PR-INF-01 | A, M | Vista previa | PDF sin encabezado ni logos; enviada por correo; no visible en portal |
| PR-INF-02 | A, E | Revisión con corrección solicitada y luego autorización | Estados y auditoría correctos |
| PR-INF-03 | A, M | Emisión final | Encabezado, firma de la titular, QR legible que abre el portal |
| PR-INF-04 | A, E | Entrega | Correo enviado y documento en el portal |
| PR-INF-05 | A | Firmar sin permiso o con firma ajena | 403 |
| PR-INF-06 | I | Cambiar plantilla, precio, cliente o resultado tras emitir | Informe emitido idéntico (hash); corrección solo por anulación + nueva versión |
| PR-DOC-01 | M | PDF de cotización vs formato de la empresa (X02) | Aprobado por la empresa |
| PR-DOC-02 | M | PDF de OT vs formato (X03) | Aprobado por la empresa |
| PR-DOC-03 | I | Nueva versión de plantilla | Documentos anteriores referencian su versión |

### Auditoría
| ID | Nivel | Caso | Resultado esperado |
|---|---|---|---|
| PR-AUD-01 | I | Cada acción crítica de los módulos | Evento con usuario, fecha, acción, entidad, antes/después, resultado |
| PR-AUD-02 | I | `UPDATE`/`DELETE` sobre auditoría con el usuario de la aplicación | Denegado por la base |
| PR-AUD-03 | A, E | Auditor consulta y exporta; intenta modificar datos | Consulta OK; modificación 403 |

### No funcionales y operación
| ID | Nivel | Caso | Resultado esperado |
|---|---|---|---|
| PR-UAT-01 | M | Usuarios de la empresa ejecutan los flujos principales | ≥ 80 % sin errores críticos (REQ-RNF-03) |
| PR-PERF-01 | M/scripts | Operaciones frecuentes con volumen justificado (el de los 10 informes × escenarios de prueba; volumen real a confirmar) | 3–5 s o menos |
| PR-COMP-01 | M | Chrome, Edge, Firefox; escritorio y móvil (Android/iOS) | Flujos principales sin errores |
| PR-SEC-01 | M/A | HTTPS, cabeceras, CORS, cookies, secretos fuera del repositorio | Cumple ARQUITECTURA §7 y §13 |
| PR-CI-01 | CI | Workflow de BE y FE en PR a la rama de integración | Build + pruebas ejecutadas y visibles |
| PR-OPS-01 | O | Stack contenerizado en staging: conectividad, persistencia tras reinicio, aislamiento de producción | OK |
| PR-OPS-02 | O | Respaldo y restauración en entorno limpio | Datos y archivos restaurados; hashes coinciden |
| PR-OPS-03 | O | Migraciones en staging desde una copia de datos | Sin pérdida |
| PR-OPS-04 | O | Reversión a la versión anterior | Servicio restablecido según guion |

## 7. Resultados por iteración

Se registra al cerrar cada release en `ESTADO_PROYECTO.md` §4: pruebas ejecutadas, % aprobadas, defectos por severidad, correcciones y regresión de lo corregido (formato exigido por S03 §6.3).
