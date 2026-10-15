# T-020 — Cierre técnico de versionamiento y recotización

**Fecha:** 2026-10-15  
**Código de producto:** `BE@c678e2165bc4784e97a48a5818d6343900391a83 + FE@fbaa720251079114687b3378e2dd1fd1d2bbe3e5`  
**Corrección contractual:** `BE@78eef26db31cbbeea7d2d877e32b7a81d289892f`  
**Jira:** GS-12, GS-13  
**Resultado:** alcance técnico aprobado; las decisiones del cliente pertenecen a T-021.

## Resultado implementado

- `POST /api/v1/cotizaciones/{id}/nueva-version` crea `Vn+1` desde una versión emitida.
- El motivo, `If-Match` e `Idempotency-Key` son obligatorios.
- El snapshot de cliente, líneas, precios, descuento, impuesto y total se copia sin alterar la versión anterior.
- Solo puede existir un borrador y una versión emitida vigente por solicitud.
- La versión anterior permanece `EMITIDA` mientras la nueva sea borrador; pasa a `REEMPLAZADA` únicamente al emitir la nueva.
- Los reintentos con la misma clave devuelven la misma versión y el contrato publica respuestas `200` y `201`.
- Angular 20 muestra el historial V1…Vn, motivo, importes y versiones reemplazadas en modo de solo lectura.

## Pruebas automatizadas

| Control | Resultado |
| --- | --- |
| Formato backend | Aprobado, sin cambios pendientes |
| Unitarias backend | 33/33 aprobadas |
| Integración PostgreSQL | 57/57 aprobadas después de la corrección OpenAPI |
| Frontend | 57/57 aprobadas |
| Build y seguridad frontend | Aprobados; auditoría productiva sin vulnerabilidades altas |
| CI backend de producto | Ejecuciones 38726280103 y 38726279939, correctas |
| CI backend de contrato | Ejecuciones 38746593751 y 38746594008, correctas |
| CI frontend | Ejecución 38726343206, correcta |

Una primera ejecución paralela de unitarias e integración encontró un bloqueo de archivo de compilación. No fue un defecto de producto: al ejecutar serialmente, ambas suites terminaron sin fallos.

## Recorrido real en navegador

Se usó una cuenta local de Secretaría configurada en `user-secrets`, sin registrar su clave.

1. Se abrió la solicitud sintética `2026-00001` con V1 emitida por `$113.85`.
2. Se creó V2 con motivo obligatorio; V1 continuó `EMITIDA` y V2 quedó `BORRADOR`.
3. Se cambió la cantidad de coliformes de 3 a 4. El servidor confirmó el nuevo total `$142.60`.
4. Se emitió V2. V1 pasó a `REEMPLAZADA` y V2 a `EMITIDA`.
5. Se recargó la SPA, se reabrió el proceso y se recuperaron los dos estados y el total desde PostgreSQL.
6. La consola terminó con cero errores y cero advertencias durante el recorrido funcional.

Capturas seleccionadas:

- `capturas/01-v2-borrador-v1-vigente.png`
- `capturas/02-v2-recalculada.png`
- `capturas/03-v2-emitida-v1-reemplazada.png`
- `capturas/04-recarga-persistente.png`

## Revisión independiente y límites

La revisión independiente aprobó dominio, concurrencia, idempotencia, historial e interfaz. Solicitó completar OpenAPI; la brecha fue corregida y protegida por una prueba contractual.

T-020 no incluye estados `APROBADA` o `RECOTIZACION_SOLICITADA`, porque la decisión del cliente y el rechazo de recotizar una cotización aprobada se integran en T-021. El hash del PDF será comprobable al implementar T-023. Estas dependencias no invalidan el versionamiento ya probado y quedan trazadas como criterios de integración del Sprint 2.

