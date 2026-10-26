# Evidencia T-042 — Revisión técnica del informe

Fecha de corte: 2026-10-23.

## Implementado

- Snapshot de datos reales de la orden, muestras, resultados, unidad, método y referencia.
- Versión correlativa por orden y conservación de cada versión anterior.
- PDF de vista previa sin membrete, logo, firma ni QR.
- Estado `EnRevision` y transición auditada a `CorreccionSolicitada` con motivo obligatorio.
- La solicitud de corrección reabre la orden en `Completada`; el analista corrige los resultados, vuelve a enviarla a informe y el sistema crea la siguiente versión sin sobrescribir la anterior.
- Envío solicitado por el usuario mediante outbox, con la vista previa PDF como adjunto.
- Bandeja Angular con acciones visibles según permisos.

## Verificación local

- Build backend Release: aprobado sin advertencias.
- Pruebas unitarias backend: 62/62 aprobadas.
- Contrato OpenAPI generado y comparado con el archivo versionado: aprobado.
- PDF de vista previa renderizado a PNG e inspeccionado: aprobado; no contiene membrete institucional.
- La regresión PostgreSQL completa no se ejecutó localmente porque no había un servidor de pruebas disponible.

## Pendiente operativo

- Aplicar la migración `20261024005947_InformesFinalesT042T050T052` en Supabase.
- Ejecutar el recorrido integrado con cuentas internas controladas y un correo de prueba.
