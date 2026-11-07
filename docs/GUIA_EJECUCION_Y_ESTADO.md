# Guía de ejecución, credenciales y estado de AssayLab

Documento operativo para clonar, levantar, demostrar y continuar AssayLab. La planificación autoritativa está en `Assaylab_Back/docs/planificacion/` y la única rama de trabajo es `developer`. `main` no se modifica hasta la promoción final.

## 1. Tecnologías y estado comprobado

- API: .NET 10, ASP.NET Core Identity, Entity Framework Core 10.0.13 y Npgsql.
- Base: PostgreSQL 17, esquema `assaylab`.
- SPA: Angular 20.3.x, PrimeNG y TypeScript 5.9.
- Ejecución actual: API y SPA locales contra PostgreSQL administrado temporalmente en Supabase; secretos del backend en `.NET User Secrets` de `AssayLab.Api.csproj`.
- Pruebas: xUnit, integración PostgreSQL opcionalmente aislada con Testcontainers, Karma/ChromeHeadless y Playwright.

El flujo funcional vigente está integrado en `developer`; Supabase y Brevo fueron confirmados por el usuario. El despliegue remoto continúa pendiente de VPS/staging, PostgreSQL 17 nativo, DNS/TLS, respaldo/restauración y correo corporativo definitivo.

## 2. Requisitos de una computadora nueva

- Git con identidad humana configurada.
- .NET SDK 10, Node.js 22, npm 10, PowerShell 7 y Chrome.
- Docker Desktop es opcional para la suite aislada de integración; no es necesario para la operación local actual.

```powershell
git --version
dotnet --info
node --version
npm --version
```

Si se ejecutan pruebas Testcontainers, `docker version` debe mostrar la sección `Server`; esto no convierte Docker en infraestructura operativa.

## 3. Clonar y actualizar

```powershell
cd "D:\noveno semestre\Proyecto Capstone"
git clone https://github.com/JOURT1/Assaylab_Back.git
git clone https://github.com/JOURT1/Assaylab_Front.git
git -C Assaylab_Back switch developer
git -C Assaylab_Front switch developer
git -C Assaylab_Back pull --ff-only origin developer
git -C Assaylab_Front pull --ff-only origin developer
git -C Assaylab_Back config core.hooksPath .githooks
git -C Assaylab_Front config core.hooksPath .githooks
```

No crear ramas de tarea ni hacer `push --force`.

## 4. Opción aislada de QA con Docker (no es la ruta actual)

Este conjunto se conserva para pruebas reproducibles con una base temporal. No se usa para la operación cotidiana, no reemplaza Supabase y no acredita un despliegue. Desde el backend:

```powershell
cd "D:\noveno semestre\Proyecto Capstone\Assaylab_Back"
Copy-Item deploy/.env.example deploy/.env
notepad deploy/.env
docker compose --env-file deploy/.env -f deploy/compose.local.yml up -d --build
docker compose --env-file deploy/.env -f deploy/compose.local.yml ps
```

En `deploy/.env`, reemplazar cada marcador por un valor aleatorio diferente. El archivo está ignorado por Git. No pegar esas claves en chats, capturas, Jira ni commits.

El arranque ejecuta en orden PostgreSQL 17, preparación de roles, 15 migraciones actuales, privilegios finales, API y Angular 20. Abrir:

- Aplicación: `http://127.0.0.1:8088/login`
- Salud por el proxy: `http://127.0.0.1:8088/health/ready`
- API directa local: `http://127.0.0.1:5080/health/ready`

### Crear las credenciales del primer ADMIN

Se hace una sola vez por base de datos:

```powershell
$env:ASSAYLAB_ADMIN_PASSWORD = Read-Host "Clave inicial segura del ADMIN" -MaskInput
docker compose --env-file deploy/.env -f deploy/compose.local.yml run --rm -e ASSAYLAB_ADMIN_PASSWORD provisioning admin-crear --email admin@assaylab.com --nombre "Administrador AssayLab"
Remove-Item Env:ASSAYLAB_ADMIN_PASSWORD
```

Ingresar con `admin@assaylab.com` y la clave elegida. La aplicación exige cambiarla en el primer acceso. El aprovisionador no muestra la clave, no la guarda en archivos y no reemplaza una cuenta existente.

Las claves no son aleatorias en cada inicio: se almacena el hash en PostgreSQL. Si dos computadoras se conectan a la misma base, ven las mismas cuentas. Si cada una usa su propio volumen Docker, son bases distintas y se aprovisionan por separado.

Después del primer ingreso, usar **Usuarios** para crear cuentas individuales de SECRETARIA, ANALISTA, DIRECCION_TECNICA y AUDITOR. Compartir permanentemente una sola cuenta impide atribuir correctamente la auditoría.

### Detener y volver a encender

```powershell
docker compose --env-file deploy/.env -f deploy/compose.local.yml stop
docker compose --env-file deploy/.env -f deploy/compose.local.yml start
```

No ejecutar `down -v` sobre una base que se desea conservar.

## 5. Ruta actual de desarrollo: API y Angular por separado

Backend:

```powershell
cd "D:\noveno semestre\Proyecto Capstone\Assaylab_Back"
.\scripts\configurar-usuarios-locales.ps1 -AdminEmail admin@assaylab.com -AdminName "Administrador AssayLab"
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/AssayLab.Api --launch-profile http
```

El script, pese a su nombre histórico, no crea cuentas locales por rol: solicita valores de forma oculta, guarda conexión/JWT en `user-secrets` de `AssayLab.Api.csproj`, ejecuta el migrador y aprovisiona un ADMIN persistente. No reutilizar ninguna clave que haya aparecido en chats, capturas o texto visible.

Frontend, en otra terminal:

```powershell
cd "D:\noveno semestre\Proyecto Capstone\Assaylab_Front"
npm ci
npm start
```

Abrir `http://127.0.0.1:4600/login`. El proxy de Angular usa la API en `http://localhost:5087`.

Si `npm ci` falla con `EPERM` sobre `esbuild.exe`, detener primero cualquier `ng serve` de esa carpeta y volver a ejecutar la instalación; no usar `npm audit fix --force`.

## 6. Qué demostrar actualmente

Con ADMIN:

1. iniciar sesión y completar el cambio obligatorio de clave;
2. comprobar el dashboard sin permisos técnicos, métricas ficticias ni notificaciones simuladas;
3. abrir **Usuarios** y crear una cuenta individual;
4. abrir **Catálogo y precios** y verificar casos/análisis/listas versionadas;
5. abrir **Solicitud**, completar cliente, datos de informe, muestras, caso y análisis; guardar y recargar;
6. abrir **Cotización**, crear V1, editarla, emitirla y descargar el PDF inmutable;
7. crear V2 con motivo y comprobar que la versión emitida anterior se conserva;
8. cerrar sesión e ingresar con otro rol para comprobar menú y rutas autorizadas;
9. intentar una ruta sin permiso y confirmar que la SPA redirige y la API responde 403;
10. comprobar que una ruta futura no aparece en el menú y, si se abre por URL con permiso, muestra “Función aún no disponible”, no una maqueta engañosa.

Los precios, formatos y datos de demostración son sintéticos hasta recibir los insumos oficiales del laboratorio.

## 7. Pruebas obligatorias

Backend:

```powershell
cd Assaylab_Back
dotnet restore
dotnet format AssayLab.sln --verify-no-changes --no-restore
dotnet build AssayLab.sln --no-restore
dotnet test AssayLab.sln --no-restore
dotnet tool run dotnet-ef migrations has-pending-model-changes --project src/AssayLab.Infrastructure --startup-project src/AssayLab.Api --no-build
dotnet list AssayLab.sln package --vulnerable --include-transitive
```

Frontend:

```powershell
cd Assaylab_Front
npm ci
npm run check:security
npm audit --omit=dev --audit-level=high
npm run build
npm run test:ci
```

El `npm audit` completo conserva avisos de Karma/Chokidar/Braces exclusivos del entorno de desarrollo sin solución compatible actual. El árbol de producción debe permanecer en cero vulnerabilidades.

## 8. Supabase temporal y futura VPS

Supabase se usa solo como PostgreSQL compartido y las migraciones vigentes fueron confirmadas por el usuario. No se reutilizan claves visibles en mensajes o capturas; cualquier credencial expuesta debe rotarse y nunca documentarse.

La migración posterior a VPS no exige reescribir la aplicación:

1. crear PostgreSQL 17 en staging;
2. preparar los mismos roles;
3. realizar `pg_dump` lógico de Supabase;
4. restaurar en PostgreSQL 17;
5. copiar el volumen de documentos por separado;
6. ejecutar migrador, salud y regresión;
7. cambiar la cadena de conexión mediante secretos;
8. conservar origen/respaldo para reversión hasta la autorización humana.

Procedimiento completo: [`operaciones/POSTGRESQL_PORTABLE.md`](operaciones/POSTGRESQL_PORTABLE.md).

Para probar correo sin envío externo, usar archivo local o SMTP con destinatarios permitidos. Brevo es el proveedor comprobado; la cuenta definitiva se configurará después de crear Zoho Mail y autenticar `assaylabcenain.com.ec`. Seguir [`operaciones/CORREO_SMTP.md`](operaciones/CORREO_SMTP.md).

## 9. Estado funcional por grupo

| Grupo | Estado comprobado | Pendiente principal |
| --- | --- | --- |
| Sprint 1 / R1 | cerrado técnicamente | insumos y aceptación oficial no alteran el cierre técnico |
| T-007 PostgreSQL portable | Supabase validado como PostgreSQL administrado temporal | migrar y restaurar en PostgreSQL 17 nativo de staging |
| Flujo funcional | integrado en `developer`; recorridos y migraciones confirmados por el usuario | mantener regresión por cada cambio |
| Correo | Brevo actual comprobado; SMTP genérico implementado | Zoho Mail, cuenta Brevo definitiva, DNS y prueba de staging |
| Servicios externos | pendiente de despliegue remoto | VPS, TLS, PostgreSQL nativo, respaldos, reversión y autorización de producción |

Jira conserva sus fechas, estimaciones y sprints originales. Un elemento se marca Done únicamente cuando sus criterios y pruebas están completos; una subtarea técnica no cierra por sí sola la historia agrupadora.

## 10. Evidencia y continuidad

- T-007: `docs/evidencias/T-007/`
- T-008: `docs/evidencias/T-008/`
- Capturas T-008: `Assaylab_Front/output/playwright/T-008/`
- Estado: `docs/planificacion/ESTADO_PROYECTO.md`
- Backlog técnico: `docs/planificacion/TASKS.md`
- Decisiones/bloqueos: `docs/planificacion/DECISIONES_Y_BLOQUEOS.md`

Cada entrega registra comandos, resultado, SHA backend/frontend, limitaciones y revisión independiente. No se modifica todavía el Word académico; estas evidencias alimentarán implementación, pruebas, resultados, conclusiones y anexos cuando el producto esté listo.

La política obligatoria de documentación, commit, push, CI y despliegue está en [`operaciones/CICLO_CAMBIO_DESPLIEGUE.md`](operaciones/CICLO_CAMBIO_DESPLIEGUE.md).
