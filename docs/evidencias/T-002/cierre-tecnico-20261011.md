# T-002 — Cierre técnico de identidad y seguridad

Fecha: 2026-10-11

Jira: GS-2

Código revisado: backend `ab57844`; frontend `677fce9`

Par de código probado: `BE@5ba84cd69063332138173f081d275d71970bdf3e + FE@4980ff19f7a904690a713ddb50c039a6cc4fa1b6`

## Alcance verificado

- Inicio, renovación y cierre de sesión con ASP.NET Core Identity y PostgreSQL.
- Bloqueo real de usuarios, usuario deshabilitado y autorización contra roles vigentes.
- Revocación de sesiones activas al cambiar/restablecer la clave o modificar roles/estado.
- Recuperación de clave con respuesta HTTP neutra, token de un solo uso, vencimiento y entrega local en archivo `.eml` fuera del repositorio.
- CORS restringido a la SPA local y cookies protegidas.
- OpenAPI con esquemas de seguridad, respuestas 401/403 y contratos tipados.
- La SPA Angular 20 restaura sesión mediante la cookie, fuerza cambio de clave y ofrece las pantallas de recuperación/restablecimiento.

## Pruebas y resultados

| Control | Resultado |
|---|---|
| Unitarias backend | 24/24 aprobadas |
| Integración PostgreSQL/Testcontainers | 42/42 aprobadas en la regresión combinada |
| Pruebas Angular 20 | 34/34 aprobadas |
| Build backend Release | Correcto, 0 advertencias |
| Build frontend producción | Correcto |
| Dependencias de ejecución frontend | 0 vulnerabilidades con severidad alta o superior |
| Migraciones | Aplicadas desde cero; modelo sin cambios pendientes |

## Defectos corregidos

- El estado de bloqueo se infería desde una propiedad de configuración en lugar de consultarse en Identity.
- La recuperación revelaba el token al cliente HTTP.
- Un cambio de clave, roles o estado no invalidaba todos los refresh tokens activos.
- El contrato OpenAPI no describía la seguridad real de los endpoints.

## Limitaciones y siguiente puerta

La entrega por `.eml` es un adaptador exclusivamente local; el envío real corresponde a T-022/T-051. Ningún token o contraseña se incluye en Git, evidencia, Jira o logs. El cierre en Jira se realizará únicamente después de comprobar CI y el recorrido de navegador sobre los SHAs publicados.
