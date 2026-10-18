# T-030 — Creación y reglas de la orden de trabajo

## Estado y trazabilidad

- Jira: GS-21 (historia) y GS-22 (tarea).
- Implementación probada: `BE@f6feb697396c17201315f546f37d82bbb28fd913`.
- Frontend de referencia no modificado: `FE@d9eb8db744a8d3b34823a7ff9f51c4cee3023f5b`.
- Rama: `developer`; `main` no fue modificada.
- Estado: **completada técnicamente**.
- Jira: GS-21 y GS-22 verificadas en `Finalizada`; reejecución idempotente sin operaciones pendientes.

## Alcance implementado

- El registro de pago `Sí` crea la orden de trabajo dentro de la misma transacción PostgreSQL.
- Una OT por solicitud, con el mismo número de orden y referencia a la cotización aprobada vigente.
- Un detalle `ot_analisis` por cada combinación de muestra y análisis cotizado.
- Los nombres de muestra, código, descripción, método/norma y unidad quedan congelados en el detalle para conservar el contexto histórico.
- Estado inicial `Pendiente` y prioridad inicial `Normal`.
- Serialización por número de orden mediante bloqueo asesor transaccional de PostgreSQL, además de restricciones únicas en base de datos.
- Reintentos concurrentes con la misma clave idempotente devuelven el mismo pago y producen una sola OT.
- Después de crear la OT, una nueva rectificación de pago de `Sí` a `No` responde `409 Conflict`.
- Auditoría `ORDEN_TRABAJO_CREADA` y notificación `OT_CREADA` dirigida al rol `ANALISTA`.
- Consulta `GET /api/v1/ot/{id}` protegida por `OT_BANDEJA`; no expone precios ni información de facturación.
- Migración `20261018225416_OrdenTrabajoT030` y contrato `contracts/openapi.v1.json` versionados.

## Verificaciones

| Control | Resultado |
| --- | --- |
| Formato y compilación | Aprobados, 0 advertencias y 0 errores |
| Pruebas unitarias | 41/41 aprobadas |
| Integración PostgreSQL | 72/72 aprobadas |
| PR-OT-01 | Aprobada: pago confirmado crea exactamente una OT con el mismo número |
| PR-OT-02 | Aprobada: dos solicitudes HTTP concurrentes producen una sola OT |
| Permisos | Analista obtiene `200`; secretaria obtiene `403` en la consulta de OT |
| Regla de rectificación | `409` después de existir la OT |
| OpenAPI | Documento generado y contrato versionado coinciden |
| Dependencias | 0 paquetes vulnerables detectados por NuGet |
| Gobierno Git | GitHub Actions `39175053417`, aprobado |
| QA automática independiente | GitHub Actions `39175053398`, aprobada sobre `BE@f6feb69` |

La suite crea PostgreSQL desde cero, aplica todas las migraciones y recorre solicitud, cotización, activación del cliente, aprobación, dos confirmaciones concurrentes, persistencia, permisos, auditoría, notificaciones y rectificación rechazada.

## Contrato funcional

1. La secretaria o un rol autorizado confirma el pago de una cotización aprobada mediante `POST /api/v1/procesos/{numeroOrden}/pago` con `Idempotency-Key`.
2. Si el valor es `true`, pago y OT quedan confirmados atómicamente; no existe un estado intermedio persistido con pago pero sin OT.
3. Todos los analistas activos reciben una notificación cuyo identificador de entidad es el de la OT.
4. Un usuario con `OT_BANDEJA` puede consultar el detalle en `GET /api/v1/ot/{id}`.
5. Las bandejas general/personal y la toma colaborativa pertenecen a T-031; el documento PDF de OT pertenece a T-044.

## Límites y continuación

- Esta tarea es backend; no agrega una pantalla ni capturas. La evidencia visual se generará con la bandeja Angular 20 de T-031.
- El formato oficial de OT X03 continúa pendiente en T-000/T-044. Este modelo no inventa campos, firmas ni reglas del laboratorio.
- Los datos de prueba son sintéticos y no se usaron credenciales compartidas ni servicios externos.
- T-031 puede construir las bandejas sobre el contrato persistido; T-044 puede generar el documento prototipo a partir de la misma OT.
