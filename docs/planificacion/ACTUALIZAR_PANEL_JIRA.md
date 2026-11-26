# Panel de avance de Jira: consulta, descarga y actualización

Estado comprobado el **26 de noviembre de 2026**: la exportación completa del proyecto GS contiene **76 incidencias**, de las cuales **58** están finalizadas, **8** en curso y **10** pendientes. El avance por número de incidencias es **76,3 %**. No es una medición de horas ni una declaración de aceptación del producto.

Se cerraron GS-41, GS-44 y GS-45 por firma y descarga segura implementadas y probadas. GS-32, GS-47, GS-48 y GS-49 pasaron a `En curso` por trabajo publicado, sin dar por terminada la entrega. GS-39/GS-40 conservan la verificación desde un móvil; GS-42/GS-43 y GS-65, el correo corporativo definitivo en staging. Las pruebas finales con los diez casos, los nueve informes pendientes, GS-74, los manuales definitivos y la infraestructura siguen abiertos. Fechas, estimaciones y sprints se conservaron. [Conciliación y evidencia](../evidencias/T-006/correo-jira-panel-20261126.md).

El panel incluye un resumen operativo fechado que separa software implementado de infraestructura, datos y aceptación pendientes. Sus contadores siguen calculándose exclusivamente con los estados exportados desde Jira. El párrafo del 12 de noviembre que sigue es una instantánea histórica.

Actualización del **12 de noviembre de 2026, 19:39 (Ecuador)**: las 76 incidencias tienen exactamente un sprint entre Sprint 1 y Sprint 5, y un responsable de los dos integrantes. Distribución: Sprint 1, 22; Sprint 2, 15; Sprint 3, 10; Sprint 4, 9; Sprint 5, 20. Responsables: Cristian Justin Gomezcoello Londoño, 54; Jhoel Suárez, 22. El HTML y la copia offline se regeneraron desde Jira después de comprobar los cambios. El total y los estados siguen siendo 76/55/6/15.

## Por qué se creó

El resumen predeterminado del espacio Jira destaca actividad reciente. Los filtros de sprint muestran subconjuntos distintos y pueden dejar fuera incidencias finalizadas de otras etapas. Para presentar el inventario acumulado sin cambiar estados ni sprints, este panel consulta todas las claves de GS y muestra en un mismo lugar el total, los estados, los responsables, las fechas, los tipos, los sprints y el detalle. Los [cuatro filtros guardados en Jira](CONTROL_BACKLOG_Y_DESPLIEGUE.md) permiten contrastar las listas de origen.

## Abrir y descargar

Con el servidor local activo: [panel de avance](http://127.0.0.1:461/dashboard_avance_jira.html). Usa **Descargar panel sin Internet** para guardar un único archivo HTML que incorpora el código y la última exportación. También se puede abrir directamente [dashboard_avance_jira_offline.html](dashboard_avance_jira_offline.html) desde el Explorador de archivos sin iniciar servidor.

La copia offline conserva búsqueda, filtros combinados, paginación, detalle por incidencia, dos cronogramas Gantt, descarga del CSV filtrado e impresión/PDF. Los enlaces que abren incidencias en Jira sí requieren conexión. La copia descargada es una **instantánea**: no cambia sola cuando alguien edita Jira.

El panel muestra por separado **fecha y hora de consulta a Jira** y **última modificación de una incidencia**. En el cronograma, las fechas del sprint o actividad provienen de Jira cuando existen. Si un sprint no trae fechas, se usa el plan académico identificado como tal. Las incidencias sin inicio y vencimiento se contabilizan como «sin calendario» y permanecen en la tabla.

## Actualizar después de cambiar estados en Jira

Cuando el usuario indique «actualiza el panel de Jira», consultar de nuevo Jira con el token nuevo guardado cifrado en el perfil de Windows, sin copiarlo al chat ni al repositorio. Ejecutar en PowerShell desde la carpeta Assaylab_Back:

    pwsh -NoProfile -File .\scripts\jira-backlog-local.ps1 -Accion Exportar

El comando recorre todas las páginas, conserva la fecha de consulta y la última modificación, actualiza dashboard_avance_jira_datos.json y regenera dashboard_avance_jira_offline.html. Después, recargar el panel web y descargar de nuevo la copia offline. No modifica Jira: solo lee. Los estados deben reflejar lo que el usuario actualizó realmente en Jira; nunca se cambian para alcanzar un porcentaje deseado.

El botón **Descargar CSV filtrado** exporta solo las filas visibles según búsqueda, estado, sprint, tipo, prioridad, responsable, informador y fechas. Para reimportar todos los detalles se usa el JSON completo generado por el script; un CSV puede carecer de descripción y fechas de sprint.

## Privacidad y alcance

La copia offline incluye nombres y descripciones internas. Tanto ella como el JSON de datos están excluidos localmente de Git; compartirlos solo con personas autorizadas. La aplicación no incluye tokens dentro del HTML. El token Atlassian antiguo expuesto en el chat no se usa y debe revocarse.

Este panel cubre los campos exportados de las incidencias: clave, título, descripción, estado, tipo, sprint, informador, responsable, creación, última modificación, inicio, vencimiento, resolución, prioridad, incidencia padre, etiquetas, componentes, versión y tiempo estimado/registrado. No descarga comentarios, adjuntos ni el historial completo de cada transición; para eso se abre la incidencia original en Jira.
