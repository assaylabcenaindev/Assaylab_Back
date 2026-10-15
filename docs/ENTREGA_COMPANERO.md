# Guía de traspaso para contribuir a AssayLab

Esta guía permite que otro integrante continúe el proyecto desde un clon limpio. La rama de integración es `developer`; `main` no se usa para trabajo diario. El frontend oficial permanece en Angular 20.

## 1. Clonar y preparar los repositorios

```powershell
git clone <URL_BACKEND> Assaylab_Back
git clone <URL_FRONTEND> Assaylab_Front
cd Assaylab_Back
git switch developer
git config core.hooksPath .githooks
dotnet --version
```

No copies archivos `.env`, contraseñas, tokens ni la carpeta `.git` desde otra máquina. Revisa primero `AGENTS.md`, `CONTRIBUTING.md`, `docs/planificacion/README.md` y `docs/planificacion/PROTOCOLO_MULTIAGENTE.md`.

## 2. Base de datos local

Inicia el contenedor existente o créalo siguiendo el README del backend. La instancia de desarrollo usa PostgreSQL en `127.0.0.1:54329`; la contraseña nunca se guarda en Git.

```powershell
docker start assaylab-postgres-dev
docker ps --filter "name=assaylab-postgres-dev"
dotnet tool restore
dotnet ef database update --project src/AssayLab.Infrastructure
```

Configura `ConnectionStrings:AssayLab` mediante `dotnet user-secrets` o la variable de entorno `ConnectionStrings__AssayLab`. No pegues el valor en Jira, commits o capturas.

## 3. Usuarios locales por rol

Para habilitar el recorrido autenticado después de clonar e integrar T-002, ejecuta desde el backend:

```powershell
.\scripts\configurar-usuarios-locales.ps1
```

El script solicita las claves de forma enmascarada y las guarda en secretos de usuario. Crea cuentas locales para `ADMIN`, `SECRETARIA`, `ANALISTA`, `DIRECCION_TECNICA` y `AUDITOR`. No existe una cuenta fija `admin/admin` y el cliente se activa mediante enlace de un solo uso.

## 4. Ejecutar y comprobar

Terminal de API:

```powershell
dotnet run --project src/AssayLab.Api --launch-profile http
```

La configuración local ya apunta a la base `assaylab_integrated`, con la cadena y la clave JWT en `dotnet user-secrets`. En un clon nuevo, ejecuta primero el script de usuarios y configura la cadena de conexión fuera de Git; no copies el archivo de secretos de otra máquina.

Terminal de frontend:

```powershell
cd ..\Assaylab_Front
npm ci
npm start
```

Antes de reportar un resultado, comprueba el estado HTTP de salud, el inicio de sesión, `/api/v1/auth/me`, la navegación protegida y el cierre de sesión. Detén los procesos iniciados por ti al terminar la sesión.

## 5. Estado al entregar

- T-002: integrado en `developer` mediante `5839dea`; suite de identidad PostgreSQL 17/17, formato y compilación Release correctos. El API integrado fue comprobado con `/health/live` y `/health/ready` en 200 contra la base limpia `assaylab_integrated`. Falta recorrido funcional de negocio y aceptación.
- T-002: corrección adicional publicada en `aead8d6`; el cambio de clave usa correctamente la identidad del JWT y la suite de identidad queda en 17/17. Las cinco cuentas locales ya fueron configuradas en secretos de usuario y sus logins fueron comprobados sin publicar sus claves.
- T-003: integrado en `Assaylab_Front/developer` en `0fbd97b`; Angular 20, `test:ci` 12/12, build y control preventivo correctos. La SPA, el proxy, login ADMIN y `/auth/me` responden; falta recorrido funcional completo desde la UI.
- T-028: manual v1 completado como prototipo en `developer`, con fuente, generador, PDF, revisión independiente y hash; capturas del portal real se incorporan con T-021.
- PostgreSQL Docker: servicio de desarrollo activo cuando se entrega esta guía; verificar siempre con `docker ps`.

No cierres Jira solo porque exista una rama. La Definition of Done exige revisión distinta del implementador, pruebas, integración en `developer`, evidencia y reconciliación de documentación/reserva. Usa commits Conventional Commits en español con `Jira: GS-nn` y nunca incluyas secretos ni atribuciones de proveedores.

## 6. Siguiente trabajo recomendado

1. En la máquina actual, iniciar PostgreSQL, API y Angular con los comandos anteriores; las cuentas locales ya existen en secretos de usuario.
2. En un clon nuevo, ejecutar `scripts/configurar-usuarios-locales.ps1` y definir claves nuevas; nunca copiar secretos de esta máquina.
3. Probar el par `BE@aead8d6 + FE@0fbd97b`: login por rol, `/api/v1/auth/me`, cambio de clave, renovación, cierre y navegación protegida; registrar evidencia antes de actualizar Jira.
4. Continuar con T-010 (catálogo sintético), T-011 (solicitudes) y T-016 (recorrido login → solicitud → cotización).
5. Mantener formatos oficiales, precios, métodos, firmas y producción como pendientes externos hasta recibir aprobación del laboratorio.
