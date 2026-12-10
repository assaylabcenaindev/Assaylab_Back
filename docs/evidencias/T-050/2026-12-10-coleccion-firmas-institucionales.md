# Firmas y sellos institucionales seleccionables

## Cambio solicitado

La carga de una imagen de Informe retiraba automáticamente todas las anteriores. Ahora **Agregar** conserva las existentes y **Quitar** las retira únicamente del catálogo de futuras emisiones. Informe de resultados administra colecciones independientes de firmas y sellos; Solicitud y Cotización conservan una sola firma y un solo sello en sus respectivas plantillas.

Al emitir con logo, firma y sello se muestran las fotografías disponibles, se elige una firma y un sello y se utiliza la misma selección en la vista previa y la emisión. Se exige selección explícita cuando existe más de una alternativa; no se elige silenciosamente la última cargada. Las claves de idempotencia distinguen las imágenes seleccionadas. Las autorizaciones registradas conservan su selección; una imagen retirada impide nuevas emisiones que intenten utilizarla.

## Persistencia e históricos

- Se reutilizan los registros de imágenes y sus huellas. La migración `ColeccionesCredencialesInstitucionales` elimina la unicidad de imagen activa por usuario en ambas colecciones; fue aplicada a la base configurada.
- Quitar no elimina el registro ni el archivo. Firma y sello registrados solo pueden cambiar su disponibilidad; sus bytes, propietario y hash permanecen inmutables.
- El informe emitido conserva los identificadores seleccionados y la fuente documental congelada con las imágenes. Una retirada posterior no cambia el PDF, su hash ni la reproducción de la versión emitida. Un reintento idempotente devuelve esa misma emisión; no permite sustituirle otra firma.
- Las preferencias del expediente se conservan en el snapshot y se trasladan a las siguientes revisiones. El autorizador real queda registrado aparte de la imagen institucional elegida. Se mantienen los permisos de autorización/firma y el control de acceso a imágenes.

## Diez expedientes preparados

Con las dos imágenes aportadas por el usuario, nueve expedientes quedan con la firma principal y **4706-00-FQ1M1** con la firma excepcional. Se conserva el sello institucional existente. Las fotografías reales y sus copias privadas no se incluyen en Git.

Se generó una revisión nueva por expediente y se dejaron los diez **En revisión**: no se autorizaron, emitieron ni enviaron informes como efecto de esta preparación. Se cotejaron las imágenes incrustadas de los diez PDF de formato final con los PNG originales (nueve + uno), y se revisaron visualmente ambas composiciones de firma/sello. Las **61 versiones previas y 100 documentos anteriores** conservan sus datos, referencias y huellas. Las tres plantillas activas no cambiaron de contenido. La bandeja de correo no recibió mensajes nuevos.

## Validación antes de publicar

Compilación Release sin advertencias ni errores; 171 unitarias y 39 pruebas de documentos aprobadas. Frontend: compilación de producción, seguridad preventiva, auditoría de producción y **414 pruebas** aprobadas. Se incorporó una regresión HTTP/PostgreSQL que comprueba agregar dos firmas y dos sellos, elección explícita, retiro, persistencia del PDF anterior, reintento y rechazo de reutilización. La suite PostgreSQL completa se ejecuta en CI sobre el commit publicado; no se inicia Docker en el equipo para esta comprobación.

La evidencia de CI y los SHA publicados se registran en Jira y en el cierre de entrega. **PENDIENTE_DESPLIEGUE**: la comprobación operativa del proyecto y de la API corresponde al entorno local; no constituye despliegue público ni aceptación manual del laboratorio.
