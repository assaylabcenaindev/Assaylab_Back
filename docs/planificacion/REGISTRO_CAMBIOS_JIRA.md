# Registro de cambios de Jira

## Actualización 2026-11-26 — conciliación autorizada con entregas publicadas

- GS-41 (firma institucional), GS-44 (descarga del cliente) y GS-45 (endpoint
  protegido) pasan a `Finalizada`, con comentarios de evidencia por componente.
- GS-32, GS-47, GS-48 y GS-49 pasan de `Tareas por hacer` a `En curso`:
  hay trabajo real publicado, pero no se afirma cierre de las épicas o manuales.
- Se leyeron las incidencias y su historial antes de escribir. Se verificaron
  estado final y preservación de campos personalizados, sprints, fechas,
  estimaciones, responsables, resúmenes, descripciones y etiquetas.
- GS-39/GS-40 siguen abiertos por verificación móvil; GS-42/GS-43 y GS-65 por
  configuración/entrega definitiva del correo en staging. No se cerraron pruebas
  finales, GS-74, documentación definitiva ni tareas de VPS/migración.
- Nueva exportación de las 76 claves: **58 finalizadas, 8 en curso, 10 pendientes
  (76,3 %)**. JSON y HTML offline permanecen fuera de Git por privacidad.
- Referencias y límites: [evidencia](../evidencias/T-006/correo-jira-panel-20261126.md).

> **Lectura actual, 2026-11-12:** este archivo conserva el historial de decisiones y escrituras de Jira, incluidas referencias antiguas a Amazon SES. La decisión vigente es Brevo SMTP para envío y Zoho Mail para el buzón corporativo; el dominio confirmado por el usuario es `assaylabcenain.com.ec`. El total original de 50 y la conciliación de 71 son instantáneas históricas, no el conteo actual. Ver [CONTROL_BACKLOG_Y_DESPLIEGUE.md](CONTROL_BACKLOG_Y_DESPLIEGUE.md).

## Actualización 2026-11-12 — responsables y sprints completos

- Se consultaron las 76 incidencias de GS y se detectaron 16 sin responsable y cuatro sin sprint.
- Se asignaron 15 subtareas a Cristian Justin Gomezcoello Londoño y GS-72 a Jhoel Suárez, siguiendo el responsable de cada incidencia padre.
- Se asignaron GS-32 a Sprint 4, GS-47 y GS-74 a Sprint 5, y GS-72 a Sprint 2. Jira rechazó el intento inicial de añadir GS-72 a Sprint 1 porque ese sprint ya estaba terminado; GS-72 se resolvió el 15 de octubre, dentro del periodo del Sprint 2 (12–30 de octubre), por lo que se usó Sprint 2 sin reabrir Sprint 1.
- Se exportó de nuevo el proyecto y se comprobó: 76 de 76 con exactamente un sprint y responsable; 54 asignadas a Cristian, 22 a Jhoel. Estados: 55 finalizadas, seis en curso y 15 pendientes. No se alteraron resúmenes, tipos, estados, fechas, estimaciones ni tiempos registrados.
- Se regeneraron el JSON local y el HTML offline del panel. No se hizo commit, push ni despliegue remoto.

**Estado global: APLICADO el 2026-09-29** (sitio `https://udla-team-q2p0la5a.atlassian.net`, tablero 306, cuenta de Cristian Gomezcoello). Resultado verificado por API: 71 incidencias; las 50 originales conservan estimación, fecha de vencimiento, sprint, prioridad y estado; 50 descripciones ampliadas con el bloque "Plan técnico (plan-v1)"; 21 incidencias creadas (GS-51…GS-71); 63 dependencias `Blocks`. Bitácora en §8. Una re-ejecución del sincronizador no crea duplicados (comprobado).

Proyecto: "Gomezcoello-Suarez", clave `GS`, id 10305, tipo equipo (next-gen). Instantánea previa leída por API el 2026-09-29: 50 incidencias, última modificación ajena 2026-07-04 (no había cambios de otras personas que conciliar).

## Actualización 2026-10-19 — cierre técnico T-031

- GS-24 y GS-25 se concilian a `Finalizada` después de QA sobre `BE@e371519` + `FE@1d28fa0`.
- Los comentarios idempotentes registran 42 unitarias, 73 integraciones PostgreSQL, 104 pruebas Angular 20, CI y el recorrido real hasta `Mis editables`.
- La captura de resultados y el cierre técnico permanecen en T-032; los datos oficiales continúan en T-000.
- No se modificaron fechas, estimaciones, sprint, descripción humana, responsable ni etiquetas ajenas.

## Actualización 2026-10-19 — cierre técnico T-044

- GS-63 pasó a `En curso` al publicar la reserva y se concilia a `Finalizada` después de la QA independiente sobre `BE@7243172`.
- El comentario idempotente registra 41/41 unitarias, 72/72 integraciones PostgreSQL, plantilla OT versionada, PDF automático, SHA-256, permisos, migración, OpenAPI y revisión visual.
- X03 y la aceptación institucional PR-DOC-02 permanecen trazados en T-000/GS-51; GS-63 cierra únicamente el prototipo técnico claramente marcado.
- No se modificaron fechas, estimaciones, sprint, descripción humana, responsable ni etiquetas ajenas.

## Actualización 2026-10-18 — cierre técnico T-030

- GS-21 y GS-22 pasaron de `En curso` a `Finalizada` después de la QA independiente sobre `BE@f6feb69`.
- Los comentarios idempotentes registran 41/41 unitarias, 72/72 integraciones PostgreSQL, creación única concurrente, permisos, migración y OpenAPI.
- La simulación posterior devolvió cero operaciones pendientes para ambas incidencias.
- No se modificaron fechas, estimaciones, sprint, descripción humana, responsable ni etiquetas ajenas.

## Actualización 2026-10-15 — T-013/T-014/T-016

- GS-8/T-013-T-014: simulación y aplicación propusieron únicamente un comentario idempotente de cierre; la incidencia ya estaba finalizada y no se reabrió.
- GS-10 y GS-11/T-016: simulación y aplicación propusieron únicamente comentarios idempotentes con el par exacto, CI, recorrido de navegador, capturas y dictamen independiente.
- Las tres escrituras fueron verificadas por la herramienta después de aplicarlas.
- No se modificaron fechas, estimaciones, sprints, descripciones humanas, responsables ni etiquetas ajenas.
- Los límites de datos sintéticos y las cuatro observaciones técnicas no bloqueantes quedaron visibles; Jira no se usó para inventar aceptación del laboratorio.

## Actualización 2026-10-14 — T-011/T-012

- GS-6/T-011: simulación propuso únicamente `comentario`; después de aplicar, una nueva simulación devolvió cero operaciones pendientes.
- GS-7/T-012: simulación propuso únicamente `comentario`; después de aplicar, una nueva simulación devolvió cero operaciones pendientes.
- Ambos comentarios registran los SHAs exactos, pruebas, recorrido integrado y límites de aceptación de negocio.
- Las incidencias conservan EN_QA/En curso: el incremento técnico está verificado, pero no se inventó la aceptación del laboratorio.
- No se modificaron fechas, estimaciones, sprints, descripciones humanas, responsables ni etiquetas ajenas.

## 1. Restricciones

- No modificar: estimación original, fechas de vencimiento, pertenencia a sprint o fechas de sprint (D-18). No modificar workflow, permisos ni otros proyectos. No eliminar incidencias. No cerrar sin evidencia.
- Cada incidencia permanece vinculada a su sprint original y solo cambia al estado que corresponda a la evidencia. No reabrir, mover, retirar ni degradar una incidencia para hacerla visible. Los sprints cerrados se consultan en Informes y los tres primeros juntos mediante `project = GS AND Sprint in (130, 131, 132) ORDER BY Sprint ASC, key ASC`.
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

## 4. Actualizaciones de incidencias existentes (aplicadas)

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

## 5. Creaciones (aplicadas, sin estimación)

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

## 6. Campos, tipos y transiciones del proyecto (verificado 2026-09-29)

| Elemento | Valor |
|---|---|
| Tipos | Epic `10347`, Historia `10343`, Tarea `10344`, Subtarea `10346`, Error `10345` |
| Estados (todos los tipos) | `Tareas por hacer` (new), `En curso` (indeterminate), `Finalizada` (done) |
| Transiciones | `2` To Do, `3` In Progress, `4` Done |
| Campo Sprint | `customfield_10020` (Sprint 1 = id 130) |
| Otros campos | `customfield_10015` Fecha de inicio, `customfield_10016` Story point estimate |
| Tipos de enlace | `Blocks` (is blocked by / blocks), `Relates`, `Duplicate`, `Cloners` |
| Etiquetas previas | Una por épica (p. ej. `Gestión_de_Solicitudes_y_Cotizaciones`); se conservaron |
| Descripciones previas | Una línea por incidencia; se conservaron y se agregó el bloque del plan al final |

Nota: en un proyecto de equipo las subtareas heredan el sprint de su padre. Por eso GS-65 (T-056) figura en Sprint 5 aunque el plan recomienda empezarla en Sprint 4.

### Claves creadas

| Tarea | Clave | Tipo | Padre | Sprint |
|---|---|---|---|---|
| T-000 | GS-51 | Tarea | GS-5 | Sprint 1 |
| T-001a | GS-52 | Subtarea | GS-3 | Sprint 1 |
| T-001b | GS-53 | Subtarea | GS-3 | Sprint 1 |
| T-001c | GS-54 | Subtarea | GS-3 | Sprint 1 |
| T-004 | GS-55 | Subtarea | GS-3 | Sprint 1 |
| T-005 | GS-56 | Subtarea | GS-4 | Sprint 1 |
| T-010 | GS-57 | Subtarea | GS-9 | Sprint 1 |
| T-022 | GS-58 | Subtarea | GS-14 | Sprint 2 |
| T-023 | GS-59 | Subtarea | GS-15 | Sprint 2 |
| T-028 | GS-60 | Subtarea | GS-14 | Sprint 2 |
| T-024 | GS-61 | Subtarea | GS-12 | Sprint 2 |
| T-025 | GS-62 | Subtarea | GS-14 | Sprint 2 |
| T-044 | GS-63 | Subtarea | GS-22 | Sprint 3 |
| T-033 | GS-64 | Subtarea | GS-27 | Sprint 3 |
| T-056 | GS-65 | Subtarea | GS-43 | Sprint 5 (heredado) |
| T-055a…T-055f | GS-66…GS-71 | Subtarea | GS-50 | Sprint 5 |
| T-007 | GS-75 | Subtarea | GS-3 | Sprint 1 heredado |
| T-008 | GS-76 | Subtarea | GS-4 | Sprint 1 heredado |

## 7. Enlaces de dependencia ("is blocked by", aplicados)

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
| 2026-11-10 | Cierre T-041 | GS-33, GS-34 | En curso | Ambas incidencias pasaron a Finalizada después de aprobar CI BE/FE, aplicar y verificar la migración Supabase y comprobar API/frontend locales. Se agregó evidencia idempotente; fechas, estimaciones, sprint, descripción y asignación se conservaron. | EQUIPO-01 / implementación auditoría |
| 2026-11-10 | Inicio T-041 | GS-33, GS-34 | Tareas por hacer | Ambas incidencias pasaron a En curso después de verificar la reserva; fechas, estimaciones y sprint se conservaron. El cierre espera CI y la migración administrativa de Supabase. | EQUIPO-01 / implementación auditoría |
| 2026-09-29 | Intento de acceso | — | — | NO REALIZADO: faltaban `JIRA_BASE_URL` y `JIRA_EMAIL` (D-10). El token no se usó contra ningún sitio no confirmado. | Planificación inicial (Claude) |
| 2026-09-29 | Autenticación | — | — | OK (`GET /myself`) con el sitio confirmado por el usuario | EQUIPO-01, Claude |
| 2026-09-29 | Lectura completa | GS-1…GS-50 | — | 50 incidencias, 1 página, sin cambios ajenos posteriores al 2026-07-04 | EQUIPO-01, Claude |
| 2026-09-29 | UPDATE descripción + etiquetas (×2, la segunda idempotente para limpiar formato) | GS-1…GS-50 | Descripción de 1 línea; etiqueta de épica | 50 OK / 50 OK; sin cambios en estimación, fechas, sprint, estado | EQUIPO-01, Claude |
| 2026-09-29 | CREATE | GS-51…GS-71 | — | 21 OK, sin estimación, etiquetas `plan-v1` + `plan-T-xxx` | EQUIPO-01, Claude |
| 2026-09-29 | LINK (error propio) | GS-2 ↔ GS-3 (link 10000) | — | Creado con dirección invertida ("GS-2 blocks GS-3"); detectado por la verificación automática y **eliminado** (solo el enlace) | EQUIPO-01, Claude |
| 2026-09-29 | LINK | 63 enlaces de §7 | Sin enlaces | 63 OK verificados; re-ejecución: 63 "sin cambio" | EQUIPO-01, Claude |
| 2026-09-29 | Verificación final | GS-1…GS-71 | — | 71 incidencias; 0 diferencias en estimación, fecha o estado de las 50 originales | EQUIPO-01, Claude |
| 2026-10-08 | Conciliación de responsables y evidencia | GS-72, GS-4, GS-57, GS-6, GS-7, GS-60 | Sin responsable | Asignadas a Jhoel Suárez tras verificar reservas, commits y entregas; comentario de evidencia idempotente agregado. Estados, fechas, estimaciones y sprints sin cambios. | EQUIPO-02, Jhoel / coordinación |
| 2026-10-08 | Registro de contribución | GS-52 | Asignada a Cristian Justin Gomezcoello Londoño | Responsable conservado; comentario agregado con la QA física ejecutada por Jhoel en EQUIPO-02 | EQUIPO-02, Jhoel / coordinación |
| 2026-10-08 | Aplicar rotación semanal D-34 | GS-2, GS-72, GS-4, GS-57, GS-6, GS-7, GS-60 | Mezcla de tareas finalizadas/en curso y asignadas/sin asignar | Cola completa sin responsable, etiquetas `qa-automatico` + `cola-oportunista`; GS-2, GS-4, GS-6 y GS-7 vuelven a En curso hasta dictamen QA suficiente. Atribución preservada en comentarios/histórico. Fechas, estimaciones y sprints sin cambios. | Coordinación + agente QA automático |
| 2026-10-15 | Conciliación T-020 | GS-12, GS-13 | Tareas por hacer | Transición a Finalizada y comentario idempotente con SHAs, CI, QA y E2E. Verificación posterior sin operaciones pendientes; fechas, estimaciones y sprint sin cambios. | EQUIPO-01 / coordinación |
| 2026-10-15 | Conciliación técnica Sprint 1 | GS-2, GS-4, GS-57, GS-6, GS-7 | En curso con etiquetas de QA | Transición a Finalizada y comentarios idempotentes después de CI, E2E S09 y matriz real de cinco roles. Los insumos oficiales permanecen trazados en T-000; fechas, estimaciones y sprint sin cambios. | EQUIPO-01 / coordinación |
| 2026-10-15 | Cierre de gobierno T-006 | GS-72 | En curso con evidencia técnica pendiente de conciliación | Transición a Finalizada y comentario idempotente después de 8/8 pruebas de gobierno, 20/20 del sincronizador y CI verde en ambos repositorios. La verificación posterior devolvió cero operaciones; fechas, estimaciones y sprint sin cambios. | EQUIPO-01 / coordinación |
| 2026-10-15 | Cierre técnico T-022 | GS-58 | Tarea por hacer | Transición a Finalizada y comentario idempotente después de CI verde con 33/33 unitarias y 61/61 integraciones PostgreSQL sobre `0f78805`. La verificación posterior devolvió cero operaciones; fechas, estimaciones y sprint sin cambios. | EQUIPO-01 / coordinación |
| 2026-10-15 | Cierre técnico T-023 | GS-59 | Tarea por hacer | Transición a Finalizada y comentario idempotente después de CI verde sobre `BE@c45f4f8` + `FE@8f700b2`, 33/33 unitarias, 62/62 integraciones PostgreSQL y 66/66 pruebas Angular 20. La verificación posterior devolvió cero operaciones; fechas, estimaciones y sprint sin cambios. | EQUIPO-01 / coordinación |
| 2026-10-15 | Cierre documental T-028 | GS-60 | En curso con etiquetas de cola | Transición a Finalizada, retiro exclusivo de etiquetas gestionadas y comentario idempotente después de revisión independiente, PDF reproducible y CI verde sobre `fd64428`. La verificación posterior devolvió cero operaciones; fechas, estimaciones y sprint sin cambios. | EQUIPO-01 / coordinación |
| 2026-10-16 | Crear T-007/T-008 | GS-75, GS-76 | No existían duplicados por texto ni etiquetas | Dos subtareas sin estimación creadas bajo GS-3/GS-4 y puestas En curso. Fechas y sprints no se modificaron; el sprint se hereda del padre. | EQUIPO-01 / coordinación |
| 2026-10-16 | Conciliar pendientes de Sprint 2 | GS-14, GS-15, GS-17, GS-18, GS-19, GS-20 | GS-14/15 Finalizada; GS-17/18/19/20 En curso, aunque T-021/T-026/T-027 no estaban implementadas | Se restauraron las seis incidencias a Tareas por hacer y se agregó comentario idempotente de conciliación. Lectura posterior confirmó categoría `new`; fechas, estimaciones, sprints, asignación y descripción se conservaron. | EQUIPO-01 / coordinación y auditoría Jira independiente |
| 2026-10-16 | Entrega T-007 y cierre T-008 | GS-75, GS-76 | Ambas En curso | GS-75 conserva En curso con etiqueta `en-qa` y limitación Supabase documentada. GS-76 pasó a Finalizada después de QA independiente `38910643835`; segunda simulación sin operaciones. Fechas, estimaciones y sprints intactos. | EQUIPO-01 / coordinación + agentes QA automáticos |
| 2026-10-16 | Iniciar T-021 | GS-14, GS-15 | Tareas por hacer después de la conciliación | Ambas incidencias pasaron a En curso con comentarios idempotentes ligados a la reserva `EQUIPO-01-20261016T1415Z-portal-cliente`; segunda simulación sin operaciones. Fechas, estimaciones y sprint intactos. | EQUIPO-01 / coordinación |
| 2026-10-18 | Cierre técnico T-026 | GS-17, GS-18 | En curso | Ambas incidencias pasaron a Finalizada con comentarios idempotentes sobre `BE@dacec82` + `FE@d9eb8db`, CI y 39/72/99 pruebas aprobadas. La verificación posterior devolvió cero operaciones; fechas, estimaciones y sprint no se modificaron. | EQUIPO-01 / coordinación + QA automatizada |
| 2026-10-21 | Auditoría de visibilidad Sprint 2 | GS-12, GS-13, GS-14, GS-15, GS-17, GS-18, GS-19, GS-20, GS-23 | Ocho elementos funcionales Finalizada; GS-23 Tareas por hacer | Lectura Agile API confirmó nueve elementos: las tareas no fueron eliminadas. La vista compacta muestra cero por tratarse de completadas en un sprint futuro. GS-23 corresponde a trabajo posterior y no se movió por la regla de conservar sprints. | EQUIPO-01 / coordinación |
| 2026-10-21 | Cierre técnico T-040 | GS-30, GS-31 | En curso | Transición a Finalizada y comentario idempotente sobre `BE@800a152` + `FE@c6432d8`, 59/77/119 pruebas y CI aprobados. Fechas, estimaciones y sprint sin cambios. | EQUIPO-01 / coordinación + QA automatizada |
| 2026-10-22 | Conciliación de épicas y ciclo de sprints | GS-1, GS-5, GS-16, GS-23; Sprint 1 y Sprint 2 | Épicas Tareas por hacer; Sprint 1 activo; Sprint 2 futuro | Se verificó que todos los hijos directos estaban en `done`, se finalizaron las cuatro épicas, se completó Sprint 1 y se inició Sprint 2. Relectura final: Sprint 2 activo, 9/9 elementos Finalizada. Se conservaron fechas originales, estimaciones, responsables y pertenencia; no se eliminó ni movió ninguna incidencia. | EQUIPO-01 / coordinación |
| 2026-10-18 | Cierre técnico T-027 / R2 | GS-19, GS-20 | En curso | Regresión integral aprobada sobre `BE@dacec82` + `FE@d9eb8db`: 39/72/99 pruebas, CI, pila Docker limpia y Playwright hasta estado `Pagada`. Se concilian a Finalizada sin modificar fechas, estimaciones ni sprint. | EQUIPO-01 / QA de release + coordinación |
| 2026-10-18 | Cierre técnico T-030 | GS-21, GS-22 | En curso | Transición a Finalizada y comentarios idempotentes sobre `BE@f6feb69`; 41/41 unitarias, 72/72 integraciones, QA `39175053398` y gobierno `39175053417`. Relectura sin operaciones pendientes; fechas, estimaciones y sprint intactos. | EQUIPO-01 / coordinación + QA automática |
| 2026-10-19 | Cierre técnico T-044 | GS-63 | En curso | Transición a Finalizada y comentario idempotente sobre `BE@7243172`; PDF OT prototipo, 41/41 unitarias, 72/72 integraciones, render, QA `39196917345` y gobierno `39196917324`. X03 sigue en T-000; fechas, estimaciones y sprint intactos. | EQUIPO-01 / coordinación + QA automática |
| 2026-10-19 | Cierre técnico T-031 | GS-24, GS-25 | En curso | Transición a Finalizada y comentarios idempotentes sobre `BE@e371519` + `FE@1d28fa0`; 42/73/104 pruebas, CI y Playwright real aprobados. Relectura sin operaciones pendientes; fechas, estimaciones y sprint intactos. | EQUIPO-01 / coordinación + QA automática |
| 2026-10-21 | Cierre técnico T-034 / R3 | GS-28, GS-29 | En curso | Transición a Finalizada y comentarios idempotentes sobre `BE@9095a46` + `FE@5206d7c`; 57/77/115 pruebas, CI, Docker desde cero y Playwright con dos analistas hasta 100 %. Fechas, estimaciones y sprint se conservaron. | EQUIPO-01 / QA de release + coordinación |
