# Solicitud de cuatro pasos e historial comercial

## Petición y alcance local

Eliminar todo el paso «Servicio y oferta», separar cotizaciones pagadas del
seguimiento, consultar el PDF emitido y conservar el circuito de comentarios,
recotización y nuevo envío.

Trabajo local sobre `BE@b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
`FE@8df26a2e812575f8c5cd767e0ee2af1941f2cf4c` y los cambios sin publicar.
Se conservan las mejoras previas de la matriz del laboratorio, muestra única,
fechas, colores, documentos, fórmulas y SAE opcional.

## Comportamiento implementado

### Solicitud

1. Facturación.
2. Datos del informe.
3. Muestra.
4. Análisis.

- No se muestran ni se envían `tipoServicio` y `numeroOfertaServicios`.
  El servidor ya no exige tipo de servicio para validar la solicitud.
- No se inventa un tipo por defecto ni una referencia comercial.
- Se mantienen columnas y contrato compatibles. Al editar, omitir los campos
  no borra valores históricos ni las marcas usadas por cargas anteriores.
- El borrador en memoria usa versión 2. Un borrador versión 1 conserva datos
  y adapta sus pasos antiguos: Servicio pasa a Muestra, Muestra a 3 y Análisis a 4.
- Se actualizan el avance, los errores por paso y el diseño del indicador
  a cuatro pasos; se conservan las restricciones de muestra y fechas.

### Cotizaciones

Las rutas muestran las mismas tres pestañas:

- **Generar cotización**.
- **En espera de respuesta o pago**.
- **Finalizadas / Historial**.

`GET /api/v1/procesos` incorpora `bandeja=seguimiento|finalizadas|todas`.
La separación se hace **antes de contar y paginar**, no filtrando veinte
resultados ya descargados. Omitir el parámetro conserva la consulta general
anterior para clientes compatibles.

El pago tiene prioridad sobre «Sin respuesta», una solicitud de recotización
o un borrador posterior. Se consideran finalizados los pagos confirmados y
los expedientes que ya tienen OT o avanzaron a Pagada/EnAnalisis/EnInforme/
Finalizada; esto contempla históricos sin un registro de respuesta del portal.

Para los pagados se elige la cotización vinculada a la OT. Sin ese vínculo,
se usa la última versión efectivamente emitida conservada, no un borrador.
El historial devuelve la referencia del documento de esa versión.

### PDF final

- «Ver PDF final» solicita `/api/v1/cotizaciones/{id}/documento`.
- Se lee el archivo ya conservado mediante la verificación de integridad
  existente. No se genera una vista previa ni se recalculan importes.
- La consulta se muestra en diálogo accesible, con número y versión.
  Cerrar o salir libera la URL local y cancela consultas pendientes.
- Sin archivo conservado se informa su ausencia: no se presenta un PDF
  fabricado hoy como si fuera el que se envió históricamente.
- Se mantienen permisos de consulta documental existentes. El historial no
  ofrece edición, nueva versión, reenvío o rectificación de pago.

### Recotización

- El comentario del cliente se conserva visible en seguimiento y al preparar
  la nueva versión.
- «Revisar cambios y recotizar» propone ese comentario como motivo.
- Crear la versión abre su editor. Los cambios se guardan/revisan y se usa
  **Emitir y enviar cotización**, con el versionamiento y la salida de correo
  existentes; preparar el borrador no emite ni envía automáticamente.
- Un borrador de recotización conserva el comentario de la versión anterior.
  Tras emitir, la nueva versión espera una nueva respuesta del cliente.
- Confirmar pago actualiza la lista de pendientes e indica el traslado a
  Finalizadas / Historial. No se cambian las reglas de autorización del pago.

## Validación comprobada

- Solución Debug y Release: compilan sin advertencias.
- 164 pruebas unitarias BE aprobadas, incluidas solicitud completa sin servicio
  ni oferta y preservación de metadatos históricos.
- 369 pruebas FE aprobadas, incluidas cuatro etapas, adaptación del borrador,
  separación por bandeja, historial sin respuesta, referencia documental,
  cierre del PDF, motivo de recotización y actualización tras pago.
- 60 seleccionadas BE aprobadas: 18 OpenAPI, 8 de clasificación/traducción SQL
  de bandejas y 34 de documentos/plantillas.
- El filtro real de historial y su exclusión se traducen con el proveedor
  PostgreSQL de EF sin conectar a una base. Esto no reemplaza ejecutarlo
  contra PostgreSQL real.
- OpenAPI exportado y cotejado; formato, build FE, control preventivo
  y audit npm producción aprobados (0 vulnerabilidades reportadas).
- Repetidas en Release: 164 unitarias y las 60 seleccionadas aprobadas.
  NuGet, incluidas dependencias transitivas, sin vulnerabilidades reportadas.
- API local reiniciada en Release con worker de correo y semillas apagados.
  Readiness y frontend HTTP 200. OpenAPI local publica `bandeja` y
  `documentoId`. No se ejecutó una emisión ni un envío real.

Se añadieron aserciones PostgreSQL al recorrido HTTP existente: pagado ausente
de seguimiento, presente en finalizadas, selección de la versión vinculada
a OT pese a un borrador posterior y disponibilidad del documento original.
**Compilan, pero no se ejecutaron**: Docker/Testcontainers no está disponible.

## Restricciones y pendientes

- Revisión humana de las tres pestañas y del PDF, y ejecución HTTP PostgreSQL
  con roles, comentarios y concurrencia reales.
- Los históricos que nunca conservaron el PDF comercial requieren aportar
  el archivo original; no se sustituye por una reconstrucción.
- Sin migraciones, borrado de datos históricos, emisión o correo reales,
  navegador automatizado, commit/push ni cambios de Jira.
- La copia FE de planificación sigue el último commit publicado. No se
  modifica manualmente para aparentar publicación de esta entrega local.
- Sin despliegue remoto: **PENDIENTE_DESPLIEGUE**.
