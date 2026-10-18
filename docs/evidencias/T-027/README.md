# T-027 - Regresión integral del MVP 2

## Dictamen

El Sprint 2 queda **completado técnicamente** sobre el par de producto:

`BE@dacec8265d3d3a9e7a849ca95713d68be203b942 + FE@d9eb8db744a8d3b34823a7ff9f51c4cee3023f5b`

La validación se ejecutó desde `developer`; `main` no fue modificada. Los datos, precios, correos y cuentas usados fueron sintéticos y el entorno se eliminó al terminar.

## Cobertura

- Regresión automática de R1 y R2: identidad, permisos, catálogo, solicitudes, cálculo, cotizaciones, versionamiento, correo local, documentos, portal, notificaciones, procesos y pago.
- Recotización y V2: cubiertas por `PortalHttpTests`, `CotizacionesHttpTests`, pruebas de concurrencia/idempotencia y las suites Angular 20.
- Recorrido real en navegador: activación del cliente, consulta de V1 emitida, aprobación, cambio interno a `Aprobada`, confirmación administrativa y estado final `Pagada`.
- Persistencia real: migraciones desde cero sobre PostgreSQL 17 y un único registro en `assaylab.registro_pago`.
- Contraste posterior: la API devolvió `Pagada` para la orden sintética `2026-00001`.

## Controles ejecutados

| Control | Resultado |
| --- | --- |
| Backend unitarias | 39/39 aprobadas |
| Backend integración PostgreSQL | 72/72 aprobadas |
| Frontend Angular 20 | 99/99 aprobadas |
| Formato, build y OpenAPI | Aprobados |
| Seguridad frontend | 0 vulnerabilidades de producción |
| CI gobierno backend | Ejecución `39143079920`, aprobada |
| CI QA backend | Ejecución `39143080035`, aprobada |
| CI QA frontend | Ejecución `39143080135`, aprobada |
| Docker desde cero | PostgreSQL, migrador, API y SPA saludables |
| Playwright CLI | Flujo cliente y flujo interno aprobados |
| Defectos críticos/altos abiertos | 0/0 |

Las respuestas `401` observadas en consola correspondieron exclusivamente al intento de renovación sin sesión al abrir y cerrar la pantalla de acceso; no aparecieron errores durante las operaciones autenticadas. La primera activación de lista de precios fue rechazada correctamente porque la preparación QA no incluía todos los análisis activos; se completó el conjunto sintético y el recorrido continuó sin cambiar el producto.

## Evidencia visual

1. [`01-portal-cotizacion-emitida.png`](01-portal-cotizacion-emitida.png): proceso visible para el cliente con V1 emitida.
2. [`02-cliente-aprueba-cotizacion.png`](02-cliente-aprueba-cotizacion.png): respuesta de aprobación registrada.
3. [`03-proceso-aprobado.png`](03-proceso-aprobado.png): vista interna antes del pago.
4. [`04-confirmacion-pago.png`](04-confirmacion-pago.png): confirmación explícita, fecha, referencia y observación.
5. [`05-pago-registrado.png`](05-pago-registrado.png): mensaje de éxito y estado final `Pagada`.

Las capturas no contienen contraseñas, tokens ni datos personales reales. Los artefactos crudos permanecen fuera de Git en `Assaylab_Front/output/playwright/T-027/`.

## Reproducibilidad y limpieza

- Proyecto Compose aislado: `assaylab-t027`.
- Servicios de prueba expuestos solo en `127.0.0.1:5091` y `127.0.0.1:8191`.
- Correo restringido al destinatario sintético y escrito en un volumen temporal.
- Cuentas y contraseñas QA generadas solo para esta ejecución; no se conservaron.
- Al finalizar se cerró el navegador, se ejecutó `docker compose down -v --remove-orphans` y se verificaron cero contenedores `assaylab-t027` restantes.

## Límites y siguiente incremento

- El cierre es técnico: formatos, precios y reglas institucionales continúan en T-000 y no se presentan como oficiales.
- No se usaron Supabase, AWS SES ni correos reales.
- T-030 inicia Sprint 3: creará la orden de trabajo al confirmar el pago y bloqueará la rectificación incompatible una vez exista la OT.
