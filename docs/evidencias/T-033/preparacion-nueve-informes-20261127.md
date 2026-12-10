# Preparación de nueve informes y variantes — solo local

Base de trabajo: BE `b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
FE `8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, con cambios locales anteriores
preservados. Sin commit, push, cambio de Jira ni despliegue remoto.

## Servicios

Se iniciaron API, Angular y panel local. Se comprobaron API `/health/ready`:
`Healthy`; frontend `/login`: HTTP 200; panel: HTTP 200.

## Fuentes: bloqueo inicial resuelto

El ZIP contiene diez PDF, diez XLS y un XLSX de sodio. La clave facilitada
protege las hojas y se comprobó en los diez XLS. La apertura usa el cifrado
predeterminado público de Excel; no hubo fuerza bruta ni cambios de originales.
Se extrajeron valores, tipos de celda y fórmulas BIFF a un directorio privado,
fuera de Git. Un error de celda se conserva como error, nunca como medición.
Los diez PDF cotejados visualmente coinciden por SHA-256 con el ZIP actual.

Se transcribieron los nueve casos pendientes y cuatro anexos nutricionales.
El 4474 existente queda fuera del ejecutor. Datos administrativos, manifiestos,
mediciones y originales permanecen fuera de los repositorios.

El usuario eligió **PDF final** ante diferencias. Ejemplos comprobados:

| Caso | Diferencia / decisión |
|---|---|
| 4476 | Encabezado PDF FQ2 frente a nombre de archivo/XLS FQ1; humedad PDF 4,38 frente a XLS 7,739967…; conservar resultados documentales del PDF |
| 4486 | Humedad PDF 14,2 frente a XLS 14,147672…; cenizas PDF 0,70 frente a XLS 0,671430… |
| 4706 | Carbohidratos PDF 3,34 frente a XLS 3,449264…; conservar PDF |
| 4722 | Fabricación y vencimiento solo por mes; no inventar días |

Sodio usa las entradas originales de NaCl 0,2 y 1,49 de las hojas identificadas
del XLSX. No se despejaron fórmulas para inventar mediciones.

## Flujo y límites autorizados

El usuario aclaró que la solicitud y cotización ya fueron aceptadas fuera del
sistema. Se registra **aceptación previa confirmada por el responsable de la
carga**, con actor real y fuente; no una sesión o decisión actual del portal.
Identificaciones generadas: `IdentificacionSimulada=true`; correos generados
no verificados, sin mensajes. API temporal con proveedor `ArchivoLocal`, sin
modificar User Secrets SMTP. Semillas automáticas deshabilitadas en ese proceso.

Preparador transaccional: fuente y huella obligatorias, análisis activos,
marca idempotente por PDF, bloqueo por fuente y numeración transaccional común.
Crea OT pendiente, documento técnico de cotización de importe desconocido
representado por cero y habilitación técnica de pago; no acredita cobro nuevo.
Conserva secciones y orden de parámetros. Las capturas posteriores corresponden
a las sesiones de los dos analistas, alternadas. Conserva el fin de ensayo
documentado en lugar de reemplazarlo por la fecha de carga.

Resultado solicitado: **EnRevision**, sin autorización ni emisión final. No se
borran auditorías, variantes usadas, documentos ni resultados anteriores.
Se guardó privadamente un control de huellas de todos los documentos y
resultados preexistentes y una referencia del snapshot/orden del 4474.

## Variantes y verificaciones de software

Tarjetas con nombre impreso, unidad, tipo de captura, expresión, precisión y
cantidad de entradas/dependencias. Ventana de trazabilidad con cantidades y
páginas de órdenes (incluidas las que todavía no tienen informe) y versiones
de informe. Consulta basada en la versión fijada en cada resultado, sin alterar
snapshots. Captura directa permite campos cualitativos y perfiles de varias filas.

El control de captura detuvo el 4491 antes de completar carbohidratos: el
servidor obtenía 0,19 al reutilizar dependencias redondeadas, frente a 0,18 en
las fuentes. Se conserva por separado la precisión de trabajo de 12 decimales
y la salida publicada de cada fórmula; el encadenamiento usa la primera.
La regresión específica pasa y el expediente se completó con 0,18. No se
recalcularon ni sobrescribieron resultados completados o snapshots anteriores.

Compilación Release: cero errores/advertencias. 102 pruebas unitarias backend
y 246 frontend aprobadas. Build frontend final sin advertencia de presupuesto;
control preventivo y auditoría de dependencias de producción: sin hallazgos.
OpenAPI regenerado por su prueba de contrato; 16 pruebas explícitas de
contrato/PDF/revisión aprobadas. En la ejecución amplia hubo
69 comprobaciones aprobadas y 45 bloqueadas al inicializar Docker/Testcontainers.
Estas últimas **no se presentan como aprobadas**; la nueva regresión HTTP
PostgreSQL aislada queda pendiente de infraestructura. Revisión visual del usuario,
sin automatización de navegador. Sin commit, push ni cambios de estado en Jira.
GS-64 y GS-39 se consultaron en modo lectura. `PENDIENTE_DESPLIEGUE`.

## Estado operativo

Carga y verificación completadas: **diez casos vigentes EnRevision**, ninguno
autorizado ni emitido. Los nueve nuevos expedientes conservan 77 filas y cuatro
anexos nutricionales mediante 74 análisis (el perfil lipídico despliega cuatro
filas). Se utilizaron 63 variantes nuevas: 24 capturas calculadas y 50
documentales, distribuidas 37/37 entre los dos analistas.

| Caso | Filas | Anexos | Estado vigente |
|---|---:|---:|---|
| 4463 | 3 | 0 | EnRevision |
| 4471 | 13 | 1 | EnRevision |
| 4476 | 10 | 1 | EnRevision |
| 4479 | 6 | 0 | EnRevision |
| 4485 | 2 | 0 | EnRevision |
| 4486 | 11 | 0 | EnRevision |
| 4491 | 12 | 1 | EnRevision |
| 4706 | 14 | 1 | EnRevision |
| 4722 | 6 | 0 | EnRevision |

Comprobaciones finales:

- Preparación repetida por fuente devuelve la misma solicitud/orden.
- Las nueve aceptaciones previas tienen actor real con rol `SECRETARIA`.
  Cero decisiones de portal y cero mensajes a los correos generados.
- Nueve identificaciones operativas marcadas como simuladas.
- Cada fila coincide en nombre, resultado, unidad, método, referencia y sección;
  también se cotejaron descriptores, organolépticos, periodos y anexos.
- CompletadoPor y mediciones verificadas mediante los formularios autenticados.
- La consulta de usos incluye las órdenes y versiones de informe correspondientes.
- Los nueve originales descargados conservan su SHA-256. Los borradores PDF
  contienen todos los parámetros, los anexos y la marca de revisión; sin texto
  fuera de los límites de página. Inspección del PDF 4463: tabla y notas legibles.
- Integridad anterior comprobada: dos archivos, un informe, doce resultados y
  53 campos previos mantienen sus huellas. Snapshot y bandeja del 4474 idénticos.
- El 4722 conserva `09/2026` y `09/2028` sin inventar día. Su hora documental
  12:20 pm se representa como 17:20 UTC para almacenamiento, interpretando la
  zona de Ecuador continental; el texto original permanece en el informe.
- Las fechas de emisión de los originales se conservan en sus fuentes; los
  nuevos documentos son borradores actuales, no una nueva emisión retroactiva.
- API ready, frontend `/login` y panel local: HTTP 200.

Permisos reales comprobados: analista rechazado al preparar carga (403),
Secretaría sin confirmación previa rechazada (422), fuentes reservadas a
Administración (403 para Secretaría), página inválida de usos rechazada (400).
No se eliminaron variantes ni auditoría. Código y documentación permanecen
**solo locales**, sin commit/push, CI remoto ni despliegue.

## Corrección posterior autorizada: identificación del 4474

Tras el control de conservación anterior, el usuario pidió identificar el
informe como **4474-00-FQ1** en lugar de `2026-00001`. Se habilitó el campo
opcional `NumeroInforme` en los complementos versionados, con validación;
omitirlo conserva el valor existente. Se conserva también al volver de análisis.

Cambio aplicado como Administración mediante la API: versión 2 `EnRevision`,
con PDF nuevo y revisión auditada que identifica el número anterior y el nuevo.
La versión 1 sigue intacta. Comparación completa del contenido: **únicamente
cambió `numeroInforme`**; doce resultados, un anexo, datos descriptivos,
fecha y organolépticos idénticos. OT interna `2026-00001` sin renumerar.
Las otras nueve tarjetas no cambiaron; siguen diez casos vigentes en revisión,
ninguno autorizado ni emitido.

Huellas previas conservadas: 29 archivos, 19 versiones de informe, 86 resultados
y 313 campos. Solo se añadieron un informe y un archivo. PDF de revisión
comprobado con `4474-00-FQ1` y sin la identificación anterior.
HTTP real: cinco identificaciones inválidas rechazadas (400), snapshot obsoleto
y edición de versión anterior rechazados (409); guardar sin número mantiene la
identificación y no crea otra versión.

Release sin errores/advertencias; formato correcto; 102 unitarias y 16 pruebas
de contrato/PDF/revisión aprobadas. OpenAPI regenerado y regresión de flujo HTTP
ampliada, **esta última pendiente de Docker**, no presentada como aprobada.
Validación local sobre BE `b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
FE `8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, con cambios sin confirmar.
Sin cambios frontend, emisión, correo, commit ni push. `PENDIENTE_DESPLIEGUE`.
