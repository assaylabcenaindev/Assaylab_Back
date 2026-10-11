# T-006 — Gobierno y automatización del desarrollo

Fecha: 2026-10-11

Jira: GS-72

Código de gobierno: backend `18abf3c`; frontend `3017c2f`

## Resultado

- `developer` es la única rama de trabajo y publicación en ambos repositorios.
- `main` queda reservada para la promoción final y no fue modificada.
- No se crean ramas por tarea: existe un escritor por repositorio y backend/frontend pueden avanzar en paralelo.
- QA revisa SHAs exactos desde un checkout temporal o detached sin crear ramas.
- Se eliminó la rotación semanal y cualquier dependencia operativa respecto de otra persona.
- Se mantienen Conventional Commits en español y el trailer `Jira: GS-nn`.
- Hooks y CI rechazan mensajes inválidos; las correcciones posteriores se publican como commits nuevos.
- Los workflows se ejecutan sobre `developer` y permiten lanzamiento manual.

## Verificación

| Control | Resultado |
|---|---|
| Pruebas de herramientas de gobierno | 8/8 aprobadas |
| Pruebas de planificación | 20/20 aprobadas |
| Ramas remotas | Solo `main` y `developer` |
| Worktrees canónicos | Uno por repositorio; sin ramas históricas remotas |
| Respaldo previo | `ENTREGA_EQUIPO/respaldo-git-2026-10-10` verificado |

La reserva de coordinación se libera únicamente después de publicar, verificar CI, sincronizar la copia documental del frontend y conciliar Jira.
