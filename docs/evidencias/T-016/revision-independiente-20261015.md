# T-016 — Dictamen independiente de R1

Fecha: 2026-10-15

Revisor: sesión `qa-r1-cotizaciones`

Par revisado: `BE@2356c2d52498be190c23dc56407d7dd824d02cf1 + FE@9e8a5cf35b2cf70ca0e50c54232030bbdb4b087c`

## Dictamen

**APROBADO.** No se identificaron defectos críticos ni altos en dominio, migración aditiva, permisos, persistencia, inmutabilidad, concurrencia optimista, contrato consumido por Angular, interfaz o pruebas.

El revisor confirmó el recorrido real con creación 201, guardado 200, emisión 200, recarga e historial 200, consola sin errores y total de servidor 113,85. También confirmó los workflows remotos verdes y reejecutó 17/17 pruebas unitarias relacionadas del backend.

## Observaciones no bloqueantes

1. Publicar explícitamente `If-Match` e `Idempotency-Key` en OpenAPI; actualmente los endpoints las consumen desde `HttpRequest`, pero no aparecen como parámetros del contrato.
2. Uniformar las respuestas anónimas 409/422 a `application/problem+json`.
3. Acotar la unicidad de la clave de idempotencia por cotización o tratar explícitamente una colisión entre cotizaciones.
4. Ofrecer una recarga directa en la interfaz después de un 412; el rodeo actual consiste en cambiar de solicitud y reabrirla.

Estas observaciones se incorporan como deuda técnica y no afectan el recorrido aceptado ni el criterio de T-016 de cero defectos críticos abiertos.

El dictamen cubre únicamente los dos SHA indicados. Los cambios locales posteriores de Sprint 2 no forman parte de esta revisión.
