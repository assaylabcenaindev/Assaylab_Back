# Auditoría Jira del Sprint 2 — 2026-10-21

Consulta de solo lectura mediante Jira Agile API para el tablero 306. No se modificaron fechas, estimaciones, sprints, descripciones ni responsables.

## Resultado

Jira conserva `Sprint 2` con ID 131, fechas originales 12–30 de octubre de 2026 y estado `future`. La API devuelve nueve elementos; por tanto, las tareas no fueron eliminadas aunque la vista Backlog muestre `0 actividades`.

| Clave | Tipo | Estado | Resumen |
| --- | --- | --- | --- |
| GS-12 | Historia | Finalizada | Editar y recotizar con historial de versiones |
| GS-13 | Tarea | Finalizada | Implementar lógica de versionamiento en BD |
| GS-14 | Historia | Finalizada | Portal cliente: revisar cotización |
| GS-15 | Tarea | Finalizada | Construir dashboard del Portal del Cliente |
| GS-17 | Historia | Finalizada | Confirmar administrativamente el pago |
| GS-18 | Tarea | Finalizada | Pantalla validación de pago |
| GS-19 | Historia | Finalizada | Calidad MVP 2 |
| GS-20 | Tarea | Finalizada | Ejecutar pruebas del MVP 2 |
| GS-23 | Épica | Tareas por hacer | Ejecución Técnica y Resultados |

## Interpretación

- Los ocho elementos funcionales propios del Sprint 2 están finalizados.
- Jira oculta los elementos terminados en la sección compacta de un sprint futuro; el contador visual en cero no significa que fueron borrados.
- GS-23 corresponde al frente técnico de sprints posteriores y figura también dentro del Sprint 2. Como existe la regla de no cambiar pertenencia a sprints, no se movió ni se cerró falsamente.
- En consecuencia, el alcance funcional R2 está cerrado, pero la entidad Jira `Sprint 2` conserva una inconsistencia de planificación externa. Corregirla requeriría autorización explícita para cambiar la pertenencia de GS-23.

Sprint 1 también fue consultado: GS-4 y sus subtareas GS-56, GS-73 y GS-76 están en `Finalizada`. El aviso anterior de subtarea incompleta era una vista desactualizada.

