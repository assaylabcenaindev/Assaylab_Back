# T-012 — Evidencia E2E del formulario digital S09

Fecha de actualización: 2026-10-14

Jira: GS-7

Frontend verificado: `f7225121404e13d7ff8815aa3c770867109ecfca`

Backend verificado: `efdaa165a9f5c7b02092c1f8a6cdbd47ae7fda05`

Par probado: `BE@efdaa165a9f5c7b02092c1f8a6cdbd47ae7fda05 + FE@f7225121404e13d7ff8815aa3c770867109ecfca`

## Alcance verificado

- Formulario Angular 20 completo por secciones: facturación, informe independiente, servicio/oferta, muestras, análisis y entrega.
- Copia puntual de facturación hacia informe, sin acoplar las modificaciones posteriores.
- Dos muestras persistidas y reconstruidas desde la API con sus UUID.
- Bloques condicionales visibles y persistentes para información sanitaria, superficie y desinfectante.
- Carga del caso y agrupación de análisis físico-químicos y microbiológicos.
- Búsqueda en servidor por número o cliente, reapertura y recarga después de guardar.
- Protección frente a respuestas obsoletas cuando cambia la carga de análisis.
- La versión devuelta por `validar` se conserva para que el guardado siguiente no produzca un 412 falso.
- Estados `INCOMPLETA` y `COMPLETA` visibles. Una edición posterior vuelve la solicitud a `INCOMPLETA` hasta validarla otra vez, como control deliberado.

## Recorrido de navegador

El recorrido se ejecutó con Playwright contra Angular en `127.0.0.1:4600`, API en `127.0.0.1:5087` y PostgreSQL local. La autenticación usó secretos locales sin imprimirlos ni guardarlos en artefactos.

1. Ingreso con el rol `SECRETARIA`.
2. Registro de facturación y datos distintos para el informe.
3. Registro de dos muestras y activación de los tres bloques condicionales en la primera.
4. Selección de un caso sintético y un análisis asociado.
5. Guardado, validación completa y nuevo guardado sin conflicto falso.
6. Recarga de la página, búsqueda de `2026-00001`, reapertura y comparación de los datos persistidos.
7. Nueva validación; la fila final quedó `COMPLETA`, con dos muestras.
8. Consola del navegador: 0 errores y 0 advertencias al concluir.

## Evidencia visual sanitizada

Todas las capturas usan nombres, correos `.invalid`, teléfonos, identificaciones y contenido sintéticos.

- [Datos para facturación](capturas/evidencia-facturacion-limpia.png)
- [Datos independientes para el informe](capturas/evidencia-informe-limpia.png)
- [Bloque sanitario/nutricional](capturas/evidencia-condicional-sanitaria.png)
- [Bloque de muestreo de superficie](capturas/evidencia-condicional-superficie.png)
- [Bloque de validación de desinfectante](capturas/evidencia-condicional-desinfectante.png)
- [Caso de estudio y análisis](capturas/evidencia-analisis-limpia.png)
- [Entrega del informe](capturas/evidencia-entrega-limpia.png)
- [Solicitud recargada y completa](capturas/evidencia-listado-validado.png)

## Verificación automatizada

- `npm run check:security`: aprobado.
- `npm run build`: aprobado en Angular 20.
- `npm run test:ci`: 42/42 aprobadas.
- `npm audit --omit=dev --audit-level=high`: 0 vulnerabilidades.
- CI frontend: [ejecución 38640056869](https://github.com/JOURT1/Assaylab_Front/actions/runs/38640056869), aprobada.
- La regresión backend del contrato se documenta en `../T-011/cierre-tecnico-20261011.md`.

## Límites y siguiente dependencia

- El formato es un prototipo técnico basado en S09; no es válido para emisión y sigue sujeto a validación del laboratorio.
- Caso, análisis y métodos de la demostración son sintéticos y están separados de datos oficiales.
- T-016 no se cierra con esta prueba: su recorrido incluye cotización y depende de implementar T-013 y T-014.
