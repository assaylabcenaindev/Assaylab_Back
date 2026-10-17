# T-024 - Procesos comerciales

## Estado y trazabilidad

- Jira: GS-61, subtarea de GS-12.
- Par integrado: `BE@ac042c2b51690dc7773e7b0ac111ec84617c5347 + FE@978fec5f6a84dddae38aae931829be4fe92ed368`.
- Rama: `developer` en ambos repositorios.
- Estado: **completada técnicamente**.

## Alcance implementado

- Consulta paginada de procesos por nombre parcial, identificación exacta y número de orden.
- Estado de la solicitud, última versión de cotización, importe y acciones comerciales en una vista Angular 20.
- Apertura directa de la cotización persistida desde el proceso.
- Creación de una nueva versión mediante el contrato versionado de T-020, conservando inmutable la versión emitida anterior.
- Reenvío idempotente de una cotización emitida mediante `Idempotency-Key`.
- Reenvío del enlace del portal y manual sin crear ni exponer contraseñas, tokens de activación o nuevas cuentas.
- Auditoría `COTIZACION_REENVIO_SOLICITADO` y notificación interna `COTIZACION_REENVIADA`.
- Permisos `PROCESOS_CONSULTAR` y `COTIZACION_REENVIAR` aplicados en la API y en la navegación.
- OpenAPI actualizado para la consulta y el encabezado idempotente.

## Verificaciones

| Control | Resultado |
| --- | --- |
| Formato y compilación backend Release | Aprobados, 0 errores y 0 advertencias |
| Unitarias backend | 37/37 aprobadas |
| Integración PostgreSQL | 71/71 aprobadas; búsqueda, permisos, reenvío idempotente y auditoría incluidos |
| Build Angular 20 | Aprobado |
| Pruebas frontend | 98/98 aprobadas |
| Seguridad frontend | Control preventivo aprobado; 0 vulnerabilidades de producción |
| QA automatizada backend | GitHub Actions `39078227365`, aprobada sobre `BE@ac042c2` |
| QA automatizada frontend | GitHub Actions `39077950127`, aprobada sobre `FE@978fec5` |
| Navegador real | Login, listado, importe, reenvío confirmado y creación V2 en borrador aprobados |

La primera ejecución completa de integraciones detectó únicamente que el contrato OpenAPI versionado todavía no contenía los endpoints nuevos. Se regeneró el contrato y la repetición completa terminó con 71/71 pruebas aprobadas.

## Recorrido visual reproducible

Se construyó una pila temporal desde cero con PostgreSQL 17, migraciones, API y Angular 20. Se aprovisionó una cuenta QA efímera, se creó una lista de precios y una solicitud sintéticas, y se emitió la cotización `2026-00001`. Playwright comprobó:

1. acceso autenticado y visibilidad de la opción Procesos;
2. carga persistente de orden, cliente, tipo de servicio, estado e importe;
3. reenvío con confirmación visible;
4. creación de V2 en borrador sin modificar V1 emitida; y
5. actualización inmediata de la tabla a `V2 · Borrador`.

El entorno temporal, sus volúmenes y la credencial QA efímera se eliminaron al finalizar. El `401` observado al intentar restaurar una sesión antes del login es el comportamiento esperado cuando aún no existe cookie de renovación.

### Capturas sanitizadas

- [Proceso con cotización emitida](01-procesos-emitida.png)
- [Reenvío confirmado](02-reenvio-confirmado.png)
- [Nueva versión en borrador](03-nueva-version.png)

## Límites

- Los clientes, precios y direcciones usados son sintéticos y no representan datos oficiales.
- El proveedor local de T-022 genera la salida de desarrollo; AWS SES permanece en T-051/T-056.
- La confirmación de pago y la creación de orden de trabajo pertenecen a T-026 y T-030.
- Los reportes estadísticos no forman parte de T-024.
