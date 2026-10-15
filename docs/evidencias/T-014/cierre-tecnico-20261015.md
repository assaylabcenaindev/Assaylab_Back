# T-014 — Evidencia técnica de la interfaz de cotización

Fecha de verificación: 2026-10-15

Jira: GS-8

Par recorrido: `BE@2356c2d52498be190c23dc56407d7dd824d02cf1 + FE@9e8a5cf35b2cf70ca0e50c54232030bbdb4b087c`

## Resultado implementado

- Ruta Angular 20 `/cotizacion`, visible únicamente con `COTIZACION_EMITIR`.
- Selección de solicitudes completas o cotizadas.
- Creación y recuperación de borradores persistidos.
- Incorporación de ítems del catálogo, cantidades, descuento, impuesto, fecha de vigencia y notas.
- Totales locales confrontados con la respuesta autoritativa del servidor.
- Guardado con versión de concurrencia y emisión idempotente.
- Recuperación por historial después de recargar la página.
- Cotización emitida presentada como inmutable, con acciones de guardar y emitir deshabilitadas.
- Rótulo visible de prototipo para evitar confundir datos sintéticos con una emisión oficial.

## Pruebas

- `npm run check:security`: aprobado.
- `npm audit --omit=dev --audit-level=high`: 0 vulnerabilidades de producción de severidad alta o crítica.
- `npm run test:ci`: 52/52 pruebas aprobadas.
- `npm run build`: aprobado con Angular 20.
- CI frontend: [ejecución 38690750655](https://github.com/JOURT1/Assaylab_Front/actions/runs/38690750655), aprobada.
- Consola del navegador: 0 errores y 0 advertencias durante el recorrido integrado.

## Defecto detectado y corregido

La primera versión no podía reconstruir de forma confiable una cotización existente al volver a seleccionar una solicitud cotizada. Se añadió consulta por número de orden y recuperación de la última versión. La regresión quedó cubierta por pruebas de componente y por recarga real del navegador.

## Evidencia visual

Las capturas seleccionadas y sanitizadas están en `../T-016/capturas/`. Los artefactos crudos permanecen fuera de Git en `output/playwright/T-016/`.
