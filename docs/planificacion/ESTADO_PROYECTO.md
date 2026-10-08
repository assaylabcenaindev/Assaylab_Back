# Estado del proyecto

> **Estado actualizado el 2026-09-30 UTC.** Jira contiene 73 incidencias tras crear GS-72/T-006 y GS-73/T-005b sin estimación. Comprobar Jira y RESERVAS.json remoto antes de actuar.

## 1. Resumen

| Aspecto | Estado |
|---|---|
| Fase | H0 Fundación: T-001a, T-001b y T-005 integradas; T-001c y T-006 en QA; T-005b cancelada |
| Sprint en curso (Jira) | Sprint 1 (21 sep–9 oct 2026) planificado pero **no iniciado** en Jira; quedan ~10 días |
| Backend | T-001a integrada en developer: merge `d46009d`, QA/evidencia `d19541d`; 3/3 pruebas y HTTP aprobados. T-001b integrada en `54b3ab3`: PostgreSQL real, migración, readiness y 12/12 pruebas. T-001c integra CI en `a00af2c`; falta comprobar la ejecución remota. |
| Frontend | T-005 integrado en `developer` (`06c2e5d`): Angular 20.3.33, pruebas limpias y auditoría sin vulnerabilidades. Falta confirmar la ejecución remota de CI. T-005b fue cancelada y su cambio de prueba, revertido. |
| Jira | 73 incidencias; estados en reconciliación por coordinación. Fechas y estimaciones originales preservadas. |
| Reservas activas | T-006. T-001c, T-005, T-004, T-015, T-001b y T-001a completadas; T-005b cancelada. Consultar remoto para SHA actual. |
| Copia de documentación en frontend | Ver §5 |
| Bloqueos | B-02 insumos de negocio, B-04 dominio/VPS/AWS |

## 2. Primeras tareas disponibles

| Prioridad | Tarea | Repo | Sugerencia de asignación | Condición |
|---|---|---|---|---|
| 1 | T-001b (GS-53) Persistencia PostgreSQL | BE | Agente backend en EQUIPO-01 | T-001a integrada; reserva activa, Docker Linux operativo |
| 1 | T-005 (GS-56) Saneamiento sobre Angular 20 | FE | QA/coordinación en EQUIPO-01 | Confirmar CI remoto y reconciliar Jira; código integrado |
| 1 | T-006 (GS-72) Gobierno y automatización | BE/FE | Coordinación y revisión independiente | Integrado/sincronizado; falta comprobar CI remoto y reconciliar Jira |
| 1 | T-000 (GS-51) Insumos de negocio | — | Persona del equipo | Contactar a la empresa |
| 2 | T-015 Motor de cálculo de cotización | BE | Quien termine primero, tras T-001a | Dominio puro, sin migraciones |
| 2 | T-028 Manual del cliente v1 | BE docs | Cualquiera | Sin dependencias |
| 3 | T-001b → T-004 → T-002 | BE | EQUIPO-01 (cadena) | `MIGRACIONES` exclusivo |
| 3 | T-003 contra contrato de T-002 | FE | EQUIPO-02 | Tras T-005 y publicación del contrato |

## 3. Estado por tarea

Estados del plan (protocolo §12). "LISTA" = dependencias satisfechas.

| Tarea | Jira | Estado | Motivo |
|---|---|---|---|
| T-000 | GS-51 (sub. de GS-5) | LISTA | Sin dependencias; ejecución humana |
| T-001a | GS-52 (sub. de GS-3) | COMPLETADA | QA independiente aprobada; integrada en developer `d46009d`, evidencia `d19541d`. EQUIPO-02 queda como incorporación posterior. |
| T-001b | GS-53 (sub. de GS-3) | COMPLETADA | Integrada en backend `developer` (`54b3ab3`), revisión independiente y verificación combinada: 12/12 pruebas |
| T-001c | GS-54 (sub. de GS-3) | COMPLETADA | Integrada en backend `developer`; revisión independiente y ejecución remota Calidad del backend 36822097709 correctas |
| T-004 | GS-55 (sub. de GS-3) | COMPLETADA | Integrada en backend `developer` (`766a74a`), revisión independiente y 30/30 pruebas correctas; privilegios operativos pendientes por entorno |
| T-002 | GS-2 | EN_QA | Identidad integrada técnicamente; autenticación/autorización funcional, revocación y contrato OpenAPI aún requieren cierre de QA. |
| T-005 | GS-56 (sub. de GS-4) | COMPLETADA | Integrado en frontend `developer` (`dd878c3`), revisión independiente y ejecución remota Calidad frontend 36822209444 correctas |
| T-005b | GS-73 (sub. de GS-4) | CANCELADA | El usuario confirmó mantener Angular 20; migración de prueba revertida en `d25fa69` |
| T-006 | GS-72 (tarea de GS-1) | EN_QA | Integrado en backend y documentación sincronizada en frontend; herramienta Jira corregida por categorías y 20/20 pruebas, GS-72 en QA con etiqueta `plan-T-006`. |
| T-003 | GS-4 | EN_QA | Correcciones de guardas y cambio obligatorio de clave integradas en frontend `20de079`; 16/16 pruebas y build aprobados, auditoría completa y menú por rol pendientes. |
| T-010 | GS-57 (sub. de GS-9) | EN_QA | Backend y frontend integrados; migraciones/semilla, 30/30 integraciones, API 401/200/422 y CI frontend aprobados. Falta recorrido de navegador y prueba explícita del rol `PRECIOS_GESTIONAR`. |
| T-011 | GS-6 | EN_PROGRESO | Reserva EQUIPO-02 activa en `feat/T-011-solicitud-api`; API de solicitudes, numeración y validación de mínimos en implementación. |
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
