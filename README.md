# AssayLab Backend

API del Sistema Integral de Gestión de Laboratorio AssayLab. La solución usa .NET 10 y una arquitectura monolítica modular con dependencias dirigidas hacia el dominio.

Guía operativa completa: [`docs/GUIA_EJECUCION_Y_ESTADO.md`](docs/GUIA_EJECUCION_Y_ESTADO.md). Incluye clonación, PostgreSQL, secretos locales, arranque coordinado API + Angular 20, pruebas, módulos pendientes y Definition of Done.

## Requisitos

- SDK .NET 10.0.401 o una revisión posterior de la misma feature band, según `global.json`.
- Git con `core.hooksPath` configurado en `.githooks`.
- Docker con motor Linux operativo para las pruebas de integración (PostgreSQL real).
- PostgreSQL 17 para desarrollo; EF Core 10.0.12 y Npgsql EF 10.0.3 están fijados en el proyecto.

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

La persistencia PostgreSQL y la identidad están disponibles; las entidades de negocio pertenecen a tareas posteriores. El contenedor de pruebas no es un despliegue del producto.

## Identidad local

La API no contiene cuentas ni claves predeterminadas. Tras aplicar las migraciones, configura los secretos de desarrollo en el almacén local de .NET (no se versionan):

```powershell
dotnet user-secrets set "Identidad:Jwt:Clave" (Read-Host 'Clave JWT de 32 o más caracteres' -MaskInput) --project src/AssayLab.Api
dotnet user-secrets set "Identidad:AdminInicial:Email" "admin@assaylab.local" --project src/AssayLab.Api
dotnet user-secrets set "Identidad:AdminInicial:Nombre" "Administrador local" --project src/AssayLab.Api
dotnet user-secrets set "Identidad:AdminInicial:Clave" (Read-Host 'Clave del administrador local' -MaskInput) --project src/AssayLab.Api
```

En `Development`, el primer inicio crea los roles `ADMIN`, `SECRETARIA`, `ANALISTA`, `DIRECCION_TECNICA`, `AUDITOR` y `CLIENTE`, y crea el administrador únicamente si se proporcionaron las cuatro claves de configuración. El administrador puede crear las demás cuentas mediante `POST /api/v1/usuarios`; las contraseñas no aparecen en respuestas, auditoría ni registros. Fuera de desarrollo, la semilla de administrador no se ejecuta.

`POST /api/v1/auth/recuperar` y `POST /api/v1/auth/restablecer` mantienen una respuesta genérica de aceptación para no filtrar cuentas. La recuperación genera un enlace de un solo uso, guarda únicamente su hash y encola el mensaje de forma transaccional. La activación del portal permanece en T-021.

## Correo local de desarrollo

El mecanismo de salida está disponible para desarrollo, pero no envía mensajes reales. El worker guarda archivos `.eml` fuera del repositorio en `%LOCALAPPDATA%\AssayLab\correo-salida` y solo acepta direcciones configuradas explícitamente en una lista permitida. No registrar direcciones personales, enlaces ni tokens en Git, Jira o capturas.

Para habilitar una cuenta sintética de demostración, configurar únicamente en `user-secrets`:

```powershell
dotnet user-secrets set "Correo:Desarrollo:DestinatariosPermitidos:0" "admin@assaylab.local" --project src/AssayLab.Api
```

El directorio predeterminado es privado y queda fuera de Git. Si se necesita una ubicación temporal distinta, definir `Correo:Desarrollo:DirectorioSalida` también en `user-secrets`. Fuera de `Development` y `Testing`, el proveedor local se niega a escribir; Amazon SES continúa pendiente de T-051.

## Documentos PDF de cotización

T-023 genera el PDF al emitir una cotización, conserva el archivo exacto y verifica su SHA-256 antes de descargarlo. La plantilla incluida es sintética y muestra **“PROTOTIPO — NO VÁLIDO PARA EMISIÓN”**; no representa el formato oficial del laboratorio.

En desarrollo, los archivos se guardan por defecto fuera del repositorio en `%LOCALAPPDATA%\AssayLab\archivos`. Para usar otra ubicación, configura una ruta absoluta externa al checkout:

```powershell
dotnet user-secrets set "Documentos:Directorio" "D:\datos-locales\assaylab\archivos" --project src/AssayLab.Api
```

La carpeta debe permanecer privada y persistente. No se debe publicar directamente con Nginx ni incluir en Git; las descargas pasan por `GET /api/v1/cotizaciones/{id}/documento`, que exige autenticación y `COTIZACION_EMITIR`. ADMIN y DIRECCION_TECNICA gestionan versiones en `/api/v1/plantillas-documento` mediante `PLANTILLAS_GESTIONAR`. El acceso propio del cliente corresponde a T-021.

Antes de cambiar el motor o usarlo comercialmente, revisar [`docs/adr/0001-motor-pdf-cotizaciones.md`](docs/adr/0001-motor-pdf-cotizaciones.md), la licencia vigente y la estrategia de respaldo conjunto de PostgreSQL + volumen.

## PostgreSQL de desarrollo y migraciones

Docker Desktop debe tener activo el motor Linux. `docker version` debe mostrar una versión de servidor, no solamente el cliente. Las pruebas crean una instancia efímera `postgres:17.9-alpine`, puerto aleatorio y contraseña aleatoria; Testcontainers la elimina al terminar. No usan una base compartida ni requieren una contraseña fija.

Para una base persistente local, iniciar un contenedor dedicado (PowerShell 7):

```powershell
$env:POSTGRES_PASSWORD = Read-Host 'Contraseña nueva para PostgreSQL local' -MaskInput
docker run --detach --name assaylab-postgres-dev --publish 127.0.0.1:54329:5432 --env POSTGRES_PASSWORD --env POSTGRES_USER=assaylab --env POSTGRES_DB=assaylab --volume assaylab-postgres-dev:/var/lib/postgresql/data postgres:17.9-alpine
Remove-Item Env:POSTGRES_PASSWORD
```

Si ese contenedor ya existe, usar `docker start assaylab-postgres-dev`; no recrear ni borrar el volumen. El servidor solo publica en loopback. La contraseña debe ser propia y nunca compartirse en Git, Jira o capturas.

La configuración se llama `ConnectionStrings:AssayLab`; en variables de entorno, `ConnectionStrings__AssayLab`. Estructura sin valores secretos: `Host=127.0.0.1;Port=54329;Database=assaylab;Username=assaylab;Password=<secreto>;Timeout=3;Command Timeout=5`.

```powershell
$env:ConnectionStrings__AssayLab = Read-Host 'Cadena de conexión local completa' -MaskInput
dotnet tool restore
dotnet ef database update --project src/AssayLab.Infrastructure
dotnet run --project src/AssayLab.Api
```

Para la API en Development también puede usarse `dotnet user-secrets` (proyecto `src/AssayLab.Api`); la fábrica de diseño de EF usa la variable de entorno anterior, no lee secretos desde archivos del repositorio. Cerrar la terminal elimina las variables de esa sesión. No habilitar `EnableSensitiveDataLogging`.

La migración inicial crea el esquema `assaylab` y la historia de migraciones de EF. No agrega tablas de negocio artificiales. Los módulos posteriores agregan sus entidades y migraciones bajo la reserva exclusiva `MIGRACIONES`.

## Usuarios locales de desarrollo

En `Development`, la semilla de identidad crea roles y puede crear usuarios internos locales leyendo claves desde `dotnet user-secrets`. No hay contraseñas fijas en código, Git, Jira ni documentación.

Para configurar usuarios locales por rol:

```powershell
.\scripts\configurar-usuarios-locales.ps1
```

El script solicita las claves en la terminal y guarda estos usuarios en `user-secrets` del proyecto API:

- `admin@assaylab.local` (`ADMIN`)
- `secretaria@assaylab.local` (`SECRETARIA`)
- `analista@assaylab.local` (`ANALISTA`)
- `direccion.tecnica@assaylab.local` (`DIRECCION_TECNICA`)
- `auditor@assaylab.local` (`AUDITOR`)

Luego aplicar migraciones y arrancar la API. La semilla se ejecuta solo en `Development`, cuando la cadena `ConnectionStrings:AssayLab` está configurada y no hay migraciones pendientes. Si un usuario ya existe, conserva la cuenta y asegura el rol configurado.

La recuperación de clave usa tokens Identity con vencimiento y consumo único. El endpoint no devuelve el token en entornos distintos de `Development`; el adaptador de correo local/SES queda para T-022. Para pruebas locales explícitas puede habilitarse solo en secretos de usuario:

```powershell
dotnet user-secrets set "Identidad:Recuperacion:DevolverTokenEnDesarrollo" "true" --project src/AssayLab.Api
```

El SPA puede llamar a la API desde otro origen únicamente cuando ese origen esté configurado de forma explícita en `Cors:AllowedOrigins`; no se usa `AllowAnyOrigin` y las credenciales se mantienen protegidas.

En Development se permite arrancar sin base: liveness sigue disponible y readiness devuelve 503. En Staging/Production el arranque falla si la base no está disponible o falta aplicar una migración. La API **no ejecuta migraciones automáticamente**. Aplicarlas con identidad de migración antes de arrancar; no conceder DDL a la identidad operativa por conveniencia. La separación de permisos de auditoría se completa en T-004.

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
