# Instrucciones de colaboración del proyecto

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

## Reglas de ejecución vigentes desde el 2026-10-08

- Lee `CONTRIBUTING.md`. Todo texto de producto, documentación, commits y PR se redacta en español; conserva nombres de APIs y tipos de Conventional Commits.
- Justin y Jhoel implementan por rotación semanal; no son el QA de su propio trabajo. Esta semana trabaja Justin y la siguiente Jhoel, alternando después. Las computadoras son metadatos históricos, no dueñas de tareas.
- No preasignar el backlog a personas ni a EQUIPO-01/EQUIPO-02. El implementador semanal toma justo a tiempo la tarea lista de mayor valor; revisar `TURNOS_Y_COLA.md`.
- El rol `AGENTE_QA_AUTOMATICO` ejecuta los workflows desde checkout limpio, publica dictamen/artefactos y no corrige el cambio que valida. Un CI verde solo aprueba la cobertura que realmente ejecutó.
- Coordinación es el único escritor de reservas, estados, Jira y documentación autoritativa. Implementación usa worktrees por tarea. Serializa migraciones y contratos; los recursos CI:BE y CI:FE son independientes.
- Cada commit debe tener asunto Conventional Commits y trailer `Jira: GS-nn`. Se rechazan menciones de proveedores o modelos de IA en asunto, cuerpo, autor y trailers; no se alteran mensajes silenciosamente ni se reescribe el historial.
- Sigue `docs/planificacion/GUIA_DESARROLLO.md` para revisión, Scrum, skills, pruebas y evidencia. Usa skills pertinentes a la tarea, nunca herramientas ajenas al alcance por obligación genérica.
- El acceso del cliente usa enlace de activación de un solo uso con vencimiento; nunca contraseña por correo ni tokens en logs. El frontend se mantiene en Angular 20; cualquier actualización mayor exige una nueva decisión humana documentada.
- Los datos y formatos de demostración son ficticios, versionados y separados de producción. No certifican aceptación de negocio, fórmulas ni firmas del laboratorio.
- No modificar el Word académico todavía. Registra evidencias desde cada entrega y conserva las fuentes privadas fuera de Git.
