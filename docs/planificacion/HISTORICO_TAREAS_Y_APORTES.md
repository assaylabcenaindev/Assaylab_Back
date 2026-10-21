# Histórico de tareas y aportes

Última conciliación técnica: **2026-10-21** (America/Guayaquil). Consultar `ESTADO_PROYECTO.md` y Jira para el estado vivo.

Este documento conserva una vista verificable del trabajo integrado y de las contribuciones del equipo. Sus fuentes son `origin/developer` de ambos repositorios, `RESERVAS.json`, `ENTREGAS.md`, las evidencias versionadas y la lectura de Jira del 2026-10-08.

## 1. Criterio de atribución

- En este proyecto, `jourt1 <jhoel.suarez@udla.edu.ec>` y `EQUIPO-02` identifican el trabajo publicado por **Jhoel Suárez**.
- Una asignación de Jira expresa responsabilidad o contribución principal; no convierte a una persona en autora exclusiva ni elimina el trabajo de otros integrantes.
- Una tarea solo se declara `COMPLETADA` cuando la evidencia técnica satisface el protocolo. El estado `Done` de Jira se registra, pero no sustituye QA, revisión ni criterios de aceptación pendientes.
- No se atribuyen a Jhoel tareas terminadas únicamente por otra persona. `GS-52` conserva su responsable existente y documenta por comentario la QA física realizada por Jhoel.

## 2. Resumen del trabajo integrado

### Tareas completadas técnicamente

| Tarea | Jira | Evidencia integrada | Estado técnico |
|---|---|---|---|
| T-001a | GS-52 | Backend base integrado en `d46009d`; evidencia `d19541d`; QA física de EQUIPO-02 en `e83f6e7` | COMPLETADA |
| T-001b | GS-53 | Persistencia PostgreSQL integrada en `54b3ab3`; 12/12 pruebas | COMPLETADA |
| T-001c | GS-54 | CI backend integrada y ejecución remota verificada | COMPLETADA |
| T-004 | GS-55 | Auditoría integrada en `766a74a`; 30/30 pruebas | COMPLETADA |
| T-005 | GS-56 | Saneamiento frontend integrado en `dd878c3`; CI verificada | COMPLETADA |
| T-015 | GS-9 | Motor de cálculo integrado en `e606c4b`; 26/26 pruebas | COMPLETADA |
| T-026 | GS-17, GS-18 | Pago administrativo en `BE@dacec82` + `FE@d9eb8db`; 39/72/99 pruebas y CI BE/FE | COMPLETADA_TECNICAMENTE |
| T-027 | GS-19, GS-20 | Regresión R2 sobre `BE@dacec82` + `FE@d9eb8db`; CI, PostgreSQL y Playwright hasta `Pagada` | COMPLETADA_TECNICAMENTE |
| T-030 | GS-21, GS-22 | OT transaccional en `BE@f6feb69`; 41 unitarias, 72 integraciones y QA `39175053398` | COMPLETADA_TECNICAMENTE |
| T-044 | GS-63 | Documento OT prototipo en `BE@7243172`; 41 unitarias, 72 integraciones, render y QA `39196917345` | COMPLETADA_COMO_PROTOTIPO |
| T-032 | GS-26, GS-27 | Resultados dinámicos en `BE@fb29e6a + FE@88cae30`; 57/77/114 pruebas, CI y Playwright | COMPLETADA_TECNICAMENTE |

### Tareas con cierre técnico local y puertas de publicación pendientes

| Tarea | Jira | Avance comprobado | Estado técnico al 2026-10-11 |
|---|---|---|---|
| T-002 | GS-2 | Bloqueo, revocación, recuperación, CORS y OpenAPI corregidos en `ab57844`; regresión combinada verde | EN_QA: falta CI/capturas/Jira |
| T-003 | GS-4 | Restauración, cambio obligatorio, guardas y menú por permiso; FE 34/34 | EN_QA: falta captura/Jira |
| T-006 | GS-72 | Flujo directo en `developer`, QA por SHA y automatización actualizados; 8/8 + 20/20 pruebas | EN_QA: falta CI/copia/Jira |
| T-010 | GS-57 | Permiso de precios, activación transaccional y auditoría en `10ebf87`/`c7a141f` | EN_QA: falta captura/Jira |
| T-011 | GS-6 | Contrato completo, numeración atómica y concurrencia en `5ba84cd`; backend 42/42 integraciones | EN_QA: falta CI/Jira |
| T-012 | GS-7 | Recarga y reconstrucción completa desde API en `4980ff1`; FE 34/34 | EN_QA: falta captura/Jira |
| T-028 | GS-60 | Manual provisional integrado en `b74d243` | EN_REVISION |

## 3. Aportes comprobados de Jhoel Suárez

Al iniciar esta conciliación, `origin/developer` registraba **30 commits en backend** y **23 commits en frontend** con la identidad Git de Jhoel. El conteo incluye implementación, integración, pruebas, reservas y documentación; no pretende medir esfuerzo por cantidad de commits.

| Área / tarea | Jira | Rol y evidencia de Jhoel |
|---|---|---|
| Creación de repositorios | — | Inicialización BE `151723e` y FE `0f2e00e` |
| T-001a | GS-52 | Reserva y QA física de EQUIPO-02: `97d1795`, `e83f6e7` |
| T-003 | GS-4 | Corrección e integración de guardas/autorización FE: `2181bba`, `20de079` |
| T-006 | GS-72 | Conciliación Jira e integración: BE `c4637e6`, `25111d5`; FE `30006e0` |
| T-010 | GS-57 | Implementación, correcciones, integración y QA del catálogo: BE `5deda29`, `f607a27`, `55fae1f`, `76e2e99`; FE `2c5ee1e`, `e752f8a`, `ac54f50` |
| T-011 | GS-6 | API de solicitudes, correcciones e integración: `c440809`, `e73bea4`, `5e973c9` |
| T-012 | GS-7 | UI de solicitudes, corrección e integración: FE `bf6f1c5`, `2c840d7`, `b45425d` |
| T-028 | GS-60 | Integración documental del manual provisional: `b74d243` |

## 4. Conciliación de Jira del 2026-10-08

Se confirmó la cuenta asignable activa `Jhoel Suárez`. Solo se modificaron responsable y comentarios de evidencia; se conservaron estados existentes, fechas, estimaciones y sprints.

La política fue reemplazada por D-34 y, finalmente, por D-35 el 2026-10-11. El flujo vigente trabaja directamente en `developer`, sin rotación semanal ni dependencia respecto de otra persona; los aportes se conservan en comentarios e histórico.

| Jira | Estado Jira verificado en la conciliación inicial | Responsable inicial | Acción inicial |
|---|---|---|---|
| GS-52 | Done | Cristian Justin Gomezcoello Londoño | Responsable conservado; comentario de QA de Jhoel agregado |
| GS-72 | In Progress | Jhoel Suárez | Asignada y comentada |
| GS-4 | Done | Jhoel Suárez | Asignada y comentada; el plan técnico sigue EN_QA |
| GS-57 | In Progress | Jhoel Suárez | Asignada y comentada |
| GS-6 | Done | Jhoel Suárez | Asignada y comentada; el plan técnico sigue EN_QA |
| GS-7 | Done | Jhoel Suárez | Asignada y comentada; el plan técnico sigue EN_QA |
| GS-60 | In Progress | Jhoel Suárez | Asignada y comentada |

Última lectura Jira registrada, 2026-10-11: `GS-2`, `GS-72`, `GS-4`, `GS-57`, `GS-6` y `GS-7` permanecen `In Progress`. No se modificaron fechas, estimaciones ni sprints. La atribución histórica permanece en este documento y en los comentarios de Jira.

## 5. Pendientes de cierre registrados al 2026-10-11

Esta sección conserva la instantánea usada en la conciliación del 2026-10-11. El estado vigente se consulta en `ESTADO_PROYECTO.md`; T-002/T-003/T-006/T-010/T-011/T-012 se cerraron técnicamente el 2026-10-15 y T-028 quedó completada como prototipo con PDF y revisión independiente.

- T-002/T-003: publicar, comprobar CI y capturar login, recuperación y permisos.
- T-006: comprobar workflows publicados, sincronizar la copia frontend y liberar la reserva.
- T-010: capturar el recorrido en navegador y la respuesta según `PRECIOS_GESTIONAR`.
- T-011/T-012: capturar alta, recarga y edición de una solicitud persistida.
- T-028: capturas, URL oficial y PDF final.

Ante una discrepancia futura, prevalecen las reservas remotas y la evidencia integrada según `PROTOCOLO_MULTIAGENTE.md`.
