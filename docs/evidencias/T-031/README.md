# Evidencia T-031 — Bandejas general y personal del analista

## Resultado

T-031 quedó completada técnicamente sobre el par exacto:

- Backend: `e3715191a10bf6b65e6edcc2262447d221cc7cd9`.
- Frontend: `1d28fa0d9669291a1d49034c2a9ee7df11fef5ff`.
- Rama de integración: `developer` en ambos repositorios.
- Frontend: Angular 20, sin migración mayor.

La solución incorpora la bandeja general de órdenes no enviadas a informe, las bandejas personales `Mis editables` y `Mis completadas`, avance porcentual, detalle de muestras y análisis y asignación colaborativa no exclusiva. Tomar una orden no la retira de la bandeja general y otros analistas pueden tomarla también.

## Contrato y persistencia

- `GET /api/v1/ot/bandeja-general`.
- `GET /api/v1/ot/bandeja-personal?estado=editables|completadas`.
- `POST /api/v1/ot/{id}/tomar`.
- Tabla PostgreSQL `assaylab.ot_asignacion`, con unicidad por orden y usuario.
- La operación de tomar es idempotente y tolera concurrencia para el mismo analista.
- Se registra el evento de auditoría `ORDEN_TRABAJO_TOMADA`.
- Las respuestas de bandeja no contienen precios, cotizaciones ni importes.

## Verificaciones

| Control | Resultado |
|---|---|
| Formato y compilación backend | Aprobado, sin advertencias ni errores |
| Pruebas unitarias backend | 42/42 aprobadas |
| Integración PostgreSQL | 73/73 aprobadas |
| Migraciones desde la base local | Aplicadas hasta `20261019041126_BandejasAnalistaT031` |
| OpenAPI | Tres operaciones T-031 publicadas y verificadas |
| Seguridad frontend | Aprobada; auditoría de producción con 0 vulnerabilidades altas |
| Build Angular 20 | Aprobado |
| Pruebas frontend | 104/104 aprobadas |
| CI backend | GitHub Actions `39268670056`, aprobado |
| Gobierno backend | GitHub Actions `39268670080`, aprobado |
| CI frontend | GitHub Actions `39268669640`, aprobado |

Las integraciones verifican permiso `OT_BANDEJA`, rechazo de un rol no autorizado, dos analistas sobre la misma orden, toma concurrente e idempotente, separación de bandejas y ausencia de campos comerciales.

## Recorrido real de navegador

Se ejecutó la pila local contra PostgreSQL real y la API real. Para obtener una OT se recorrió: solicitud → validación → cotización → emisión → activación del cliente → aprobación → pago administrativo → creación automática de OT. Las cuentas de QA usaron claves aleatorias solo en memoria y quedaron deshabilitadas al terminar.

1. [Bandeja general](01-bandeja-general.png): la OT aparece disponible con prioridad, estado, muestras y avance.
2. [Confirmación y detalle](02-detalle-confirmacion.png): se muestran análisis y la pregunta para agregar la orden, indicando que seguirá visible para los demás analistas.
3. [Bandeja personal](03-bandeja-personal.png): después de tomarla aparece en `Mis editables` y continúa en `General`.

## Límites y continuación

- La captura y corrección de resultados, el cierre técnico y el envío a informe pertenecen a T-032.
- Los métodos y datos utilizados son sintéticos; los insumos institucionales siguen en T-000.
- La ejecución de esta evidencia usó PostgreSQL local. Supabase no fue utilizado y T-007 conserva su validación externa pendiente hasta rotar la credencial expuesta.
- T-033 puede avanzar en paralelo con fórmulas versionadas; T-032 queda habilitada cuando T-033 esté disponible.
