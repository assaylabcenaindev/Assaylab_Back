# T-011 — API de solicitudes

Implementación en `feat/T-011-solicitud-api` (GS-6), sin datos reales.

## Alcance

- Cliente reutilizable por identificación; solicitud, muestras y análisis solicitados.
- Número anual textual `AAAA-NNNNN`, asignado dentro de una transacción serializable y conservado al editar.
- Estados `BORRADOR`, `INCOMPLETA` y `COMPLETA`, con lista de faltantes.
- API de clientes y solicitudes, permisos `SOLICITUD_REGISTRAR`/`SOLICITUD_EDITAR`.
- Edición protegida por `If-Match` y `412 Precondition Failed` ante versión obsoleta.
- Auditoría automática de creación y modificación mediante el interceptor existente.

## Verificación

- `dotnet format AssayLab.sln --verify-no-changes --no-restore`: OK.
- `dotnet build AssayLab.sln -c Release --no-restore`: 0 advertencias, 0 errores.
- `dotnet test tests/AssayLab.UnitTests/AssayLab.UnitTests.csproj -c Release --no-build`: 24/24.
- `dotnet test tests/AssayLab.IntegrationTests/AssayLab.IntegrationTests.csproj -c Release --no-build`: 30/30 con PostgreSQL efímero Docker.

La aplicación de la migración a una base de desarrollo persistente queda a cargo de integración, usando la cadena de conexión local del entorno; no se incluye ninguna credencial en esta evidencia.
