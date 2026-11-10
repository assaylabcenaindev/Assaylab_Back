# Instrucciones de colaboración de AssayLab

Repositorio: `Assaylab_Back` (API .NET 10). La planificación autoritativa está en `docs/planificacion/`; el frontend conserva una copia generada de solo lectura.

## Antes de modificar

1. Leer `docs/planificacion/README.md`, `ESTADO_PROYECTO.md`, `TURNOS_Y_COLA.md` y la tarea correspondiente en `TASKS.md`.
2. Ejecutar `git status`, comprobar que la rama sea `developer`, hacer `git fetch origin` y actualizar únicamente con `git pull --ff-only origin developer`.
3. Consultar Jira `GS` sin alterar fechas, estimaciones ni sprints.
4. Verificar `origin/developer:docs/planificacion/RESERVAS.json` y publicar una reserva en `developer` antes de editar. La reserva es un bloqueo de escritor, no una asignación personal del backlog.

## Reglas obligatorias

- Solo existen `main` y `developer`. Todo trabajo ordinario se confirma y publica directamente en `developer`; no crear ramas de tarea. `main` permanece intocable hasta una promoción final autorizada expresamente.
- Todo cambio terminado actualiza su documentación en el mismo alcance, se confirma, se publica en `developer`, espera sus workflows de CI y se despliega/verifica cuando existe un destino autorizado. Sin destino remoto, debe quedar explícitamente como `PENDIENTE_DESPLIEGUE`; `localhost`, un push o CI verde no se presentan como despliegue.
- Hay un único escritor activo por repositorio. Backend y frontend pueden avanzar en paralelo; migraciones, contratos y archivos compartidos se serializan mediante los recursos de la reserva.
- QA no modifica la entrega que revisa. Prueba el SHA exacto de `developer` desde un clon temporal o checkout detached, sin crear ramas.
- Antes de cada push: volver a consultar el remoto, confirmar que `origin/developer` no avanzó, ejecutar los controles aplicables y validar los commits. Si el remoto avanzó, detenerse y conciliar sin reescribir historia.
- Un fallo detectado después del push se corrige con otro commit. Están prohibidos `push --force`, rebase de commits publicados y `reset --hard` sobre trabajo ajeno.
- Commits Conventional Commits, texto en español y trailer `Jira: GS-nn`. Activa `git config core.hooksPath .githooks`.
- No incluir atribuciones, firmas ni menciones de proveedores o herramientas de IA en commits, PR, Jira o metadatos. Conservar la identidad Git humana configurada.
- No guardar secretos, tokens, contraseñas ni datos personales en archivos, comandos documentados, logs, capturas o Jira. Usar variables de entorno, `dotnet user-secrets` o almacenes aprobados.
- Angular permanece en la línea 20. Un cambio mayor necesita una nueva decisión humana documentada.
- Datos, precios, fórmulas y formatos provisionales deben identificarse como sintéticos o `PROTOTIPO — NO VÁLIDO PARA EMISIÓN`.
- No modificar todavía `Gomezcoello-Suárez.docx`. Cada tarea sí debe generar evidencia reutilizable para la tesis.

## Calidad y trazabilidad

- Ejecutar compilación, formato, pruebas unitarias, PostgreSQL real, controles de seguridad y E2E según el riesgo y `PLAN_PRUEBAS.md`.
- La revisión visual interactiva corresponde al usuario. No ejecutar Playwright, Computer Use ni otra automatización de navegador salvo que el usuario la solicite explícitamente en el turno actual; por defecto validar con compilación, pruebas automatizadas no visuales y comprobaciones HTTP.
- Toda validación integrada registra el par exacto `BE@sha + FE@sha`.
- Cuando el usuario autorice expresamente una validación de navegador, los artefactos crudos se guardan en `output/playwright/T-xxx/`; solo capturas seleccionadas, sanitizadas y reproducibles pasan a `docs/evidencias/T-xxx/`.
- Actualizar `ENTREGAS.md`, evidencia, estado y Jira solo con resultados comprobados. Un workflow verde cubre únicamente las pruebas que ejecutó.
- Fechas, estimaciones y pertenencia a sprints de Jira nunca se cambian. Una incidencia permanece vinculada a su sprint original y solo cambia al estado real `Tareas por hacer`, `En curso` o `Finalizada`; nunca se elimina, retira del sprint, reabre ni falsea para modificar su visibilidad.
- El ciclo del sprint se gestiona por estado real: futuro hasta su inicio, activo mientras se ejecuta y cerrado cuando termina. Jira oculta por diseño los elementos `Finalizada` de sprints futuros y retira los sprints cerrados del Backlog; se consultan en **Lista/Informes** o con JQL, sin alterar estados, columnas ni pertenencia para hacerlos aparecer.

El procedimiento completo está en `docs/planificacion/PROTOCOLO_MULTIAGENTE.md`, `CONTRIBUTING.md` y `docs/operaciones/CICLO_CAMBIO_DESPLIEGUE.md`.
