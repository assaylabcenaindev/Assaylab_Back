# Registro de cambios de Jira

**Estado global: NINGÚN CAMBIO APLICADO.** Jira no fue accedido por API (D-10: falta URL del sitio y correo de la cuenta). Este archivo es el registro de cambios **pendientes**. No afirmar que Jira fue actualizado hasta que cada fila tenga resultado `APLICADO` con fecha y verificación.

Proyecto: "Gomezcoello-Suarez", clave `GS`. Instantánea de origen: capturas S11 + tabla 23 de S03 (fecha de creación del tablero).

## 1. Restricciones

- No modificar: estimación original, fechas de vencimiento, sprint, fechas de sprint (D-18). No modificar workflow, permisos ni otros proyectos. No eliminar incidencias. No cerrar sin evidencia.
- Conservar la información existente: las descripciones se **amplían** con una sección "Plan técnico"; no se reemplaza texto previo.
- Antes de escribir cada incidencia: leer su versión actual y su historial reciente (`GET /rest/api/3/issue/{key}?expand=changelog`); si otra persona la cambió después de esta instantánea, conciliar antes de escribir.
- Las subtareas nuevas se crean **sin estimación** para no alterar las 616 h.

## 2. Procedimiento idempotente de sincronización

1. `GET /rest/api/3/myself` (verifica credenciales, sin imprimir el token).
2. `GET /rest/api/3/project/GS` y `GET /rest/api/3/issue/createmeta/GS/issuetypes` → confirmar tipos (`Epic`, `Historia`, `Tarea`, `Subtarea`) y campos obligatorios; registrar en §6.
3. `POST /rest/api/3/search/jql` con `jql: "project = GS ORDER BY key ASC"`, `fields: [summary, status, issuetype, parent, labels, timeoriginalestimate, duedate, customfield sprint, description, issuelinks, assignee, priority]`, paginar con `nextPageToken` hasta que no exista. Verificar que el total sea ≥ 50.
4. Por cada incidencia existente de §4: calcular la descripción nueva = descripción actual + bloque delimitado `--- Plan técnico (T-xxx) ---`. Si el bloque ya existe, reemplazar solo el bloque (idempotente).
5. Por cada creación de §5: buscar `project = GS AND labels = "plan-<T-xxx>"`. Si existe → actualizar; si no → crear con esa etiqueta. Nunca crear sin buscar antes.
6. Enlaces de §7: consultar `issuelinks` de la incidencia; crear el enlace "is blocked by" solo si no existe.
7. Timeout o error de red: **no reintentar a ciegas**; repetir la búsqueda por etiqueta/clave para comprobar si la operación se aplicó.
8. Registrar cada operación en §8 (fecha UTC, operación, clave, valor previo resumido, resultado).

Autenticación: HTTP Basic `JIRA_EMAIL:JIRA_API_TOKEN` desde variables de entorno contra `JIRA_BASE_URL`. Si el token es de alcance limitado (scoped), usar `https://api.atlassian.com/ex/jira/<cloudId>/…` con el `cloudId` obtenido de `JIRA_BASE_URL/_edge/tenant_info`.

## 3. Clasificación de las incidencias existentes

Clasificaciones (S01 §4): V = vigente y suficientemente definida; VI = vigente pero incompleta; IMP = implementada con evidencia; TPV = terminada pendiente de verificación; DUP = duplicada/solapada; CON = contradictoria; FA = fuera de alcance; BLQ = bloqueada por decisión.

| Clave | Tipo | Resumen | Sprint | Estim. | Estado Jira | Clasificación | Tareas del plan |
|---|---|---|---|---|---|---|---|
| GS-1 | Épica | Configuración Base y Seguridad | S1 | — | To Do | VI | T-001a/b/c, T-002…T-005 |
| GS-2 | Historia | US 1.1: Administrador gestiona usuarios y roles | S1 | 1d | To Do | VI | T-002, T-003 |
| GS-3 | Tarea | Tarea 1.1.1: Configurar .NET 10 y PostgreSQL | S1 | 2d | To Do | VI | T-001a, T-001b, T-001c, T-004 |
| GS-4 | Tarea | Tarea 1.1.2: UI/UX login y acceso por roles | S1 | 2d | To Do | VI | T-005, T-003 |
| GS-5 | Épica | Gestión de Solicitudes y Cotizaciones | S1–S2 | — | To Do | VI | T-000, T-010…T-016, T-020, T-021, T-024 |
| GS-6 | Historia | US 1.2: Registro de solicitudes con validación | S1 | 1d | To Do | VI | T-011 |
| GS-7 | Tarea | Tarea 1.2.1: Construir formulario web de recepción | S1 | 2d | To Do | VI (formulario actual contradice S09: C-09) | T-012 |
| GS-8 | Historia | US 1.3: Generación de cotizaciones y costos | S1 | 1d | To Do | VI | T-013, T-014 |
| GS-9 | Tarea | Tarea 1.3.1: Desarrollar motor de cálculo | S1 | 2d | To Do | VI; BLQ parcial (D-06) | T-015, T-010 |
| GS-10 | Historia | US 1.4: Calidad MVP 1 | S1 | 1d | To Do | VI | T-016 |
| GS-11 | Tarea | Tarea 1.4.1: Ejecutar pruebas del MVP 1 | S1 | 2d | To Do | VI; solapa con GS-10 (par historia/tarea, no duplicado) | T-016 |
| GS-12 | Historia | US 2.1: Editar y recotizar con historial de versiones | S2 | 1d | To Do | VI | T-020, T-024 |
| GS-13 | Tarea | Tarea 2.1.1: Implementar lógica de versionamiento en BD | S2 | 3d | To Do | VI | T-020 |
| GS-14 | Historia | US 2.2: Portal cliente - revisar cotización | S2 | 1d | To Do | VI; BLQ parcial (D-17) | T-021, T-022, T-025, T-028 |
| GS-15 | Tarea | Tarea 2.2.1: Construir dashboard del Portal del Cliente | S2 | 3d | To Do | VI | T-021, T-023 |
| GS-16 | Épica | Pagos y Órdenes de Trabajo | S2–S3 | — | To Do | VI | T-026, T-027, T-030, T-044 |
| GS-17 | Historia | US 2.3: Confirmar administrativamente el pago | S2 | 1d | To Do | V | T-026 |
| GS-18 | Tarea | Tarea 2.3.1: Pantalla validación de pago | S2 | 2d | To Do | V | T-026 |
| GS-19 | Historia | US 2.4: Calidad MVP 2 | S2 | 1d | To Do | VI | T-027 |
| GS-20 | Tarea | Tarea 2.4.1: Ejecutar pruebas del MVP 2 | S2 | 2d | To Do | VI | T-027 |
| GS-21 | Historia | US 3.1: Generar orden de trabajo | S3 | 1d | To Do | V | T-030 |
| GS-22 | Tarea | Tarea 3.1.1: Reglas de negocio para órdenes | S3 | 3d | To Do | VI | T-030, T-044 |
| GS-23 | Épica | Ejecución Técnica y Resultados | S3–S4 | — | To Do | VI | T-031…T-034, T-040 |
| GS-24 | Historia | US 3.2: Consultar bandeja de órdenes | S3 | 1d | To Do | VI (faltan reglas de S02 l.12) | T-031 |
| GS-25 | Tarea | Tarea 3.2.1: Construir UI de bandejas del analista | S3 | 2d | To Do | VI | T-031 |
| GS-26 | Historia | US 3.3: Registrar resultados y avances | S3 | 1d | To Do | VI | T-032 |
| GS-27 | Tarea | Tarea 3.3.1: Formulario dinámico para resultados | S3 | 3d | To Do | VI; BLQ parcial (D-05) | T-032, T-033 |
| GS-28 | Historia | US 3.4: Calidad MVP 3 | S3 | 1d | To Do | VI | T-034 |
| GS-29 | Tarea | Tarea 3.4.1: Ejecutar pruebas del MVP 3 | S3 | 2d | To Do | VI | T-034 |
| GS-30 | Historia | US 4.1: Registrar correcciones y cierre técnico | S4 | 1d | To Do | V | T-040 |
| GS-31 | Tarea | Tarea 4.1.1: Programar bloqueos de cierre técnico | S4 | 2d | To Do | V | T-040 |
| GS-32 | Épica | Emisión de Informes y Trazabilidad | S4–S5 | — | To Do | VI | T-041, T-042, T-045, T-050…T-053, T-056 |
| GS-33 | Historia | US 4.2: Consultar trazabilidad de auditoría | S4 | 1d | To Do | VI (la captura debe existir desde S1: C-13) | T-041 |
| GS-34 | Tarea | Tarea 4.2.1: Construir vista de auditoría (logs) | S4 | 2d | To Do | VI | T-041 |
| GS-35 | Historia | US 4.3: Revisar vista previa del informe | S4 | 1d | To Do | VI | T-042 |
| GS-36 | Tarea | Tarea 4.3.1: Desarrollar exportación preliminar a PDF | S4 | 3d | To Do | VI (el motor PDF se necesita en S2: T-023) | T-042 |
| GS-37 | Historia | US 4.4: Calidad MVP 4 | S4 | 1d | To Do | VI | T-045 |
| GS-38 | Tarea | Tarea 4.4.1: Ejecutar pruebas del MVP 4 | S4 | 2d | To Do | VI | T-045 |
| GS-39 | Historia | US 5.1: Autorizar informe final con QR y firma | S5 | 1d | To Do | VI; BLQ parcial (D-14) | T-050 |
| GS-40 | Tarea | Tarea 5.1.1: Generar código QR dinámico | S5 | 2d | To Do | V | T-050 |
| GS-41 | Tarea | Tarea 5.1.2: Incrustar firma institucional en PDF | S5 | 2d | To Do | V | T-050 |
| GS-42 | Historia | US 5.2: Enviar notificaciones por correo | S5 | 1d | To Do | CON parcial (correo se necesita desde S2: C-11) | T-051 (y T-022 en S2) |
| GS-43 | Tarea | Tarea 5.2.1: Integrar servicio SMTP y adjuntos | S5 | 3d | To Do | CON parcial ("SMTP" vs Amazon SES: C-03) | T-051, T-056 |
| GS-44 | Historia | US 5.3: Cliente descarga informe final | S5 | 1d | To Do | V | T-052 |
| GS-45 | Tarea | Tarea 5.3.1: Endpoint de descarga segura en Portal | S5 | 2d | To Do | V | T-052 |
| GS-46 | Tarea | Tarea 5.3.2: Ejecutar pruebas finales del MVP 5 | S5 | 4d | To Do | VI | T-053 |
| GS-47 | Épica | Documentación Técnica y Despliegue | S5 | — | To Do | VI | T-054, T-055a…f |
| GS-48 | Historia | US 5.4: Elaborar documentación técnica y despliegue | S5 | 1d | To Do | VI | T-054 |
| GS-49 | Tarea | Tarea 5.4.1: Redactar alcance y manuales de sistema | S5 | 3d | To Do | VI | T-054 |
| GS-50 | Tarea | Tarea 5.4.2: Desplegar contenedores Docker en VPS Linux | S5 | 2d | To Do | VI; BLQ (D-21, D-22); producción requiere autorización humana | T-055a…T-055f |

Ninguna incidencia es IMP ni TPV (nada está implementado ni marcado como terminado). No hay duplicados reales ni incidencias fuera de alcance.

## 4. Actualizaciones pendientes de incidencias existentes

Para todas las incidencias GS-1…GS-50 (mismo patrón):

| Campo | Valor previo | Valor nuevo | Justificación |
|---|---|---|---|
| Descripción | Leer antes de escribir (no visible en S11) | Texto previo + bloque "Plan técnico": tareas del plan, resultado esperado, requisitos (`REQ-…`), criterios de aceptación y pruebas (`PR-…`) copiados de `TASKS.md`, enlace a `docs/planificacion/TASKS.md` en el repo backend | S01 §4: completar tareas existentes antes de crear otras |
| Etiquetas | Leer | + `plan-v1` y `plan-<T-xxx>` por cada tarea asociada | Idempotencia y trazabilidad |
| Estimación, fechas, sprint, prioridad, estado | — | **Sin cambio** | D-18 |

Cambios específicos adicionales:

| Clave | Cambio | Justificación |
|---|---|---|
| GS-43 | Agregar al bloque del plan: "Proveedor definido: Amazon SES (S01, S04 diap.14); 'SMTP' del título se interpreta como SMTP de SES o API v2". **No** cambiar el título sin aprobación. | C-03 |
| GS-42 | Nota: el mecanismo de correo se adelanta a S2 como subtarea de GS-14 (T-022); aquí queda la integración real SES. | C-11 |
| GS-33 | Nota: la captura de auditoría se implementa en S1 (T-004); aquí queda la consulta. | C-13 |
| GS-36 | Nota: el motor PDF se implementa en S2 (T-023); aquí quedan las plantillas de informe. | Dependencia real |
| GS-50 | Nota: la promoción a producción requiere autorización humana explícita (T-055f). | S01 §6, §14 |
| GS-7 | Nota: el formulario debe seguir el formato S09 rev. 01; el actual del frontend no lo sigue. | C-09 |

## 5. Creaciones pendientes (sin estimación)

| Etiqueta (clave de idempotencia) | Tipo | Padre | Resumen | Sprint |
|---|---|---|---|---|
| `plan-T-000` | Tarea (en épica GS-5) | GS-5 | [T-000] Recopilar insumos de negocio de la empresa (informes, precios, formatos) | S1 |
| `plan-T-001a` | Subtarea | GS-3 | [T-001a] Solución backend base .NET 10 | S1 |
| `plan-T-001b` | Subtarea | GS-3 | [T-001b] PostgreSQL, EF Core, migraciones y pruebas de integración | S1 |
| `plan-T-001c` | Subtarea | GS-3 | [T-001c] CI del backend | S1 |
| `plan-T-004` | Subtarea | GS-3 | [T-004] Auditoría transversal (captura) | S1 |
| `plan-T-005` | Subtarea | GS-4 | [T-005] Saneamiento del frontend y CI FE | S1 |
| `plan-T-010` | Subtarea | GS-9 | [T-010] Catálogo de análisis y precios versionados | S1 |
| `plan-T-022` | Subtarea | GS-14 | [T-022] Bandeja de salida de correo y plantillas de correo | S2 |
| `plan-T-025` | Subtarea | GS-14 | [T-025] Notificaciones internas (campana) | S2 |
| `plan-T-028` | Subtarea | GS-14 | [T-028] Manual guía del cliente v1 | S2 |
| `plan-T-023` | Subtarea | GS-15 | [T-023] Motor documental: plantillas, PDF y archivos | S2 |
| `plan-T-024` | Subtarea | GS-12 | [T-024] Procesos: búsqueda y reenvío de cotización | S2 |
| `plan-T-044` | Subtarea | GS-22 | [T-044] Documento de orden de trabajo | S3 |
| `plan-T-033` | Subtarea | GS-27 | [T-033] Motor de fórmulas versionadas | S3 |
| `plan-T-056` | Subtarea | GS-43 | [T-056] Dominio y Amazon SES listos para producción | S4 |
| `plan-T-055a` … `plan-T-055f` | Subtarea (6) | GS-50 | [T-055a] Contenerización · [T-055b] Pruebas contenerizadas · [T-055c] Staging OVH · [T-055d] Respaldo y restauración · [T-055e] Regresión, reversión y candidata · [T-055f] Promoción a producción (autorización humana) | S5 |

Total: 1 tarea + 20 subtareas. Ninguna altera el alcance aprobado: descomponen historias/tareas existentes o hacen explícitas dependencias ya implícitas en S02/S03.

## 6. Campos, tipos y transiciones del proyecto

Pendiente de inspección por API. Completar aquí: tipos disponibles, campos obligatorios por tipo, id del campo Sprint, transiciones disponibles por estado, estados reales del workflow (para confirmar el mapeo de `PROTOCOLO_MULTIAGENTE.md` §12).

## 7. Enlaces de dependencia pendientes ("is blocked by")

| Incidencia | Bloqueada por | Origen en el plan |
|---|---|---|
| GS-2 | GS-3 | T-002 ← T-004 ← T-001b |
| GS-4 | GS-2 | T-003 ← contrato de T-002 |
| GS-6 | GS-2, GS-9 | T-011 ← T-002, T-010 |
| GS-7 | GS-6, GS-4 | T-012 ← T-011, T-003 |
| GS-8 | GS-6, GS-9 | T-013 ← T-011, T-015, T-010 |
| GS-10, GS-11 | GS-4, GS-7, GS-8 | T-016 |
| GS-12, GS-13 | GS-8 | T-020 ← T-013 |
| GS-14, GS-15 | GS-8 | T-021 ← T-013, T-022, T-023 |
| GS-17, GS-18 | GS-14 | T-026 ← T-021 |
| GS-19, GS-20 | GS-12, GS-14, GS-17 | T-027 |
| GS-21, GS-22 | GS-17 | T-030 ← T-026 |
| GS-24, GS-25 | GS-21 | T-031 ← T-030 |
| GS-26, GS-27 | GS-24 | T-032 ← T-031, T-033 |
| GS-28, GS-29 | GS-26 | T-034 |
| GS-30, GS-31 | GS-26 | T-040 ← T-032 |
| GS-33, GS-34 | GS-3 | T-041 ← T-004 |
| GS-35, GS-36 | GS-30, GS-15 | T-042 ← T-040, T-023 |
| GS-37, GS-38 | GS-30, GS-33, GS-35 | T-045 |
| GS-39, GS-40, GS-41 | GS-35 | T-050 ← T-042 |
| GS-42, GS-43 | GS-14 | T-051 ← T-022 |
| GS-44, GS-45 | GS-39, GS-14 | T-052 ← T-050, T-021 |
| GS-46 | GS-39, GS-42, GS-44 | T-053 |
| GS-48, GS-49 | GS-46 | T-054 ← T-053 |
| GS-50 | GS-46 | T-055a ← T-053 |

## 8. Bitácora de operaciones

| Fecha UTC | Operación | Clave | Valor previo (resumen) | Resultado | Sesión |
|---|---|---|---|---|---|
| 2026-09-29 | Intento de acceso | — | — | NO REALIZADO: faltan `JIRA_BASE_URL` y `JIRA_EMAIL` (D-10). El token no se usó contra ningún sitio no confirmado. | Planificación inicial (Claude) |
