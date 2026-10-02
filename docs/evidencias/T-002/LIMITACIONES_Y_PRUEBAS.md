# T-002 — Limitaciones y pruebas de identidad

Fecha: 2026-10-01 UTC. Rama de entrega: `feat/T-002-identidad`.

## Cobertura incluida

- Prueba de la matriz inicial rol × permiso: administración de usuarios, auditoría y portal propio.
- Compilación de la solución después de añadir Identity, JWT, refresh token rotativo y la migración `Identidad`.

## Verificación pendiente de revisión independiente

Las pruebas HTTP contra PostgreSQL real (login, bloqueo por intentos y rotación/reutilización de refresh) requieren una ejecución estable de Testcontainers. Durante esta sesión `vstest` dejó procesos `testhost` sin emitir resultado final; se identificaron por ruta del worktree y se detuvieron antes de compilar de nuevo. No se interpreta esa interrupción como una prueba aprobada.

El revisor debe ejecutar, desde un checkout limpio con Docker disponible:

```powershell
dotnet restore
dotnet test tests/AssayLab.IntegrationTests/AssayLab.IntegrationTests.csproj -c Release
dotnet format AssayLab.sln --verify-no-changes --no-restore
```

## Límite funcional explícito

Los endpoints de recuperación devuelven una respuesta genérica para evitar enumeración de usuarios, pero todavía no entregan un enlace ni cambian una contraseña. La emisión local de correo, el token de un solo uso almacenado como hash y su vencimiento son trabajo de T-020; la activación de cuentas de clientes es T-021. No usar esta rama como evidencia de recuperación o activación finalizada.
