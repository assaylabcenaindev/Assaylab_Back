# Cierre visual de Jira — Sprint 1 y Sprint 2

Fecha: 2026-10-22.

## Objetivo

Hacer visible en el Backlog el contenido finalizado de Sprint 2, del mismo modo que se mostraba Sprint 1, sin mover ni eliminar incidencias y sin alterar las fechas planificadas.

## Verificaciones previas

- GS-1: GS-2, GS-3, GS-4 y GS-72 en categoría `done`.
- GS-5: once hijos directos en categoría `done`.
- GS-16: GS-17 a GS-22 en categoría `done`.
- GS-23: GS-24 a GS-31 en categoría `done`.
- Sprint 1: trece de trece elementos en categoría `done` antes de completarlo.

## Acciones

1. GS-1, GS-5, GS-16 y GS-23 pasaron a `Finalizada`, cada una con comentario de la verificación de sus hijos.
2. Sprint 1 pasó de `active` a `closed`.
3. Sprint 2 pasó de `future` a `active`.

Las fechas se reenviaron sin cambios porque Jira las exige al iniciar o cerrar mediante API:

- Sprint 1: 21 de septiembre a 9 de octubre de 2026.
- Sprint 2: 12 a 30 de octubre de 2026.

## Resultado verificado

La relectura final de Sprint 2 devolvió:

```text
total = 9
done = 9
estado del sprint = active
```

Elementos: GS-23, GS-12, GS-13, GS-14, GS-15, GS-17, GS-18, GS-19 y GS-20; todos en `Finalizada`.

No se modificaron estimaciones, responsables, descripciones humanas ni pertenencia a sprint. No se eliminaron ni trasladaron incidencias.
