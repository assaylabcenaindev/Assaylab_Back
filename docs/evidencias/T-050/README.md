# Evidencia T-050 — Informe final autorizado

Fecha de corte: 2026-10-23.

## Implementado

- Firma PNG/JPEG privada, ligada a su titular; registrar una nueva desactiva la anterior.
- Autorización separada de la emisión y rechazo de firma ajena.
- Emisión idempotente del PDF final con snapshot, membrete, firma, QR y código de verificación.
- Archivo inmutable con tamaño y SHA-256; las descargas vuelven a comprobar integridad.
- Token QR aleatorio; en base de datos sólo se conserva su hash.
- La fecha del PDF final corresponde al momento real de emisión, aunque la vista previa se haya preparado en un día anterior.
- Anulación con motivo e historial; la siguiente preparación crea una versión nueva sin reemplazar el PDF anterior.
- Correo final encolado con el PDF como adjunto.

## Verificación local

- Flujo de dominio autorización → emisión → anulación aprobado en pruebas unitarias.
- Proveedor local MIME con adjunto PDF aprobado.
- PDF final renderizado e inspeccionado: datos, tabla, responsable, firma, QR, código y pie visibles sin desbordes.
- OpenAPI documenta `Idempotency-Key` como cabecera obligatoria.

## Verificación remota

- Backend funcional `8172b90`, ajuste de infraestructura de prueba `e3b8115` y frontend `22ee428`, todos publicados en `developer`.
- [QA backend 40248451781](https://github.com/JOURT1/Assaylab_Back/actions/runs/40248451781): formato, build, 62 unitarias y 81 integraciones PostgreSQL aprobadas.
- [Gobierno backend 40248451790](https://github.com/JOURT1/Assaylab_Back/actions/runs/40248451790): reglas de planificación y commits aprobadas.
- [QA frontend 40248167567](https://github.com/JOURT1/Assaylab_Front/actions/runs/40248167567): seguridad, auditoría productiva, build y 129 pruebas aprobadas.

## Pendiente operativo

- Aplicar la migración en Supabase y ejecutar el recorrido HTTP completo.
- En un despliegue público, configurar `Informes__QrBaseUrl` y `Frontend__BaseUrl` con las URL HTTPS reales; los valores versionados son sólo para la ejecución local.
- Validación institucional final de membrete, firma y posición del QR.
- El envío real por SES depende de T-051/T-056; el outbox y los adjuntos sí quedan listos.
