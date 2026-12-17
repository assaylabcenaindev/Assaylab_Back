# Alcance funcional del sistema

Versión 1.0 · 2026-12-17 · GS-48 / GS-49.

AssayLab administra el expediente del laboratorio desde la solicitud hasta la emisión y consulta del informe. Mantiene la relación entre cliente, muestras, análisis, cotizaciones, pago administrativo, orden de trabajo, resultados, revisiones y documentos. La autorización depende de los permisos vigentes del usuario; ocultar una opción del menú no constituye por sí solo una autorización.

| Área | Funciones disponibles |
| --- | --- |
| Acceso | Inicio y cierre de sesión, renovación por cookie protegida, cambio y recuperación de clave, activación del cliente, roles y permisos. |
| Catálogo y fórmulas | Casos de estudio, análisis, precios, variantes/versiones de fórmulas, simulación, validación y activación. |
| Flujo comercial | Solicitudes por muestras, revisión del cliente, cotización versionada, aprobación o recotización y registro administrativo de pago. |
| Operación técnica | Orden única derivada del pago, bandejas, toma/asignación de análisis, trazabilidad de muestras, captura y cierre de resultados y correcciones con motivo. |
| Informes | Revisión, vista previa, autorización, selección de firma/sello, documento final, hash de integridad y verificación pública por token QR. |
| Documentos | Plantillas institucionales versionadas para Solicitud, Cotización, OT e Informe; conservación del origen de generación y referencias de archivos privados. |
| Seguimiento | Portal limitado a expedientes del cliente, notificaciones internas, auditoría y bandeja transaccional de correo con reintentos. |
| Operación | CI/CD por rama, imágenes por SHA, PostgreSQL separado por ambiente, TLS, SSH por llave, respaldo diario local y restauración aislada comprobable. |

El pago registra una comprobación realizada por el laboratorio por un medio externo: el sistema no cobra, valida transferencias bancarias ni emite facturación electrónica tributaria. Las fórmulas y formatos requieren validación del laboratorio antes de su uso oficial. Los resultados completados y documentos emitidos conservan su trazabilidad; las correcciones siguen los estados y autorizaciones de la aplicación.

El código incluye el adaptador SMTP y los adjuntos. En la VPS, el envío real sigue deshabilitado hasta configurar y verificar remitente, dominio y credenciales del proveedor. La recuperación por correo y las invitaciones dependen de esa habilitación. No se garantiza recepción con solo encolar un mensaje.

Staging usa `developer`; producción usa `main`. Ambos tienen base, documentos y secretos propios. Publicar migraciones y plantillas del producto no copia usuarios, clientes, resultados ni expedientes de staging a producción. Los ensayos sintéticos se ejecutan en bases desechables o en staging y deben identificarse como pruebas.

El respaldo diario actual está en la propia VPS. La copia externa recurrente y el snapshot semanal del proveedor siguen siendo entregables operativos distintos. Un hash, un dump lógico o una copia de configuración no se presentan como un snapshot completo de la VPS.

La revisión manual del laboratorio, el escaneo del QR desde un teléfono, las imágenes institucionales oficiales, la entrega SMTP real y la revisión académica requieren evidencia específica. Su estado se consulta en la planificación y Jira; no se deduce de una compilación o de CI.
