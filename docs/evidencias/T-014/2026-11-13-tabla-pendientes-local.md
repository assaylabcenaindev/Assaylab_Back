# T-014 — Tabla de solicitudes pendientes de cotización (cambio local)

Fecha: 2026-11-13. Jira: GS-8. Base publicada: BE@1aad816 + FE@fa7c2cd, ambas ramas developer; esta entrega añade cambios locales sin confirmar.

## Comportamiento

«Generar cotización» reemplaza el desplegable por una tabla con orden, servicio, cliente, identificación/correo, muestras, número de análisis, estado y acción por fila. Incluye filtros combinables por nombre o razón social (parcial), identificación (exacta) y número de orden (parcial), botones Buscar/Limpiar y paginación de veinte registros. Los filtros se conservan al paginar y al volver desde el editor. La selección abre el formulario existente de ítems, precios, IVA, borrador y versiones; si ya existe un borrador, se recupera el existente mediante el comportamiento previo de conflicto.

La API aplica el nuevo grupo pendientesCotizacion (solo SolicitudAprobada) y los filtros antes de contar/paginar. Ya no se descargan cien solicitudes de todos los estados para filtrarlas en el navegador. Las solicitudes con cotización emitida, pago, análisis o informe continúan en seguimiento. Se conserva la apertura por numeroOrden desde seguimiento, sin incluir una solicitud cotizada en la tabla de pendientes.

Una consulta fallida se muestra como error con Reintentar; no se confunde con una lista vacía. Se cancelan consultas anteriores al buscar de nuevo y al destruir la pantalla. La espera de listado se limita a 25 segundos.

## Comprobaciones

- Backend Release compilado sin errores/advertencias; contrato OpenAPI regenerado con los tres filtros opcionales y nueve pruebas de contrato aprobadas.
- Frontend build y control preventivo de seguridad aprobados; 207 pruebas aprobadas. Cobertura de acción por fila, filtros y páginas, cancelación de consultas antiguas, error frente a vacío y apertura desde seguimiento.
- Lecturas autenticadas contra la API local por el puerto 460: pendientes HTTP 200 con pagina=1/tamano=20/total=0; listado general HTTP 200 con total=1; filtro por orden HTTP 200 con total=1; nombre inexistente HTTP 200 con total=0. No se modifican solicitudes ni cotizaciones para generar evidencia.
- Añadida y compilada una regresión PostgreSQL con 21 aprobadas, una cotizada y un borrador: espera 20+1 registros y filtros combinados. Su ejecución con la base de pruebas queda pendiente del próximo CI autorizado; no se ejecuta Docker local ni se publican cambios para disparar CI en este turno.
- La revisión visual corresponde al usuario; no se usa Playwright ni Computer Use.

## Límite de publicación solicitado

El usuario indicó expresamente que no se haga commit, push ni deploy. Código, contrato, pruebas y documentación permanecen locales. La reserva también es local por esta excepción explícita. La copia generada de planificación del frontend continúa apuntando al último commit publicado: se regenerará cuando se autorice la próxima publicación, pues su herramienta copia desde commits. No se modifica main ni se aplican migraciones.
