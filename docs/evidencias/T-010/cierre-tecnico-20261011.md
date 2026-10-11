# T-010 — Cierre técnico de catálogo y precios

Fecha: 2026-10-11

Jira: GS-57

Código revisado: backend `10ebf87`; frontend `c7a141f`

Par de código probado: `BE@5ba84cd69063332138173f081d275d71970bdf3e + FE@4980ff19f7a904690a713ddb50c039a6cc4fa1b6`

## Alcance verificado

- Catálogo y listas de precios persistentes con datos sintéticos separados de producción.
- Lectura disponible para perfiles autorizados; mutaciones protegidas por `PRECIOS_GESTIONAR`.
- Activación transaccional de una única lista de precios vigente.
- Auditoría de creación y activación.
- UI Angular 20 con menú por permiso, fechas locales, carga, vacío y errores precisos.

## Pruebas

- HTTP con SECRETARIA: lectura autorizada y mutaciones rechazadas con 403.
- HTTP con ADMIN y DIRECCION_TECNICA: creación autorizada.
- Creación/activación y eventos de auditoría verificados en PostgreSQL.
- Regresión combinada backend: 42/42 integraciones; frontend: 34/34 pruebas y build correcto.

Los análisis, precios y vigencias usados para desarrollo no son oficiales. Su reemplazo requerirá insumos y aceptación del laboratorio sin modificar documentos históricos.
