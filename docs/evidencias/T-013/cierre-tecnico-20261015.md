# T-013 — Evidencia técnica de cotización base

Fecha de verificación: 2026-10-15

Jira: GS-8

Backend verificado: `2356c2d52498be190c23dc56407d7dd824d02cf1`

Frontend integrado: `9e8a5cf35b2cf70ca0e50c54232030bbdb4b087c`

## Resultado implementado

- Borrador persistente creado desde una solicitud completa.
- Número de orden, datos del cliente, líneas y precios congelados en servidor.
- Edición protegida con `If-Match` y control de concurrencia.
- Emisión idempotente mediante `Idempotency-Key`.
- Estado `EMITIDA` inmutable y solicitud asociada en estado `COTIZADA`.
- Consulta individual y de historial por número de orden.
- Contrato OpenAPI actualizado para los cinco endpoints de cotizaciones.
- Migración aditiva `20261014215359_CotizacionesT013` aplicada desde PostgreSQL real.

## Pruebas

- `dotnet format AssayLab.sln --verify-no-changes --no-restore`: aprobada.
- `dotnet build AssayLab.sln --no-restore -c Release`: 0 advertencias, 0 errores.
- Pruebas unitarias: 30/30 aprobadas.
- Pruebas de integración PostgreSQL: 54/54 aprobadas.
- CI de calidad: [ejecución 38690491928](https://github.com/JOURT1/Assaylab_Back/actions/runs/38690491928), aprobada.
- CI de gobierno: [ejecución 38690491942](https://github.com/JOURT1/Assaylab_Back/actions/runs/38690491942), aprobada.
- Recorrido HTTP/UI real: creación 201, guardado 200, emisión 200, recarga 200 e historial 200.

## Resultado funcional observado

Con datos sintéticos, la cotización se guardó con subtotal 100,00; descuento 1,00; impuesto 14,85 y total 113,85. El servidor reprodujo exactamente el cálculo mostrado por Angular. Después de emitir y recargar, conservó el mismo total y bloqueó la edición.

## Límites

- Los precios, el impuesto y los datos empleados son sintéticos y no constituyen aprobación comercial o tributaria.
- Esta tarea no genera PDF, no envía correo y no habilita todavía el portal del cliente; esos resultados pertenecen al Sprint 2.
- Jira GS-8 ya figuraba como finalizada antes de este cierre técnico. La automatización no la reabre; la conciliación añade evidencia sin alterar fechas, estimación ni sprint.
