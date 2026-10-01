# Evidencia de T-001b: persistencia PostgreSQL

## Alcance entregado

- `AssayLabDbContext` con esquema `assaylab`, convenciones de UUID v7, UTC, `snake_case` y concurrencia mediante `xmin`.
- Migración inicial idempotente y comprobación de disponibilidad en `GET /health/ready`.
- Arranque protegido: en `Staging` y `Production` se rechaza una base inaccesible o con migraciones pendientes; la aplicación no aplica migraciones automáticamente.
- Pruebas de integración con PostgreSQL 17.9 real y efímero mediante Testcontainers. No se usa SQLite ni memoria como sustitutos.

## Verificaciones locales realizadas el 30 de septiembre de 2026

| Control | Resultado |
|---|---|
| `dotnet build AssayLab.sln -c Release` | Correcto, sin advertencias ni errores. |
| `dotnet test AssayLab.sln -c Release` | 12/12 pruebas correctas: 3 unitarias y 9 de integración. |
| `dotnet format AssayLab.sln --verify-no-changes --no-restore` | Correcto. |
| PostgreSQL real | Contenedor efímero `postgres:17.9-alpine`; migración aplicada dos veces sin duplicación, readiness 200 posterior y persistencia/concurrencia verificadas. |

Las pruebas cubren configuración UTC, ausencia de base, migraciones pendientes, disponibilidad, ida y vuelta con UUID v7, y conflicto de concurrencia. No constituyen aceptación funcional del laboratorio ni autorización de despliegue.

## Entrega para revisión independiente

La rama debe revisarse en un checkout limpio antes de integrarse en `developer`. La persona revisora debe ejecutar al menos compilación, formato y la suite completa con Docker Linux activo; después registrará commit, resultado y limitaciones en este directorio.
