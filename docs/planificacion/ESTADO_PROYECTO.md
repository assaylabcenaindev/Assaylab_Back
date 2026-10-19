# Estado del proyecto

> **Estado actualizado el 2026-10-19.** R1 y R2 están cerrados técnicamente; T-030, T-044 y T-031 ya cubren la creación, documento y bandejas colaborativas de la OT. El frontend conserva Angular 20. Comprobar siempre Jira, CI y `RESERVAS.json` remoto antes de cambiar un estado.

## 1. Resumen

| Aspecto | Estado |
|---|---|
| Fase | R1 y Sprint 2/R2 cerrados técnicamente; T-007 continúa en QA por la validación externa de Supabase. |
| Sprint en curso (Jira) | Sprint 2: 12–30 oct 2026 según la línea base; no modificar fechas ni sprint desde la automatización. |
| Backend | .NET 10 en `e371519`: build/format, 42/42 unitarias y 73/73 integraciones PostgreSQL aprobadas; bandejas, asignaciones y migración T-031 verificadas. |
| Frontend | Angular 20 en `1d28fa0`: build, seguridad y 104/104 pruebas aprobadas; bandejas recorridas contra la API real. |
| Jira | GS-14/15/17/18 ya están Finalizadas; GS-19/20 se cierran con la evidencia T-027. GS-75/T-007 conserva el pendiente externo. Fechas, estimaciones y sprints no se modifican. |
| Reservas activas | T-031 liberó backend, frontend, migraciones y contrato OT; T-007 conserva su pendiente externo sin bloquear Sprint 3. |
| Copia de documentación en frontend | Ver §5 |
| Bloqueos | B-02 insumos de negocio, B-04 dominio/VPS/AWS y rotación de la clave Supabase antes de validar T-007 contra la base compartida. |

## 2. Trabajo inmediato

| Prioridad | Tarea | Repo | Toma | Condición |
|---|---|---|---|---|
| 0 | T-007 (GS-75) Persistencia compartida portable | BE | En QA | Publicada en `3e66aed`; QA independiente verde; falta validar contra Supabase con credencial rotada |
| 0 | T-008 (GS-76) Saneamiento UX | FE | Completada | Publicada en `d8acfac`; Angular 20, 70 pruebas, navegador y QA independiente aprobados |
| 1 | T-002 (GS-2) Identidad | BE/FE | Completada técnicamente | API, recuperación, permisos y cinco roles comprobados |
| 1 | T-003 (GS-4) Login, guardas y menú | FE | Completada técnicamente | Menús y acceso directo por URL comprobados por rol |
| 1 | T-006 (GS-72) Gobierno y automatización | BE/FE | Completada | CI backend y frontend verde; Jira verificado sin operaciones pendientes |
| 1 | T-010 (GS-57) Catálogo y precios | BE/FE | Completada técnicamente | Lectura, administración y rechazo sin permiso comprobados |
| 1 | T-011 (GS-6) API de solicitudes | BE | Completada técnicamente | S09 sintético; validación institucional se concentra en T-000 |
| 1 | T-012 (GS-7) Interfaz de solicitudes | FE | Completada técnicamente | Recorrido UI persistente y capturas aprobados |
| 1 | T-020 (GS-12/GS-13) Versionamiento | BE/FE | Completada técnicamente | Vn+1, reemplazo, historial, concurrencia, OpenAPI y UI Angular 20 aprobados |
| 2 | T-022 (GS-58) Correo local | BE | Completada | Outbox, plantillas, proveedor local, reintentos y recuperación aprobados |
| 2 | T-023 (GS-59) Motor documental | BE/FE | Completada técnicamente | PDF prototipo, plantillas, SHA-256 y descarga aprobados; X02 oficial pendiente |
| 2 | T-028 (GS-60) Manual del cliente v1 | BE docs | Completada como prototipo | Fuente, generador, PDF v1 y revisión visual; capturas/URL/soporte se actualizan con T-021 |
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
| T-002 | GS-2 | COMPLETADA_TECNICAMENTE | Brechas corregidas, CI publicado y evidencia real por cinco roles en `docs/evidencias/Sprint-1/`. |
| T-005 | GS-56 (sub. de GS-4) | COMPLETADA | Integrado en frontend `developer` (`dd878c3`), revisión independiente y ejecución remota Calidad frontend 36822209444 correctas |
| T-005b | GS-73 (sub. de GS-4) | CANCELADA | El usuario confirmó mantener Angular 20; migración de prueba revertida en `d25fa69` |
| T-006 | GS-72 (tarea de GS-1) | COMPLETADA | Flujo directo en `developer`; 8/8 pruebas de gobierno, 20/20 de planificación, CI `38748788205`/`38748788212`/`38748041632` y conciliación Jira idempotente aprobados. |
| T-007 | GS-75 (sub. de GS-3) | EN_QA | `BE@3e66aed`; identidad persistente, Data Protection, roles, migración, Docker, restauración y QA independiente `38910649081` aprobados. Supabase real espera rotación de credencial. |
| T-008 | GS-76 (sub. de GS-4) | COMPLETADA | `FE@d8acfac`; Angular 20, saneamiento UX, contenedor, 70/70 pruebas, recorrido Playwright y QA independiente `38910643835` aprobados. |
| T-003 | GS-4 | COMPLETADA_TECNICAMENTE | Restauración, guardas y menú por permisos; Angular 20 y recorrido por cinco roles aprobados. |
| T-010 | GS-57 (sub. de GS-9) | COMPLETADA_TECNICAMENTE | `PRECIOS_GESTIONAR`, lectura, administración y rechazo `403` comprobados en navegador/HTTP. |
| T-011 | GS-6 | COMPLETADA_TECNICAMENTE | Contrato S09, PostgreSQL, concurrencia y recorrido persistente aprobados; datos oficiales quedan en T-000. |
| T-012 | GS-7 | COMPLETADA_TECNICAMENTE | Angular 20, CI y E2E real con recarga, dos muestras y estado COMPLETA; aceptación institucional queda en T-000. |
| T-015 | GS-9 | COMPLETADA | Integrada en backend `developer` (`e606c4b`) tras revisión independiente; 26/26 pruebas correctas |
| T-013 | GS-8 | COMPLETADA | Backend `2356c2d`, CI verde, PostgreSQL y revisión independiente aprobados. |
| T-014 | GS-8 | COMPLETADA | Angular 20 `9e8a5cf`, 52/52 pruebas, CI y recorrido real aprobados. |
| T-016 | GS-10, GS-11 | COMPLETADA | R1 verificado sobre el par exacto, reporte y capturas publicadas, cero defectos críticos o altos. |
| T-020 | GS-12, GS-13 | COMPLETADA_TECNICAMENTE | `BE@c678e21` + `FE@fbaa720`; OpenAPI `BE@78eef26`; CI, QA y E2E aprobados. |
| T-022 | GS-58 (sub. de GS-14) | COMPLETADA | Código `0f78805`; CI `38765809034`/`38765809267`, 33/33 unitarias y 61/61 integraciones PostgreSQL aprobadas. SES queda en T-051. |
| T-023 | GS-59 (sub. de GS-15) | COMPLETADA_TECNICAMENTE | `BE@c45f4f8` + `FE@8f700b2`; CI, PostgreSQL, Angular 20, PDF renderizado, hash e inmutabilidad aprobados. GS-59 Finalizada; X02 oficial sigue en T-000. |
| T-028 | GS-60 (sub. de GS-14) | COMPLETADA_COMO_PROTOTIPO | `BE@fd64428`; manual actualizado a 1.1-prototipo, PDF de 6 páginas, capturas sanitizadas, hash y revisión visual aprobados. GS-60 Finalizada; validación institucional pendiente. |
| T-021 | GS-14, GS-15 | COMPLETADA_TECNICAMENTE | `BE@be66cdd` + `FE@ebe88a5`; activación, aislamiento, proceso, documento, decisiones, auditoría y notificación probados. |
| T-024 | GS-61 (sub. de GS-12) | COMPLETADA_TECNICAMENTE | `BE@ac042c2` + `FE@978fec5`; 37 unitarias, 71 integraciones, 98 frontend, CI y Playwright aprobados. |
| T-025 | GS-62 (sub. de GS-14) | COMPLETADA_TECNICAMENTE | `BE@be66cdd` + `FE@ebe88a5`; 37 unitarias, 70 integraciones, 96 frontend, CI y Playwright aprobados. |
| T-026 | GS-17, GS-18 | COMPLETADA_TECNICAMENTE | `BE@dacec82` + `FE@d9eb8db`; 39/72/99 pruebas y CI BE/FE aprobadas. |
| T-027 | GS-19, GS-20 | COMPLETADA_TECNICAMENTE | `BE@dacec82` + `FE@d9eb8db`; 39/72/99 pruebas, CI y Docker + Playwright hasta `Pagada`. |
| T-030 | GS-21, GS-22 | COMPLETADA_TECNICAMENTE | `BE@f6feb69`; creación atómica e idempotente de OT, 41/72 pruebas y QA remota aprobadas. |
| T-044 | GS-63 (sub. de GS-22) | COMPLETADA_COMO_PROTOTIPO | `BE@7243172`; PDF OT automático, plantilla versionada, hash, permisos y revisión visual. X03 oficial permanece en T-000. |
| T-031 | GS-24, GS-25 | COMPLETADA_TECNICAMENTE | `BE@e371519` + `FE@1d28fa0`; 42/73/104 pruebas, CI y Playwright real aprobados. |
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
| R1 | `BE@2356c2d52498be190c23dc56407d7dd824d02cf1 + FE@9e8a5cf35b2cf70ca0e50c54232030bbdb4b087c` | 30 unitarias BE, 54 integraciones PostgreSQL, 52 FE, CI BE/FE y recorrido Playwright de cotización | 100 % en controles ejecutados | 0/0/4/0; cuatro observaciones técnicas no bloqueantes registradas | Recuperación de cotización tras recarga corregida y reprobada |
| R2 | `BE@dacec8265d3d3a9e7a849ca95713d68be203b942 + FE@d9eb8db744a8d3b34823a7ff9f51c4cee3023f5b` | 39 unitarias, 72 integraciones PostgreSQL, 99 FE; CI BE/FE y recorrido Docker + Playwright de activación, aprobación y pago | 100 % en controles ejecutados | 0/0/0/0 | Flujo comercial hasta confirmación administrativa del pago aprobado; evidencia T-027 publicada |
| R3 | — | — | — | — | — |
| R4 | — | — | — | — | — |
| R5 | — | — | — | — | — |

## 5. Sincronización de documentación

| Destino | Commit de origen | Estado |
|---|---|---|
| `Assaylab_Front/docs/planificacion/` (rama `developer`) | Ver `MANIFIESTO_SINCRONIZACION.json` en el frontend | Sincronizar tras cada cambio de planificación; comprobar con `sincronizar_copia.py verificar` |
