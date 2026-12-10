# Publicación conjunta del flujo de laboratorio

El usuario autorizó publicar los cambios acumulados en `developer`, actualizar Jira y el panel de avance. La corrección final de Solicitud muestra **Análisis solicitados por muestra** antes de cada tabla y únicamente nombres, sin códigos del catálogo. No se modificó `main` ni el documento Capstone.

## Par de código publicado y verificado

| Repositorio | Commit | CI |
| --- | --- | --- |
| Backend | [7ae57930681109a0789290c70d60a4486bbbe0e9](https://github.com/JOURT1/Assaylab_Back/commit/7ae57930681109a0789290c70d60a4486bbbe0e9) | [Aprobado](https://github.com/JOURT1/Assaylab_Back/actions/runs/48477040085) |
| Frontend | [fc4171607f4ef095ce53fece66c9aa75ea2daf1d](https://github.com/JOURT1/Assaylab_Front/commit/fc4171607f4ef095ce53fece66c9aa75ea2daf1d) | [Aprobado](https://github.com/JOURT1/Assaylab_Front/actions/runs/48477141096) |

El backend pasó formato, compilación Release, **171 unitarias y 247 integraciones con PostgreSQL**, sin omisiones, y empaquetado verificable. El frontend pasó instalación reproducible, seguridad preventiva, auditoría de producción sin vulnerabilidades, compilación y **411 pruebas**. Los workflows conservaron dictámenes y artefactos para estos SHA. Gobierno backend también aprobado. Esta revisión automática no sustituye aceptación manual o de negocio.

La documentación de cierre se confirma después de este par; sus commits no modifican el código de aplicación y tienen sus propios workflows verificables en el historial de `developer`.

## Comprobación local posterior al push

- Frontend `http://127.0.0.1:460`, API `http://127.0.0.1:5587/health/ready` y panel `http://127.0.0.1:461/dashboard_avance_jira.html` respondieron HTTP 200.
- Diez Solicitudes descargadas dos veces: bytes idénticos, diez revisiones R1 históricas y diez R2 actuales. Las 16 páginas actuales contienen las tablas con nombres, sin columna Código.
- Numeración coherente entre diez solicitudes, 29 cotizaciones, diez OT y 61 versiones de informe. El expediente antes denominado 2026-00001 usa 4474-00-FQ1. Respuestas históricas vigentes de cliente: cero.
- 32 productos con 70 variantes visibles y numeradas sin saltos. Hum muestra 1…7. Se cotejaron 86 filas de nombre/método con los diez informes; Sodio del 4474 conserva variante 3.
- La API conserva la variante al crear otra versión y rechaza el número siguiente obsoleto. Los intentos de comprobación no guardaron versiones de prueba.
- Docker se utilizó únicamente para PostgreSQL aislado de pruebas, separado de Supabase. Los contenedores y Docker Desktop quedaron cerrados; frontend y API siguen activos.

## Jira y panel

Se agregaron comentarios con commits y enlaces CI a **13 incidencias**: GS-2, GS-3, GS-6, GS-7, GS-8, GS-55, GS-56, GS-57, GS-59, GS-64, GS-76, GS-39 y GS-72. Se verificó antes y después que estados, vencimientos, estimaciones y sprints no cambiaran. No se reabrieron incidencias finalizadas ni se declararon completos los criterios de aceptación pendientes.

El panel vuelve a exportar el inventario completo de 76 incidencias desde Jira. La distribución continúa siendo **58 Finalizada, ocho En curso y diez Tareas por hacer**; las mejoras pertenecen principalmente a tareas ya finalizadas y se registran como nueva evidencia. La exportación privada JSON/CSV y la copia offline permanecen fuera de Git. El resumen operativo visible del panel se actualizó con el trabajo implementado.

**PENDIENTE_DESPLIEGUE**: no existe VPS/staging autorizado para esta entrega. Quedan los criterios externos ya registrados: aceptación del laboratorio, QR desde móvil con URL accesible, correo corporativo real, respaldo/restauración y documentación final. Ni localhost ni CI se presentan como despliegue remoto.
