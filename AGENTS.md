# Instrucciones para agentes (Codex, Claude y otros)

Repositorio: `Assaylab_Back` (API .NET 10 del sistema AssayLab). Este repo aloja la **planificación autoritativa** en `docs/planificacion/`.

Antes de modificar cualquier archivo:

1. Lee `docs/planificacion/README.md` y sigue el orden de lectura.
2. Ejecuta el arranque de `docs/planificacion/PROTOCOLO_MULTIAGENTE.md` §3: identifica equipo, sesión y rol; `git fetch`; revisa `origin/developer`; consulta Jira `GS` y `origin/developer:docs/planificacion/RESERVAS.json`.
3. No trabajes en una tarea sin una reserva publicada y verificada en `origin/developer` (§5).

Reglas que no se negocian:
- Integración solo en `developer`. Prohibido modificar `main`, desplegar producción, `push --force` o `reset --hard` sobre trabajo ajeno.
- **Sin atribución de agentes en Git:** ningún commit ni PR lleva `Co-Authored-By` de Claude, Codex u otra IA, ni "Generated with Claude Code". En GitHub solo figuran las personas del equipo (JustinGomezcoello y JOURT1). Activa el hook una vez por clon: `git config core.hooksPath .githooks`.
- Nada de secretos en archivos, commits, logs o Jira (`JIRA_API_TOKEN` y demás solo en variables de entorno).
- Un cambio local sin publicar no existe para la otra computadora.
- Registra tu entrega en `docs/planificacion/ENTREGAS.md` antes de terminar la sesión.
