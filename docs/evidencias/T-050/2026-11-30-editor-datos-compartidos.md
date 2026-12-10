# Verificación de datos del informe — cambios locales

## Alcance solicitado

Vista exclusiva para el informe seleccionado, retorno con protección de cambios
sin guardar y distribución en tarjetas de cliente, identificación de muestra,
toma/procedencia, recepción/ejecución, organolépticos y textos. Controles PrimeNG,
texto multilínea autoajustable, estilos adaptables y ayudas de 16 px.
Equivalencias, notas, descargo y comentarios ocupan cada uno una fila completa.
Guardar sigue preparando una nueva versión de revisión, no una emisión.

Los **17 datos** del formato son cliente, dirección, muestra, descripción, lote,
elaboración, vencimiento, fecha/hora de toma, lugar de toma, responsable, muestra
tomada por, recepción, período de ensayo, temperatura, contenido declarado,
contenido encontrado y envase. La fecha de emisión es automática. Las condiciones
ambientales son un encabezado que contiene Temperatura; se retiró la captura
adicional de observaciones en Solicitud, Cotización e Informes. Los valores
legados se conservan sin controles visibles ni borrado de columnas.
Organolépticos, título complementario, textos y anexos no integran ese conteo.

## Datos compartidos

- «Otro (escribir)» disponible también en Parámetros de Muestras. Se conservan
  varias características libres junto a las siete conocidas. Validación de
  vacíos, duplicados, 30 filas y longitudes; eliminación explícita con lista vacía.
- Calendario reutilizable en Solicitud, Cotización e Informes. Distingue día
  exacto, solo mes/año y transcripción documental; no asigna un día a un mes.
  El período permite inicio/fin o conservar texto del original.
- Se añadieron dos columnas JSONB opcionales: características adicionales y
  datos documentales que las fechas operativas DateOnly no pueden representar.
- Guardado sincronizado opcional y compatible con clientes anteriores. El
  editor solicita sincronizar destinatario del informe y muestra única. No
  modifica facturación, nombre interno de la muestra, numeración, análisis,
  resultados ni PDF anteriores.
- Dos huellas controlan snapshot y origen. Un cambio concurrente en la muestra
  impide sobrescribirlo; al reabrir la versión vigente se muestran los datos de
  origen actualizados. Nunca se reemplaza el snapshot de una versión anterior.
- La sincronización exige permiso de trazabilidad, versión vigente en revisión
  y OT cerrada/enviada a informe. Acepta el origen EnInforme y la revisión
  explícita de un proceso finalizado, sin reabrirlo. Un informe
  agregado de varias muestras no se distribuye arbitrariamente a todas: el
  editor informa que hay que revisar sus orígenes individualmente.
- El período documental mensual no se sustituye automáticamente por fechas
  diarias durante la captura de resultados.

## Validación y límites

Par base: BE `b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
FE `8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, más cambios locales sin confirmar.
Release sin advertencias ni errores; 110 unitarias backend, 17 comprobaciones
de contrato/PDF/revisión y 256 frontend aprobadas. Build frontend y control
preventivo de código aprobados; OpenAPI regenerado. Modelo EF consistente con
sus migraciones; formato y diff correctos. Control de integridad previo/posterior
coincidente para muestras, informes, archivos, resultados y campos de resultados.
Se ampliaron las regresiones HTTP de persistencia y de flujo
con huella de origen; requieren Docker/Testcontainers, no disponible, y **no se
presentan como aprobadas**. Sin automatización de navegador; aceptación visual
pendiente del usuario.

**Bloqueo inicial**: la conexión de aplicación no tiene permiso CREATE
sobre el esquema ni pertenece al propietario. El usuario primero eligió ejecutar en Supabase el
[SQL aditivo revisado](2026-11-30-datos-compartidos-migracion.sql).
En ese control previo no estaban presentes las columnas ni migraciones.

## Activación completada con acceso seguro autorizado

Posteriormente el usuario pidió que la operación completa se realizara mediante
una terminal con entrada oculta. La contraseña de PostgreSQL se usó solo en
memoria y en el entorno del proceso hijo; no se guardó en archivos, argumentos,
User Secrets ni logs. Se utilizó el rol propietario ya autorizado, sin cambiar
permisos, cuentas o contraseñas.

Aplicadas y verificadas mediante la conexión ordinaria de aplicación:

- `20261130181938_OtrosParametrosOrganolepticosMuestra`.
- `20261130183228_DatosDocumentalesCompartidosInforme`.

Dos columnas disponibles. Huellas previas/posteriores coincidentes para muestras,
informes, archivos, resultados y sus campos; ningún expediente real fue editado.
El caso 4474 conserva un origen histórico Finalizada y borrador EnRevision: la
verificación explícita admite esa combinación, sin cambiar estados. La regresión
unitaria mantiene bloqueada la edición ordinaria del proceso finalizado.

Comprobaciones HTTP reales autenticadas:

- Los diez editores y sus solicitudes de origen responden correctamente.
- Los diez orígenes de muestra única publican huella y capacidad de sincronización.
- Solicitudes publica listas de otros parámetros y datos documentales.
- Huellas obsoletas de origen y snapshot se rechazan con 409, sin nuevas versiones.
- Identificaciones, versiones y estados de los diez informes se conservan.
- 4474 conserva doce resultados y anexo; 4722 conserva `09/2026` y `09/2028`.
- API, frontend, proxy y panel: HTTP 200.

Durante esta activación no se hizo un guardado positivo sobre los expedientes
históricos para evitar versiones de prueba y cambios no solicitados. Los cambios
documentales posteriores expresamente autorizados se detallan a continuación.
La regresión positiva de persistencia
y flujo HTTP aislados sigue pendiente de Docker; las pruebas unitarias y de
contrato/PDF/revisión sí están aprobadas.

API local en 5800 (5587 reservado por Windows), frontend 460 y panel 461 activos.
Sin commit, push, correo, emisión ni despliegue remoto. `PENDIENTE_DESPLIEGUE`.

## Ajustes posteriores del editor y de la composición PDF

- Nutriente incorpora «Otro (escribir)», nombre libre de hasta 150 caracteres
  y unidad opcional de hasta 20. Usa el contrato existente, conserva el valor
  y porcentaje, y reconoce el nutriente al reabrir el anexo. El identificador
  técnico de la opción no se serializa. Se conserva el límite de once filas.
- Retirado «Notas del anexo» de la interfaz. Sus valores históricos siguen
  cargándose y enviándose sin borrarlos; los textos principales del informe
  permanecen en filas completas.
- El cierre ya no crea una página obligatoria. Notas, descargo, comentarios y
  responsable continúan tras los resultados con espaciado uniforme. Las celdas
  de cada resultado no se fragmentan; responsable, firma y sello se agrupan.
  Cada cabecera de grupo se mantiene unida a su primera fila de resultado,
  evitando títulos aislados al pie de página. Los anexos conservan su separación
  documental.
- La procedencia «Carga operativa histórica …» se excluye de las observaciones
  públicas al construir un snapshot nuevo y al renderizar. No se modifican
  las observaciones fuente, las observaciones analíticas reales ni el historial.
  Composición continua v6; el marcador
  `4474-2026-11-30-flujo-continuo-v7` añade la unión de cabecera y primera fila.
- Frontend: 258 pruebas aprobadas, compilación y control preventivo correctos;
  auditoría de dependencias de producción sin vulnerabilidades.
- Backend: Release sin errores ni advertencias, 110 unitarias y 27 pruebas
  de contrato/PDF/revisión aprobadas; formato correcto. Dependencias directas
  y transitivas sin vulnerabilidades conocidas en las fuentes consultadas.
- PDF sintéticos: uno y dos resultados con textos y firma caben en una página;
  cuarenta resultados, observación larga y notas extensas fluyen sin perder
  filas ni texto. Vitamina C y las observaciones analíticas reales aparecen;
  la procedencia administrativa no se imprime.

Las pruebas HTTP aisladas que necesitan PostgreSQL/Testcontainers siguen
pendientes de Docker; no se presentan como ejecutadas. La revisión de los PDF
usa extracción de texto, geometría de celdas/imágenes y renderizado privado,
sin automatizar el navegador ni sustituir la aceptación humana del laboratorio.

## Renovación autorizada de los nueve borradores históricos

La operación posterior sí crea versiones y PDF nuevos: ocho casos pasan de v2
a v3; 4486 pasa por v3 y termina en v4 por el ajuste adicional de cabecera
microbiológica. Son **diez versiones nuevas para nueve casos**, no expedientes
nuevos. Todas las versiones intermedias y anteriores se conservan.
El 4474 sigue en v2 sin cambios.

Cada guardado utilizó el snapshot almacenado y la huella vigente consultada
por API, con `SincronizarOrigen=false`. No se copiaron datos enriquecidos desde
el editor ni se modificó el origen. La comparación de los snapshots permite
únicamente el marcador de formato y la retirada pública de las 77 observaciones
administrativas; las 77 filas, valores, unidades, métodos, referencias, cuatro
anexos, organolépticos y textos restantes permanecen iguales.

Páginas comprobadas mediante descarga real; los totales incluyen los anexos:

| Informe | Vista previa almacenada: antes → después | Vista final con firma/sello: antes → después |
|---|---:|---:|
| 4463-02-FQ2M2 | 2 → 2 | 2 → 2 |
| 4471-00-FQ1 | 4 → 3 | 4 → 3 |
| 4476-00-FQ2 | 4 → 3 | 4 → 3 |
| 4479-00-FQ1M1 | 3 → 2 | 3 → 2 |
| 4485-00-FQ1 | 2 → 1 | 2 → 1 |
| 4486-00-FQ1M1 | 3 → 2 | 3 → 2 |
| 4491-00-FQ1M1-S01 | 4 → 3 | 4 → 3 |
| 4706-00-FQ1M1 | 4 → 3 | 4 → 3 |
| 4722-00-FQ1M1 | 3 → 1 | 3 → 2 |
| **Total** | **29 → 20** | **29 → 21** |

La vista interna del 4722 ya no tiene una página casi vacía de continuación;
la vista con imágenes mantiene dos páginas por el espacio real del cierre y
del bloque de firma/sello. El 4485 incorpora la firma en su única página.
No se achicaron las fuentes para forzar el contenido en una hoja.

Controles finales:

- Los 18 PDF vigentes descargados (nueve internos y nueve con firma/sello)
  no contienen «Carga operativa histórica» ni su variante sin tilde.
- Las 77 filas completas se cotejaron geométricamente: parámetro, resultado,
  unidad, método y referencia permanecen en la misma fila/página.
- Textos y fechas completos, sin texto fuera de la página; responsable,
  firma y sello juntos. Las cabeceras de grupo acompañan su primera fila.
  El defecto de cabecera aislada del 4486 se reprodujo antes y dejó de ocurrir
  después del ajuste; su v3 y PDF anterior se volvieron a descargar intactos.
- El 4722 conserva `09/2026` y `09/2028`; el 4491 conserva carbohidratos `0,18`.
- **829 filas previas intactas**, comparadas por huella, en clientes, solicitudes,
  muestras, cotizaciones, órdenes, asignaciones, resultados/campos, informes,
  revisiones, archivos/referencias, históricos y correo. Solo se añaden diez
  informes versionados, diez archivos PDF y diez revisiones auditadas.
- Los **30 archivos anteriores** mantienen su SHA-256; los 40 archivos
  actuales también coinciden con sus huellas registradas.
- Diez casos vigentes `EnRevision`, sin autorizar, emitir, crear documentos
  finales ni encolar correo. Origen, facturación y resultados fuente intactos.
- API 5800, frontend 460, proxy y panel 461: HTTP 200. API con proveedor de
  correo local y ambas semillas deshabilitadas.

Los PDF e imágenes reales, snapshots y controles detallados permanecen en el
directorio temporal privado `opencode/pdfqa/flujo-continuo-20261130`; no se
incorporan datos personales ni firmas a este repositorio. El par base y el
alcance exclusivamente local siguen siendo los indicados arriba. Jira se
consultó solo en lectura. Sin commit/push, correo, emisión o despliegue remoto.

## Firma y sello al final de cada anexo — ajuste posterior solicitado

En la vista previa con credenciales, cada anexo conserva el logo de cabecera
y agrega al final su propio bloque «RESPONSABLE», firma y sello. Usa el mismo
componente de cierre del cuerpo principal, manteniendo juntos el rótulo y las
imágenes. Cada anexo sigue comenzando en una página nueva. Si un anexo ocupa
varias páginas, su firma aparece una sola vez, al final, no en cada continuación.
La opción sin logo/firma/sello sigue sin imprimir esos bloques.
El generador aplica la misma composición a futuras emisiones con credenciales;
no se emitió ningún informe para comprobarla.

Verificación:

- Release sin errores/advertencias; 110 unitarias y **29 contrato/PDF/revisión**
  aprobadas; formato correcto. Sin cambios de frontend en este ajuste.
- Seis PDF sintéticos cotejados con dos y tres anexos, con/sin credenciales.
  El caso de tres anexos tiene uno de 80 filas que ocupa tres páginas:
  se conservan sus filas y los tres anexos empiezan en las páginas 2, 3 y 6.
  Con credenciales hay cuatro cierres (cuerpo más tres anexos); sin ellas, cero.
- Diez descargas reales, con/sin credenciales, de los cinco informes vigentes
  con anexo: 4474, 4471, 4476, 4491 y 4706. Logo de cabecera y dos imágenes de
  firma/sello bajo el responsable, después del contenido y antes del pie.
  Geometría y número/ubicación de cierres comprobados; páginas de anexo
  renderizadas privadamente y muestras reales inspeccionadas.
- **859 filas de negocio y 40 archivos conservados íntegramente** respecto al
  control posterior de la renovación anterior. No se crean versiones nuevas:
  cambia la vista previa dinámica con imágenes; los PDF almacenados de revisión
  sin firmas, snapshots y versiones anteriores permanecen intactos.
- Diez casos EnRevision, sin autorizar, emitir ni correo. API reiniciada en 5800,
  con correo local y semillas deshabilitadas. GS-39 consultado solo en lectura.

Controles e imágenes privados en `opencode/pdfqa/firma-cada-anexo-20261130`.
Sin commit/push ni despliegue remoto. Se mantienen las limitaciones de Docker
y la aceptación humana ya indicadas.
