# Reemplazo de imágenes institucionales obligatorias

## Comportamiento

Solo las firmas de Informe forman una colección: Agregar firma / Agregar otra firma. Se pueden retirar firmas, conservando al menos una disponible. El sello de Informe es único y utiliza Reemplazar sello institucional; no ofrece Quitar ni una selección entre varios sellos al emitir.

Solicitud y Cotización ofrecen Reemplazar logo del documento, Reemplazar firma institucional y Reemplazar sello institucional. No existe Quitar de esta actualización para estas imágenes. El logo principal de Informe también se reemplaza. El logo SAE continúa siendo opcional, según su decisión anterior.

Cancelar la selección, proporcionar un archivo vacío o inválido, o fallar la carga no borra la imagen anterior. Guardar y activar una plantilla no permite vaciar una imagen fija ya configurada. El servidor comprueba esta regla tanto al crear la versión como al activarla, para que tampoco se pueda activar una versión anterior incompleta. Las configuraciones iniciales de prototipo y el logo predeterminado siguen siendo compatibles.

El reemplazo del sello es transaccional: se guarda un único sello vigente y se retiran los anteriores de futuras emisiones. No se eliminan registros ni archivos. Los informes emitidos mantienen sus identificadores y fuente congelada; la reproducción y el reintento de la emisión original conservan las imágenes anteriores. Los expedientes pendientes utilizan el sello vigente aunque su preferencia provenga del anterior; la firma sigue siendo explícita. Las autorizaciones ya fijadas no se cambian silenciosamente.

No se reescriben informes, imágenes reales ni plantillas actuales como efecto de esta corrección. No se requieren migraciones ni envío de correo.

## Verificación

Se comprueban reemplazo válido/inválido, prohibición de quitar el sello y la última firma, persistencia del PDF histórico después del reemplazo, y rechazo de plantilla vacía en creación y activación. Frontend incluye la preservación de imágenes tras fallo/cancelación y el uso del sello vigente en expedientes pendientes. Compilación Release: cero advertencias y errores; 171 unitarias y 417 pruebas FE aprobadas. Build Angular, seguridad preventiva y auditoría de producción sin vulnerabilidades aprobados. API local y proxy autenticado comprobados; diez expedientes y dos firmas originales sin cambios, con un sello vigente. La suite PostgreSQL completa se ejecuta en GitHub Actions; sus SHA y resultados se registran en Jira al finalizar, sin iniciar Docker local.

**PENDIENTE_DESPLIEGUE**: CI y servicios locales no equivalen a despliegue público ni aceptación manual del laboratorio.

## Publicación comprobada

Par publicado en developer: **BE@a885a7c009459 + FE@6e8749778d92**.

- [CI backend aprobado](https://github.com/JOURT1/Assaylab_Back/actions/runs/48708450488): 171 unitarias y **251 integraciones PostgreSQL**, sin fallos ni omitidas. Compilación Release y formato aprobados.
- [CI frontend aprobado](https://github.com/JOURT1/Assaylab_Front/actions/runs/48708516284): **417 pruebas**, compilación y controles preventivos aprobados.
- Local: 57 pruebas de documentos/contratos, 171 unitarias, 417 FE y compilaciones aprobadas; API actualizada y proxy autenticado correctos. Los diez expedientes y sus dos firmas originales siguen intactos.
- Jira GS-39/41/59 documentado con commits y CI; estados, fechas, sprints y estimaciones sin cambios. Panel actualizado. La reserva se completa y se publica la copia documental.

Los commits posteriores de cierre solo registran esta evidencia y sincronización; sus CI se comprueban por SHA antes de comunicar el cierre. No se emite ni envía ningún informe y no se declara despliegue público.
