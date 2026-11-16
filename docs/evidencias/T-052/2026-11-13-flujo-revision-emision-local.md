# Revisión, corrección y emisión del informe de resultados

Validación local sobre `BE@1aad8163b20bc63e3702a841318ee288bdbdccf7` y `FE@fa7c2cd1fdf8b958e32dd4330492959264be4e80`, con los cambios de esta entrega en los árboles de trabajo.

## Flujo

- La bandeja ofrece preparar la vista previa y abrirla internamente como acciones distintas. El motivo de anulación se solicita desde un informe final emitido.
- Enviar la vista previa comparte el PDF correspondiente a esa revisión en el portal y encola su correo. Si el cliente deja observaciones, quedan pendientes en la bandeja y la orden conserva su estado.
- El laboratorio puede editar los datos descriptivos en una nueva versión o devolver la orden para corregir los ensayos. Cuando la orden regresa, la bandeja ofrece preparar una nueva versión con sus resultados actualizados. Las revisiones anteriores conservan su historial.
- Administración y Dirección Técnica pueden emitir directamente o después de compartir la vista previa. Pueden previsualizar el formato con o sin logo, firma y sello. Ambos PDF finales incluyen un QR y un código de verificación por página, también en los anexos. El QR consulta la vigencia del documento y permite contrastar su huella SHA-256.

## Verificación local

- Compilaciones de API y frontend correctas. Pasaron 219 pruebas de Angular, 96 del dominio y 26 del generador PDF, contrato OpenAPI, seguimiento del portal y plantillas de correo.
- Se generaron tres páginas por formato con datos de prueba. Se comprobó la lectura del QR y el código visible en las seis páginas finales, incluida la página de anexo. Las tres páginas del borrador conservan su marca y se generan sin QR.
- HTTP 200 en `/informes`, `/health/ready` y ambas páginas de la bandeja con autenticación y Supabase. La orden 2026-00001 aparece **En revisión**. El verificador rechazó un token inválido con HTTP 404.
- La prueba integrada que escribe en PostgreSQL quedó compilada. Su fixture requiere Testcontainers y la entrega local se verificó con consultas de lectura en Supabase. No se emitieron informes ni se enviaron correos de prueba sobre los datos reales.

## Revisión manual

1. En **Informes de resultados → Revisión y emisión**, prepara y abre una vista previa. Usa **Completar datos del informe** para editar la descripción y **Enviar vista previa al cliente** para compartir esa revisión.
2. Desde el portal, envía una observación sobre la vista compartida. En la bandeja elige **Aplicar corrección en el informe** para un dato descriptivo, o **Devolver a Orden de trabajo** para revisar resultados. Si la orden se devuelve, vuelve a enviarla desde Órdenes de trabajo y comprueba **Preparar nueva versión**.
3. Con Dirección Técnica, selecciona **Emitir informe final** y el formato. Abre el PDF en el archivo y compara el código con el que devuelve el verificador.

La URL de verificación local usa `127.0.0.1`. Para abrirla desde un teléfono, `Informes:QrBaseUrl` debe apuntar a una dirección del portal accesible desde ese dispositivo. Configúrala antes de emitir los PDF que se compartirán fuera del equipo.

## Guardado, imágenes y permisos

- PostgreSQL rechazaba el segundo PDF de borrador con el índice único de documento por entidad y categoría. Guardar cambios genera una nueva versión con su propio PDF y conserva el anterior. Guardar los mismos datos devuelve la versión actual. Solo se permite compartir la revisión vigente.
- Administración y Dirección Técnica comparten las imágenes institucionales vigentes. Los adjuntos originales se verificaron por SHA-256 mediante la API privada. Las dos previsualizaciones de la orden 2026-00001 devolvieron HTTP 200 y llevan la marca de revisión interna. Ambos formatos muestran un QR por página que abre el aviso de vista previa. El PDF emitido recibe el QR y el código únicos de verificación.
- Administración tiene acceso integral. Dirección Técnica conserva fórmulas, órdenes, informes y auditoría. Secretaría gestiona solicitudes, cotizaciones, catálogo y precios, consulta órdenes y administra cuentas de clientes y analistas. Administración conserva las altas privilegiadas y la eliminación definitiva. Auditor consulta exclusivamente Auditoría. Analista accede a Órdenes y Cliente a su portal.
- El guardado con los datos vigentes devolvió HTTP 200 y conservó la huella del informe de referencia. La prueba integrada de edición y emisión quedó compilada y su ejecución completa con el fixture de PostgreSQL sigue pendiente. No se alteraron los datos del informe de referencia ni se enviaron correos de prueba.

### QR en la vista previa del formato final

Se descargaron ambas previsualizaciones de la orden 2026-00001 vía API autenticada. Se decodificó el QR en la página del formato sin credenciales y en las dos del formato con credenciales. Se repitió la comprobación con ambos formatos de prueba de tres páginas, incluidos los anexos. La ruta del aviso devolvió HTTP 200. Pasaron 13 pruebas de PDF y OpenAPI y 220 de Angular.
