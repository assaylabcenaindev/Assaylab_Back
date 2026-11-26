# Control del backlog y transición a la VPS

## Corte vigente — 2026-11-26

Consulta completa y conciliación autorizada: **76 incidencias, 58 finalizadas, 8
en curso y 10 pendientes; 76,3 % por conteo**. GS-41, GS-44 y GS-45 cerradas con
evidencia técnica; GS-32, GS-47, GS-48 y GS-49 en curso por trabajo ya publicado.
No se alteraron fechas, estimaciones, sprints ni responsables. Los estados
históricos y propuestas de abajo no sustituyen este corte.

Ya existen commits, pushes, artefactos y CI aprobados en ambos repositorios.
El bloqueo anterior de no publicar dejó de estar vigente por autorización del
usuario. No hay despliegue remoto autorizado: `PENDIENTE_DESPLIEGUE`.

Además de VPS, DNS/TLS, migración y correo corporativo, quedan los nueve informes
con sus Excel, regresión/UAT final, escaneo móvil del QR, aislamiento de pruebas
respecto de User Secrets (GS-74) y documentación definitiva/Capstone.
[Detalle de la conciliación](../evidencias/T-006/correo-jira-panel-20261126.md).

Estado de este documento: **consulta actual de Jira y preparación local, 2026-11-12**. Se usó un token nuevo introducido ocultamente y cifrado en el perfil de Windows; no se utilizó el token expuesto en el chat. El commit, el push y el despliegue siguen pendientes por instrucción del usuario. Esta consulta no modificó incidencias en Jira.

## Qué mide cada vista de Jira

- La línea base académica fue **50 incidencias**: 6 épicas, 20 historias y 24 tareas. No es el tamaño actual del backlog.
- La conciliación por API del 2026-09-29 verificó **71 incidencias** tras añadir 21 subtareas técnicas. El 2026-11-12 una consulta completa de `project = GS ORDER BY key ASC`, paginada por la API de Jira, devolvió **76 claves únicas: 55 Finalizada, 6 En curso y 15 Tareas por hacer**. El porcentaje por incidencias es **72,4 %** (55/76), sin equivalencia automática a horas, aceptación institucional ni despliegue.
- El gráfico **Resumen de estado** del espacio muestra `Done` solo para elementos finalizados en las últimas dos semanas, según la documentación de Jira Cloud. Sus 27 elementos visibles (25 `To Do`, 2 `Done` en la captura) **no son el total histórico**. Los cuatro indicadores superiores también se refieren a los últimos siete días.
- Los cinco filtros guardados de sprint responden a otra pregunta: qué pertenece a cada sprint. No se deben cambiar fechas, sprint ni estado real para alterar la visualización.

Para el total real, se guardaron en Jira cuatro filtros favoritos sin condiciones de sprint, responsable ni fecha:

| Filtro | ID | Resultado al 2026-11-12 |
| --- | ---: | ---: |
| [Todas las incidencias](https://udla-team-q2p0la5a.atlassian.net/issues/?filter=10374) | 10374 | 76 |
| [Finalizadas](https://udla-team-q2p0la5a.atlassian.net/issues/?filter=10375) | 10375 | 55 |
| [En curso](https://udla-team-q2p0la5a.atlassian.net/issues/?filter=10376) | 10376 | 6 |
| [Pendientes](https://udla-team-q2p0la5a.atlassian.net/issues/?filter=10377) | 10377 | 15 |

El filtro completo utiliza:

```jql
project = GS ORDER BY key ASC
```

Los filtros de estado usan `statusCategory` (`Done`, `In Progress`, `To Do`) para incluir también épicas y subtareas. Las categorías evitan depender de los nombres traducidos de los estados. Se verificó por API que los cuatro filtros quedaron guardados. La suma 55 + 6 + 15 coincide con el total 76. Para reproducir la consulta:

```jql
project = GS AND statusCategory = Done ORDER BY key ASC
project = GS AND statusCategory = "In Progress" ORDER BY key ASC
project = GS AND statusCategory = "To Do" ORDER BY key ASC
```

Si la suma de los filtros difiere del inventario, revisar las categorías y las incidencias archivadas. El panel local de abajo presenta el total y los detalles para exposición; aún no se ha creado un dashboard con gadgets dentro de Jira. El resumen predeterminado del espacio conserva su propia regla temporal; no se presenta como contador acumulado.

Se preparó un [panel local de avance](dashboard_avance_jira.html) que carga el JSON de Jira y muestra total, estados, porcentaje, tipos, responsables, informadores, fechas, descripción, filtros combinados y dos cronogramas Gantt. La [guía de actualización y descarga offline](ACTUALIZAR_PANEL_JIRA.md) distingue la fecha de consulta de la última modificación y explica el alcance de los campos. La consulta del 2026-11-12 mostró Sprint 1: 22/22 finalizadas; Sprint 2: 14/14; Sprint 3: 10/10; Sprint 4: 8/8; Sprint 5: 0/18 (6 en curso, 12 pendientes); sin sprint: 1/4 finalizada. Los datos incluyen fechas de los cinco sprints y pares inicio/vencimiento de 50 incidencias; las otras 26 permanecen en la tabla sin barra de Gantt. Las cifras históricas 50 y 71 no sustituyen el estado actual.

Para obtener los datos sin trasladar el token al chat ni al repositorio, `scripts/jira-backlog-local.ps1` permite guardarlo con entrada oculta y cifrado DPAPI en el perfil de Windows (`-Accion GuardarToken`), y después consultar todas las páginas de `project = GS` (`-Accion Exportar`). `-Accion ConfigurarFiltros` crea los cuatro filtros favoritos de forma idempotente. El exportador genera JSON completo y CSV en `%LOCALAPPDATA%\AssayLab`, rechaza una respuesta menor a 71 y nunca usa el `JIRA_API_TOKEN` anterior del entorno. Actualiza `dashboard_avance_jira_datos.json` y genera `dashboard_avance_jira_offline.html`, ambos excluidos localmente de Git por contener datos internos. La URL del panel servido localmente es `http://127.0.0.1:461/dashboard_avance_jira.html`; ese servidor local no es un despliegue remoto ni se presume permanente.

## Arquitectura vigente y destino

| Capa | Hoy | Objetivo y dependencia |
| --- | --- | --- |
| Aplicación | Angular 20 y API .NET 10 en dos repositorios; CI de GitHub Actions en `developer`. | Publicar artefactos identificados por SHA y desplegar el par backend/frontend probado. |
| Datos | Supabase se usa únicamente como **PostgreSQL administrado temporal** mediante Npgsql y migraciones EF; la aplicación no depende de Auth, Storage, Realtime ni Data API de Supabase. | PostgreSQL 17 nativo en la VPS; probar respaldo, restauración, permisos, migraciones, documentos y regresión antes del corte. |
| Servidor | No existe un destino remoto de staging aprovisionado y autorizado en los repositorios. | El laboratorio contrata/paga la VPS; el equipo configura Linux, Nginx/TLS, API, PostgreSQL, volúmenes privados, secretos, monitoreo y backups. |
| Dominio | El usuario confirma que `assaylabcenain.com.ec` ya está comprado en Dominios del Ecuador. | Obtener acceso DNS y verificar titularidad antes de cambiar registros. |
| Buzón | El buzón corporativo Zoho aún no está contratado. | Contratar Zoho Mail Lite, crear el buzón y verificar MX. Referencia comercial consultada: desde USD 1 por usuario/mes con pago anual; confirmar impuestos y precio al comprar. |
| Salida de correo | SMTP genérico de la aplicación con Brevo comprobado en el entorno actual; Amazon SES quedó descartado. | Cuenta Brevo corporativa definitiva y remitente autenticado con el dominio; plan gratuito anunciado de 300 envíos/día, sujeto a condiciones vigentes. Credenciales y DNS fuera de Git y Jira. |

Zoho **recibe** el correo del buzón institucional; Brevo **envía** los mensajes transaccionales de la plataforma. Tener el dominio comprado no equivale a tener configurado el correo. La migración a la VPS no elimina la API: el frontend seguirá llamando a la API .NET.

## Historias propuestas para Jira (aún no creadas)

Las siguientes historias amplían el backlog sin modificar las 50 incidencias originales ni atribuirles un sprint o estimación inventados. Antes de crearlas, comprobar duplicados y las incidencias GS-50, GS-65…GS-71 y GS-72. Conservar los identificadores `T-057` y `T-058` en los criterios; asignar clave Jira, prioridad, responsable, sprint y estimación con el equipo al sincronizar.

### HU: ver el avance completo del proyecto

**Como** integrante del equipo, **quiero** consultar el total de incidencias de AssayLab y cuántas siguen pendientes o están terminadas, **para** no confundir el resumen reciente del espacio con el backlog completo.

**T-057 — Control del backlog en Jira.** Crear el filtro de proyecto completo y los filtros por categoría; construir un dashboard con total, estados y tipos; verificar sumas y visibilidad de los cinco sprints y de subtareas; registrar conteo/fecha/evidencia. No reabrir, mover ni duplicar incidencias para que aparezcan en un gráfico.

### HU: entregar versiones verificables mediante GitHub Actions

**Como** responsable del despliegue, **quiero** que cada cambio de `developer` produzca artefactos verificables y que staging reciba solo el par de SHAs aprobados, **para** poder probar, auditar y revertir una versión.

**T-058 — Fortalecer CI.** Ejecutar formato, build, seguridad y pruebas en ambos repositorios para `developer` y propuestas dirigidas a `developer`; publicar artefactos de API y SPA con SHA y manifiesto de integridad; registrar resultados por commit. Este trabajo local prepara los workflows, pero **no está verificado por GitHub Actions** hasta su publicación.

**T-059 — CD a staging en la VPS.** Cuando el laboratorio entregue acceso y la VPS esté aprovisionada, configurar el entorno protegido de GitHub Actions, secretos, transferencia del par BE/FE aprobado, migración controlada, healthcheck, smoke test, respaldo previo y reversión. Una ejecución fallida detiene la promoción y conserva evidencia. No desplegar `main` ni producción automáticamente; la promoción exige autorización humana.

**T-060 — Correo corporativo y migración de datos.** Vincular esta historia con T-056 y T-055c, sin duplicar su implementación: confirmar dominio, contratar Zoho, autenticar Brevo, configurar DNS, comprobar entrega y recepción; migrar Supabase PostgreSQL a PostgreSQL nativo con restauración y cotejos. No marcarla finalizada solo por la prueba local de Brevo.

## Puertas para el siguiente paso

1. Mantener revocado el token Atlassian compartido y custodiar el token nuevo cifrado fuera del repositorio; rotarlo si hay cualquier sospecha de exposición.
2. Los conteos actuales ya se consultaron y los cuatro filtros están guardados en Jira. Si se decide crear un dashboard con gadgets o nuevas historias, comprobar duplicados y permisos antes de escribir, sin alterar sprints/estimaciones existentes.
3. Publicar los cambios locales solo cuando el usuario levante la instrucción vigente de no hacer commit, push ni despliegue; entonces comprobar CI en el SHA exacto.
4. Configurar CD real únicamente después de recibir la VPS, DNS, secretos y autorización de staging. Hasta entonces el estado es `PENDIENTE_DESPLIEGUE`.

Referencias comerciales: [Brevo, límites del plan gratuito](https://help.brevo.com/hc/en-us/articles/208580669-FAQs-What-are-the-limits-of-the-Free-plan) y [Zoho Mail, precios](https://www.zoho.com/mail/zohomail-pricing.html). Referencia funcional: [Resumen del espacio en Jira Cloud](https://support.atlassian.com/jira-software-cloud/docs/what-is-the-summary-view/) y [gadgets de dashboard](https://support.atlassian.com/jira-cloud-administration/docs/use-dashboard-gadgets/).
