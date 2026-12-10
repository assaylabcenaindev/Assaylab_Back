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

## Publicación y CI comprobados

Par de aplicación publicado en `developer`: **BE@6caacaf104a87 + FE@947600c884d4**.

- [CI backend aprobado](https://github.com/JOURT1/Assaylab_Back/actions/runs/48649116365): 171 unitarias y **248 integraciones PostgreSQL**, sin fallos ni omitidas; formato y compilación Release aprobados. Incluye la regresión de colecciones, selección, retirada e históricos.
- [CI frontend aprobado](https://github.com/JOURT1/Assaylab_Front/actions/runs/48650225499): **414 pruebas**, compilación y controles de seguridad aprobados. Si la preferencia del expediente fue retirada, se exige elegir otra imagen vigente incluso cuando solo quede una disponible.
- Gobierno del backend aprobado. Contrato OpenAPI actualizado; copia de planificación sincronizada desde un commit del backend.
- Jira GS-39, GS-41 y GS-59 documentados con el par y los enlaces CI; fechas, sprints, estimaciones y estados comprobados sin cambios. Panel local regenerado desde las 76 incidencias.

El cierre documental posterior conserva el mismo código de aplicación y se valida también por sus SHA finales. Los diez expedientes continúan En revisión con la selección preparada; emitir sigue siendo una acción explícita del usuario. **PENDIENTE_DESPLIEGUE** y aceptación manual del laboratorio.
