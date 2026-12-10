# Matriz validada: captura progresiva y expediente compartido

## Fuente y alcance

Fuente: `Validacion Flujo Assaylab  ENTREGADO.docx`, apartado
«Matriz campo por campo para respuesta del laboratorio», 22 campos/agrupaciones.
Se leyeron también las etapas de ejecución, revisión y emisión. El DOCX no
contenía comentarios ni cambios pendientes. No se modifica el documento fuente.

Implementación **local sin publicar**, sobre
`BE@b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
`FE@8df26a2e812575f8c5cd767e0ee2af1941f2cf4c` más los cambios de trabajo.
No es una validación del par publicado ni un despliegue remoto.

## Campo, momento y responsabilidad

Se mantienen permisos institucionales existentes. S = Secretaría/Administración;
T = analista participante autorizado; R = Dirección Técnica/Administración.
La revisión final de datos compartidos corresponde a R; no concede acceso
a precios al analista ni permisos de resultados técnicos a Secretaría.

| Campo de la matriz | Registro / actualización | Responsable y regla |
|---|---|---|
| Fecha de emisión | Al emitir el PDF final | Automática, día de Ecuador UTC−05; R emite. No reutiliza la fecha del borrador. |
| Cliente | Solicitud; verificación en Informe | S, nombre personal o razón social del destinatario; distinto de facturación. |
| Dirección del cliente | Solicitud; verificación en Informe | S; puede diferir de la dirección fiscal. |
| Muestra | Solicitud → Cotización → identificación OT | S/T; opcional al inicio, clasificación vigente compartida. |
| Descripción | Solicitud → Cotización → identificación OT | S/T; datos del cliente/etiqueta, no se fabrica un nombre. |
| Lote / identificación | Solicitud → Cotización → identificación OT | S/T; no es una secuencia automática. |
| Fecha de elaboración | Solicitud → Cotización → identificación OT | S/T; respeta precisión declarada, incluidas fechas mensuales. |
| Fecha de vencimiento | Solicitud → Cotización → identificación OT | S/T; valida coherencia con elaboración. |
| Fecha/hora de toma | Solicitud → Cotización → identificación OT | S/T; según toma del laboratorio o del cliente. |
| Lugar de toma | Solicitud → Cotización → identificación OT | S/T; información declarada. |
| Responsable | Solicitud → Cotización → identificación OT | S/T; responsable de toma, no asignación automática del analista. |
| Muestra tomada por | Solicitud → Cotización → identificación OT | S/T; según procedencia de la toma. |
| Fecha de recepción | Creación de OT al confirmar pago / llegada a bandeja | Automática, independientemente de que alguien tome el trabajo. Consulta en Solicitud/OT; corrección verificada en Informe. |
| Período de ensayo | Primera toma de trabajo → Enviar a informe | Inicio y fin automáticos distintos de emisión; conserva fechas/textos históricos y evita reemplazarlos al repetir una acción. |
| Temperatura | Solo recepción OT; verificación en Informe | S/T; condición térmica al llegar al laboratorio. |
| Contenido declarado | Solo recepción OT; verificación en Informe | S/T; etiqueta/declaración. No se copia de cantidad comercial. |
| Contenido encontrado | Solo recepción OT; verificación en Informe | S/T; observación/peso al recibir la muestra. |
| Tipo de envase | Solo recepción OT; verificación en Informe | S/T; indicaciones/recipiente recibido. |
| Características organolépticas | Parámetros en Solicitud/Cotización; resultados en OT | S selecciona parámetros; T/R registra resultados. Se puede guardar avance, pero no cerrar con parámetros sin resultado. |
| Parámetro y unidad | Catálogo y variante cotizada | Se conserva el flujo existente de variante/método/unidad; no se crean campos duplicados. |
| Resultado | Análisis de OT | Analista que reserva ese análisis, cálculo o valor directo, método/referencia y auditoría existentes. |
| Equivalencias, notas y comentarios | Informe | Se conserva el editor existente; comentarios opcionales. No se trasladan a Solicitud/Cotización. |

## Implementación y límites de edición

- Fuente canónica: `Solicitud.Muestras`. No hay fichas duplicadas por etapa,
  nuevas columnas ni migraciones por esta ampliación.
- OT incorpora «Datos de muestra y recepción», con identificación,
  «Condiciones ambientales de recepción en el laboratorio» (exactamente los
  cuatro campos indicados) y características organolépticas.
- `GET /api/v1/ot/{id}/muestras` devuelve muestra, versión de Solicitud y
  capacidades de edición; no devuelve facturación, precios ni credenciales.
- `PUT /api/v1/ot/{id}/muestras/{seccion}` admite `identificacion`, `recepcion`
  u `organolepticos`. `If-Match` protege la versión de Solicitud, no la de OT.
  Rechaza mezclar secciones, muestras ajenas/repetidas, longitudes excesivas,
  fechas automáticas y edición técnica sin permiso/asignación.
- La escritura de OT participa también en la concurrencia del cierre de la
  orden. Conflictos EF/PostgreSQL de escritura se traducen a 412 sin reintentar
  silenciosamente una ficha obsoleta.
- Solicitud/Cotización no capturan recepción ni resultados organolépticos.
  El servidor protege también la captura inicial y las actualizaciones, no
  solamente los controles de pantalla. Valores técnicos anteriores no pueden
  borrarse desde las pantallas comerciales.
- Las vistas de detalle/bandeja, formulario de resultados, portal y selección
  de cotización consultan descripción vigente antes del nombre interno antiguo.
  Este identificador histórico se conserva por compatibilidad.
- En Informe de una muestra, guardar exige la huella vigente del origen y
  sincroniza aunque se omita el indicador opcional antiguo. Borradores anteriores
  y PDF emitidos permanecen conservados. Cambios posteriores en el origen
  bloquean la emisión de datos desactualizados hasta guardar una revisión.
- La fecha real final se almacena en el mismo snapshot utilizado para el PDF;
  la revisión de emisión conserva ese snapshot final. Reintentar una emisión
  ya confirmada sigue devolviendo su archivo inmutable.
- Cambiar de sección o cerrar confirma descarte de cambios; alternar
  Análisis/Muestra no destruye el editor. No se cierra durante el guardado ni
  se envía a informe con cambios locales pendientes.
- Se conservan calendarios sin escritura, contrato ISO, colores globales,
  muestra única opcional y logo SAE opcional de la plantilla V4.

## Evidencia comprobada

- Build Debug de solución completa: correcto, sin advertencias.
- Build Release de solución completa: correcto, sin advertencias; 162 unitarias
  y las 51 pruebas seleccionadas (34 documentos + 17 OpenAPI) también aprobadas
  en Release.
- 162 pruebas unitarias backend aprobadas; incluyen política por sección,
  protección comercial, fechas automáticas/idempotencia e inmutabilidad final.
- 364 pruebas frontend aprobadas, incluidas captura parcial, campos exclusivos
  de OT, concurrencia, permisos de resultados y conservación del editor.
- 34 pruebas de documentos/plantillas aprobadas.
- 17 pruebas OpenAPI aprobadas; contrato exportado y cotejado, rutas nuevas
  protegidas y respuesta técnica sin facturación.
- Build frontend y control preventivo de seguridad aprobados.
- Dependencias: npm producción y NuGet transitivas sin vulnerabilidades
  reportadas por las fuentes consultadas.
- Verificación de copia de planificación: al día respecto al último commit
  publicado. Los cambios documentales locales no se copian como si estuvieran
  publicados; el sincronizador exige un commit remoto.
- API local reiniciada con Release, worker de correo y semillas apagados.
  Readiness HTTP 200 y las dos rutas nuevas presentes en OpenAPI HTTP 200.
- Frontend local levantado en `http://127.0.0.1:460`, comprobado con HTTP 200.
  Esta comprobación no es aceptación visual ni recorrido integrado.

Se añadieron aserciones HTTP PostgreSQL sobre permisos, recepción/inicio,
escritura parcial, rechazo 412, rechazo de secciones mezcladas y lectura del
origen actualizado. **Compilan, pero su ejecución está pendiente**:
`docker info` confirma que el motor Docker/Testcontainers no está disponible.
Las pruebas OpenAPI sin base de datos no sustituyen esa integración.

## Pendientes y restricciones

- Suite HTTP PostgreSQL nueva/completa; carrera real edición/cierre y recorrido
  Solicitud → Cotización → OT → Informe con dos sesiones.
- Aceptación visual e institucional humana. No se ejecutó navegador automatizado.
- Los expedientes históricos de varias muestras no se redistribuyen
  automáticamente: Informe rechaza correcciones compartidas ambiguas, aunque
  permite complementos propios. La pantalla inicial histórica que conserva la
  primera muestra sigue requiriendo una decisión específica.
- DetSA `4722-00-FQ1M1` sin precio vigente continúa siendo bloqueo independiente.
- Sin emisión, envíos de correo, migraciones, cambios masivos, commit/push
  ni cambios de Jira. Reserva de escritor solo local por la restricción vigente.
- Sin destino remoto autorizado: **PENDIENTE_DESPLIEGUE**.
