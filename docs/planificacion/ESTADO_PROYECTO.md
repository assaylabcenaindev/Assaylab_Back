# Estado del proyecto

> **Estado actualizado el 2026-10-11.** La base local reconciliada conserva Angular 20 y prepara la publicación de los cierres técnicos. Comprobar siempre Jira, CI y `RESERVAS.json` remoto antes de cambiar un estado.

## 1. Resumen

| Aspecto | Estado |
|---|---|
| Fase | Sprint 1 en cierre técnico: fundación completada y brechas de T-002, T-003, T-006, T-010, T-011 y T-012 corregidas; publicación, CI, QA de navegador y conciliación Jira en curso |
| Sprint en curso (Jira) | Sprint 1: 21 sep–9 oct 2026. Comprobar el tablero antes de cambiar estado o sprint. |
| Backend | .NET 10: 24/24 unitarias, 42/42 integraciones PostgreSQL, build Release sin advertencias y migraciones sin cambios pendientes sobre `5ba84cd`. |
| Frontend | Angular 20 preservado sobre `4980ff1`: 34/34 pruebas, build de producción, control de seguridad y auditoría de dependencias de ejecución aprobados. |
| Jira | Lectura del 2026-10-11: GS-2, GS-4, GS-6, GS-7, GS-57 y GS-72 permanecen `En curso`. Conciliar solo tras publicar, verificar CI y adjuntar evidencia; no cambiar fechas, estimaciones ni sprints. |
| Reservas activas | T-006 reservada por coordinación para la reconciliación integral; se libera al terminar publicación, CI, copia documental y Jira. |
| Copia de documentación en frontend | Ver §5 |
| Bloqueos | B-02 insumos de negocio, B-04 dominio/VPS/AWS |

## 2. Trabajo inmediato

| Prioridad | Tarea | Repo | Toma | Condición |
|---|---|---|---|---|
| 1 | T-002 (GS-2) Identidad | BE/FE | Coordinación | Publicar, comprobar CI y recorrer login/recuperación/permisos |
| 1 | T-003 (GS-4) Login, guardas y menú | FE | Coordinación | Capturar recorrido de navegador por rol y permiso |
| 1 | T-006 (GS-72) Gobierno y automatización | BE/FE | Coordinación | Sincronizar documentación, verificar CI y liberar reserva |
| 1 | T-010 (GS-57) Catálogo y precios | BE/FE | Coordinación | Recorrido de navegador con lectura y rechazo de mutación sin permiso |
| 1 | T-011 (GS-6) API de solicitudes | BE | Coordinación | Publicar el contrato persistente y verificar CI |
| 1 | T-012 (GS-7) Interfaz de solicitudes | FE | Coordinación | Recorrido UI con recarga de una solicitud persistida |
| 2 | T-028 (GS-60) Manual del cliente v1 | BE docs | Sin preasignación | Capturas, URL oficial y PDF final |
| 2 | T-000 (GS-51) Insumos de negocio | — | Persona del equipo | Contactar a la empresa |

## 3. Estado por tarea

Estados del plan (protocolo §12). "LISTA" = dependencias satisfechas.

| Tarea | Jira | Estado | Motivo |
|---|---|---|---|
| T-000 | GS-51 (sub. de GS-5) | LISTA | Sin dependencias; ejecución humana |
| T-001a | GS-52 (sub. de GS-3) | COMPLETADA | Integrada en developer `d46009d`, evidencia `d19541d`; QA física de EQUIPO-02 aprobada y registrada en `e83f6e7`. |
| T-001b | GS-53 (sub. de GS-3) | COMPLETADA | Integrada en backend `developer` (`54b3ab3`), revisión independiente y verificación combinada: 12/12 pruebas |
| T-001c | GS-54 (sub. de GS-3) | COMPLETADA | Integrada en backend `developer`; revisión independiente y ejecución remota Calidad del backend 36822097709 correctas |
| T-004 | GS-55 (sub. de GS-3) | COMPLETADA | Integrada en backend `developer` (`766a74a`), revisión independiente y 30/30 pruebas correctas; privilegios operativos pendientes por entorno |
| T-002 | GS-2 | EN_QA | Brechas de bloqueo, revocación, recuperación, CORS y OpenAPI corregidas en `ab57844`; regresión local completa aprobada; falta CI publicado y evidencia de navegador. |
| T-005 | GS-56 (sub. de GS-4) | COMPLETADA | Integrado en frontend `developer` (`dd878c3`), revisión independiente y ejecución remota Calidad frontend 36822209444 correctas |
| T-005b | GS-73 (sub. de GS-4) | CANCELADA | El usuario confirmó mantener Angular 20; migración de prueba revertida en `d25fa69` |
| T-006 | GS-72 (tarea de GS-1) | EN_QA | Flujo directo en `developer` documentado en `18abf3c`/`3017c2f`; 8/8 pruebas de gobierno y 20/20 de planificación; cierre pendiente de CI, copia y Jira. |
| T-003 | GS-4 | EN_QA | Restauración, cambio obligatorio, guardas y menú por permisos completados; Angular 20 build y 34/34 pruebas aprobados; falta evidencia del recorrido en navegador. |
| T-010 | GS-57 (sub. de GS-9) | EN_QA | Permiso `PRECIOS_GESTIONAR`, activación transaccional y auditoría cubiertos en `10ebf87`/`c7a141f`; pruebas HTTP aprobadas; falta captura de navegador. |
| T-011 | GS-6 | EN_QA | Contrato completo, numeración atómica, caso de estudio y 50 altas concurrentes cubiertos en `5ba84cd`; 42/42 integraciones; falta CI publicado. |
| T-012 | GS-7 | EN_QA | Recarga desde API y reconstrucción de cliente, servicio, caso, muestras y análisis cubiertas en `4980ff1`; 34/34 pruebas; falta captura UI. |
| T-015 | GS-9 | COMPLETADA | Integrada en backend `developer` (`e606c4b`) tras revisión independiente; 26/26 pruebas correctas |
| T-013 | GS-8 | PENDIENTE | T-011, T-010, T-015 |
| T-014 | GS-8 | PENDIENTE | T-013, T-012 |
| T-016 | GS-10, GS-11 | PENDIENTE | R1 |
| T-020 | GS-12, GS-13 | PENDIENTE | T-013 |
| T-022 | GS-58 (sub. de GS-14) | PENDIENTE | T-001b, T-004 |
| T-023 | GS-59 (sub. de GS-15) | PENDIENTE | T-013; formato X02 |
| T-028 | GS-60 (sub. de GS-14) | EN_REVISION | Manual provisional integrado en backend `b74d243`; faltan capturas, URL oficial y PDF final. |
| T-021 | GS-14, GS-15 | PENDIENTE | T-013, T-022, T-023, T-028; D-17 |
| T-024 | GS-61 (sub. de GS-12) | PENDIENTE | T-020, T-021 |
| T-025 | GS-62 (sub. de GS-14) | PENDIENTE | T-021 |
| T-026 | GS-17, GS-18 | PENDIENTE | T-021 |
| T-027 | GS-19, GS-20 | PENDIENTE | R2 |
| T-030 | GS-21, GS-22 | PENDIENTE | T-026 |
| T-044 | GS-63 (sub. de GS-22) | PENDIENTE | T-030, T-023; formato X03 |
| T-031 | GS-24, GS-25 | PENDIENTE | T-030 |
| T-033 | GS-64 (sub. de GS-27) | PENDIENTE | T-010; datos X01 |
| T-032 | GS-26, GS-27 | PENDIENTE | T-031, T-033 |
| T-034 | GS-28, GS-29 | PENDIENTE | R3 |
| T-040 | GS-30, GS-31 | PENDIENTE | T-032 |
| T-041 | GS-33, GS-34 | PENDIENTE | T-004 |
| T-042 | GS-35, GS-36 | PENDIENTE | T-040, T-023; formato X04 |
| T-056 | GS-65 (sub. de GS-43) | BLOQUEADA | D-20, D-21, cuenta AWS |
| T-045 | GS-37, GS-38 | PENDIENTE | R4 |
| T-050 | GS-39, GS-40, GS-41 | PENDIENTE | T-042; D-14 |
| T-051 | GS-42, GS-43 | PENDIENTE | T-022; T-056 |
| T-052 | GS-44, GS-45 | PENDIENTE | T-050, T-021 |
| T-053 | GS-46 | PENDIENTE | R5 |
| T-054 | GS-48, GS-49 | PENDIENTE | T-053 |
| T-055a | GS-66 (sub. de GS-50) | PENDIENTE | T-053 |
| T-055b | GS-67 (sub. de GS-50) | PENDIENTE | T-055a |
| T-055c | GS-68 (sub. de GS-50) | BLOQUEADA | D-21, D-22 |
| T-055d | GS-69 (sub. de GS-50) | PENDIENTE | T-055c |
| T-055e | GS-70 (sub. de GS-50) | PENDIENTE | T-055d |
| T-055f | GS-71 (sub. de GS-50) | BLOQUEADA | Autorización humana explícita |

## 4. Resultados por release

| Release | Par probado (BE@sha + FE@sha) | Pruebas ejecutadas | % aprobadas | Defectos (crít/alto/medio/bajo) | Corregidos y re-probados |
|---|---|---|---|---|---|
| R1 | — | — | — | — | — |
| R2 | — | — | — | — | — |
| R3 | — | — | — | — | — |
| R4 | — | — | — | — | — |
| R5 | — | — | — | — | — |

## 5. Sincronización de documentación

| Destino | Commit de origen | Estado |
|---|---|---|
| `Assaylab_Front/docs/planificacion/` (rama `developer`) | Ver `MANIFIESTO_SINCRONIZACION.json` en el frontend | Sincronizar tras cada cambio de planificación; comprobar con `sincronizar_copia.py verificar` |
