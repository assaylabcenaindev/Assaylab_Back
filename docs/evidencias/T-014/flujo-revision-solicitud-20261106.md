# Evidencia — revisión de solicitud antes de cotización

Fecha: 2026-11-06  
Par publicado: `BE@7b10840 + FE@2500bed`  
Rama: `developer`

## Alcance comprobado

- El cliente puede aprobar la solicitud, pedir correcciones con comentario obligatorio o rechazarla.
- La administración corrige y reenvía la misma solicitud conservando el historial de revisión.
- La generación de cotización consulta únicamente solicitudes aprobadas por el cliente.
- El seguimiento comercial clasifica cotizaciones en espera de respuesta, espera de pago, pagadas, rechazadas y bajas.
- Las pestañas de cotización navegan con Angular Router y no fuerzan recarga completa del documento.

## Controles ejecutados

- Backend: build Release sin advertencias ni errores y 71/71 pruebas unitarias aprobadas.
- Frontend: build de producción aprobado, control preventivo aprobado, auditoría de dependencias de ejecución sin vulnerabilidades y 146/146 pruebas aprobadas.
- Supabase: la migración del ciclo de revisión fue aplicada; se verificó la tabla de revisiones y el registro de migración.
- Correo: la plantilla activa para revisión de solicitud quedó registrada durante la comprobación integrada.

## Límites

- No se modificó Jira.
- `main` no intervino.
- No se registraron ni expusieron secretos en repositorio, evidencia o consola.
