# Validación integrada T-002 + Angular 20

Fecha: 2026-10-02  
Responsable de coordinación: EQUIPO-01  
Entornos: backend `developer` + frontend `developer`

## Versiones comprobadas

- Backend: `5839dea` (`chore(T-002): integrar identidad seguridad y auditoria`).
- Documentación de seguimiento: `62729cd` (`docs(T-002): actualizar seguimiento de integracion`).
- Frontend Angular 20: `0fbd97b`.
- Base de validación: PostgreSQL Docker `assaylab_integrated`, separada de la base histórica `assaylab`.

## Controles ejecutados

Backend, desde un checkout limpio de la integración:

```text
dotnet format AssayLab.sln --verify-no-changes --no-restore --verbosity minimal  -> correcto
dotnet build AssayLab.sln -c Release --no-restore -m:1 -p:UseSharedCompilation=false -nodeReuse:false -> 0 advertencias, 0 errores
dotnet test tests/AssayLab.IntegrationTests/AssayLab.IntegrationTests.csproj -c Release --no-build --filter "FullyQualifiedName~Identidad" -> 16/16 aprobadas
```

API local integrada:

```text
GET http://localhost:5087/health/live  -> 200
GET http://localhost:5087/health/ready -> 200
GET http://localhost:5087/openapi/v1.json -> 200
```

Frontend, en Angular 20:

```text
npm run test:ci       -> 12/12 aprobadas
npm run check:security -> correcto
npx ng build assaylab-front --configuration development --output-path dist/assaylab-front-integrated -> correcto
```

Comprobación de pareja local mediante el proxy de desarrollo:

```text
GET http://127.0.0.1:4200/       -> 200
GET http://127.0.0.1:4200/health/live -> 200
GET http://127.0.0.1:4200/api/v1/auth/me sin cookie -> 401 (esperado)
```

## Limitaciones y siguiente control

- No se registran claves en esta evidencia. Para probar login se debe ejecutar `scripts/configurar-usuarios-locales.ps1` y guardar las claves únicamente en `dotnet user-secrets`.
- La base histórica `assaylab` no se modifica: su historial de migraciones no coincide con el esquema existente. La validación usa `assaylab_integrated` para evitar una reparación destructiva.
- Falta el recorrido autenticado completo (login, renovación, permisos, cierre y navegación protegida) con cuentas locales. Hasta adjuntar esa evidencia, GS-2 permanece en revisión/QA y no se declara finalizada.
