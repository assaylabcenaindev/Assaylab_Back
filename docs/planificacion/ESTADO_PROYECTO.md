# Estado del proyecto

> **Estado actualizado el 2026-10-08.** Jira contiene 73 incidencias. La atribución y el estado integrado se conciliaron en `HISTORICO_TAREAS_Y_APORTES.md`; comprobar siempre Jira y `RESERVAS.json` remoto antes de actuar.

## 1. Resumen

| Aspecto | Estado |
|---|---|
| Fase | Sprint 1 en cierre técnico: fundación completada; T-002, T-003, T-006, T-010, T-011 y T-012 con avance integrado y QA pendiente |
| Sprint en curso (Jira) | Sprint 1: 21 sep–9 oct 2026. Comprobar el tablero antes de cambiar estado o sprint. |
| Backend | Fundación, persistencia, CI, auditoría y cálculo completados. Identidad, catálogo y solicitudes tienen incrementos integrados; T-002, T-010 y T-011 conservan QA pendiente. |
| Frontend | Angular 20 preservado. Saneamiento completado; guardas, catálogo e interfaz de solicitudes integrados. T-003, T-010 y T-012 conservan QA funcional pendiente. |
| Jira | 73 incidencias. El 2026-10-08 se asignaron a Jhoel las incidencias con contribución comprobada que estaban sin responsable: GS-72, GS-4, GS-57, GS-6, GS-7 y GS-60. Fechas, estimaciones, sprints y responsables existentes se preservaron. |
| Reservas activas | T-002, T-003, T-006, T-010, T-011, T-012 y T-028. Consultar `origin/developer:docs/planificacion/RESERVAS.json` para la versión vigente. |
| Copia de documentación en frontend | Ver §5 |
| Bloqueos | B-02 insumos de negocio, B-04 dominio/VPS/AWS |

## 2. Trabajo inmediato

| Prioridad | Tarea | Repo | Sugerencia de asignación | Condición |
|---|---|---|---|---|
| 1 | T-002 (GS-2) Identidad | BE | Reserva EQUIPO-01 | Cerrar QA funcional y de seguridad sobre el incremento integrado |
| 1 | T-003 (GS-4) Login, guardas y menú | FE | Reserva EQUIPO-02 / Jhoel | Completar auditoría, menú por rol y QA integrada |
| 1 | T-006 (GS-72) Gobierno y automatización | BE/FE | Reserva EQUIPO-02 / Jhoel | Verificación final de workflow/CI y cierre técnico |
| 1 | T-010 (GS-57) Catálogo y precios | BE/FE | Reserva EQUIPO-02 / Jhoel | Recorrido de navegador y permiso `PRECIOS_GESTIONAR` |
| 1 | T-011 (GS-6) API de solicitudes | BE | Reserva EQUIPO-02 / Jhoel | QA funcional del contrato integrado |
| 1 | T-012 (GS-7) Interfaz de solicitudes | FE | Reserva EQUIPO-02 / Jhoel | Completar contrato cliente/tipoServicio y recorrido HTTP/UI |
| 2 | T-028 (GS-60) Manual del cliente v1 | BE docs | Reserva EQUIPO-01 | Capturas, URL oficial y PDF final |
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
| T-002 | GS-2 | EN_QA | Identidad integrada técnicamente; autenticación/autorización funcional, revocación y contrato OpenAPI aún requieren cierre de QA. |
| T-005 | GS-56 (sub. de GS-4) | COMPLETADA | Integrado en frontend `developer` (`dd878c3`), revisión independiente y ejecución remota Calidad frontend 36822209444 correctas |
| T-005b | GS-73 (sub. de GS-4) | CANCELADA | El usuario confirmó mantener Angular 20; migración de prueba revertida en `d25fa69` |
| T-006 | GS-72 (tarea de GS-1) | EN_QA | Integrado en backend y documentación sincronizada en frontend; herramienta Jira corregida por categorías y 20/20 pruebas, GS-72 en QA con etiqueta `plan-T-006`. |
| T-003 | GS-4 | EN_QA | Correcciones de guardas y cambio obligatorio de clave integradas en frontend `20de079`; 16/16 pruebas y build aprobados, auditoría completa y menú por rol pendientes. |
| T-010 | GS-57 (sub. de GS-9) | EN_QA | Backend y frontend integrados; migraciones/semilla, 30/30 integraciones, API 401/200/422 y CI frontend aprobados. Falta recorrido de navegador y prueba explícita del rol `PRECIOS_GESTIONAR`. |
| T-011 | GS-6 | EN_QA | API de solicitudes, numeración y concurrencia integradas en backend `developer` (`5e973c9`); Jira figura Done, pero el cierre técnico conserva QA funcional pendiente. |
| T-012 | GS-7 | EN_QA | Frontend integrado en `developer` (`b45425d`), 23/23 pruebas y build correctos; falta contrato completo de cliente/tipoServicio en backend y recorrido UI. |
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
