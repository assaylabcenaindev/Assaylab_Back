# Protocolo multiagente (dos computadoras, Claude y Codex)

Objetivo: que cualquier agente (Claude o Codex) en cualquiera de las dos computadoras pueda retomar el proyecto sin historial privado de conversación, sin duplicar trabajo y sin carreras.

**Regla cero:** un archivo local sin publicar no existe para la otra computadora. Nada se considera reservado, entregado ni cerrado hasta que está en el remoto y se verificó allí.

## Actualización operativa aprobada el 2026-10-08

Esta actualización reemplaza toda preasignación histórica por computadora o persona:

- trabaja una sola persona implementadora por semana: Justin del 5 al 11 de octubre de 2026, Jhoel del 12 al 18, y luego alternan semanalmente;
- el backlog permanece sin responsable fijo; la persona activa toma justo a tiempo la tarea lista de mayor valor descrita en `TURNOS_Y_COLA.md`;
- `EQUIPO-01`/`EQUIPO-02` se conservan solo como trazabilidad histórica y del entorno, no como dueños de tareas;
- Justin y Jhoel no cumplen QA sobre su propia implementación;
- `AGENTE_QA_AUTOMATICO` ejecuta los workflows, prueba el SHA exacto y publica un dictamen; coordinación cierra Jira solo con cobertura suficiente;
- se permite adelantar trabajo, pero jamás cambiar fechas, sprints ni estimaciones de Jira;
- las reservas se crean justo al comenzar trabajo real y no sirven para repartir anticipadamente el backlog.

Ante contradicción, esta sección prevalece sobre las asignaciones por equipo y sobre la actualización operativa del 2026-09-30.

## 1. Fuentes autoritativas

| Qué | Autoridad | Ubicación |
|---|---|---|
| Planificación técnica (este directorio) | Backend, rama `developer` | `Assaylab_Back/docs/planificacion/` |
| Copia de lectura de la planificación | Frontend, rama `developer` | `Assaylab_Front/docs/planificacion/` + `MANIFIESTO_SINCRONIZACION.json` |
| Estado operativo, prioridad, dependencias | Jira proyecto `GS` | `https://udla-team-q2p0la5a.atlassian.net` (tablero 306) |
| Exclusividad de ejecución | Registro de reservas | `Assaylab_Back` `origin/developer:docs/planificacion/RESERVAS.json` |
| Código integrado | `developer` en cada repo | `develop` del frontend está en desuso (D-01) |
| Producción | `main` | **Prohibido tocar sin autorización humana explícita para esa promoción** |

Orden de consulta ante discrepancia: reservas remotas (exclusividad) > Jira (estado) > `TASKS.md` (definición). Si Jira dice "Listo" pero no hay evidencia integrada, la tarea se trata como `PENDIENTE_DE_VERIFICACION`, no como hecha.

## 2. Identidades

| Elemento | Formato | Ejemplo |
|---|---|---|
| Computadora | `EQUIPO-01`, `EQUIPO-02` (D-12) | `EQUIPO-01` |
| Agente | `claude` o `codex` | `codex` |
| Sesión | `<EQUIPO>-<AAAAMMDDTHHMMZ>-<agente>` | `EQUIPO-02-20261001T1400Z-codex` |
| Rol en la sesión | uno de §10 | `IMPLEMENTACION` |

Asignación de computadoras (completar al resolver D-12):
- `EQUIPO-01`: computadora de Cristian Gomezcoello
- `EQUIPO-02`: computadora del compañero (Jhoel Suárez)

Proveedor ≠ tecnología: Claude y Codex pueden ejecutar cualquier tarea para la que tengan contexto y herramientas.

## 3. Arranque de sesión (obligatorio, en orden)

1. Declarar computadora, sesión y rol (§2).
2. En cada repo: `git status`, `git branch --show-current`, `git remote -v`. Si hay cambios locales ajenos a la tarea, **no** descartarlos: registrarlos y consultar.
3. `git fetch origin` en ambos repos; `git log --oneline -15 origin/developer` en cada uno.
4. Actualizar la copia local solo por avance rápido (`git merge --ff-only`) o trabajar en un worktree nuevo; nunca `reset --hard` sobre trabajo local.
5. Leer en el backend remoto: `PLAN_MAESTRO_IMPLEMENTACION.md`, `ESTADO_PROYECTO.md`, `DECISIONES_Y_BLOQUEOS.md`, las últimas 5 entradas de `ENTREGAS.md`.
6. Consultar Jira (JQL `project = GS AND statusCategory != Done ORDER BY rank`) si hay acceso; si no, registrarlo y **no** iniciar ni cerrar tareas compartidas (§7).
7. Leer `origin/developer:docs/planificacion/RESERVAS.json`.
8. Para la tarea candidata: ¿está completada con evidencia, en curso, bloqueada o pendiente de integración? Revisar ramas remotas `git branch -r | grep T-xxx` y commits `git log origin/developer --grep T-xxx`.
9. Elegir una tarea `LISTA` con dependencias satisfechas y sin conflicto de recursos (§6) con reservas activas.
10. Reservar (§5) **antes** de modificar código.

Antes de rehacer una tarea marcada como completada, verificar su evidencia. Si hay un defecto, abrir o vincular una tarea de corrección; no reimplementar.

## 4. Espacios de trabajo por computadora

```
<carpeta del proyecto>/
  Assaylab_Back/          clon principal (sin trabajo pendiente mezclado)
  Assaylab_Front/         clon principal
  wt-coord-back/          worktree de coordinación: SOLO reservas y documentación (detached en origin/developer)
  wt-back-T-xxx/          worktree de implementación por tarea (rama feat/T-xxx-...)
  wt-front-T-xxx/
```

Crear el worktree de coordinación una vez:

```bash
git -C Assaylab_Back fetch origin
git -C Assaylab_Back worktree add ../wt-coord-back --detach origin/developer
```

Crear un worktree de tarea:

```bash
git -C Assaylab_Back worktree add ../wt-back-T-011 -b feat/T-011-solicitud-api origin/developer
```

## 5. Reservas (exclusión mutua por Git)

Leer Jira y luego asignar **no** es un bloqueo atómico. La exclusividad la da únicamente una reserva publicada en `origin/developer` del backend y verificada después del push.

### 5.1 Formato de `RESERVAS.json`

```json
{
  "version_esquema": "1.0.0",
  "reservas": [
    {
      "tarea": "T-011",
      "jira": "GS-6",
      "estado": "ACTIVA",
      "agente": "codex",
      "equipo": "EQUIPO-02",
      "sesion": "EQUIPO-02-20261001T1400Z-codex",
      "rol": "IMPLEMENTACION",
      "alcance": "API y dominio de solicitud (sin UI)",
      "repos": ["BE"],
      "recursos": ["MIGRACIONES", "CONTRATO:solicitudes"],
      "rama": "feat/T-011-solicitud-api",
      "creada_utc": "2026-10-01T14:05:00Z",
      "ultima_actividad_utc": "2026-10-01T14:05:00Z",
      "cerrada_utc": null,
      "nota": ""
    }
  ]
}
```

Estados de reserva: `ACTIVA`, `LIBERADA` (se deja sin terminar, con entrega), `TRANSFERIDA` (a otra sesión; se crea una nueva `ACTIVA`), `COMPLETADA`. Las reservas no se borran; se cambian de estado (historial).

### 5.2 Procedimiento

```bash
cd wt-coord-back
git fetch origin
git checkout --detach origin/developer          # parte SIEMPRE de la versión remota actual
# 1. Leer docs/planificacion/RESERVAS.json
# 2. Si la tarea o un recurso exclusivo está ACTIVO en otra reserva: NO empezar; elegir otra tarea.
# 3. Agregar la reserva (estado ACTIVA) editando el JSON.
git add docs/planificacion/RESERVAS.json
git commit -m "chore(T-011): reservar implementación de solicitudes" -m "Jira: GS-6"
git push origin HEAD:developer                   # push normal; NUNCA --force
```

- **Push aceptado** → verificar: `git fetch origin && git show origin/developer:docs/planificacion/RESERVAS.json` contiene la reserva con tu `sesion`. Solo entonces la reserva es tuya.
- **Push rechazado** (el remoto avanzó) → `git fetch origin && git checkout --detach origin/developer` (esto abandona tu commit local de reserva), volver al paso 1 y reconstruir la reserva sobre el contenido nuevo si la tarea sigue libre. **No** usar `pull --rebase` automático sobre `RESERVAS.json`: podría conservar una reserva contradictoria.
- Después de reservar, actualizar Jira (asignado + estado EN_PROGRESO). Si Jira falla, anotar la discrepancia en la `nota` de la reserva y en `ENTREGAS.md`, y reconciliar en la siguiente sesión con acceso.

### 5.3 Actividad, liberación, transferencia y recuperación

- Actualizar `ultima_actividad_utc` al publicar avances (mismo procedimiento de push).
- **Liberar**: publicar una entrega (§11), poner `estado: LIBERADA`, `cerrada_utc`. El trabajo parcial debe estar en una rama remota; si no se publicó, se declara expresamente "no disponible".
- **Transferir**: el titular (o una persona) marca `TRANSFERIDA` indicando la sesión destino; la sesión destino crea su propia `ACTIVA`.
- **Sesión interrumpida o reserva antigua**: la falta de actividad **no** autoriza a tomar la tarea. Antes, revisar commits recientes en la rama de la reserva, ramas remotas relacionadas, `ENTREGAS.md` y consultar a la persona responsable de esa computadora. Solo con evidencia de abandono y registro en la `nota` puede otra sesión marcarla `LIBERADA` y reservar.
- Al completar: `estado: COMPLETADA` en el mismo push que (o después de) la entrega final.

## 6. Recursos y compatibilidad para trabajo paralelo

| Recurso | Exclusivo | Motivo |
|---|---|---|
| `MIGRACIONES` | Sí | Dos migraciones EF simultáneas generan instantáneas del modelo en conflicto |
| `CONTRATO:<modulo>` | Sí | Un solo dueño del contrato de API de un módulo a la vez |
| `SHARED-FE` (`src/app/shared`, `core`, layout) | Sí | Componentes compartidos del frontend |
| `SHARED-BE` (Infrastructure transversal, autenticación, auditoría) | Sí | Afecta a todos los módulos |
| `CI:BE`, `CI:FE` (workflows del repositorio indicado) | Sí, por repositorio | Permite CI BE y FE en paralelo sin editar el mismo workflow |
| `GOBIERNO` | Sí | Reglas, hooks y automatización compartida; coordinación administra las reservas |
| `PLANTILLAS` | Sí | Plantillas documentales versionadas |
| `INFRA` (Docker, Nginx, VPS) | Sí | Fase final |
| `REPO:BE`, `REPO:FE` | No | Varias tareas pueden tocar el mismo repo en archivos distintos |

Dos tareas son compatibles en paralelo si no comparten un recurso exclusivo y ninguna depende de la otra. `TASKS.md` §3 propone pares compatibles.

## 7. Sin conectividad

Sin acceso al remoto de GitHub o a Jira: no reservar, no liberar, no cerrar tareas compartidas. Se puede continuar trabajo local de una tarea ya reservada, registrando que no está publicado. Sin Jira pero con GitHub: se puede reservar y trabajar; la actualización de Jira queda como discrepancia pendiente.

## 8. Tareas que afectan ambos repositorios

1. El contrato (OpenAPI) se publica primero en BE (`contracts/openapi.v1.json`) en la rama de la tarea.
2. FE implementa contra ese contrato (mock si el BE no está integrado).
3. Integración: BE primero en `developer`, luego FE en `developer`; se prueba el par **exacto** y se registra: `BE@<sha> + FE@<sha>` en la entrega y en Jira.
4. Si se integra un lado y el otro falla, la tarea queda `EN_QA` con la discrepancia registrada; no se cierra.

## 9. Sincronización de la documentación al frontend

La documentación se edita **solo** en el backend y luego se copia. Nunca editar la copia.

```bash
# 1. Publicar primero el cambio de documentación en origin/developer del backend.
# 2. En un worktree del frontend basado en origin/developer:
python Assaylab_Back/docs/planificacion/herramientas/sincronizar_copia.py copiar \
  --back Assaylab_Back --front wt-front-docs --equipo EQUIPO-0X --sesion <sesion>
git -C wt-front-docs add docs/planificacion
git -C wt-front-docs commit -m "docs(planificacion): sincronizar desde Assaylab_Back@<sha12>" -m "Jira: GS-72"
git -C wt-front-docs push origin HEAD:developer
# 3. Verificar:
python Assaylab_Back/docs/planificacion/herramientas/sincronizar_copia.py verificar --back Assaylab_Back --front wt-front-docs
```

Detección de sincronización incompleta (las dos actualizaciones no son atómicas):
- `verificar` responde `DESACTUALIZADA` si el backend tiene cambios de planificación (excepto `RESERVAS.json`) posteriores al commit del manifiesto → reanudar con `copiar`.
- Si algún archivo de la copia no coincide con su hash del manifiesto, la herramienta se detiene: alguien editó la copia. No sobrescribir: llevar el cambio al backend si procede, registrar la discrepancia y luego sincronizar.
- Un commit de sincronización que falló al hacer push se reintenta con el mismo procedimiento; la copia es determinista para un commit de origen dado.

## 10. Organización de agentes por rol

No hay agentes permanentes ejecutándose. Cada sesión asume **un** rol declarado. Si no hay capacidad de lanzar agentes concurrentes, los roles se ejecutan en secuencia por sesiones distintas. El agente que implementa no es la única autoridad que valida: la revisión la hace otra sesión (idealmente otro proveedor u otra computadora) con intensidad proporcional al riesgo.

| Rol | Responsabilidades | Límites | Entradas | Entregables | Evidencia | Escala cuando |
|---|---|---|---|---|---|---|
| `COORDINACION` | Prioriza, verifica dependencias, mantiene Jira y `ESTADO_PROYECTO.md`, resuelve reservas antiguas | No implementa código de producto | Jira, reservas, entregas | Plan del día, Jira actualizado | Commits de docs, registro Jira | Conflicto de prioridades o de alcance |
| `ANALISIS` | Refina requisitos, criterios de aceptación y dudas con la empresa | No cambia alcance aprobado | Fuentes S0x, decisiones | Requisitos y criterios actualizados | Referencias a fuente | Falta un dato de negocio (→ decisión) |
| `ARQUITECTURA` | Contratos de API, modelo de datos, ADR, revisión de migraciones | No integra sin revisión | ARQUITECTURA, tareas | OpenAPI, ADR, diagramas | ADR en `docs/adr/` | Cambio de estilo o de tecnología |
| `IMPLEMENTACION` | Código + pruebas de la tarea reservada | Solo el alcance de la reserva; no toca `main` | Tarea, contrato | Rama con commits `T-xxx`, pruebas | Salida de pruebas, commits | Dependencia rota, alcance ambiguo |
| `AGENTE_QA_AUTOMATICO` | Ejecuta workflows, pruebas del plan y regresión según §4 de PLAN_PRUEBAS; reporta defectos | No corrige lo que valida ni inventa pruebas manuales/negocio | SHA integrado, criterios | Dictamen y artefactos | Ejecución remota + reportes con commit probado | Defecto crítico o cobertura ausente |
| `SEGURIDAD_DATOS` | Revisa permisos, secretos, datos personales, migraciones, inmutabilidad de documentos | Solo recomienda o bloquea | Diff, matriz de permisos | Revisión escrita | Checklist firmado en la entrega | Hallazgo alto |
| `INTEGRACION` | Merge a la rama de integración, verificación del combinado BE+FE, sincronización de docs | No promueve a `main` | Tarea aprobada por revisión y QA | Merge verificado en remoto | SHA integrados, CI verde | Conflictos no triviales, CI rojo |
| `DOCUMENTACION` | Actualiza plan, entregas, manuales y la sección del documento Capstone | No modifica decisiones sin aprobación | Entregas | Documentos actualizados | Commits | Contradicción entre fuentes |

Revisión mínima por riesgo:
- Bajo (texto, estilos): revisión por la misma sesión con checklist + CI.
- Medio (lógica de módulo): revisión por otra sesión.
- Alto (autenticación, permisos, migraciones, documentos emitidos, correo, despliegue): revisión por otra sesión **y** rol `SEGURIDAD_DATOS`.

## 11. Entregas y continuidad

Cada entrega (parcial o final) se agrega al principio de `ENTREGAS.md` y se publica:

```
## <fecha UTC> — T-xxx (GS-nn) — <PARCIAL|FINAL|INTERRUMPIDA>
- Sesión / equipo / rol:
- Reserva: estado resultante
- Resultado:
- Estado real de la tarea:
- Repos, rama(s) y commits publicados: BE@..., FE@...
- Cambios locales NO publicados (no disponibles para la otra computadora):
- Pruebas ejecutadas (comando, commit, resultado):
- Fallos conocidos / preexistentes:
- Pendientes:
- Siguiente paso exacto:
- Condiciones para transferir:
- Jira actualizado: sí/no (discrepancia)
```

## 12. Estados y mapeo a Jira

Flujo del plan: `PENDIENTE → LISTA → EN_PROGRESO → EN_REVISION → EN_QA → COMPLETADA`, más `BLOQUEADA` y `PENDIENTE_DE_VERIFICACION`.

Workflow real de `GS` (verificado por API el 2026-09-29): `Tareas por hacer` → `En curso` → `Finalizada`; transiciones id `2` (To Do), `3` (In Progress), `4` (Done). Dependencias con el enlace `Blocks` ("is blocked by"). Mapeo sin modificar el workflow:

| Estado del plan | Jira |
|---|---|
| PENDIENTE | Tareas por hacer |
| LISTA | Tareas por hacer + etiqueta `lista` |
| EN_PROGRESO | En curso (transición 3) |
| EN_REVISION | En curso + etiqueta `en-revision` |
| EN_QA | En curso + etiqueta `en-qa` |
| BLOQUEADA | Estado actual + etiqueta `bloqueada` + comentario con D-xx |
| COMPLETADA | Finalizada (transición 4) |
| PENDIENTE_DE_VERIFICACION | Finalizada sin evidencia integrada: comentar y etiquetar `verificar` |

## 13. Definición de terminado (cierre)

Una tarea pasa a `COMPLETADA` solo si:
1. Cumple sus criterios de aceptación.
2. Tiene pruebas ejecutadas con evidencia (PLAN_PRUEBAS §5).
3. Recibió la revisión requerida por su riesgo (§10).
4. Sus cambios están en la rama de integración de **todos** los repos afectados.
5. Se verificó la combinación integrada (par `BE@sha + FE@sha` si aplica).
6. Jira y la documentación están actualizados (o la discrepancia está registrada como cierre pendiente de reconciliación).
7. La entrega final está publicada y la reserva está `COMPLETADA`.

Si el código está integrado pero falló la actualización de estado, se registra "cierre pendiente de reconciliación": el siguiente agente **verifica**, no reimplementa.

## 14. Reglas de Git

- Todo termina en `developer` de cada repo (en el frontend, `develop` está en desuso: no integrar ahí). Ramas de tarea `feat/T-xxx-slug`, `fix/T-xxx-slug`, `docs/...`.
- Prohibido: modificar `main`, desplegar producción, `push --force`, `reset --hard` sobre trabajo ajeno, borrar ramas ajenas, `--no-verify`.
- Mensajes de commit: `<tipo>(T-xxx): descripción en español` y línea `Jira: GS-nn`. Tipos: feat, fix, docs, test, refactor, perf, ci, build, chore, style, revert. Sin menciones de proveedores/modelos de IA en asunto, cuerpo, autores ni trailers. El hook valida y rechaza; nunca elimina líneas silenciosamente. CI repite la validación. No reescribir mensajes históricos.
- Antes de integrar: `git fetch`, revisar commits ajenos nuevos en la rama de integración, rebase/merge local de la rama de tarea, **re-ejecutar** las pruebas afectadas, luego push normal.
- Verificar después del push que el commit está en el remoto (`git branch -r --contains <sha>`).

## 15. Seguridad

## Actualización operativa aprobada el 2026-09-30

Esta actualización prevalece sobre referencias anteriores a dos computadoras, cambios de rol o asignaciones sugeridas. EQUIPO-01 ejecuta las tareas disponibles sin esperar a Jhoel. Un agente separado revisa la implementación; no basta renombrar la sesión. La prueba en EQUIPO-02 será una verificación posterior de incorporación. T-001a puede integrarse después de QA independiente desde checkout limpio; T-001c agrega CI después, sin crear una dependencia circular.

Coordinación reserva y actualiza Jira, implementación publica solo ramas de tarea, revisión entrega dictamen, integración verifica el resultado combinado en developer. Si no hay capacidad de agente independiente, avanzar implementación y publicar EN_REVISION, sin inventar aprobación ni cerrar tareas. Conservar identidad humana Git configurada. Las sesiones nuevas pueden identificarse por función (coordinacion, frontend, qa); los IDs históricos no se reescriben.

Guía operativa: [GUIA_DESARROLLO.md](GUIA_DESARROLLO.md). Evidencias: [EVIDENCIA_ACADEMICA.md](EVIDENCIA_ACADEMICA.md). Jira no se cierra por un commit o un mock: exige criterios completos, pruebas, revisión e integración.

- Credenciales solo en variables de entorno o almacenes locales: `JIRA_BASE_URL`, `JIRA_EMAIL`, `JIRA_API_TOKEN`, `JIRA_PROJECT_KEY=GS`. Nunca en archivos versionados, prompts, commits, logs, Jira ni respuestas. No imprimirlas para "comprobar" que existen: usar `test -n "$JIRA_API_TOKEN"`.
- Autenticación Jira Cloud con token de API: HTTP Basic `JIRA_EMAIL:JIRA_API_TOKEN` contra `JIRA_BASE_URL/rest/api/3/...`. Un token con alcance (scoped) puede requerir `https://api.atlassian.com/ex/jira/<cloudId>/rest/api/3/...`; verificar el tipo antes de usarlo.
- No versionar documentos de la empresa con datos personales (cédulas, correos, firmas).
