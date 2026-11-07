# Puesta en marcha de una computadora

## 1. Herramientas

| Herramienta | Requisito |
|---|---|
| Git | versión reciente e identidad humana configurada |
| .NET SDK | versión fijada por `global.json` |
| Node/npm | versiones de `.nvmrc` y `package.json` |
| Python | 3.9 o superior |
| Chrome | requerido por ChromeHeadless y E2E |
| Docker Desktop | opcional, solo para pruebas PostgreSQL aisladas con Testcontainers |
| PowerShell | 7 o superior en Windows |

La operación local actual no requiere Docker. Si se ejecutan pruebas Testcontainers, `docker version` debe mostrar cliente y servidor.

## 2. Clonar y preparar

```powershell
cd "<carpeta del proyecto>"
git clone https://github.com/JOURT1/Assaylab_Back.git
git clone https://github.com/JOURT1/Assaylab_Front.git
git -C Assaylab_Back switch developer
git -C Assaylab_Front switch developer
git -C Assaylab_Back pull --ff-only origin developer
git -C Assaylab_Front pull --ff-only origin developer
git -C Assaylab_Back config core.hooksPath .githooks
git -C Assaylab_Front config core.hooksPath .githooks
```

No crear ramas de tarea. No modificar `main`. En cada sesión se trabaja directamente en `developer` con un escritor activo por repositorio.

## 3. Configuración local

- Guardar Jira/GitHub y demás credenciales fuera del repositorio.
- Configurar la conexión de PostgreSQL/Supabase como explica el README del backend.
- Las credenciales del backend se guardan en `.NET User Secrets` asociados a `src/AssayLab.Api/AssayLab.Api.csproj` y se introducen de forma oculta.
- No copiar archivos de secretos entre computadoras.
- Las fuentes privadas y el Word académico no se suben a GitHub.

## 4. Primera validación

Backend:

```powershell
dotnet restore AssayLab.sln
dotnet format AssayLab.sln --verify-no-changes --no-restore
dotnet build AssayLab.sln -c Release --no-restore
dotnet test AssayLab.sln -c Release --no-build
```

Frontend:

```powershell
npm ci
npm run check:security
npm audit --omit=dev --audit-level=high
npm run build
npm run test:ci
```

## 5. Continuar trabajo

1. Leer `AGENTS.md`, planificación y Jira.
2. Actualizar ambos `developer` por fast-forward.
3. Publicar una reserva de escritor en el backend.
4. Implementar, probar y documentar.
5. Confirmar con commits en español y trailer Jira.
6. Volver a comprobar el remoto y publicar sin forzar.
7. Solicitar QA del SHA exacto desde checkout detached.
8. Esperar CI, desplegar/verificar si existe destino autorizado o registrar `PENDIENTE_DESPLIEGUE`.
9. Conciliar evidencia, documentación, reserva y Jira.

La Definition of Done completa está en `../operaciones/CICLO_CAMBIO_DESPLIEGUE.md`.

Las computadoras y sesiones se registran solo para trazabilidad; ninguna persona es un bloqueo para continuar una tarea técnicamente lista.
