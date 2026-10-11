# T-012 — Cierre técnico de la interfaz de solicitudes

Fecha: 2026-10-11

Jira: GS-7

Código revisado: frontend `4980ff1`; contrato backend `5ba84cd`

Par de código probado: `BE@5ba84cd69063332138173f081d275d71970bdf3e + FE@4980ff19f7a904690a713ddb50c039a6cc4fa1b6`

## Alcance verificado

- Listado persistente cargado desde la API, no desde el estado temporal del navegador.
- Consulta completa para edición y recarga confiable.
- Cliente, tipo de servicio, caso de estudio, muestras y análisis reconstruidos desde el contrato.
- UUID de muestras preservados al editar.
- Acciones adaptadas a los permisos de registrar/editar.
- Estados de carga, vacío, error y conflicto visibles.

## Pruebas

- Servicio HTTP con serialización/deserialización del contrato completo.
- Componentes de solicitud y navegación cubiertos en la suite Angular.
- `npm run test:ci`: 34/34 aprobadas.
- `npm run build`: aprobado en Angular 20.
- Backend del contrato: 42/42 integraciones PostgreSQL.

El formulario sigue usando datos de desarrollo cuando faltan insumos oficiales. El E2E de emisión de cotización corresponde a T-016 y depende de T-013/T-014.
