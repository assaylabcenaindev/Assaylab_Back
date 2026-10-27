# Correo transaccional: pruebas, SMTP y cambio de proveedor

AssayLab guarda los mensajes en `assaylab.correo_salida` y un worker los entrega mediante `IProveedorCorreo`. La opción inicial `ArchivoLocal` crea archivos `.eml` privados y **no envía correos por Internet**. Los envíos fallidos quedan registrados para revisión y reintento manual; cambiar el proveedor no reenvía por sí solo los mensajes fallidos.

## Pruebas locales sin cuenta externa

Mantener `Correo:Proveedor=ArchivoLocal`. Definir `Correo:Desarrollo:DestinatariosPermitidos:0` con una dirección de prueba controlada. La API sólo escribe `.eml` para las direcciones de esa lista. Las aprobaciones y descargas del portal no dependen de que llegue un correo si la cuenta ya está activada.

## SMTP temporal

El adaptador `Smtp` usa autenticación SMTP, TLS obligatorio y adjuntos MIME. En desarrollo y staging exige una lista de destinatarios permitidos para evitar enviar datos de prueba a terceros. No poner credenciales en `appsettings.json`, Git, el frontend ni el historial de comandos. Guardarlas en el gestor de secretos del entorno o en variables protegidas del servidor:

| Configuración | Significado |
| --- | --- |
| `Correo__Proveedor` | `Smtp` |
| `Correo__Smtp__Host` | Host SMTP del proveedor |
| `Correo__Smtp__Puerto` | Puerto, normalmente 587 o 465 |
| `Correo__Smtp__Seguridad` | `StartTls` para 587 o `SslOnConnect` para 465 |
| `Correo__Smtp__Usuario` | Usuario SMTP, que puede diferir del correo de acceso |
| `Correo__Smtp__Clave` | **Clave SMTP**, no clave de API ni de la cuenta web |
| `Correo__Smtp__Remitente` | Dirección verificada por el proveedor |
| `Correo__Smtp__NombreRemitente` | Nombre visible, opcional |
| `Correo__Smtp__DestinatariosPermitidos__0` | Primera dirección de prueba, obligatoria fuera de producción |

Para una cuenta gratuita de pruebas, Brevo anuncia 300 envíos diarios en su plan Free y admite correo transaccional por SMTP. Exige configurar y autenticar un dominio y un remitente; la activación SMTP y la entrega efectiva deben comprobarse en la cuenta. Su host documentado es `smtp-relay.brevo.com`. Consultar las [condiciones actuales](https://help.brevo.com/hc/en-us/articles/208589409-About-Brevo-s-pricing-plans), la [configuración SMTP](https://help.brevo.com/hc/en-us/articles/7924908994450-Send-transactional-emails-using-Brevo-SMTP) y las [claves SMTP](https://help.brevo.com/hc/en-us/articles/7959631848850-Create-and-manage-your-SMTP-keys) antes de activarlo.

El usuario debe crear la cuenta, autenticar un dominio que controle, verificar el remitente y generar una clave SMTP. La clave se introduce sólo en el gestor de secretos del entorno. Una prueba válida requiere un destinatario propio incluido en la lista permitida, un mensaje marcado `Enviado` en la bandeja de salida y su recepción efectiva; `Enviado` por sí solo confirma aceptación SMTP, no entrega en la bandeja del destinatario.

## Paso posterior a VPS y correo corporativo

El proveedor de correo se cambia mediante configuración; los casos de uso y los mensajes encolados no cambian. El plan técnico vigente propone Amazon SES para producción: se pueden usar credenciales SMTP de SES con el mismo adaptador después de verificar dominio, SPF, DKIM, DMARC, límites de cuenta, gestión de rebotes/quejas y lista de supresión. Estas últimas funciones y la prueba de entrega real siguen pendientes de T-051/T-056; el adaptador genérico no equivale a completar esas tareas.

La VPS alojaría API, SPA y almacenamiento privado de archivos. PostgreSQL puede permanecer en Supabase temporalmente o migrarse a PostgreSQL 17 en la VPS con respaldo lógico, restauración y verificación. **También hay que copiar el volumen de documentos y proteger las claves de cifrado de datos**: migrar sólo la base dejaría PDFs y adjuntos inaccesibles. El procedimiento de base se detalla en [POSTGRESQL_PORTABLE.md](POSTGRESQL_PORTABLE.md). CI de backend y frontend ya existe en GitHub Actions; el despliegue automático, secretos de staging, respaldo, reversión y aprobación de producción aún requieren implementación y pruebas.
