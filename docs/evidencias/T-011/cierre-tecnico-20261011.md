# T-011 — Cierre técnico de la API de solicitudes

Fecha: 2026-10-11

Jira: GS-6

Código revisado: backend `5ba84cd`

Par de código probado: `BE@5ba84cd69063332138173f081d275d71970bdf3e + FE@4980ff19f7a904690a713ddb50c039a6cc4fa1b6`

## Alcance verificado

- Alta, edición, consulta individual y listado paginado/filtrable.
- Número generado por el servidor mediante operación atómica de PostgreSQL.
- Cliente, tipo de servicio, caso de estudio, muestras y análisis persistidos.
- UUID estable por muestra para que la interfaz pueda reconstruir y editar sin depender del estado de sesión.
- Validación de que el caso existe y los análisis pertenecen al caso seleccionado.
- Autorización alternativa para registrar o editar y control de concurrencia existente.

## Pruebas

- 50 registros concurrentes sin duplicar la numeración.
- Persistencia y recarga completa del agregado.
- Permisos, entradas inválidas, ETag/If-Match y auditoría.
- Migración `20261011175459_SolicitudCasoEstudioT012` aplicada desde cero y de forma idempotente.
- Regresión combinada: 24/24 unitarias y 42/42 integraciones PostgreSQL.

Los identificadores y datos usados en pruebas son sintéticos. La API conserva `/api/v1`, UUID, JSON camelCase y errores ProblemDetails.
