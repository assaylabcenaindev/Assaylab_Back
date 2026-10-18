# T-026 - Confirmación administrativa del pago

## Estado y trazabilidad

- Jira: GS-17 (historia) y GS-18 (pantalla).
- Par integrado: `BE@dacec8265d3d3a9e7a849ca95713d68be203b942 + FE@d9eb8db744a8d3b34823a7ff9f51c4cee3023f5b`.
- Rama: `developer` en ambos repositorios; `main` no fue modificada.
- Estado: **completada técnicamente**.

## Alcance implementado

- Registro administrativo de pago únicamente para procesos con cotización aprobada.
- Estado Sí/No, fecha y usuario autenticado; referencia y observación opcionales.
- Persistencia PostgreSQL uno a uno con la solicitud y clave foránea restrictiva.
- `Idempotency-Key` obligatorio; el reintento no duplica registros, auditoría ni notificaciones y una clave usada por otro proceso responde conflicto.
- Permiso `PAGO_REGISTRAR` aplicado en API y Angular 20.
- Confirmación explícita en la pantalla Procesos y opción de rectificar el estado.
- Auditoría `PAGO_ADMINISTRATIVO_REGISTRADO` y notificaciones `PAGO_CONFIRMADO`/`PAGO_RECTIFICADO`.
- Proyección del pago en el listado interno y estado `Pagada` visible también en el portal del cliente.
- Contrato OpenAPI y migración `20261018155312_ConfirmacionPagoT026` versionados.

## Verificaciones

| Control | Resultado |
| --- | --- |
| Formato y compilación backend Release | Aprobados |
| Unitarias backend | 39/39 aprobadas |
| Integración PostgreSQL | 72/72 aprobadas |
| Contrato OpenAPI | Aprobado y regenerado |
| Build Angular 20 | Aprobado |
| Pruebas frontend | 99/99 aprobadas |
| Seguridad frontend | Control preventivo aprobado; 0 vulnerabilidades de producción |
| QA automatizada backend | GitHub Actions `39143080035`, aprobada sobre `BE@dacec82` |
| Gobierno backend | GitHub Actions `39143079920`, aprobado |
| QA automatizada frontend | GitHub Actions `39143080135`, aprobada sobre `FE@d9eb8db` |

La prueba integrada cubre rechazo antes de aprobación, confirmación correcta, reintento idempotente, persistencia única, auditoría, notificación, proyección interna y estado visible para el cliente. Los tests de frontend cubren el contrato HTTP con la cabecera obligatoria.

## Uso funcional

1. Ingresar con un usuario interno que tenga `PAGO_REGISTRAR`.
2. Abrir **Procesos** y localizar una orden en estado **Aprobada**.
3. Elegir **Confirmar pago**, indicar estado y fecha, y opcionalmente referencia u observación.
4. Confirmar el registro. La fila se recarga como **Pagada** cuando se eligió Sí.
5. Si hubo un error administrativo, elegir **Rectificar pago**; toda rectificación queda auditada.

## Límites y continuación

- No hay pasarela, conciliación bancaria ni monto bancario obligatorio; están fuera de REQ-PAG-01.
- T-030 creará la orden de trabajo al confirmar el pago. Hasta integrar T-030 no existe una OT que pueda bloquear una rectificación de Sí a No; esa regla queda expresamente asignada a T-030.
- Los datos usados en pruebas son sintéticos. No se utilizó la credencial Supabase expuesta ni servicios de correo reales.
- La aceptación de reglas por el laboratorio es distinta del cierre técnico.
