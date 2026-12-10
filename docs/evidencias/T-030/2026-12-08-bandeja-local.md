# Bandeja de órdenes: corrección local (2026-12-08)

Par de repositorios verificado: `BE@b27034f + FE@8df26a2`, ambos con cambios locales sin confirmar. El frontend quedó servido en `127.0.0.1:460` y la API en `127.0.0.1:5587`.

## Incidencia y causa

Con un JWT local válido, las vistas `general`, `editables` y `completadas` de `GET /api/v1/ot/bandeja` respondían 500, tanto directamente como por el proxy Angular. El servidor registró `InvalidOperationException` de Entity Framework al traducir una subconsulta de muestras con `Distinct()` dentro de la proyección paginada.

## Corrección y comprobación

La consulta pagina las órdenes y obtiene muestras y asignaciones de las 20 órdenes visibles en consultas separadas. La respuesta conserva muestras únicas ordenadas y asignaciones por fecha. Se añadieron aserciones de regresión para las vistas paginadas `general` y `editables` en el recorrido de portal.

La API Release y el proyecto de pruebas compilaron sin errores. Con una sesión local válida, las tres vistas respondieron 200 por la API y el proxy; `completadas` devolvió 10 órdenes y las otras dos, 0. `/health/ready` y `/login` respondieron 200. La prueba de integración no pudo ejecutarse porque Docker no estaba disponible para Testcontainers (`npipe://./pipe/docker_engine`). No se realizó validación visual automatizada.
