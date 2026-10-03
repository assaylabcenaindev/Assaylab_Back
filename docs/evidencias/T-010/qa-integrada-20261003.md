# QA integrada T-010 / GS-57

- Fecha UTC: 2026-10-03.
- Backend integrado: `developer`.
- Base de validación: PostgreSQL Docker `assaylab_t010`, aislada de la base histórica `assaylab`.

## Evidencia

- Migraciones EF completas, incluidas `CatalogoT010` y `CorreccionesCatalogoT010`.
- Pruebas de integración PostgreSQL: **30/30 aprobadas**.
- API en Development con semilla sintética: `GET /health/ready` HTTP 200 `Healthy`.
- Catálogo sin autenticación: HTTP 401.
- Usuario ADMIN: catálogo semilla disponible, 1 caso de estudio y 2 análisis.
- Precio vigente resuelto por fecha: `25.0000` para el análisis semilla.
- Activación de lista incompleta: HTTP 422.
- La API fue detenida al terminar la comprobación.

## Pendientes de cierre

La UI frontend está integrada y su CI pasa, pero GS-57 permanece en QA hasta completar recorrido funcional desde navegador y cubrir explícitamente el rol exclusivo `PRECIOS_GESTIONAR`.
