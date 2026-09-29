# Revisión de arquitectura — T-001a (GS-52)

- Fecha UTC: 2026-09-29.
- Sesión: `EQUIPO-01-20260929T1653Z-codex`.
- Rol: `ARQUITECTURA`.
- Commit revisado: `origin/feat/T-001a-solucion-base@b61bf84`.
- Método: worktree nuevo, detached y limpio; comparación completa contra `7f6a555`.
- Dictamen: **CAMBIOS SOLICITADOS**.

## Verificaciones aprobadas

- La solución contiene Domain, Application, Infrastructure, Api y UnitTests.
- Las referencias siguen `Domain ← Application ← Infrastructure ← Api`; UnitTests solo referencia Domain.
- El alcance no incluye PostgreSQL, autenticación ni Docker.
- `global.json` activa SDK 10.0.401 con `rollForward: latestFeature`.
- Restore y build Release aprobados con 0 advertencias y 0 errores.
- xUnit: 3 ejecutadas y 3 aprobadas.
- Consulta NuGet: ningún paquete vulnerable con las fuentes configuradas.
- No se detectaron secretos en los archivos de producto.
- La inspección del pipeline confirma logs JSON, correlación, ProblemDetails y OpenAPI limitado a Development.

## Hallazgos que bloquean la integración

### ARQ-001 — Normalización de finales de línea no reproducible

`.editorconfig` exige LF, pero el repositorio no incluye `.gitattributes`. En un checkout nuevo de Windows, Git materializa los archivos C# con CRLF y `dotnet format AssayLab.sln --verify-no-changes --no-restore` termina con código 2 y errores `ENDOFLINE`.

Corrección requerida: publicar una política Git reproducible para LF y comprobarla en un checkout nuevo, no solo en el worktree donde se crearon los archivos.

### ARQ-002 — Contrato OpenAPI no publicado

T-001a introduce `GET /health/live`, pero no existe `contracts/openapi.v1.json`. Esto incumple `TASKS.md` §2 y `ARQUITECTURA.md` §9 para cambios de contrato.

Corrección requerida: publicar un contrato determinista que documente `/health/live` y su respuesta 200.

### ARQ-003 — Archivo sin salto final

`tests/AssayLab.UnitTests/AssayLab.UnitTests.csproj` no termina en salto de línea, en contra de `.editorconfig`.

## Observación no bloqueante

`NumeroOrden` congela el máximo en 99 999 aunque D-04 continúa pendiente y pide formato parametrizable. Es aceptable como ejemplo de T-001a, pero debe revisarse antes de T-011 y no tratarse todavía como decisión de negocio aprobada.
