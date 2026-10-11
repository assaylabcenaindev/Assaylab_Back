# T-003 — Cierre técnico del acceso Angular 20 por roles

Fecha: 2026-10-11

Jira: GS-4

Código revisado: frontend `677fce9`, `c7a141f` y `4980ff1`

Par de código probado: `BE@5ba84cd69063332138173f081d275d71970bdf3e + FE@4980ff19f7a904690a713ddb50c039a6cc4fa1b6`

## Alcance verificado

- Restauración de sesión antes de resolver rutas públicas y privadas.
- Redirección obligatoria a cambio de clave cuando lo exige la API.
- Guardas y menú basados en permisos efectivos, no solamente en el nombre del rol.
- Acceso a solicitudes con `SOLICITUD_REGISTRAR` o `SOLICITUD_EDITAR`.
- Acceso al catálogo con permiso de catálogo o gestión de precios.
- Pantallas de carga, vacío, error, prohibición y conflicto.

## Pruebas y resultados

- `npm run check:security`: aprobado.
- `npm audit --omit=dev --audit-level=high`: 0 vulnerabilidades.
- `npm run build`: aprobado en Angular 20.
- `npm run test:ci`: 34/34 pruebas aprobadas en Chrome Headless.
- La API utilizada por el par integrado superó 24/24 unitarias y 42/42 integraciones PostgreSQL.

## Evidencia pendiente de la siguiente puerta

Las capturas de navegación autenticada y por permisos se producirán con Playwright en el recorrido integrado. Los artefactos crudos permanecerán en `output/playwright/T-003/` y solamente las capturas sanitizadas se incorporarán al repositorio. No se declara aceptación del laboratorio.
