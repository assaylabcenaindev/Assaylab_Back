# Selección por sección y reenvío de solicitudes

La primera sección incorpora los análisis que ya estaban marcados. Al quitar una sección se conservan sus análisis. Los registros previos con asignaciones mixtas muestran una pestaña adicional solo si tienen análisis sin agrupar.

La búsqueda consulta PostgreSQL por código o nombre en páginas de 20. Al limpiar el texto, se muestran las selecciones de la sección y el catálogo se puede volver a abrir. La consulta de selecciones recupera sus nombres por ID al cargar registros existentes. La tabla de seguimiento conserva la celda de acciones como parte de la fila.

En Entrega se distingue el estado de la revisión en el portal del estado de su correo. El reenvío conserva el número de revisión, evita duplicar un envío activo y registra la acción en auditoría.

## Comprobación local

El historial de la solicitud 2026-00002 mostraba dos correos fallidos tras tres intentos. Su destinatario no figuraba en la lista SMTP del entorno local. Se actualizó esa lista en .NET User Secrets y se verificó la autenticación contra Brevo. El reenvío de R1 devolvió HTTP 202. Brevo aceptó el nuevo aviso y el correo de activación en el primer intento. Queda por confirmar la recepción en el buzón.

La consulta de los dos análisis seleccionados y la búsqueda por «humedad» respondieron HTTP 200. Se completaron las compilaciones, 223 pruebas frontend, 96 pruebas unitarias backend y 13 verificaciones de contrato y SMTP. Base verificada BE `1aad816` y FE `fa7c2cd` con cambios locales. Revisión visual manual.
