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

## Verificación remota

- Backend funcional `8172b90`, ajuste de infraestructura de prueba `e3b8115` y frontend `22ee428`, todos publicados en `developer`.
- [QA backend 40248451781](https://github.com/JOURT1/Assaylab_Back/actions/runs/40248451781): formato, build, 62 unitarias y 81 integraciones PostgreSQL aprobadas.
- [QA frontend 40248167567](https://github.com/JOURT1/Assaylab_Front/actions/runs/40248167567): seguridad, auditoría productiva, build y 129 pruebas aprobadas.

## Pendiente operativo

- Aplicar la migración `20261024005947_InformesFinalesT042T050T052` en Supabase.
- Ejecutar el recorrido integrado con cuentas internas controladas y un correo de prueba.
