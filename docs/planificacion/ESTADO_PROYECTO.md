# Estado del proyecto

> **Instantánea del 2026-09-29 UTC.** Jira consultado por API ese día (71 incidencias). Antes de actuar, un agente conectado debe comprobar Jira y `origin/developer:docs/planificacion/RESERVAS.json`.

## 1. Resumen

| Aspecto | Estado |
|---|---|
| Fase | H0 Fundación en implementación; T-001a en QA |
| Sprint en curso (Jira) | Sprint 1 (21 sep–9 oct 2026) planificado pero **no iniciado** en Jira; quedan ~10 días |
| Backend | Solución base .NET 10 publicada y aprobada por ARQUITECTURA en `feat/T-001a-solucion-base@541961f`; pendiente QA en EQUIPO-02 e integración, por lo que `developer` aún no contiene el código |
| Frontend | Maquetas Angular 20 que compilan; 1 prueba fallida preexistente (DEF-06); defectos DEF-01…07 |
| Jira | 71 incidencias (50 originales + GS-51…GS-71 creadas), todas "Tareas por hacer"; plan técnico, etiquetas y 63 dependencias aplicados (`REGISTRO_CAMBIOS_JIRA.md`) |
| Reservas activas | Ninguna; la reserva de T-001a quedó liberada para QA en EQUIPO-02 |
| Copia de documentación en frontend | Ver §5 |
| Bloqueos | B-02 insumos de negocio, B-04 dominio/VPS/AWS |

## 2. Primeras tareas disponibles

| Prioridad | Tarea | Repo | Sugerencia de asignación | Condición |
|---|---|---|---|---|
| 1 | T-001a (GS-52) Solución backend base | BE | EQUIPO-02 (QA pendiente) | ARQUITECTURA aprobó `feat/T-001a-solucion-base@541961f`; falta validar en la segunda computadora |
| 1 | T-005 (GS-56) Saneamiento FE + CI | FE | EQUIPO-02 (compañero) | Integrar en `developer` del frontend |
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
| T-001a | GS-52 (sub. de GS-3) | EN_QA | ARQUITECTURA aprobó `feat/T-001a-solucion-base@541961f` en checkout limpio; falta prueba en EQUIPO-02 e integración |
| T-001b | GS-53 (sub. de GS-3) | PENDIENTE | T-001a |
| T-001c | GS-54 (sub. de GS-3) | PENDIENTE | T-001a |
| T-004 | GS-55 (sub. de GS-3) | PENDIENTE | T-001b |
| T-002 | GS-2 | PENDIENTE | T-004 |
| T-005 | GS-56 (sub. de GS-4) | LISTA | — |
| T-003 | GS-4 | PENDIENTE | T-005, contrato T-002 |
| T-010 | GS-57 (sub. de GS-9) | PENDIENTE | T-001b, T-002 |
| T-011 | GS-6 | PENDIENTE | T-002, T-004, T-010 |
| T-012 | GS-7 | PENDIENTE | T-003, contrato T-011 |
| T-015 | GS-9 | PENDIENTE | T-001a |
| T-013 | GS-8 | PENDIENTE | T-011, T-010, T-015 |
| T-014 | GS-8 | PENDIENTE | T-013, T-012 |
| T-016 | GS-10, GS-11 | PENDIENTE | R1 |
| T-020 | GS-12, GS-13 | PENDIENTE | T-013 |
| T-022 | GS-58 (sub. de GS-14) | PENDIENTE | T-001b, T-004 |
| T-023 | GS-59 (sub. de GS-15) | PENDIENTE | T-013; formato X02 |
| T-028 | GS-60 (sub. de GS-14) | LISTA | — |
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
