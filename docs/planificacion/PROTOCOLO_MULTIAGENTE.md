# Protocolo de coordinación y desarrollo

Vigente desde el 2026-10-10. Sustituye el modelo de rotación semanal, ramas por tarea y worktrees de implementación. El historial anterior se conserva en Git y en los registros de entrega, pero ya no define la operación.

## 1. Autoridades

| Información | Fuente |
|---|---|
| Definición técnica y evidencias | `Assaylab_Back/docs/planificacion/` en `developer` |
| Estado, fechas, sprints y estimaciones | Jira, proyecto `GS` |
| Exclusividad de escritura | `origin/developer:docs/planificacion/RESERVAS.json` del backend |
| Código integrado | `developer` de cada repositorio |
| Producción | `main`, únicamente por promoción final autorizada |

La copia de planificación del frontend es generada y de solo lectura. Jira nunca autoriza a omitir evidencia técnica; una evidencia técnica tampoco autoriza a cambiar fechas, sprints o estimaciones de Jira.

## 2. Modelo Git

- Solo se mantienen `main` y `developer`.
- Todo cambio ordinario se confirma directamente en `developer`.
- No se crean ramas de tarea, ramas de QA ni ramas de documentación.
- `main` no se modifica hasta la promoción final.
- No se usa force-push, rebase de commits publicados ni `reset --hard` sobre trabajo compartido.
- Si el remoto avanzó, el escritor se detiene, compara y concilia de forma explícita.
- Si el CI posterior falla, se publica una corrección en un commit nuevo.
- Cada cambio terminado actualiza documentación, se publica en `developer`, espera CI y se despliega/verifica cuando existe un destino autorizado. Si el destino no existe, el estado es `PENDIENTE_DESPLIEGUE` con bloqueo concreto.
- `localhost`, Docker local, un push o CI verde no equivalen a despliegue.

## 3. Arranque obligatorio

En cada repositorio:

```powershell
git status --short --branch
git branch --show-current
git fetch origin --prune
git pull --ff-only origin developer
git log --oneline -10 origin/developer
```

Después:

1. confirmar que el árbol esté limpio y la rama sea `developer`;
2. leer `ESTADO_PROYECTO.md`, `TURNOS_Y_COLA.md`, la tarea en `TASKS.md` y las últimas entregas;
3. leer Jira en vivo y preservar fechas, estimaciones y sprints;
4. revisar las reservas remotas;
5. seleccionar una tarea lista y publicar su reserva;
6. anotar el SHA base de cada repositorio implicado.

Un cambio local ajeno no se descarta. Se respalda y se concilia antes de continuar.

## 4. Reserva y escritor único

La reserva es un lease operativo que impide escrituras concurrentes. No asigna permanentemente el backlog a una persona o computadora.

Campos vigentes:

```json
{
  "tarea": "T-011",
  "jira": "GS-6",
  "estado": "ACTIVA",
  "agente": "implementacion-solicitudes",
  "equipo": "EQUIPO-01",
  "sesion": "EQUIPO-01-20261010T1900Z-solicitudes",
  "rol": "IMPLEMENTACION",
  "alcance": "Contrato y persistencia de solicitudes",
  "repos": ["BE"],
  "recursos": ["REPO:BE", "MIGRACIONES", "CONTRATO:solicitudes"],
  "rama": "developer",
  "creada_utc": "2026-10-11T00:00:00Z",
  "ultima_actividad_utc": "2026-10-11T00:00:00Z",
  "cerrada_utc": null,
  "nota": ""
}
```

Procedimiento:

1. actualizar `developer` por fast-forward;
2. verificar que no haya una reserva `ACTIVA` para el repositorio o recurso;
3. agregar la reserva con `rama: developer`;
4. validar JSON, crear commit y ejecutar la puerta local aplicable;
5. volver a hacer `git fetch origin`;
6. si `origin/developer` cambió, no publicar: conciliar primero;
7. hacer `git push origin developer` y verificar la reserva remota.

Estados: `ACTIVA`, `LIBERADA`, `TRANSFERIDA`, `COMPLETADA`, `CANCELADA`. Las entradas históricas no se eliminan. Una sesión interrumpida deja entrega, SHA, pruebas, límites y siguiente paso.

## 5. Recursos exclusivos

| Recurso | Regla |
|---|---|
| `REPO:BE`, `REPO:FE` | un escritor por repositorio |
| `MIGRACIONES` | un único generador/revisor del snapshot EF |
| `CONTRATO:<módulo>` | un único dueño mientras cambia el contrato |
| `SHARED-BE`, `SHARED-FE` | serializar cambios transversales |
| `CI:BE`, `CI:FE` | independiente por repositorio |
| `GOBIERNO` | una sola actualización normativa |
| `PLANTILLAS`, `INFRA` | un único escritor |

Los agentes pueden investigar y revisar en paralelo, pero no editar el mismo repositorio mientras exista otro escritor.

## 6. Implementación y contratos

1. Backend publica primero el contrato versionado cuando una tarea cruza repositorios.
2. Se mantienen `/api/v1`, UUID, JSON camelCase y ProblemDetails.
3. El frontend puede avanzar con mocks fieles al contrato, pero no se declara integrado hasta probar API real.
4. Migraciones se aplican a PostgreSQL real desde cero y sobre una base representativa.
5. Numeración, permisos, importes, concurrencia e idempotencia se deciden en servidor.
6. Datos sintéticos y prototipos permanecen identificados y separados de producción.

## 7. Puerta local y publicación

Antes de publicar:

- backend: restore, formato, build, unitarias e integraciones PostgreSQL;
- frontend: instalación reproducible, seguridad, build y pruebas;
- cambios integrados: recorrido HTTP/UI y, cuando aplique, Playwright;
- gobierno: pruebas de hooks y herramientas;
- revisar secretos, datos personales, contrato, migraciones y documentación;
- validar commits y árbol limpio.

Luego:

```powershell
git fetch origin
git rev-parse HEAD
git rev-parse origin/developer
git status --short
git push origin developer
```

El primer push de una reserva y los siguientes commits siguen el mismo control. Un rechazo nunca se resuelve forzando.

Después del push se espera el CI del SHA exacto. Si existe un entorno autorizado, se despliega ese mismo SHA y se registran salud, smoke test y reversión. Si no existe, se conserva la reserva hasta documentar `PENDIENTE_DESPLIEGUE` y se cierra la intervención sin afirmar que hubo despliegue. La política completa está en `../operaciones/CICLO_CAMBIO_DESPLIEGUE.md`.

## 8. QA independiente

QA recibe `repo + SHA + tarea + criterios`. Usa un clon temporal o:

```powershell
git fetch origin
git worktree add --detach <ruta-temporal> <sha>
```

No crea una rama, no modifica la entrega y elimina el checkout temporal al finalizar. Su dictamen incluye comandos, resultados, cobertura, defectos, limitaciones y el par `BE@sha + FE@sha` cuando corresponda.

## 9. Evidencia

Cada tarea mantiene `docs/evidencias/T-xxx/` con:

- requisitos y decisiones;
- SHA base y SHA probado;
- comandos y resultados;
- pruebas positivas, negativas, permisos y concurrencia;
- defectos y correcciones;
- capturas sanitizadas;
- limitaciones externas;
- regresión y dictamen.

Playwright guarda crudos en `output/playwright/T-xxx/`. La evidencia seleccionada se copia al directorio de la tarea sin secretos ni datos personales.

## 10. Jira

Antes de escribir, leer el elemento y su estado. Reglas:

- no cambiar fechas, estimaciones ni pertenencia a sprints;
- conservar cada incidencia en su sprint original y cambiar únicamente su estado real; nunca eliminarla, retirarla del sprint, reabrirla ni moverla para forzar que aparezca en el Backlog;
- inicio real → `En curso`;
- entrega → comentario de revisión/QA;
- criterios completos → `Done`;
- dependencia externa → comentario concreto con trabajo técnico logrado;
- comentarios idempotentes con tarea, SHAs, pruebas, capturas y límites;
- tras timeout, volver a leer antes de reintentar;
- nunca cerrar una historia agrupada por completar solo backend, UI o prototipo.

El estado del contenedor Scrum también debe ser real: `future` antes del inicio, `active` durante la ejecución y `closed` al terminar. No se inicia ni se mantiene abierto un sprint solo para visualizar tareas. Jira oculta los elementos `Done` de un sprint futuro y deja de mostrar un sprint cerrado en Backlog; esto no significa que se eliminaron. La consulta histórica se hace en **Informes**, y la vista transversal en **Lista** con JQL:

```text
project = GS AND Sprint in (130, 131, 132) ORDER BY Sprint ASC, key ASC
```

Antes de cerrar un sprint: comprobar que historias, tareas, subtareas y épicas del alcance están en `Done`, capturar evidencia, cerrar sin trasladar elementos y verificar por API. Si existen elementos incompletos, el sprint no se cierra automáticamente.

## 11. Sincronización al frontend

La planificación se edita solo en backend. Después de publicar el commit de backend:

```powershell
python Assaylab_Back/docs/planificacion/herramientas/sincronizar_copia.py copiar --back Assaylab_Back --front Assaylab_Front --equipo EQUIPO-01 --sesion <sesion>
python Assaylab_Back/docs/planificacion/herramientas/sincronizar_copia.py verificar --back Assaylab_Back --front Assaylab_Front
```

El frontend confirma esa copia en su propio `developer`. Si la verificación detecta edición manual o desactualización, se corrige primero en backend y se regenera.

## 12. Conectividad y bloqueos

Sin GitHub no se inicia una tarea nueva compartida ni se publica una reserva. Sin Jira se puede avanzar solo si GitHub está disponible y se registra la discrepancia pendiente. Los insumos oficiales del laboratorio no detienen el desarrollo técnico cuando sea seguro usar prototipos claramente marcados; sí impiden declarar aceptación de negocio.
