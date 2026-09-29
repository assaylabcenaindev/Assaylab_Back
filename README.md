# AssayLab Backend

API del Sistema Integral de Gestión de Laboratorio AssayLab. La solución usa .NET 10 y una arquitectura monolítica modular con dependencias dirigidas hacia el dominio.

## Requisitos

- SDK .NET 10.0.401 o una revisión posterior de la misma feature band, según `global.json`.
- Git con `core.hooksPath` configurado en `.githooks`.

Comprueba el SDK activo:

```powershell
dotnet --info
```

## Compilar y probar

Desde la raíz del repositorio:

```powershell
dotnet restore
dotnet build --no-restore
dotnet test --no-build
```

## Ejecutar la API

```powershell
dotnet run --project src/AssayLab.Api
```

En desarrollo, la API expone:

- `GET /health/live`: estado de vida del proceso; responde `{"status":"Healthy"}`.
- `GET /openapi/v1.json`: documento OpenAPI, disponible únicamente en `Development`.

El contrato versionado que consumirá el frontend está en `contracts/openapi.v1.json`. Cualquier cambio de endpoint debe actualizarlo en el mismo cambio.

La URL local exacta se muestra al iniciar la aplicación y también puede configurarse con `ASPNETCORE_URLS`.

## Estructura

```text
src/
  AssayLab.Domain/          Entidades, value objects y reglas sin dependencias.
  AssayLab.Application/     Casos de uso, contratos y puertos; depende de Domain.
  AssayLab.Infrastructure/  Adaptadores e infraestructura; depende de Application.
  AssayLab.Api/             Host HTTP; depende de Infrastructure.
tests/
  AssayLab.UnitTests/       Pruebas unitarias del dominio.
```

La persistencia PostgreSQL, autenticación y contenedores están fuera del alcance de T-001a y se incorporan en tareas posteriores.

## Convenciones iniciales

- Los errores HTTP globales usan `application/problem+json` mediante `ProblemDetails`.
- Cada respuesta incluye `X-Correlation-ID`; si el cliente envía un valor válido, se conserva.
- Los logs salen a `stdout` en JSON e incluyen el identificador de correlación dentro del alcance de cada solicitud.
- Los secretos no se guardan en el repositorio. Para desarrollo se usarán variables de entorno o `dotnet user-secrets` cuando una tarea los requiera.
