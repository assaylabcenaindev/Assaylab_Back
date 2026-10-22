# Regla de permanencia y visibilidad de sprints

Vigente desde el 2026-10-22.

## Condición obligatoria

1. Toda incidencia se mantiene vinculada al sprint original.
2. Solo cambia su estado real: `Tareas por hacer`, `En curso` o `Finalizada`.
3. Nunca se elimina, retira, traslada, reabre o degrada para alterar la apariencia del Backlog.
4. Un sprint permanece `future` antes de iniciar, `active` durante su ejecución y `closed` al terminar.
5. Antes de cerrar se comprueba que historias, tareas, subtareas y épicas estén finalizadas y se registra evidencia.

## Cómo consultar Sprint 1, 2 y 3

Jira muestra en Backlog el sprint activo y los futuros, pero oculta por diseño los elementos finalizados de un sprint futuro. Los sprints cerrados se conservan en Informes y dejan de aparecer en Backlog.

Para ver los elementos de los tres sprints sin modificar su historia, abrir **Lista** o la búsqueda avanzada y usar:

```text
project = GS AND Sprint in (130, 131, 132) ORDER BY Sprint ASC, key ASC
```

Esta vista muestra la pertenencia y el estado actual sin falsear Scrum. No se modifica el mapeo de la columna `Finalizada`, porque Jira dejaría de considerar terminado ese trabajo.

## Fundamento operativo

- Atlassian documenta que los elementos completados salen de Sprints activos al cerrar el sprint.
- Atlassian documenta que los sprints completados dejan de aparecer en Backlog y se conservan en los reportes de sprint.
- Atlassian identifica como comportamiento esperado que los elementos `Done` de un sprint futuro no aparezcan en Backlog.
