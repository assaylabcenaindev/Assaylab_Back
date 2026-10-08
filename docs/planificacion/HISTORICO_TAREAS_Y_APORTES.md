# Histórico de tareas y aportes

Última conciliación: **2026-10-08** (America/Guayaquil).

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

### Tareas con avance integrado y cierre pendiente

| Tarea | Jira | Avance comprobado | Estado técnico al 2026-10-08 |
|---|---|---|---|
| T-002 | GS-2 | Identidad integrada y validación local por roles | EN_QA |
| T-003 | GS-4 | Guardas y autorización integradas en FE `20de079`; 16/16 pruebas | EN_QA |
| T-006 | GS-72 | Gobierno y sincronizador Jira integrados; 20/20 pruebas | EN_QA |
| T-010 | GS-57 | Catálogo BE/FE integrado; 30/30 integraciones y validación API | EN_QA |
| T-011 | GS-6 | API de solicitudes integrada en BE `5e973c9` | EN_QA |
| T-012 | GS-7 | Interfaz integrada en FE `b45425d`; 23/23 pruebas | EN_QA |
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

La política fue reemplazada más tarde el mismo 2026-10-08 por D-34: el backlog vuelve a quedar sin preasignación y los aportes se conservan en comentarios e histórico, no mediante una asignación permanente.

| Jira | Estado Jira verificado en la conciliación inicial | Responsable inicial | Acción inicial |
|---|---|---|---|
| GS-52 | Done | Cristian Justin Gomezcoello Londoño | Responsable conservado; comentario de QA de Jhoel agregado |
| GS-72 | In Progress | Jhoel Suárez | Asignada y comentada |
| GS-4 | Done | Jhoel Suárez | Asignada y comentada; el plan técnico sigue EN_QA |
| GS-57 | In Progress | Jhoel Suárez | Asignada y comentada |
| GS-6 | Done | Jhoel Suárez | Asignada y comentada; el plan técnico sigue EN_QA |
| GS-7 | Done | Jhoel Suárez | Asignada y comentada; el plan técnico sigue EN_QA |
| GS-60 | In Progress | Jhoel Suárez | Asignada y comentada |

Estado vigente tras D-34, el mismo 2026-10-08: `GS-2`, `GS-72`, `GS-4`, `GS-57`, `GS-6`, `GS-7` y `GS-60` quedan `In Progress`, sin responsable, con etiquetas `qa-automatico` y `cola-oportunista`. La atribución histórica permanece en este documento y en los comentarios de Jira.

## 5. Pendientes de cierre

- T-003: auditoría completa y menú por rol.
- T-006: verificación final del workflow/CI y cierre técnico.
- T-010: recorrido en navegador y prueba explícita de `PRECIOS_GESTIONAR`.
- T-011: completar QA funcional del contrato de solicitudes.
- T-012: contrato completo de cliente/tipo de servicio y recorrido HTTP/UI.
- T-028: capturas, URL oficial y PDF final.

Ante una discrepancia futura, prevalecen las reservas remotas y la evidencia integrada según `PROTOCOLO_MULTIAGENTE.md`.
