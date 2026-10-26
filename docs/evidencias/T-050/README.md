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

## Pendiente operativo

- Aplicar la migración en Supabase y ejecutar el recorrido HTTP completo.
- En un despliegue público, configurar `Informes__QrBaseUrl` y `Frontend__BaseUrl` con las URL HTTPS reales; los valores versionados son sólo para la ejecución local.
- Validación institucional final de membrete, firma y posición del QR.
- El envío real por SES depende de T-051/T-056; el outbox y los adjuntos sí quedan listos.
