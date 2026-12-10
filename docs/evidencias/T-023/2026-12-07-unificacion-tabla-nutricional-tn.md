# Tabla Nutricional: unificación en el producto existente TN

Solicitud expresa del usuario del 2026-12-07. Se deja de utilizar TAB-NUT y se
usa **TN**, que ya existía en el catálogo a USD 5 sin IVA. **TNFDA no pertenece
a esta unificación y se conserva sin cambios.**

Base BE `b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
FE `8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, más cambios locales conservados.
Sin commit/push ni nuevas migraciones. Jira consultado solo en lectura.

## Inspección y operación

- TN estaba activo, con precio vigente 5 y **sin fórmulas existentes**.
- TAB-NUT tenía una fórmula activa, sin resultados ni OT, utilizada únicamente
  en una línea del borrador de cotización 4474.
- Se creó TN V1: resultado directo, nombre Tabla Nutricional, método
  «Cálculo según Norma INEN 1334-2», unidad vacía, límite vacío y
  `SoloCotizacion=true`.
- Se sustituyó solo la línea comercial TAB-NUT por TN en 4474. Se conservaron
  los IDs y contenido de sus otras doce líneas, orden de productos, cantidades,
  precios, condiciones, número documental y revisión comercial del borrador.
  Se actualizó la fecha de última modificación.
- TAB-NUT y su fórmula se **retiraron del uso activo**, no se borraron
  físicamente: el modelo protege las versiones y su trazabilidad. Ya no
  aparecen como disponibles en el catálogo ni en la selección de fórmulas.
- No se agregó Tabla Nutricional a los otros nueve expedientes: solo se
  sustituye donde ya estaba solicitada. En futuras cotizaciones se utiliza TN.
- La preparación oficial y su endpoint usan TN y no vuelven a crear TAB-NUT.

Primero se ensayó la operación con rollback en PostgreSQL real; después se
guardó. Segunda ejecución persistente idempotente:
**0 fórmulas creadas, 0 retiradas y 0 borradores modificados**.

## Exclusión del laboratorio

La fórmula queda marcada como exclusivamente comercial y esa marca se congela
en la cotización. Como protección adicional, el filtro de creación de OT y de
sincronización de análisis excluye expresamente TN aunque un snapshot legado
careciera de la marca. La API impide crear para TN una fórmula técnica o directa
sin la opción Solo cotización.

Fórmulas selecciona automáticamente resultado directo, método y unidad vacía
para TN, sin ofrecer desmarcarlo como servicio comercial. Los textos de ayuda
aclaran que no existe captura del analista ni resultado.

El mismo predicado usado al construir la OT se comprobó con las líneas reales
del 4474: **13 líneas comerciales → 12 análisis de laboratorio**, ninguno TN.
No se confirmó ningún pago ni se creó una OT de prueba persistente. El informe
final solo recibe los análisis técnicos, no el servicio comercial.

## Conservación y controles

- 4474 conserva subtotal **USD 186,00** y total **USD 213,90**. Su PDF interno
  mantiene dos páginas, una sola Tabla Nutricional y el método indicado.
- Controles antes/después preservan otras líneas, catálogo fuera de TN/TAB-NUT,
  fórmulas ajenas, cotizaciones emitidas, resultados, informes y sus versiones,
  correos y todas las plantillas, incluido el pie corregido del informe.
- Control histórico: **859 filas originales y 40 archivos SHA-256 intactos**.
  Siguen siendo 97 altas de cotización/líneas respecto de la baseline anterior;
  la sustitución no agrega una nueva cotización ni cambia importes.
- Catálogo comprobado después: TN activo con una fórmula activa; TAB-NUT
  retirado con cero fórmulas activas; TNFDA activo, sin alteraciones.
- 130 unitarias backend y 86 pruebas seleccionadas aprobadas. OpenAPI regenerado
  por el cambio de resumen y cotejado posteriormente sin modo de actualización.
  Debug/Release y formato aprobados.
- Frontend: **317 pruebas aprobadas**, build final correcto, control preventivo
  aprobado y audit de producción con 0 vulnerabilidades informadas.
- API Release 5587, frontend 460 y salud vía proxy HTTP 200; preparación anónima
  401. ArchivoLocal, worker de correo y ambas semillas deshabilitados.

No se emitió, autorizó ni envió ningún documento. Sin navegación automatizada.
Se mantienen los pendientes de precio DetSA en 4722, aceptación humana,
adecuación/suite HTTP completa Docker, QA de commits publicados y despliegue
remoto. **PENDIENTE_DESPLIEGUE**.

## Continuidad

Recargar catálogo y Fórmulas; buscar **TN**. En 4474, abrir la cotización vigente:
la fila comercial ya referencia TN y no debe duplicarse. Las evidencias previas
que nombran TAB-NUT describen un estado histórico, no el código vigente.
No volver a ejecutar preparadores privados antiguos que esperaban TAB-NUT o
restauraban la plantilla inicial: estas correcciones posteriores ya están
aplicadas y esos preparadores no son el flujo ordinario del portal.
