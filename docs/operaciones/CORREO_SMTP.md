# Correo transaccional: pruebas, SMTP y cambio de proveedor

AssayLab guarda los mensajes en `assaylab.correo_salida` y un worker los entrega mediante `IProveedorCorreo`. La opción inicial `ArchivoLocal` crea archivos `.eml` privados y **no envía correos por Internet**. Los envíos fallidos quedan registrados para revisión y reintento manual; cambiar el proveedor no reenvía por sí solo los mensajes fallidos.

## Pruebas locales sin cuenta externa

Mantener `Correo:Proveedor=ArchivoLocal`. Definir `Correo:Desarrollo:DestinatariosPermitidos:0` con una dirección de prueba controlada. La API sólo escribe `.eml` para las direcciones de esa lista. Las aprobaciones y descargas del portal no dependen de que llegue un correo si la cuenta ya está activada.

## SMTP configurable y Brevo actual

En **Solicitud → Estado de solicitudes → Ver detalle → Entrega**, el personal autorizado consulta el destinatario y el estado del aviso de revisión. Si la revisión sigue pendiente, puede reenviar el aviso de la misma ronda. El sistema prepara un enlace nuevo de activación cuando la cuenta sigue sin activar. Las solicitudes detectan un destinatario fuera de la lista SMTP antes de abrir una revisión o encolar su reenvío. La aceptación SMTP indica que el proveedor recibió el mensaje para procesarlo. Con la URL local, los enlaces de los correos apuntan al equipo que ejecuta AssayLab.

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

Brevo es el proveedor SMTP actualmente comprobado. Su relay documentado es `smtp-relay.brevo.com` y requiere una **clave SMTP**, no una API key. La cuenta, límites, remitentes y entrega efectiva deben verificarse en cada entorno. Consultar la [integración SMTP oficial](https://developers.brevo.com/docs/smtp-integration), la [autenticación de dominio](https://help.brevo.com/hc/en-us/articles/12163873383186-Authenticate-your-domain-with-Brevo-Brevo-code-DKIM-DMARC) y las [claves SMTP](https://help.brevo.com/hc/en-us/articles/7959631848850-Create-and-manage-your-SMTP-keys) antes de rotar la configuración.

El usuario debe crear la cuenta, autenticar un dominio que controle, verificar el remitente y generar una clave SMTP. La clave se introduce sólo en el gestor de secretos del entorno. Una prueba válida requiere un destinatario propio incluido en la lista permitida, un mensaje marcado `Enviado` en la bandeja de salida y su recepción efectiva; `Enviado` por sí solo confirma aceptación SMTP, no entrega en la bandeja del destinatario.

## Migración a correo corporativo y cuenta Brevo definitiva

El proveedor se cambia mediante configuración; los casos de uso y los mensajes encolados no cambian. El dominio público identificado es `assaylabcenain.com.ec`, pero antes de publicar DNS se debe confirmar el acceso y la titularidad con el laboratorio.

La transición prevista es:

1. contratar Zoho Mail Lite y asociar el dominio corporativo;
2. crear el buzón/remitente institucional y publicar los MX y registros de verificación indicados por Zoho;
3. crear una cuenta Brevo definitiva separada de la cuenta temporal actual;
4. autenticar el dominio/remitente en Brevo con su código, DKIM y un único registro DMARC compatible;
5. generar una clave SMTP y cargarla mediante secretos protegidos;
6. probar en staging con destinatarios permitidos, comprobar recepción y cabeceras, y revisar fallos/reintentos;
7. retirar las credenciales anteriores solo después de una prueba satisfactoria y con reversión preparada.

Zoho publica Mail Lite desde USD 1 por usuario/mes para 5 GB con facturación anual; precio, impuestos y disponibilidad regional deben confirmarse al contratar en la [página oficial](https://www.zoho.com/es-xl/mail/zohomail-pricing.html). El buzón de Zoho no reemplaza a Brevo: Zoho gestiona el correo corporativo y Brevo entrega los mensajes transaccionales de la aplicación.

La VPS alojaría API, SPA y almacenamiento privado de archivos. PostgreSQL migrará desde Supabase a PostgreSQL 17 nativo con respaldo lógico, restauración y verificación. **También hay que copiar el volumen de documentos y proteger las claves de cifrado de datos**: migrar solo la base dejaría PDF y adjuntos inaccesibles. El procedimiento se detalla en [POSTGRESQL_PORTABLE.md](POSTGRESQL_PORTABLE.md). CI de backend y frontend ya existe; CD, staging, secretos, respaldo, reversión y aprobación de producción siguen pendientes.
