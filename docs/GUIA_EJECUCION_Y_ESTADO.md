# Guía completa de ejecución y estado de AssayLab

Documento operativo para clonar, preparar, ejecutar, probar y continuar el proyecto. La planificación autoritativa sigue siendo `docs/planificacion/` en el backend, rama `developer`.

## 1. Estado verificado para publicación

| Repositorio | Rama | Referencia de código | Estado |
| --- | --- | --- | --- |
| `Assaylab_Back` | `developer` | `c45f4f8` | API .NET 10 con cotizaciones V1…Vn, correo local, motor PDF, plantillas, SHA-256 y OpenAPI verificado. |
| `Assaylab_Front` | `developer` | `8f700b2` | SPA Angular 20 con cotizaciones, descarga PDF y administración de plantillas por permiso. |

La validación más reciente comprobó `BE@c45f4f8f374640dce14aff6c29d036f61e865fe8 + FE@8f700b2c364544f33df739f4d9ff2c74aaaaf15a`: backend 33/33 unitarias y 62/62 integraciones PostgreSQL; frontend 66/66 pruebas, build Angular 20, control preventivo y 0 vulnerabilidades de producción. Las migraciones locales aplicaron T-022/T-023 y readiness respondió `200 Healthy`.

## 2. Requisitos de una computadora nueva

- Git y una identidad humana configurada.
- .NET SDK 10.0.401 o la versión indicada por `global.json`.
- Node.js 22.14.x y npm 10.9.x, según `Assaylab_Front/package.json`.
- PostgreSQL 17 mediante Docker Desktop con el motor Linux activo.
- Google Chrome para `ChromeHeadless`.
- PowerShell 7 en Windows.

Comprobar antes de continuar:

```powershell
git --version
dotnet --info
node --version
npm --version
docker version
```

`docker version` debe mostrar también `Server`. Tener solo el cliente instalado no permite ejecutar PostgreSQL ni las pruebas reales.

## 3. Clonar y seleccionar la integración

```powershell
cd "D:\noveno semestre\Proyecto Capstone"
git clone https://github.com/JOURT1/Assaylab_Back.git
git clone https://github.com/JOURT1/Assaylab_Front.git
git -C Assaylab_Back switch developer
git -C Assaylab_Front switch developer
git -C Assaylab_Back config core.hooksPath .githooks
git -C Assaylab_Front config core.hooksPath .githooks
```

Se trabaja únicamente en `developer`; `main` no se toca hasta la promoción final y `develop` está en desuso. Antes de editar, leer `AGENTS.md`, `CONTRIBUTING.md` y `docs/planificacion/README.md`. Las fuentes privadas del laboratorio y el documento Word no se suben a GitHub.

## 4. PostgreSQL local

Crear el contenedor una sola vez. La contraseña se escribe de forma enmascarada y no se guarda en el repositorio:

```powershell
$env:POSTGRES_PASSWORD = Read-Host "Contraseña nueva para PostgreSQL local" -MaskInput
docker run --detach --name assaylab-postgres-dev --publish 127.0.0.1:54329:5432 --env POSTGRES_PASSWORD --env POSTGRES_USER=assaylab --env POSTGRES_DB=assaylab --volume assaylab-postgres-dev:/var/lib/postgresql/data postgres:17.9-alpine
Remove-Item Env:POSTGRES_PASSWORD
```

Si el contenedor ya existe:

```powershell
docker start assaylab-postgres-dev
docker ps --filter "name=assaylab-postgres-dev"
```

Configurar la cadena fuera de Git. En una base nueva se puede usar `assaylab`; en la computadora de coordinación se usa `assaylab_integrated` porque la base histórica `assaylab` conserva una discrepancia de migraciones y no se modifica destructivamente.

```powershell
$env:ConnectionStrings__AssayLab = Read-Host "Cadena de conexión completa" -MaskInput
dotnet tool restore
dotnet ef database update --project src/AssayLab.Infrastructure --startup-project src/AssayLab.Api --context AssayLabDbContext
```

La API no aplica migraciones automáticamente. Revisar siempre el SQL y respaldar una base que contenga datos antes de migrar.

## 5. Usuarios locales y secretos

No existe `admin/admin` ni una contraseña escrita en código. Configurar las cinco cuentas internas en secretos de usuario:

```powershell
cd "D:\noveno semestre\Proyecto Capstone\Assaylab_Back"
.\scripts\configurar-usuarios-locales.ps1
```

El script solicita enmascaradamente las claves de `ADMIN`, `SECRETARIA`, `ANALISTA`, `DIRECCION_TECNICA` y `AUDITOR`. Para consultar valores solo en la propia computadora:

```powershell
dotnet user-secrets list --project src/AssayLab.Api | Select-String "Identidad:UsuariosLocales"
```

Nunca copiar esas claves a Git, capturas, Jira, tickets o mensajes. Los clientes no reciben contraseñas: su acceso futuro será mediante enlace de activación de un solo uso.

Las cuentas locales sintéticas son:

| Rol | Correo local | Uso para demostración |
| --- | --- | --- |
| ADMIN | `admin@assaylab.local` | Usuarios, catálogo y operación completa |
| SECRETARIA | `secretaria@assaylab.local` | Solicitudes, cotizaciones y pago |
| ANALISTA | `analista@assaylab.local` | Órdenes y resultados |
| DIRECCION_TECNICA | `direccion.tecnica@assaylab.local` | Catálogo, autorización y auditoría |
| AUDITOR | `auditor@assaylab.local` | Consulta de auditoría |

La contraseña es la que cada desarrollador configuró mediante el script. Si no se conoce, se vuelve a ejecutar el script y se reinicia la API; no se inventa ni se publica una contraseña compartida.

## 6. Ejecutar el backend

En una terminal:

```powershell
cd "D:\noveno semestre\Proyecto Capstone\Assaylab_Back"
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/AssayLab.Api --launch-profile http
```

Comprobar en otra terminal:

```powershell
curl.exe -i http://localhost:5087/health/live
curl.exe -i http://localhost:5087/health/ready
curl.exe -i http://localhost:5087/openapi/v1.json
```

`live` confirma que el proceso está levantado; `ready` confirma que PostgreSQL y las migraciones están disponibles. OpenAPI solo se publica en `Development`.

## 7. Ejecutar Angular 20

En otra terminal, sin cerrar la terminal del API:

```powershell
cd "D:\noveno semestre\Proyecto Capstone\Assaylab_Front"
npm ci
npm start
```

Abrir `http://127.0.0.1:4600`. El puerto evita rangos dinámicos que Windows/Hyper-V puede reservar alrededor de 4200. El proxy reenvía `/api/**` y `/health/**` al API en el puerto 5087; no se guardan tokens en `localStorage`.

Si `npm ci` informa `EPERM` sobre `esbuild.exe`, primero detener el `ng serve` que esté usando la carpeta (`Ctrl+C`). Para localizar un proceso huérfano:

```powershell
Get-CimInstance Win32_Process -Filter "Name='node.exe'" | Where-Object CommandLine -match "ng serve" | Select-Object ProcessId,CommandLine
Stop-Process -Id <PID> -Force
```

Después repetir `npm ci`. No ejecutar `npm audit fix --force` sin una tarea de actualización aprobada, porque puede cambiar Angular 20.

## 8. Pruebas obligatorias

Backend:

```powershell
dotnet format AssayLab.sln --verify-no-changes --no-restore --verbosity minimal
dotnet build AssayLab.sln -c Release --no-restore -m:1 -p:UseSharedCompilation=false -nodeReuse:false
dotnet test AssayLab.sln -c Release
```

Frontend:

```powershell
npm run check:security
npm run build
npm run test:ci
```

No declarar una tarea terminada por un mock o por una prueba aislada. Registrar el par exacto `BE@sha + FE@sha`, el comando y la limitación observada.

### Demostración del Sprint 1 y avance del Sprint 2

Con API y Angular levantados:

1. Abrir `http://127.0.0.1:4600/login` e ingresar como `SECRETARIA` con la clave local de `user-secrets`.
2. En **Solicitud**, abrir o registrar el formato S09, incluir muestras y análisis, guardar y recargar para demostrar persistencia.
3. En **Cotización**, seleccionar la solicitud completa, crear/abrir V1, guardar y emitir. Los importes confirmados deben venir del servidor.
4. Crear una nueva versión con motivo. Mientras V2 sea borrador, V1 debe seguir `EMITIDA`.
5. Cambiar una cantidad, guardar V2 y comprobar el total recalculado por la API.
6. Emitir V2: V2 queda `EMITIDA` y V1 `REEMPLAZADA`; recargar y reabrir para demostrar persistencia.
7. Cerrar sesión e ingresar con ADMIN, ANALISTA, DIRECCION_TECNICA y AUDITOR para mostrar que cada menú y ruta cambia según permisos.
8. Con SECRETARIA o ANALISTA intentar `/administracion/catalogo`: la SPA redirige y la API de administración responde `403`. Con ADMIN o DIRECCION_TECNICA la pantalla se abre.
9. Emitir una cotización y comprobar que aparece **Descargar PDF**. Abrir el archivo y verificar el aviso **PROTOTIPO — NO VÁLIDO PARA EMISIÓN**.
10. Ingresar como ADMIN o DIRECCION_TECNICA y abrir `/administracion/plantillas`: crear Vn+1, activarla y emitir otra cotización.
11. Descargar la versión anterior y comprobar que conserva su diseño y hash; la versión nueva debe registrar la plantilla Vn+1.

Evidencia reproducible: `docs/evidencias/Sprint-1/auditoria-cierre-20261015.md`, `docs/evidencias/T-016/` y `docs/evidencias/T-020/`.

## 9. Mapa de módulos y pendientes

| Grupo | Tareas | Estado actual | Siguiente trabajo |
| --- | --- | --- | --- |
| Fundación | T-001a, T-001b, T-001c, T-004, T-005, T-006, T-015 | Base integrada y verificaciones disponibles. | Mantener CI, auditoría, contratos y evidencias. |
| Identidad | T-002, T-003 | Alcance técnico completo; cinco roles, menús y rutas comprobados. | Conciliar Jira; la activación del cliente pertenece a T-021. |
| Catálogo | T-010 | Persistencia, permisos, auditoría y UI comprobados con datos sintéticos. | Sustituir datos cuando llegue T-000. |
| Solicitudes | T-011, T-012 | Contrato S09, UI recargable y E2E completados. | Aceptación institucional y datos oficiales en T-000. |
| Cotización MVP 1 | T-013, T-014, T-015 | Motor y UI persistentes completados. | Reglas comerciales oficiales siguen parametrizadas. |
| Calidad MVP 1 | T-016 | E2E login → solicitud → cotización aprobado. | Mantener regresión al integrar Sprint 2. |
| Comercial | T-020, T-021, T-022, T-023, T-024, T-025, T-026, T-028 | T-020, T-022 y T-023 completadas técnicamente; T-028 completada como prototipo. | Portal, procesos, notificaciones, pago y actualización final del manual. |
| Calidad MVP 2 | T-027 | Pendiente. | Regresión del flujo comercial y autorización de QA. |
| Laboratorio | T-030, T-031, T-032, T-033, T-044 | Pendiente. | OT, bandejas, fórmulas versionadas, resultados y documento de OT. |
| Calidad MVP 3 | T-034 | Pendiente. | Concurrencia, trazabilidad y recorrido técnico completo. |
| Cierre técnico | T-040, T-041, T-042 | Pendiente. | Correcciones, consulta de auditoría y vista previa de informe. |
| Informe y portal final | T-045, T-050, T-051, T-052, T-053, T-054 | Pendiente. | QR, firma/autorización, emisión inmutable, SES, descarga segura, regresión, manuales y documento académico. |
| Despliegue | T-055a…T-055f, T-056 | Pendiente y bloqueado por infraestructura/autorización. | Contenedores, staging, respaldo/restauración, reversión y autorización humana de producción. |

Datos reales del laboratorio, precios, fórmulas, firmas, dominio, VPS, AWS SES y autorización de producción siguen siendo dependencias externas. Se puede avanzar con datos sintéticos deterministas sin presentarlos como resultados oficiales.

## 10. Flujo de trabajo y Definition of Done

1. Leer planificación y reservar la tarea en `RESERVAS.json` del backend remoto.
2. Confirmar que `developer` está actualizado por fast-forward y reservar el repositorio/recursos compartidos.
3. Publicar contrato antes de construir consumidores.
4. Implementar con pruebas, formato, controles de secretos y documentación.
5. Solicitar revisión independiente; quien implementa no aprueba su propio cambio.
6. Publicar el commit verificado directamente en `developer`, sin ramas de tarea y sin tocar `main`.
7. Repetir pruebas desde checkout limpio y registrar evidencia.
8. Actualizar seguimiento y Jira solo con resultado comprobado.

Los commits usan Conventional Commits en español y `Jira: GS-nn`. No contienen secretos, atribuciones de proveedores ni cambios silenciosos de mensaje.

## 11. Detener servicios

En cada terminal de desarrollo presionar `Ctrl+C`. Para PostgreSQL, conservar el volumen y detener solo el contenedor del proyecto:

```powershell
docker stop assaylab-postgres-dev
```

No borrar el volumen ni la base histórica como solución a un error de migración.

