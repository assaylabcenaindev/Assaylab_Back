# AssayLab Backend

VPS y CI/CD (autorizado 2026-12-11): [staging `developer`, produccion `main`, Docker, migraciones y seguridad](docs/operaciones/VPS_OVH_CICD.md). Esta guia actualiza las propuestas anteriores de infraestructura de este README.


API del Sistema Integral de Gestión de Laboratorio AssayLab. La solución usa .NET 10 y una arquitectura monolítica modular con dependencias dirigidas hacia el dominio.

Guía operativa completa: [`docs/GUIA_EJECUCION_Y_ESTADO.md`](docs/GUIA_EJECUCION_Y_ESTADO.md). La arquitectura vigente y la Definition of Done están en [`docs/operaciones/ARQUITECTURA_OPERATIVA_ACTUAL.md`](docs/operaciones/ARQUITECTURA_OPERATIVA_ACTUAL.md) y [`docs/operaciones/CICLO_CAMBIO_DESPLIEGUE.md`](docs/operaciones/CICLO_CAMBIO_DESPLIEGUE.md).

## Requisitos

- SDK .NET 10.0.401 o una revisión posterior de la misma feature band, según `global.json`.
- Git con `core.hooksPath` configurado en `.githooks`.
- Docker con motor Linux es opcional para ejecutar la suite de integración aislada; no forma parte de la operación local actual ni equivale a un despliegue.
- PostgreSQL 17 para desarrollo; EF Core 10.0.16 y Npgsql EF 10.0.3 están fijados en el proyecto.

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
- `GET /health/ready`: PostgreSQL accesible y todas las migraciones aplicadas; responde 200 `{"status":"Healthy"}` o 503 `{"status":"Unhealthy"}` sin detalles de conexión.
- `GET /openapi/v1.json`: documento OpenAPI, disponible únicamente en `Development`.

El contrato versionado que consumirá el frontend está en `contracts/openapi.v1.json`. Cualquier cambio de endpoint debe actualizarlo en el mismo cambio.

Para regenerarlo y comprobar que coincide con la API:

```powershell
$env:ASSAYLAB_ACTUALIZAR_OPENAPI = '1'
dotnet test tests/AssayLab.IntegrationTests/AssayLab.IntegrationTests.csproj --filter FullyQualifiedName~DocumentoPublicadoCoincideConRutasVersionadasYDeclaraSeguridad
Remove-Item Env:ASSAYLAB_ACTUALIZAR_OPENAPI
```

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
  AssayLab.IntegrationTests/ PostgreSQL real, migraciones, HTTP, UTC y concurrencia.
```

La persistencia PostgreSQL, la identidad y los módulos de negocio están implementados. El entorno compartido actual usa Supabase únicamente como PostgreSQL administrado; no usa Supabase Auth, Storage, Realtime ni Data API. Un contenedor de pruebas o una ejecución local no es un despliegue del producto.

## Identidad persistente

La API no contiene cuentas ni claves predeterminadas y no crea usuarios al arrancar. Los roles se aplican con `AssayLab.DatabaseMigrator`; el primer ADMIN se crea una sola vez con `AssayLab.Provisioning`. Si la cuenta ya existe, el aprovisionador se detiene sin cambiar su contraseña. Las cuentas y hashes viven en PostgreSQL y son los mismos al reiniciar o usar otra computadora contra la misma base.

La ruta operativa actual ejecuta la API y Angular localmente contra PostgreSQL en Supabase, con la conexión guardada en `.NET User Secrets` para `src/AssayLab.Api/AssayLab.Api.csproj`. Consultar [`docs/operaciones/POSTGRESQL_PORTABLE.md`](docs/operaciones/POSTGRESQL_PORTABLE.md) para Supabase temporal, aprovisionamiento, respaldo y transición a PostgreSQL 17 nativo en VPS. Docker queda disponible para pruebas aisladas y la futura fase de infraestructura, no como requisito del arranque cotidiano.

`POST /api/v1/auth/recuperar` y `POST /api/v1/auth/restablecer` mantienen una respuesta genérica de aceptación para no filtrar cuentas. La recuperación genera un enlace de un solo uso, guarda únicamente su hash y encola el mensaje de forma transaccional. La activación del portal permanece en T-021.

## Correo transaccional

El mecanismo usa una bandeja de salida transaccional y un adaptador SMTP genérico. Para pruebas sin proveedor puede guardar `.eml` fuera del repositorio en `%LOCALAPPDATA%\AssayLab\correo-salida`; el entorno actual también ha comprobado Brevo por SMTP. En desarrollo y staging solo acepta destinatarios permitidos. No registrar direcciones personales, enlaces, claves SMTP ni tokens en Git, Jira o capturas.

Para habilitar una cuenta sintética de demostración, configurar únicamente en `user-secrets`:

```powershell
dotnet user-secrets set "Correo:Desarrollo:DestinatariosPermitidos:0" "admin@assaylab.local" --project src/AssayLab.Api
```

El directorio predeterminado es privado y queda fuera de Git. Si se necesita una ubicación temporal distinta, definir `Correo:Desarrollo:DirectorioSalida` también en `user-secrets`. Fuera de `Development` y `Testing`, el proveedor local se niega a escribir. La meta productiva es una cuenta Brevo definitiva con remitente del dominio corporativo y buzón en Zoho Mail; consultar [`docs/operaciones/CORREO_SMTP.md`](docs/operaciones/CORREO_SMTP.md).

## Documentos PDF de cotización

T-023 genera el PDF al emitir una cotización, conserva el archivo exacto y verifica su SHA-256 antes de descargarlo. La plantilla incluida es sintética y muestra **“PROTOTIPO — NO VÁLIDO PARA EMISIÓN”**; no representa el formato oficial del laboratorio.

En desarrollo, los archivos se guardan por defecto fuera del repositorio en `%LOCALAPPDATA%\AssayLab\archivos`. Para usar otra ubicación, configura una ruta absoluta externa al checkout:

```powershell
dotnet user-secrets set "Documentos:Directorio" "D:\datos-locales\assaylab\archivos" --project src/AssayLab.Api
```

La carpeta debe permanecer privada y persistente. No se debe publicar directamente con Nginx ni incluir en Git; las descargas pasan por `GET /api/v1/cotizaciones/{id}/documento`, que exige autenticación y `COTIZACION_EMITIR`. ADMIN y DIRECCION_TECNICA gestionan versiones en `/api/v1/plantillas-documento` mediante `PLANTILLAS_GESTIONAR`. El acceso propio del cliente corresponde a T-021.

Antes de cambiar el motor o usarlo comercialmente, revisar [`docs/adr/0001-motor-pdf-cotizaciones.md`](docs/adr/0001-motor-pdf-cotizaciones.md), la licencia vigente y la estrategia de respaldo conjunto de PostgreSQL + volumen.

## PostgreSQL, migraciones y administrador inicial

El entorno compartido usa PostgreSQL en Supabase mediante Npgsql. La conexión y claves se guardan en `.NET User Secrets`; las migraciones se aplican con `AssayLab.DatabaseMigrator` y el primer ADMIN se aprovisiona con `AssayLab.Provisioning`, solicitando la clave de forma oculta. El ADMIN debe cambiarla en el primer acceso y crear cuentas individuales para los demás roles. No existe `admin/admin`, no se regeneran claves y no se guardan contraseñas en Git.

Docker/Testcontainers queda disponible exclusivamente para pruebas aisladas contra PostgreSQL 17 efímero. No es la ruta operativa actual ni un sustituto de la futura validación en VPS.

Para ejecución directa, `scripts/configurar-usuarios-locales.ps1` conserva su nombre por compatibilidad, pero ahora configura conexión/JWT, ejecuta migraciones y aprovisiona solamente el ADMIN solicitado.

El historial EF reside en `assaylab.__EFMigrationsHistory`. `NormalizadorHistorialMigraciones` mueve una historia heredada desde `public`, rechaza bases con historias divergentes y no elimina datos para resolver inconsistencias.

La recuperación de clave usa tokens Identity con vencimiento y consumo único. El endpoint no devuelve el token en entornos distintos de `Development`; el mensaje se encola y se entrega mediante el proveedor configurado. Para pruebas locales explícitas puede habilitarse solo en secretos de usuario:

```powershell
dotnet user-secrets set "Identidad:Recuperacion:DevolverTokenEnDesarrollo" "true" --project src/AssayLab.Api
```

El SPA puede llamar a la API desde otro origen únicamente cuando ese origen esté configurado de forma explícita en `Cors:AllowedOrigins`; no se usa `AllowAnyOrigin` y las credenciales se mantienen protegidas.

En Development se permite arrancar sin base: liveness sigue disponible y readiness devuelve 503. La API **no ejecuta migraciones ni crea cuentas automáticamente**. Aplicarlas con `AssayLab.DatabaseMigrator` antes de arrancar y usar `assaylab_app` sin DDL para la API.

```powershell
dotnet ef migrations add NombreEnEspanol --project src/AssayLab.Infrastructure --output-dir Persistence/Migrations
dotnet ef migrations script --idempotent --project src/AssayLab.Infrastructure
dotnet ef migrations has-pending-model-changes --project src/AssayLab.Infrastructure
```

Revisar el SQL antes de aplicarlo y respaldar bases con datos. No eliminar ni regenerar una migración ya aplicada a una base compartida.

## Convenciones y pruebas de persistencia

- `Entidad` usa UUID v7 generado en aplicación. Las entidades concretas se incorporan por configuración EF; el dominio no referencia EF Core.
- Las tablas y columnas usan snake_case; los metadatos se almacenan como `created_at` y `updated_at` UTC. El interceptor rechaza fechas `Local` o `Unspecified` antes de acceder a la base.
- `Version` se mapea al `xmin` nativo de PostgreSQL. Una edición con versión obsoleta genera `DbUpdateConcurrencyException`; cada futuro endpoint debe traducirla a su contrato HTTP de concurrencia.
- Las pruebas de ida y vuelta usan una entidad y tabla exclusivas del ensamblado de pruebas; nunca se agregan al modelo ni migraciones del producto.

```powershell
dotnet test AssayLab.sln -c Release
dotnet format AssayLab.sln --verify-no-changes --no-restore
```

Diagnóstico sin Docker: `dotnet test AssayLab.sln -c Release --filter 'Categoria!=PostgreSQL'`. Este subconjunto **no sustituye** la integración contra PostgreSQL real ni permite cerrar T-001b. Si Docker no funciona, la prueba integral falla explícitamente; no se omite silenciosamente ni utiliza SQLite/InMemory.

Fuentes técnicas: [Npgsql EF 10](https://www.npgsql.org/efcore/release-notes/10.0.html), [concurrencia xmin](https://www.npgsql.org/efcore/modeling/concurrency.html), [Testcontainers PostgreSQL](https://dotnet.testcontainers.org/modules/postgres/), [aplicación de migraciones EF](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying).

## Convenciones iniciales

- Los errores HTTP globales usan `application/problem+json` mediante `ProblemDetails`.
- Cada respuesta incluye `X-Correlation-ID`; si el cliente envía un valor válido, se conserva.
- Los logs salen a `stdout` en JSON e incluyen el identificador de correlación dentro del alcance de cada solicitud.
- Los secretos no se guardan en el repositorio. Para desarrollo se usarán variables de entorno o `dotnet user-secrets` cuando una tarea los requiera.
