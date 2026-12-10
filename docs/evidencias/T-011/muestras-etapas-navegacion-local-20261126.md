# Muestras por etapa y regreso desde detalles — entrega local

Estado: cambios locales sobre BE `b27034f382ad4aa03cfeb3053b20619f6305dfc4`
y FE `8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`. Sin commit, push, cambios
en Jira ni despliegue remoto por instrucción expresa. `PENDIENTE_DESPLIEGUE`.

## Análisis previo de los diez formatos

Se revisó el texto de los diez originales locales. Su capa de texto contiene
errores OCR: no se transcribieron fechas, cifras ni resultados a la base.
Las diferencias funcionales confirmadas por los formatos y la revisión previa
de sus imágenes son:

| Informe | Diferencia relevante para el formulario |
|---|---|
| 4463 | Estabilidad; no equivale necesariamente a un anexo nutricional |
| 4471 | Producto lácteo, recepción refrigerada y anexo nutricional |
| 4474 | Cuatro unidades de 100 g recibidas; presentación nutricional de 450 g |
| 4476 | Cantidad recibida y presentación nutricional de 1000 g son distintas |
| 4479 | Organolépticos distintos de otros informes; no exigir un conjunto uniforme |
| 4485 | Elaboración, vencimiento y declaración no constan; sí hay recepción y encontrado |
| 4486 | Declaración no consta aunque hay cantidad encontrada |
| 4491 | Bebida y suplemento del informe con anexo: no confundir cantidad enviada y envase comercial |
| 4706 | Vencimiento/declaración no constan; recepción registra condición térmica específica |
| 4722 | Sí hay fecha/hora, lugar y responsable de toma; fechas del producto con precisión mensual |

No deben inventarse fechas para llenar un control `date`. Una fecha solo mensual
puede conservarse como texto en los datos finales del informe. Los datos de toma
y los campos declarados pueden no constar. Los resultados analíticos no son
descriptivos de la muestra ni datos comerciales.

## Matriz de reglas

| Etapa | Necesario | Qué puede esperar |
|---|---|---|
| Solicitud | Identificación del producto, matriz/familia, cantidad prevista, conservación y análisis por muestra; datos mínimos de cliente/destinatario/servicio/entrega conservados | Descripción ampliada, lote, fechas, toma, envase y declaración; recepción, ensayos y planificación nutricional |
| Cotización | Ningún descriptivo adicional bloquea la cotización | Captura opcional de descriptivos y datos reales de recepción/ejecución, con permiso de trazabilidad |
| Informe en revisión | Se permite guardar incompleto | Lista explícita de pendientes para terminar |
| Autorizar o emitir | Cliente, dirección, muestra, descripción, recepción, quién tomó la muestra, período de ensayo, temperatura/condición térmica, encontrado y envase | Lote, fechas del producto/toma, declaración y organolépticos no son universales; anexos según servicio y revisión técnica |

No se convierte la cantidad prevista en contenido declarado ni el empaque
comercial en envase físico confirmado. La descripción
puede partir del nombre inicial. La tabla nutricional es un anexo del informe:
sus cantidades/presentaciones no se deducen de las muestras recibidas.

La comprobación final opera sobre el **snapshot del informe**, tanto al autorizar
como al emitir, incluyendo la emisión sin firma/sello. No reescribe documentos
emitidos ni vuelve a validar descargas o reintentos idempotentes ya finalizados.
Guardar complementos conserva su contrato de versiones y huella de concurrencia.

## Implementación

- Solicitud: cuatro mínimos de muestra coherentes en dominio e interfaz; retiro
  de requisitos prematuros de datos nutricionales. Ayudas y nombres por finalidad.
  Sin responsable de toma predeterminado ficticio.
- Cotización: editor opcional por muestra con permiso
  `MUESTRA_TRAZABILIDAD_EDITAR`. Recupera la solicitud vigente al abrir: la creación
  de la cotización puede haber cambiado su versión desde el listado.
- La ruta existente de trazabilidad acepta además descripción, lote, fechas del
  producto y toma, procedencia y declaración. No acepta cambio de nombre inicial,
  matriz, cantidad comercial, análisis ni precios. Campos omitidos se preservan.
- Ediciones de muestra marcan también la raíz del agregado para renovar su ETag.
  Versiones obsoletas o concurrencia en `SaveChanges` reciben 412. Se mantienen
  autorización, estados editables y auditoría existentes.
- Informe: faltantes visibles y guardia equivalente en servidor. Los datos
  desconocidos declarados no se exigen como fechas ficticias.
- Solicitud: botón de regreso al listado de origen, conserva formulario en
  memoria y filtros/página. Abrir otro registro sucio requiere confirmación.
  Se cancelan lecturas de detalle al regresar/cambiar de pestaña.
- Cotización: regreso visible al listado; confirmación si hay cambios comerciales
  o de muestra. No cierra durante guardado.
- Informes: cerrar editor, cambiar vista o abrir emisión pide confirmación si
  hay cambios; bloqueado mientras procesa.
- Órdenes: cierre visible al pie y Escape sin operación de escritura en curso.
  Conserva cancelación de lecturas ya existente.
- Auditoría: conserva X, pie y backdrop; agrega Escape. No cambia filtros.
- Contrato OpenAPI regenerado con los campos opcionales, sin migración de esquema.

## Validación y límites

- Backend Release: compilación sin errores ni advertencias.
- Formato de archivos C# cambiados: verificación aprobada.
- Unitarias backend: 100 aprobadas.
- Contrato OpenAPI, PDF e identificación de faltantes finales: 15 aprobadas.
- Frontend: build aprobado; 232 pruebas aprobadas, incluidas siete nuevas de
  mínimos, regreso, protección de cambios, permiso y concurrencia.
- Control preventivo de seguridad aprobado; auditoría npm de producción sin
  vulnerabilidades.
- Se agregaron escenarios HTTP de rechazo de emisión incompleta y renovación
  de ETag del agregado. **No ejecutados con PostgreSQL**: Docker no tiene daemon
  disponible en este equipo. No usar los datos reales como fixture alternativo.
- No se hizo revisión visual automatizada ni aceptación del laboratorio.
- No se modificaron resultados, fórmulas, snapshots o documentos reales.
- API y proxy `/health/ready`: `Healthy`; frontend `/login`: HTTP 200.
  API y servidor Angular quedaron activos con la compilación local.
- La copia frontend de planificación sigue apuntando al último commit publicado:
  el sincronizador copia por SHA y no publica los cambios locales del backend.

La entrega no está aprobada para publicación hasta completar las pruebas
PostgreSQL aisladas y la revisión humana del flujo.

## Ajuste posterior — nombres iguales al informe y ayuda contextual

Por observación del usuario sobre el 4474, la nomenclatura visible ahora comparte
un catálogo frontend entre Solicitud, captura de Cotización e Informes:
MUESTRA, DESCRIPCIÓN, Lote / Identificación, FECHA DE ELABORACIÓN,
FECHA DE VENCIMIENTO, FECHA/HORA DE TOMA DE MUESTRA, LUGAR DE TOMA DE MUESTRA,
RESPONSABLE, MUESTRA TOMADA POR, FECHA DE RECEPCIÓN,
PERÍODO DE REALIZACIÓN DE ENSAYO, TEMPERATURA, condiciones ambientales,
CONTENIDO DECLARADO, CONTENIDO ENCONTRADO y TIPO DE ENVASE.
RESPONSABLE se captura donde ya existe: el editor final; no se inventa un campo
de dominio ni se confunde con el firmante.

Cada etiqueta compartida ofrece `?`, explicación al pasar el cursor y al enfocarla
con teclado, además de texto accesible. Se aclara que FECHA DE EMISIÓN DEL INFORME
se asigna al emitir. Los datos que no son casillas del PDF se distinguen como
planificación, no se hacen pasar por contenido verificado.

En Solicitud se presenta primero MUESTRA (familia/matriz) y después DESCRIPCIÓN
(producto/nombre). El nombre interno mantiene su contrato; sirve también como
descripción del PDF si no existe una descripción ampliada. La alternativa existente
queda en un desplegable explícito y una guía reactiva muestra cuál prevalece.
No se duplican campos obligatorios ni se sobreescriben descripciones existentes.
La guía no es un documento emitido y no deduce la declaración de la cantidad.

Pruebas adicionales: equivalencia de etiquetas, ayuda accesible y guía reactiva.
Suite frontend ampliada: 235 pruebas aprobadas en la ejecución de esta iteración.
Sin commit ni push; continúa pendiente la revisión visual humana.

## Ajuste de ayudas que se cortaban — 2026-11-26

Se retira `title` del disparador compartido: el navegador ya no crea una segunda
ayuda nativa con el mismo texto. Solo se muestra el cuadro personalizado, que
conserva la descripción accesible para teclado/lector de pantalla.

El cuadro se posiciona respecto de la ventana y se limita al área visible del
contenido de la app, sin invadir el menú lateral. Cambia de lado horizontalmente
y se coloca arriba cuando no cabe debajo. Su ancho/alto se adaptan al espacio
disponible; se cierra con Escape, al salir, desplazar o redimensionar.
Se permite encoger el contenido flex principal y las celdas del formulario
para evitar el desbordamiento horizontal por textos largos.

Pruebas añadidas: ausencia de tooltip nativo, un único cuadro al enfocar,
cierre y cálculo de límites junto al menú y bordes derecho/inferior.
Verificación de esta corrección en curso; no se afirma revisión visual.

## Editor de organolépticos unificado por filas

Se reutiliza un único editor para Solicitud, Cotización e Informes, siguiendo
el formato solicitado: PARÁMETROS / RESULTADO, Añadir característica y Quitar.
Las filas se adaptan a pantallas estrechas y utilizan la ayuda compartida.
No se crean siete filas vacías ni se exige reportar características no observadas.
Los resultados particulares se conservan y se editan con Otro (escribir).

Compatibilidad explícita:

- Solicitud/Cotización conservan el contrato existente de siete propiedades
  (color, olor, sabor, textura, aspecto, estado, apariencia). Los parámetros
  adicionales se ofrecen en Informes, donde el contrato ya admite filas libres.
  La interfaz indica esta diferencia; no ofrece datos que luego descartaría.
- En Informes se conservan los parámetros/resultados libres ya guardados,
  hasta treinta filas, sin convertirlos en opciones desconocidas vacías.
- Se detectan filas incompletas o parámetros repetidos. Los controles respetan
  la deshabilitación/solo lectura y los cambios participan en el formulario.
- Quitar una característica previamente guardada envía una cadena vacía
  explícita: el servidor puede borrarla. No se convierte en campo omitido,
  porque eso preservaría involuntariamente el valor anterior.
- Cotización incluye la misma captura opcional y mantiene permiso, ETag y
  carga de la versión vigente implementados en esta entrega local.

Sin migración ni modificación del contrato backend por este ajuste.
Se agregaron seis pruebas del editor: carga compatible, borrado explícito,
resultado libre, validación de filas, parámetros libres finales y solo lectura.
Compilación y suite ampliada lanzadas en segundo plano; pendientes de confirmar.
