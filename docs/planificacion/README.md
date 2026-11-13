# Planificación técnica — AssayLab

Ubicación autoritativa: repositorio `Assaylab_Back`, rama `developer`, carpeta `docs/planificacion/`.
Si estás leyendo esto en `Assaylab_Front` (rama `developer`), es una **copia de solo lectura**: revisa `MANIFIESTO_SINCRONIZACION.json` y edita únicamente en el backend.

Orden de lectura para un agente que inicia:

1. [PLAN_MAESTRO_IMPLEMENTACION.md](PLAN_MAESTRO_IMPLEMENTACION.md)
2. [PROTOCOLO_MULTIAGENTE.md](PROTOCOLO_MULTIAGENTE.md)
3. [ESTADO_PROYECTO.md](ESTADO_PROYECTO.md) y [ENTREGAS.md](ENTREGAS.md)
4. [DECISIONES_Y_BLOQUEOS.md](DECISIONES_Y_BLOQUEOS.md)
5. [TASKS.md](TASKS.md) (solo la tarea que vas a tomar y sus dependencias)
6. Según la tarea: [ARQUITECTURA.md](ARQUITECTURA.md), [REQUISITOS_Y_TRAZABILIDAD.md](REQUISITOS_Y_TRAZABILIDAD.md), [PLAN_PRUEBAS.md](PLAN_PRUEBAS.md)

Nueva computadora: [PUESTA_EN_MARCHA.md](PUESTA_EN_MARCHA.md).

Control del total del backlog, diferencia con el resumen reciente de Jira y transición de CI/CD, VPS y correo: [CONTROL_BACKLOG_Y_DESPLIEGUE.md](CONTROL_BACKLOG_Y_DESPLIEGUE.md).

Para presentar el avance con el total de Jira, abre [dashboard_avance_jira.html](dashboard_avance_jira.html). En este equipo carga automáticamente el JSON local actualizado con `scripts/jira-backlog-local.ps1 -Accion Exportar`. La copia HTML descargable funciona sin Internet. Instrucciones, alcance y actualización manual: [ACTUALIZAR_PANEL_JIRA.md](ACTUALIZAR_PANEL_JIRA.md). Los cuatro filtros favoritos de Jira figuran en [CONTROL_BACKLOG_Y_DESPLIEGUE.md](CONTROL_BACKLOG_Y_DESPLIEGUE.md).

Ejecución diaria y estado por módulos: [`../GUIA_EJECUCION_Y_ESTADO.md`](../GUIA_EJECUCION_Y_ESTADO.md).

Calidad y Scrum: [GUIA_DESARROLLO.md](GUIA_DESARROLLO.md). QA independiente: [QA_AUTOMATIZADA.md](QA_AUTOMATIZADA.md). Rotación y cola: [TURNOS_Y_COLA.md](TURNOS_Y_COLA.md). Evidencia para el Word futuro: [EVIDENCIA_ACADEMICA.md](EVIDENCIA_ACADEMICA.md). Histórico verificable: [HISTORICO_TAREAS_Y_APORTES.md](HISTORICO_TAREAS_Y_APORTES.md). Contribución: `CONTRIBUTING.md` en la raíz. Automatización de Jira: herramientas/sincronizar_jira.py (simulación por defecto, aplicar solo con evidencia y coordinación).

Operación: [`../operaciones/CICLO_CAMBIO_DESPLIEGUE.md`](../operaciones/CICLO_CAMBIO_DESPLIEGUE.md), [`../operaciones/ARQUITECTURA_OPERATIVA_ACTUAL.md`](../operaciones/ARQUITECTURA_OPERATIVA_ACTUAL.md), [INVENTARIO_FUENTES.md](INVENTARIO_FUENTES.md), [REGISTRO_CAMBIOS_JIRA.md](REGISTRO_CAMBIOS_JIRA.md), `RESERVAS.json` (válido solo en `origin/developer` del backend) y `herramientas/sincronizar_copia.py`.

Versión del esquema de documentación: `1.0.0`.
