# Entregas

## Ajuste del acceso compartido — 2027-01-02

Se retira la explicación extensa de primera solicitud/cotización del login y
queda «Ingresa con tu correo y contraseña», válido para clientes y
administrativos. FE@0fa86229a0a80820cb46eda1383a696fe813d108 aprobado por 427 pruebas,
CI/despliegue developer y HTTP en staging; promovido a main por autorización
vigente. La verificación final de producción se conserva en Jira y el TXT de
entrega, por SHA y workflow, sin anticiparla. Sin cambios de API, datos o esquema.
[Evidencia](../evidencias/T-053/2027-01-02-login-compacto.md).

## Despliegue de marca, acceso y auditoría — 2027-01-02

Par funcional BE@db65a4c7250fea97c275417065b20e7bd656b45c + FE@77ae764013cf7c2891a9a3c6dc1ef666f5416085 desplegado y
verificado: developer y CI/staging primero; main y CI/producción después, por
autorización del usuario. Salud HTTPS, marca/metadatos, reenvío de acceso de
cuenta activa e historial/auditoría comprobados. Staging: recorrido de 45
solicitudes, resultado 1.08 g/100 g, vista previa sin logos y cuatro envíos SMTP.
Producción conserva su base independiente; ambas mantienen 54 migraciones.
Sin nuevas ramas ni migraciones. Se libera la reserva al cerrar la entrega
funcional; este cierre documental no altera la aplicación. UAT/compatibilidad,
aceptación institucional y QR físico siguen diferenciados.
[Evidencia](../evidencias/T-053/2026-12-31-marca-acceso-auditoria.md).

## Marca institucional y primer acceso — 2026-12-31

Candidata integrada desde BE@431c478572e566a2e82a8f4f046729a3b767c353 y
FE@7a76cb68963ec4c3a4c5a6672680f00f809f2897: 172 unitarias, 261 integraciones
PostgreSQL, 427 FE, 15 casos HTTP de metadatos y 55 comprobaciones previas de
auditoría en VPS aprobados. Incluye reenvío de acceso transaccional sin modificar
la cotización y vista previa sin logos. Sin migraciones ni nuevas ramas.
Publicación y CI/CD pendientes de comprobar por sus SHA exactos.
[Detalle y límites](../evidencias/T-053/2026-12-31-marca-acceso-auditoria.md).

## Staging: regresión, reversión y política de dos ramas — 2026-12-17

BE@c07aed3af931 + FE@888e9a1092d2: CI/CD aprobado, 171 unitarias, 256 integraciones PostgreSQL, 417 FE, 62 peticiones HTTPS de extremo a extremo y QR automático con hash coincidente. Reversión real a imágenes previas y regreso, esquema y datos conservados, sin cambiar contenedores de producción. [Evidencia T-055e](../evidencias/T-055e/2026-12-17-regresion-reversion.md). Las etiquetas de candidata se verifican sobre los extremos finales que aprueben sus propios workflows.

Por confirmación expresa del usuario se conservan solo developer/staging y main/producción. Se retiran siete ramas de Dependabot y sus PR sin integrar cambios de dependencias no probados; sus referencias quedan recuperables. Límites automáticos a cero, hooks de ramas y auditorías semanales sin escritura remota.

## Aislamiento HTTP y paquete documental — 2026-12-17

T-006a: bootstrap/configuración de pruebas independientes del perfil personal y repetición adversa en CI. Local: Release correcto, 171 unitarias y 256 integraciones aprobadas por perfil limpio/adverso. [Evidencia](../evidencias/T-006a/2026-12-17-aislamiento-http.md).

T-054: alcance, manual por rol, técnico y arquitectura, más insumos Capstone sin editar el documento Word. T-055e: guion de reversión con validación de SHA/esquema, bloqueo y respaldo; comprobación real y candidata se registran al ejecutarse. La publicación remota aún debe validar su propio SHA.

## Plantillas institucionales base en staging y producción — 2026-12-16

Staging y producción no tenían plantillas: la única semilla corría solo en desarrollo. Nueva semilla de plantillas institucionales en todos los entornos; crea la plantilla de un tipo solo si no hay una activa y nunca reemplaza versiones configuradas. Sin migrar datos de Supabase; logo, firma y sello se cargan desde Plantillas institucionales. Verificado que Solicitud, Cotización, Orden de trabajo e Informe se reconstruyen desde la base (origen + SHA-256) sin conservar el PDF. Local: formato correcto, 171 unitarias y 254 integraciones PostgreSQL aprobadas. **PENDIENTE_DESPLIEGUE**.
[Evidencia](../evidencias/T-023/2026-12-16-plantillas-base-entornos.md).

## Reemplazo de imágenes fijas — 2026-12-10

Solo firmas de Informe admiten agregar/quitar, conservando al menos una. El sello de Informe es único y se reemplaza; los logos principales y firma/sello de Solicitud/Cotización tampoco admiten quedar vacíos. Carga fallida conserva la imagen anterior; creación y activación impiden eliminar imágenes ya configuradas. Histórico conservado, sin modificar datos reales ni enviar correo. Release sin advertencias, 171 unitarias y 417 pruebas FE aprobadas; build/seguridad FE correctos. CI aprobado para `BE@a885a7c00945 + FE@6e8749778d92`: 171 unitarias, 251 integraciones PostgreSQL y 417 FE, sin fallos. Jira GS-39/41/59 actualizado sin modificar campos protegidos. **PENDIENTE_DESPLIEGUE**.
[Evidencia](../evidencias/T-050/2026-12-10-reemplazo-imagenes-obligatorias.md).

## Colección de firmas y sellos de Informe — 2026-12-10

Informe admite agregar/retirar varias firmas y sellos y seleccionar las imágenes al emitir. Solicitud/Cotización conservan sus imágenes únicas. Nueve expedientes preparados con la firma principal y 4706 con la excepcional, en nuevas revisiones sin emisión ni correo; 61 versiones y 100 documentos previos intactos. Migración aplicada. Validación local: 171 unitarias BE, 39 de documentos y 414 FE aprobadas, compilaciones y seguridad correctas. CI del par publicado `BE@6caacaf104a87 + FE@947600c884d4` aprobado: 171 unitarias, 248 integraciones PostgreSQL y 414 FE. Jira GS-39/41/59 documentado y panel actualizado; los campos protegidos de Jira permanecen iguales. **PENDIENTE_DESPLIEGUE**.
[Evidencia](../evidencias/T-050/2026-12-10-coleccion-firmas-institucionales.md).

## Cierre de publicación conjunta — 2026-12-10

Publicado y verificado el par `BE@7ae579306811 + FE@fc4171607f4e`: CI backend con 171 unitarias y 247 integraciones PostgreSQL aprobadas; CI frontend con 411 pruebas, build, seguridad y auditoría de producción aprobados. Gobierno y copia de planificación verificados. Diez Solicitudes actuales muestran análisis por muestra con nombres, sin códigos; lectura repetible e históricos conservados. 70 variantes visibles y sin saltos, 86 filas de informe cotejadas.

Jira: 13 incidencias documentadas con commits/CI, sin cambiar fechas, sprints, estimaciones ni estados. Panel actualizado desde las 76 incidencias (58 finalizadas, ocho en curso, diez pendientes). Frontend, API y panel activos en local; Docker de pruebas cerrado. **PENDIENTE_DESPLIEGUE** y aceptación externa según los bloqueos vigentes.
[Evidencia y enlaces CI](../evidencias/T-006/2026-12-10-publicacion-conjunta.md).

## Publicación acumulada y Solicitud sin códigos — 2026-12-09

El usuario autoriza commit/push de todos los cambios acumulados y actualización de Jira y panel. Se publica catálogo, solicitud/cotización, editor y versiones de fórmulas, mapeo de resultados, perfiles/roles, auditoría e informes y plantillas. Las notas anteriores «sin commit/push» describen su verificación histórica local y quedan sustituidas por esta autorización para la publicación actual.

Solicitud muestra **Análisis solicitados por muestra**, solo nombres. Diez PDF actuales verificados por HTTP, lectura repetible y revisiones históricas conservadas. 171 unitarias BE, 411 pruebas FE y 34 controles Python aprobados. Compilación, seguridad de código y auditoría de producción FE aprobadas. La regresión PostgreSQL detectó fixtures anteriores al método obligatorio, selección documental y revocación de sesión; se actualizan sus precondiciones y se añade rechazo de emisión incompleta. CI del SHA publicado se comprobará antes de cerrar la entrega. **PENDIENTE_DESPLIEGUE**.
[Evidencia](../evidencias/T-023/2026-12-09-solicitud-analisis-sin-codigos.md).

## Nueva versión: misma variante y elección de datos — 2026-12-09, local

El editor identifica origen y destino (variante 1, versión 1 → variante 1,
versión 2). Antes de editar permite copiar los cinco pasos o empezar vacío,
con avance secuencial. La copia debe simularse nuevamente. El servidor conserva
la variante seleccionada y verifica el número siguiente esperado. 59 pruebas
FE, 29 de fórmulas BE y 18 OpenAPI aprobadas; verificación HTTP sin guardar
versiones de prueba. Servicios locales iniciados; sin commit/push.
**PENDIENTE_DESPLIEGUE**.
[Evidencia](../evidencias/T-033/2026-12-09-nueva-version-con-o-sin-datos.md).


## PDF de Solicitud y expediente compartido — 2026-12-09, local

Solicitud incorpora PDF desde datos y plantilla institucional propia, con lema,
pie, logo, firma y sello copiados inicialmente de Cotización. Plantillas se ordena
Solicitud / Cotización / Informe. El expediente 2026-00001 pasa a 4474-00-FQ1;
10 solicitudes, 29 cotizaciones, 10 OT y 61 versiones de informe comparten su
número. Una respuesta histórica se anuló sin borrarla: todas las cotizaciones
cargadas quedan Sin respuesta. Tres perfiles conservados. 170 unitarias BE,
29 seleccionadas de PDF/contratos y 39 FE aprobadas; 20 descargas de Solicitud
correctas sin duplicar revisiones. Servicios locales iniciados. Sin commit/push.
**PENDIENTE_DESPLIEGUE**.
[Evidencia](../evidencias/T-033/2026-12-09-solicitud-pdf-y-numero-compartido.md).


## Numeración de variantes sin saltos — 2026-12-09, local

Se repararon 18 números en Hum, Prot, Cebase, AzT y CaNoFi tras la depuración
anterior. Los 32 productos y 70 variantes empiezan en 1 y son consecutivos,
comprobados por PostgreSQL y API. Identificadores y vínculos conservados;
86 nombres/métodos de informes coincidentes. Hum va de 1 a 7; Sodio 4474 sigue
como variante 3. Sin commit/push. **PENDIENTE_DESPLIEGUE**.
[Evidencia](../evidencias/T-033/2026-12-09-numeracion-completa-variantes.md).


## Paso 5 con datos guardados y servidor local vigente — 2026-12-09

Se corrigió la tabla de Humedad que ocultaba entradas guardadas al buscar otro
esquema de campos. Se actualizó el servidor Angular que entregaba una compilación
antigua y se configuró sondeo de cambios. 30/30 fórmulas calculadas con datos
completos y simulación HTTP correcta; 55 pruebas frontend aprobadas. Campos en
lectura, resultado esperado visible y simulación disponible. Sin commit/push.
**PENDIENTE_DESPLIEGUE**. [Evidencia](../evidencias/T-033/2026-12-09-paso5-datos-cargados-y-servidor-local.md).


## Simulación, perfil y PDF desde datos — 2026-12-09, local

Paso 5 sin nombre del caso ni tolerancia, comparación de todos los casos y
aceptación explícita de diferencias; simulación disponible en lectura. Perfil
CLIENTE comprobado contra la misma identidad de Usuarios. PDF generados desde
orígenes y plantillas versionadas: 80 documentos migrados, cero PDF físicos
activos de esos registros. Respaldo temporal conservado. 169 unitarias BE,
40 seleccionadas de documentos/perfil/contratos y 29 FE aprobadas. Compilaciones
BE Release/FE producción y comprobaciones HTTP correctas. Sin commit/push ni
despliegue remoto. **PENDIENTE_DESPLIEGUE**.
[Evidencia](../evidencias/T-033/2026-12-09-simulacion-perfil-pdf-bajo-demanda.md).


Registro de entregas y traspasos entre sesiones, la más reciente primero. Formato: `PROTOCOLO_MULTIAGENTE.md` §11.

## 2026-12-08 — Contacto del 4474 y PDF vigentes (local)

- El PDF del 4474 muestra el correo y el teléfono indicados por el usuario,
  con los importes de la referencia (total USD 213,90).
- Nueve expedientes reemitidos como versión 2 con la plantilla V5; sus PDF
  anteriores se conservan reemplazados. 4722 sigue en borrador por el precio
  DetSA «por confirmar» y solo tiene vista previa privada.
- Se ajustó el ancho de la columna «Método» de la tabla comercial. Sin correos,
  sin regenerar archivos históricos, sin commit/push.
- 164 unitarias BE, 61 seleccionadas BE y 370 FE aprobadas; OpenAPI regenerado,
  Debug/Release y build FE correctos. API Release con readiness 200.
  **PENDIENTE_DESPLIEGUE**.
  [Evidencia](../evidencias/T-023/2026-12-08-contacto-4474-y-pdf-vigentes.md).

## 2026-12-08 — Cuatro pasos e historial de cotizaciones pagadas (local)

- Retirado Servicio y oferta; backend no exige ni inventa tipo de servicio.
  Se preservan metadatos y borradores anteriores.
- Tres pestañas comerciales; pagadas fuera de seguimiento incluso sin
  respuesta o con borrador posterior. PDF emitido conservado, sin regeneración.
- Recotización con comentarios, apertura del nuevo borrador y envío explícito.
- 164 unitarias BE, 369 FE y 60 seleccionadas BE aprobadas; Debug/Release/FE, formato,
  control preventivo y audit npm correctos. HTTP PostgreSQL compilado,
  pendiente de Docker; aceptación humana pendiente.
- API Release actualizada sin correo/semillas; readiness y frontend HTTP 200.
- Sin migraciones, emisión/correo reales, navegador automatizado ni commit/push.
  **PENDIENTE_DESPLIEGUE**.
  [Evidencia](../evidencias/T-014/2026-12-08-solicitud-sin-servicio-historial-cotizaciones.md).

## 2026-12-08 — Matriz respondida y datos compartidos de inicio a fin (local)

- Identificación progresiva; recepción y resultados organolépticos en pestañas
  de OT; fechas automáticas separadas; verificación final con sincronización
  obligatoria y huella de origen. Se mantienen permisos actuales y documentos
  emitidos/versiones históricas. Sin campos nuevos ni migraciones.
- 162 unitarias BE, 364 FE, 34 documentos y 17 OpenAPI aprobadas; build Debug/Release,
  frontend, control de seguridad y dependencias sin vulnerabilidades reportadas.
- API Release reiniciada sin correo/semillas; API readiness y frontend HTTP 200.
- Nuevas aserciones HTTP PostgreSQL compiladas, pendientes por falta de Docker.
  Aceptación humana, expedientes históricos multimuestra y despliegue remoto
  siguen pendientes. Sin commit/push, emisión/correo ni navegador automatizado.
- **PENDIENTE_DESPLIEGUE**.
  [Matriz campo/etapa/rol y límites](../evidencias/T-050/2026-12-08-matriz-validada-flujo-compartido.md).

## 2026-12-07 — Estándar global de títulos verdes y datos negros

- Títulos/etiquetas/encabezados en verde institucional; datos de campos en negro,
  incluidos selectores, fechas, readonly y foco. Placeholders grises.
- Regla global centralizada que prevalece sobre los colores locales.
  Se conservan errores/advertencias y contraste de acciones y dashboard oscuro.
- 355 pruebas frontend, build, control preventivo y audit aprobados
  (0 vulnerabilidades). Sin cambios de API, datos, plantillas almacenadas o PDF.
- Solo local, sin commit/push, emisión/correo ni navegador automatizado.
  Aceptación humana y despliegue remoto pendientes. `PENDIENTE_DESPLIEGUE`.
- [Evidencia](../evidencias/T-008/2026-12-07-estandar-colores-interfaz.md).

## 2026-12-07 — Logo SAE opcional en la cabecera del informe

- Logo a la derecha, repetido en páginas y anexos; vacío o quitado conserva
  el diseño anterior. Editor de imagen opcional y distribución de cabecera.
- Carga expresamente solicitada: nueva plantilla de informe activa V4.
  Rollback previo y control idempotente aprobados; históricos, credenciales,
  cotizaciones, informes y archivos conservados. Sin emisión/correo.
- 347 pruebas FE, 150 unitarias BE y 21 de documentos/plantillas aprobadas;
  build, Release, formato y seguridad correctos. Tres PDF sintéticos de
  cuatro páginas cotejados. API/frontend 200.
- Sin commit/push ni navegador automatizado; aceptación humana y despliegue
  remoto pendientes. `PENDIENTE_DESPLIEGUE`.
- [Evidencia](../evidencias/T-023/2026-12-07-logo-sae-opcional.md).

## 2026-12-07 — Fechas por selección, sin escritura

- Controles compartidos con calendario y listas por clic, sin texto libre ni
  borrado por teclado. Confirmar aplica el valor; cancelar no lo altera.
- Tres precisiones: Fecha completa, Mes y año y Fecha completa + hora.
  Retirados «Dato documental» y escritura libre del período de ensayos.
- Vista e informes nuevos: `DD-MM-YYYY`, `MM-YYYY`,
  `DD-MM-YYYY / hh:mm am/pm`; modelos ISO y documentos emitidos intactos.
- 345 pruebas FE, 150 unitarias BE y 11 de generación de documentos aprobadas.
  Build, Release, formato del cambio, seguridad, audit y diff correctos.
  API reiniciada y readiness 200.
- Solo local, sin commit/push, emisión/correo, Jira ni navegador automatizado.
  Aceptación humana, suite HTTP PostgreSQL y despliegue remoto pendientes.
  `PENDIENTE_DESPLIEGUE`.
- [Evidencia](../evidencias/T-012/2026-12-07-selector-fechas-sin-escritura.md).

## 2026-12-07 — Paso 4 «Muestra» única, sin campos obligatorios y fechas DD-MM-AAAA

- Paso 4 renombrado a **Muestra**, con una sola ficha sin agregar ni quitar.
- Retirados guía de correspondencia, marca, cantidad, conservación,
  observaciones, tipo de envase, contenido declarado, información sanitaria,
  muestreo de superficie, validación de desinfectante y recepción/ejecución.
- Ficha en una columna con el orden muestra, descripción, lote/identificación,
  fechas de elaboración y vencimiento, fecha/hora de toma, lugar de toma,
  responsable, muestra tomada por y fecha de recepción; ningún campo obligatorio.
- **Características organolépticas** solo pide el parámetro en modo muestra.
  `Faltantes()` no exige cantidad ni conservación.
- Toda la SPA muestra e ingresa fechas como **DD-MM-AAAA** con formato global,
  pipe `fechaApp` y componente `app-fecha-input`; el contrato sigue en ISO.
- 130 unitarias backend y 327 frontend aprobadas, build Release y seguridad
  correctos; integración PostgreSQL bloqueada por Docker no disponible.
- Sin cambios operativos, migraciones, emisión/correo, commit/push, Jira ni
  navegador automatizado. Aceptación humana, suite HTTP completa y despliegue
  remoto pendientes. `PENDIENTE_DESPLIEGUE`.
- [Evidencia](../evidencias/T-012/2026-12-07-paso4-muestra-unica.md).

## 2026-12-07 — Solicitud sin paso de entrega

- Asistente reducido a cinco pasos; se retiró «Forma prevista de entrega».
  El paso 5 genera, valida y envía la solicitud al cliente.
- Entrega digital conservada como valor por defecto del contrato; el panel de
  correo de revisión se movió a un bloque visible al editar una revisión.
- 327 pruebas frontend aprobadas, build, seguridad y audit correctos; bundle
  sin los textos del paso retirado.
- Sin cambios operativos, migraciones, emisión/correo, commit/push, Jira ni
  navegador automatizado. Aceptación humana, suite HTTP completa y despliegue
  remoto pendientes. `PENDIENTE_DESPLIEGUE`.
- [Evidencia](../evidencias/T-012/2026-12-07-solicitud-sin-paso-entrega.md).

## 2026-12-07 — Paso 5 muestra solo código y nombre

- Catálogo y análisis seleccionados del paso 5 muestran `Código — Nombre`;
  se retiraron método y unidad de la presentación.
- Búsqueda por código/nombre, paginación, selección por muestra, secciones y
  metadatos internos conservados; sin cambios de contrato ni de datos.
- 325 pruebas frontend aprobadas, build, seguridad y audit correctos.
- Sin cambios operativos, migraciones, emisión/correo, commit/push, Jira ni
  navegador automatizado. Aceptación humana, suite HTTP completa y despliegue
  remoto pendientes. `PENDIENTE_DESPLIEGUE`.
- [Evidencia](../evidencias/T-012/2026-12-07-paso5-solo-codigo-nombre.md).

## 2026-12-07 — Detalle y comparación de variantes en cotización

- Nombre, versión y tipo en el selector; ficha seleccionada y comparador
  plegable con expresión final, método, límite y unidad. Directos y servicios
  comerciales se explican sin inventar un cálculo o captura técnica.
- Consulta de la versión congelada dentro del mismo producto. Variantes
  inactivas/sin método solo consultables, no elegibles como nuevas; elegir no
  cambia precios ni guarda/emite automáticamente.
- 130 unitarias BE, 93 backend seleccionadas y 324 frontend aprobadas.
  OpenAPI regenerado y cotejado; build/seguridad frontend aprobados y audit
  producción 0 vulnerabilidades informadas.
- Consulta PostgreSQL real READ ONLY del mismo endpoint: tres productos,
  21 variantes activas, lectura de versión retirada y aislamiento correctos.
  859 filas y 40 archivos intactos. Debug/Release/formato correctos, API 5587
  restaurada y nuevo contrato comprobado sin emitir ni enviar.
- Sin migraciones, modificaciones de expedientes, emisión/correo, commit/push,
  cambios de Jira ni navegador automatizado. Se conservan TN y plantillas.
  Aceptación humana, suite HTTP completa y despliegue remoto pendientes.
  `PENDIENTE_DESPLIEGUE`.
- [Evidencia](../evidencias/T-023/2026-12-07-ficha-formulas-cotizacion.md).

## 2026-12-07 — TN reemplaza al duplicado TAB-NUT

- Se reutiliza TN, ya existente a USD 5 sin IVA; nueva fórmula directa V1,
  método INEN 1334-2, unidad/límite vacíos y marca exclusiva de cotización.
  TAB-NUT/producto y fórmula retirados del uso activo, no borrados físicamente
  por trazabilidad. TNFDA sin cambios.
- Una línea sustituida en el borrador 4474, con sus otras doce líneas intactas
  y total USD 213,90 conservado. No se agregó el servicio a otras cotizaciones.
  Preparación ya usa TN; protección por código y marca en creación de OT.
- Primero rollback y después aplicación; repetición idempotente 0/0/0.
  13 líneas comerciales del 4474 dan 12 análisis técnicos sin TN; no se creó
  una OT persistente ni se confirmó pago de prueba.
- 130 unitarias BE, 86 backend seleccionadas, 317 frontend y OpenAPI/formato/builds aprobados.
  859 filas históricas y 40 archivos intactos; plantillas/pie corregido,
  informes/resultados y correos conservados. API 5587/frontend 460 HTTP 200.
- Sin nuevas migraciones, navegador automatizado, emisión/correo, commit/push
  ni cambios de Jira. Permanecen DetSA, revisión humana, suite HTTP Docker y
  despliegue remoto pendientes. `PENDIENTE_DESPLIEGUE`.
- [Evidencia y continuidad](../evidencias/T-023/2026-12-07-unificacion-tabla-nutricional-tn.md).

## 2026-12-07 — Corrección de Plantillas y búsqueda de Tabla Nutricional

- Ajuste posterior solicitado: pie del informe con dirección y contactos
  completos, en `contactoPie` y `piePagina`; nueva plantilla activa V3 sin tocar
  V2, logos, credenciales ni documentos. Rollback previo y texto verificado en
  las 24 páginas de diez PDF privados; guardado/control de integridad correctos.
  Sin cambios de código del producto, migración, emisión ni correo.
- Nombre fijo Oferta de servicios/Informe de resultados, normalizado también
  por API. Edición limitada a los cinco textos de cotización y dos de informe.
  Tres subsecciones en ambos: Textos, Logo y Firma/sello; interfaz reorganizada,
  guardado con histórico interno, sin nombre editable.
- Retirado el bloque de preparación de TAB-NUT de Plantillas. Producto ya
  existente/activo a USD 5 sin IVA; buscador lo muestra aun si ya está incluido,
  como «Ya agregado», sin permitir duplicarlo.
- Cargadas dos versiones de plantilla con los recursos de sus fuentes PDF:
  cotización en blanco y negro con firma y sello igual al logo, informe a color
  conservando sus credenciales. Cabeceras repetidas en anexos extensos.
- Primero rollback real, después guardado controlado; sin nuevas migraciones,
  cambios en cotizaciones/resultados/informes, emisión ni correo. 859 filas y
  40 archivos intactos; siguen las mismas 97 altas previas de cotización/líneas.
- 121 unitarias BE, 86 backend seleccionadas y 316 FE aprobadas; builds/formato/
  seguridad correctos, audit producción 0 vulnerabilidades. 20 PDF privados
  cotejados por texto/geometría y logo en cada página; 4474 sigue con dos páginas
  y total USD 213,90.
- Base BE `b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
  FE `8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, más cambios locales conservados.
  Sin commit/push ni cambios de Jira. API Release 5587, frontend 460 y panel 461
  HTTP 200, recursos protegidos anónimos 401; ArchivoLocal, worker/semillas apagados.
- Se mantienen pendientes precio DetSA de 4722, aceptación humana, adecuación y
  suite HTTP completa Docker, QA independiente y despliegue remoto.
  `PENDIENTE_DESPLIEGUE`.
- [Evidencia e instrucciones](../evidencias/T-023/2026-12-07-ajuste-plantillas-y-tabla-nutricional.md).

## 2026-12-07 — Cotización oficial y diez borradores preparados, solo local

- Editor de datos y vista previa interna; revisión comercial incremental,
  número visible coherente y precios/métodos/límites congelados. Método del
  analista solo lectura; reenvío oficial mediante una nueva revisión.
- Plantillas institucionales: Cotización/Informe, textos/logos versionados,
  activación y credenciales del informe fuera de su bandeja operativa.
- Dos migraciones aplicadas en terminal segura autorizada. Diez borradores V2
  guardados; 81 revisiones documentales y fórmula comercial TAB-NUT sin modificar
  fórmulas/resultados históricos. Segunda preparación: 0 fórmulas nuevas.
- 4474: 13 productos, subtotal USD 186,00, IVA 27,90 y total 213,90 según fuente,
  sin cambiar tarifas generales. Tabla Nutricional solo en su cotización, nunca
  OT/informe. DetSA en 4722 pendiente de precio: emisión bloqueada.
- 121 unitarias, 80 backend seleccionadas y 309 frontend aprobadas; builds,
  formato, OpenAPI y diff check correctos; control preventivo frontend aprobado,
  audit producción 0 vulnerabilidades. Diez PDF cotejados por texto/geometría:
  nueve de dos páginas, 4486 de tres.
- 859 filas históricas y 40 archivos íntegros; 97 filas nuevas solo en
  cotizaciones/líneas del control de negocio. Resultados/OT/informes/versiones
  intactos, sin correos nuevos. Los diez documentos siguen en borrador,
  `EmitidaEn=null`, `DocumentoId=null`.
- API Release 5587, frontend 460 y panel 461 disponibles por HTTP; readiness
  directa/proxy 200 y recursos documentales anónimos 401. ArchivoLocal y
  worker/semillas apagados. Abrir Cotización → Seguimiento → expediente → Abrir
  → Completar datos / Vista previa.
- Base BE `b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
  FE `8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, más cambios locales conservados.
  Sin commit/push ni cambios de Jira; copia frontend verificada contra la
  planificación publicada, sin esta ampliación.
- Pendientes: precio DetSA, aceptación humana, adecuación de fixtures y suite
  HTTP completa con Docker, QA de commits publicados, CI y despliegue remoto.
  Sin navegación automatizada, emisión ni envío real. `PENDIENTE_DESPLIEGUE`.
- [Evidencia, límites e instrucciones](../evidencias/T-023/2026-12-06-cotizacion-oficial.md).

## 2026-12-01 — UI/UX responsive transversal, solo local

- Auditoría usa diálogo nativo sobre la cabecera, con cierre/pie visibles,
  scroll del cuerpo y tarjetas móviles de eventos/comparación. Perfil sin
  desbordamiento y menú móvil accesible que se cierra al navegar.
- Layout y estilos responsive compartidos; ajustes de formularios, tablas,
  módulos operativos y portal. Sin alterar contratos, permisos ni datos.
- 299 pruebas frontend aprobadas; build, control preventivo y diff check
  correctos; audit de producción con 0 vulnerabilidades. DOM/CSS sintético
  en cinco anchos entre 320 y 1440 px y tres tamaños de diálogo.
- API 5800 y frontend 460 restaurados con proxy temporal: salud/shell 200 y
  endpoints protegidos anónimos 401. ArchivoLocal, worker/semillas apagados.
  859 filas, 40 archivos y versiones intactos; sin nuevos correos ni emisión.
- Base BE `b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
  FE `8df26a2e812575f8c5cd767e0ee2af1941f2cf4c` más cambios locales conservados.
  Sin commit/push ni cambios de Jira. No es QA de un SHA publicado.
- Aceptación visual humana, HTTP aislado con Docker y despliegue remoto
  pendientes. Sin navegación automatizada. La copia frontend sigue la
  planificación publicada. `PENDIENTE_DESPLIEGUE`.
- [Evidencia y límites](../evidencias/T-041/2026-12-01-ui-responsive-transversal.md).

## 2026-11-30 — Editar correo y perfil propio conservando el portal

- Usuarios edita nombre/correo de cuentas administrables. Perfil propio para
  todos los roles, con contraseña actual y cambio opcional de contraseña.
- Se conserva la misma identidad y sus vínculos; correo antiguo deja de servir
  para login. Cambio de correo/contraseña invalida JWT/refresh y tokens previos,
  y pide reingreso. Nombre solo no obliga a cerrar la sesión.
- Contacto actual por vínculo estable para nuevas solicitudes y comunicaciones.
  No se reescriben la ficha de origen, solicitudes ni documentos históricos;
  no se reenvían correos al editar. Sin migración.
- Debug/Release/formato, 110 unitarias, 94 backend seleccionadas y 285 frontend
  aprobadas. Prueba PostgreSQL transaccional para seis roles, middleware,
  sesiones y continuidad; rollback verificado, sin datos de prueba persistidos.
- API Release 5800 verificada sin modificar cuentas reales: perfil protegido,
  validación inválida con rollback, directorio y contrato. 859 filas y 40
  archivos íntegros; diez informes intactos, sin emisión ni correos.
- Base BE `b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
  FE `8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, más cambios locales conservados.
  Sin commit/push ni cambios de Jira. Docker HTTP, revisión visual e
  institucional y despliegue remoto pendientes. `PENDIENTE_DESPLIEGUE`.
- [Evidencia](../evidencias/T-002-perfil-cuenta-20261130.md).

## 2026-11-30 — Roles por casillas y auditoría legible, solo local

- **Resultado:** creación protegida de roles con nombre y 27 permisos por
  módulo, persistencia Identity/RoleClaims, requisitos y prevención de escalado.
  Auditoría con acciones/cambios, 21 módulos y filtros combinables; comparación
  por campos, motivo registrado, advertencias y detalle técnico protegido.
- **Base:** BE `b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
  FE `8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, más cambios locales conservados.
  Sin commit, push, migración para este alcance ni modificación de Jira.
- **Verificación:** Debug/Release/formato, 110 unitarias, 84 backend
  seleccionadas y 276 frontend aprobadas; builds, controles preventivos y
  consulta de vulnerabilidades sin hallazgos informados. Prueba PostgreSQL
  transaccional con rollback verificado desde otro scope, sin datos de prueba.
  API real: persona sola, filtros AND, roles, fechas Ecuador, JSONB, número de
  informe, detalle, CSV y negativos sin perfiles permanentes.
- **Conservación:** 859 filas y 40 archivos íntegros; diez informes y sus
  versiones intactos, sin autorización, emisión ni correo.
- **Operación:** API 5800 actualizada con correo ArchivoLocal y ambas semillas
  deshabilitadas; frontend 460 y panel 461 disponibles.
- **Pendientes:** suite HTTP aislada sin Docker, aceptación
  visual/institucional, cotejo de la edición SAE vigente y despliegue remoto.
  No equivale a acreditación SAE ni QA independiente de un SHA publicado.
  `PENDIENTE_DESPLIEGUE`.
- **Documentación:** solo backend autoritativo; la copia frontend conserva la
  versión publicada porque el sincronizador exige un commit remoto.
  [Detalle](../evidencias/T-041/2026-11-30-roles-personalizados-auditoria-granular.md).

## 2026-11-30 — Firma y sello al final de cada anexo

Cada anexo conserva página nueva y logo de cabecera; en la vista con credenciales
incorpora Responsable/firma/sello al final, unidos y sin repetirlos en sus
continuaciones. La variante sin imágenes permanece sin firma/sello.

Release/formato correctos, 110 unitarias y 29 contrato/PDF/revisión aprobadas.
Seis PDF sintéticos y diez descargas reales cotejadas, incluyendo varios anexos
y uno extenso. 859 filas y 40 archivos intactos; sin versiones nuevas, emisión,
autorización ni correo. Sin cambios frontend ni commit/push.
API local en 5800, sin semillas ni SMTP. Docker aislado/aceptación humana
pendientes; `PENDIENTE_DESPLIEGUE`.
[Evidencia](../evidencias/T-050/2026-11-30-editor-datos-compartidos.md).

## 2026-11-30 — Nutrientes libres y nueve PDF de revisión corregidos

«Otro (escribir)» permite nombre y unidad de nutriente; retirados controles
adicionales de recepción y notas del anexo sin borrar valores históricos.
Cierre PDF continuo, filas completas, cabecera de grupo con primera fila y
responsable/firma/sello unidos. La procedencia administrativa no se imprime.

Nueve casos renovados mediante versiones auditadas, sin sincronizar el origen:
ocho v3 y 4486 v4, conservando su revisión intermedia y todas las anteriores.
4474 sin cambios. 77 filas y cuatro anexos íntegros; diez vigentes EnRevision,
sin autorización, emisión ni correo. 829 filas previas y 30 archivos anteriores
verificados. Páginas internas 29 → 20; con firma/sello 29 → 21.

Builds y formato correctos; 110 unitarias, 27 contrato/PDF/revisión y 258 FE
aprobadas. 18 PDF descargados/cotejados, servicios locales HTTP 200.
HTTP PostgreSQL aislado pendiente de Docker; aceptación humana pendiente.
Solo local, sin commit/push ni despliegue remoto. `PENDIENTE_DESPLIEGUE`.
[Evidencia, composición e integridad](../evidencias/T-050/2026-11-30-editor-datos-compartidos.md).

## 2026-11-30 — Editor de verificación por secciones, activo localmente

17 datos principales, organolépticos y textos separados. Vista única del editor
con retorno protegido, campos amplios PrimeNG, fechas documentales compartidas
y «Otro» en parámetros de muestra. Sincronización del origen con huellas y
versionado, sin modificar resultados ni PDF anteriores. Builds y 110/17/256
pruebas aprobadas; control preventivo FE correcto. HTTP aislado sin Docker y
aceptación visual pendientes.

Dos columnas JSONB aditivas aplicadas mediante terminal segura autorizada,
sin guardar credenciales ni cambiar permisos. API/frontend/proxy/panel HTTP 200,
diez editores/orígenes y rechazos 409 comprobados. Todos los registros previos
conservan sus huellas; no se hicieron guardados de prueba sobre los informes
históricos ni se cambió su estado. Sin commit/push ni despliegue remoto.
[Evidencia y SQL](../evidencias/T-050/2026-11-30-editor-datos-compartidos.md).

## 2026-11-27 — Nueve expedientes cargados; diez casos en revisión

Corrección posterior solicitada: el informe 4474 muestra `4474-00-FQ1` en
tarjeta y PDF, en una versión 2 auditada. Solo cambió su identificador; versión
anterior, doce resultados, anexo y OT interna intactos. Los diez casos siguen
en revisión. Release, formato, 102 unitarias y 16 contrato/PDF/revisión
aprobadas; cambio aplicado y validado por HTTP local, sin emisión ni correo.
Sin commit/push; regresión HTTP aislada ampliada, pendiente de Docker.

Carga histórica completada como Secretaría y captura alternada 37/37 entre
analistas: 74 análisis, 77 filas y cuatro anexos. Diez informes vigentes
`EnRevision`, sin autorizar ni emitir; 4474 y registros/documentos anteriores
intactos. Aceptaciones previas declaradas con procedencia y actor reales,
identificaciones simuladas y correos no verificados sin mensajes. La clave
de hojas quedó comprobada y los diez XLS se leyeron sin modificar originales.

Información y usos paginados de variantes implementados; 63 variantes nuevas
utilizadas. Corregido el redondeo prematuro de dependencias detectado en 4491.
Builds, formato, 102 unitarias BE, 16 contrato/PDF/revisión y 246 FE aprobadas;
auditorías de dependencias sin hallazgos. HTTP operativo, idempotencia, autores,
fuentes, PDFs y enlaces de uso comprobados. Pendientes integración PostgreSQL
aislada por Docker y aceptación visual humana. Solo local, sin commit/push.
`PENDIENTE_DESPLIEGUE`.
[Resultados y límites](../evidencias/T-033/preparacion-nueve-informes-20261127.md).

## 2026-11-26 — Muestras por etapa y navegación (solo local)

Organolépticos: editor compartido por filas en Solicitud/Cotización/Informes,
con añadir/quitar, resultado libre y preservación de datos existentes.
Contrato inicial de siete parámetros conservado; parámetros adicionales en
Informes. Validación y borrado explícito, sin migración. Validación ampliada
en curso; sin commit/push.

Ajuste posterior solicitado: etiquetas equivalentes al informe en Solicitud,
Cotización e Informes, ayuda compartida `?` al pasar el cursor/enfocar y guía
reactiva MUESTRA/DESCRIPCIÓN sin duplicar captura. Suite frontend ampliada a
235 pruebas aprobadas. Sin cambios del contrato de datos por este ajuste.

Se reducen mínimos de muestra a producto/matriz/cantidad prevista/conservación,
se agrega captura opcional desde Cotización y revisión de faltantes antes de
autorizar/emitir el snapshot. Se aclaran declaración, recepción y presentación
nutricional; fechas que no constan no se inventan. Regreso desde Solicitud y
Cotización, protección del editor de Informes, cierre/Escape en órdenes/auditoría.
Sin cambios en resultados ni documentos reales, sin commit/push ni Jira por
instrucción expresa. Base BE `b27034f` + FE `8df26a2`, con cambios locales.
[Evidencia y matriz de los diez formatos](../evidencias/T-011/muestras-etapas-navegacion-local-20261126.md).
Builds, 100 unitarias backend, 15 pruebas de contrato/PDF/revisión y 232 frontend
aprobadas. **Pendientes pruebas HTTP PostgreSQL aisladas (Docker no disponible)
y revisión humana**, antes de publicar. `PENDIENTE_DESPLIEGUE`.

## 2026-11-26 - T-006 / T-051 - Correo permitido y avance real de Jira

Habilitados los dos destinatarios indicados por el usuario en User Secrets de
SMTP, conservando la lista anterior; uno ya estaba permitido. No se publican
direcciones ni credenciales ni se envían correos de prueba. API reiniciada y
readiness de API/proxy saludable. Panel local de `461` y datos HTTP 200:
76 incidencias, 58 finalizadas, 8 en curso y 10 pendientes (76,3 %).
GS-41/GS-44/GS-45 cerradas; GS-32/GS-47/GS-48/GS-49 en curso, con evidencia y
campos protegidos preservados. Panel y copia offline distinguen software,
infraestructura, nueve informes, pruebas finales y documentación pendientes.
[Evidencia](../evidencias/T-006/correo-jira-panel-20261126.md).
Despliegue remoto `PENDIENTE_DESPLIEGUE`.

## 2026-11-26 - T-033 / T-050 - Unidades literales del formato 4474

Corregidas las doce unidades de las variantes activas y del informe en revisión
`2026-00001` según las fotos: `g/100g`, `mg/100g` y `mg/kg`. Se conservan
valores, operadores, expresiones y versiones retiradas. SQL transaccional con
validación de alcance y auditoría; PDF autenticado HTTP 200 y doce parejas
parámetro/unidad verificadas por extracción. [Evidencia](../evidencias/T-050/2026-11-26-unidades-4474.md).
No cambia código de API/SPA. Aplicación remota `PENDIENTE_DESPLIEGUE`.

## 2026-11-23 - T-000 / T-033 / T-050 - Nombre de fórmula y vista previa 4474

El catálogo y las pantallas de creación de análisis usan **Nombre**; toda variante nueva o versionsada exige **Nombre de la fórmula**. El nombre viaja a la orden de trabajo y a la columna **PARÁMETROS** del informe, con respaldo de la descripción del análisis para versiones históricas. La migración `20261123011421_AgregarNombreFormulaVersion` quedó aplicada y el backfill de doce variantes fue verificado. Se corrigió el `500` de **Vista previa del formato**: el snapshot de `2026-00001` tenía acentos convertidos en caracteres de dibujo y QuestPDF rechazaba esos glifos; tras la corrección UTF-8 el endpoint autenticado devuelve `200` y el PDF de tres páginas conserva anexos al final, firma y sello una sola vez. Validación: 98 unitarias y 133 integraciones PostgreSQL en el CI backend [45113428462](https://github.com/JOURT1/Assaylab_Back/actions/runs/45113428462), 225 pruebas frontend, compilaciones y controles de seguridad correctos; gobierno backend [45113428505](https://github.com/JOURT1/Assaylab_Back/actions/runs/45113428505) y calidad frontend [45113470044](https://github.com/JOURT1/Assaylab_Front/actions/runs/45113470044) aprobados. [Evidencia](../evidencias/T-050/2026-11-23-nombres-formula-vista-previa.md). `PENDIENTE_DESPLIEGUE` por ausencia de VPS o staging autorizado; la aceptación visual del formato y la carga de los nueve informes y nueve archivos siguen a cargo del laboratorio.

## 2026-11-16 - T-050 - Tabla organoléptica y actualización directa

El formato 4474 presenta `INFORME` y la tabla organoléptica centrados. Los siete parámetros proceden de la muestra registrada; la tabla permanece visible y usa `No consta` cuando un dato falta. El rótulo de condiciones ambientales se alinea a la izquierda. `Abrir PDF final` actualiza una sola vez los documentos anteriores y luego reutiliza la versión vigente; ya no existe un botón separado de actualización. [Implementación, pruebas y render](../evidencias/T-050/2026-11-16-organolepticos-formato-4474.md).

## 2026-11-15 - T-050 - Reemisión auditada y composición 4474

Los informes emitidos pueden actualizarse mediante una nueva versión inmutable: el PDF anterior queda anulado y conservado para auditoría, y la versión vigente usa la plantilla institucional actual, un QR y una huella nuevos. El bloque de 19 campos, las tablas, los textos y la hoja de responsables se alinean y centran siguiendo la referencia 4474; cada página repite encabezado, pie institucional y numeración. [Implementación, comprobaciones y límite local](../evidencias/T-050/2026-11-15-reemision-formato-4474.md).

## 2026-11-15 - T-050 - Formato multipágina del informe

Las vistas previas e informes finales nuevos alinean sus 19 campos, tabla de parámetros/resultados, bloques de texto y pie institucional con la referencia 4474. El PDF conserva su QR cuando el formato lo requiere y enumera todas las páginas. [Comprobaciones y límites](../evidencias/T-050/2026-11-15-formato-informe-4474.md).

## 2026-11-14 — T-011 — Secciones y reenvío de solicitud

El catálogo conserva la búsqueda paginada, las selecciones quedan visibles al limpiar y Entrega permite consultar y reenviar el aviso de la revisión pendiente. [Validación local de la solicitud 2026-00002](../evidencias/T-011/2026-11-14-secciones-y-reenvio.md).

## 2026-11-13 — T-031 — Filtros y visibilidad de órdenes finalizadas

Las bandejas muestran tablas filtrables de 20 órdenes por página. La orden 2026-00001 vuelve a estar visible en Finalizadas para Administración y para su analista participante. [Comprobaciones locales y alcance por rol](../evidencias/T-031/2026-11-13-bandejas-filtros-finalizadas.md).

## 2026-11-13 — T-052 — Guardado de borradores y emisión desde Administración

Corregido el conflicto del índice único que impedía guardar complementos. Cada cambio crea su versión y su propio PDF. Administración y Dirección Técnica pueden previsualizar ambos formatos, gestionar firma y sello institucionales y emitir. Se ajustaron los permisos de Secretaría y Auditor. [Cambios y comprobaciones locales](../evidencias/T-052/2026-11-13-flujo-revision-emision-local.md#guardado-imágenes-y-permisos).

## 2026-11-13 — T-052 — Revisión y emisión de informes

Las observaciones del cliente quedan en la bandeja de informes. El laboratorio puede ajustar los datos del PDF o devolver la orden para revisar ensayos. Dirección Técnica puede emitir en dos formatos con QR por página. La [evidencia local](../evidencias/T-052/2026-11-13-flujo-revision-emision-local.md) registra la verificación, los pasos para probar y la configuración del enlace de verificación.

## Carga rápida y paginación local — 2026-11-13

Auditoría, órdenes, fórmulas y los principales listados sirven páginas de 20 desde PostgreSQL. Auditoría carga por separado sus eventos, métricas, opciones y cambios. Se conserva el historial y se amplía la cobertura de escrituras de AssayLab. Las lecturas autenticadas con cuatro peticiones concurrentes alcanzaron un p95 de 2.061 ms en Auditoría, 388 ms en Fórmulas y 1.659 ms en el detalle de la orden 2026-00001. La [evidencia de rendimiento](../evidencias/T-031/2026-11-13-carga-rapida-paginacion.md) registra arranques en frío, validaciones, carga sintética y pasos de revisión.

## 2026-11-13 — T-031 — BUCLE DE RENDERIZADO DE VARIANTES REPRODUCIDO Y CORREGIDO (SOLO LOCAL)

GS-25. Se reprodujo NG0103 al abrir un análisis propio con selector de variantes: grupos nuevos en cada comprobación destruían/recreaban NgModel indefinidamente. Grupos conservados y claves estables por sección/muestra/análisis corrigen el ciclo y mantienen la selección durante el refresco. Se retira la interfaz técnica de contador/límite; conserva cierre y carga simple. La identidad exacta reportada obtiene HTTP 200 con doce análisis en aproximadamente 1,13 s. Suite frontend 220/220; build, seguridad y auditoría de dependencias aprobados. Servidores y módulo actualizado comprobados por HTTP. [Evidencia y límites](../evidencias/T-031/2026-11-13-bucle-variantes.md). Sin modificaciones de datos, permisos ni migraciones, sin automatizar la sesión del navegador y sin commit, push ni deploy.

## 2026-11-13 — T-031 — APERTURA ACOTADA Y MENOS CONSULTAS DE REFRESCO (SOLO LOCAL)

GS-25. La lectura de usuario/roles actual se acota a seis segundos y usa contexto nuevo por intento con cancelación; detalle de orden a doce segundos; apertura frontend a veinte con contador, Cancelar y Reintentar. Se prioriza la apertura cancelando las bandejas pendientes. Refresco solo del detalle/pestaña visible, pausado en pestañas ocultas y con espera creciente ante cortes. 218 pruebas frontend, 95 unitarias y 17 comprobaciones locales backend aprobadas. Release/build/formato/seguridad correctos. Lectura real como analista: doce análisis y HTTP 200, con cancelación seguida de reapertura y restricción de permisos actuales 403. [Evidencia](../evidencias/T-031/2026-11-13-espera-orden-acceso.md). Cambios locales; sin commit, push ni deploy; se preservan las ampliaciones de cotización, portal y guía.

## 2026-11-13 — T-028 — GUÍA ILUSTRADA DEL CLIENTE 2.0 (SOLO LOCAL)

GS-60. Guía de nueve páginas con el flujo actual de inicio a fin, esquemas orientativos, decisiones del cliente, porcentaje de análisis, vista previa/final, QR, avisos y ayuda. Se conserva la ruta pública de descarga y se empaqueta el PDF v2; los nuevos correos enlazan al mismo origen del portal y explican las acciones actuales. Release y formato aprobados; 17 pruebas de correos/contrato, extracción, reproducción determinista, revisión visual y descarga HTTP 200 con hash idéntico. [Evidencia](../evidencias/T-028/2026-11-13-guia-cliente-v2.md). API/frontend activos. No se envían correos para probar, no se modifican estados/sprints Jira y no se hace commit, push ni deploy por instrucción vigente.

## 2026-11-13 — T-052 — SEGUIMIENTO CLIENTE Y VERIFICACIÓN PÚBLICA (SOLO LOCAL)

GS-44/GS-45. Pipeline de cinco etapas, porcentaje real por análisis, estados de espera/ejecución/revisión/emisión, tarjetas de procesos con filtros y actualización periódica. Vista previa compartida con observaciones del cliente, control de propietario, reapertura y auditoría. QR en todas las páginas nuevas y consulta pública sin resultados privados; comparación local del PDF por SHA-256. Comprobado en la orden actual: 11/12 completados, uno en ejecución, 92 %, HTTP 200. 95 unitarias, 19 verificaciones locales backend y 213 pruebas frontend aprobadas; PDF final/vista previa de tres páginas revisados. [Evidencia y límites](../evidencias/T-052/2026-11-13-portal-trazabilidad-local.md). Sin commit, push ni deploy por petición expresa; no se modifican documentos emitidos ni se aplican migraciones. Revisión visual del portal corresponde al usuario; despliegue remoto pendiente de destino y autorización.

## 2026-11-13 — T-014 — TABLA DE PENDIENTES (SOLO LOCAL)

Tabla de solicitudes aprobadas pendientes de cotización, filtros de cliente/identificación/orden y paginación real de veinte en servidor. Se mantiene el editor existente y la apertura desde seguimiento. Backend y frontend compilados, nueve pruebas OpenAPI y 207 pruebas frontend aprobadas; lectura autenticada local HTTP 200. Regresión PostgreSQL añadida y compilada, pendiente de ejecución en el próximo CI autorizado. [Evidencia y límites](../evidencias/T-014/2026-11-13-tabla-pendientes-local.md). Por instrucción explícita del usuario: sin commit, push ni deploy; la documentación y el código son cambios locales, aún sin sincronizar la copia frontend desde un commit nuevo.

## 2026-11-13 — T-031 — APERTURA DE ÓRDENES SIN ESPERA INDEFINIDA

GS-25. Proyección ligera de variantes, consultas separadas del detalle y reintentos de lectura con contexto nuevo. Apertura cancelable con Reintentar/Cerrar, respuestas tardías descartadas, restauración de sesión con timeout y pantalla inicial informativa. Verificación: 95 unitarias, 14 pruebas locales de contrato/resiliencia, 201 pruebas frontend, build y seguridad correctos. Lectura autenticada de la orden real por el puerto 460: HTTP 200 y 12 análisis, 14 variantes (1,2–1,4 s). [Evidencia y límites](../evidencias/T-031/2026-11-13-carga-orden.md). Publicación solo en developer y CI de ambos repositorios; sin destino remoto, PENDIENTE_DESPLIEGUE.

## 2026-11-13 — T-033 — SODIO Y RECUPERACIÓN DE RESERVAS

- Sodio: una entrada, constantes 22,990 y 35,453, peso molecular calculado 58,443 y resultado final mg/100 g. SODIO V4 cargado; las variantes de resultado directo conservan su historial.
- Etiquetas de Proteína y Energía sin coordenadas, incluidas las etiquetas históricas presentadas al analista; constantes visibles en el formulario. Nuevas versiones PROTEINA V3 y ENERGIA V5.
- Reserva idempotente con reintento de conexión usando contexto/transacción nuevos, mensaje 503 en español si persiste el corte y liberación del indicador de espera en la interfaz. El aviso también aparece dentro del detalle de la orden.
- Verificación local: 95 unitarias, 9 pruebas OpenAPI y 3 pruebas específicas aprobadas; build backend/Angular y seguridad frontend correctos. Fuente e inversa para Sodio 20: [GUIA_4474_REPLICAS.md](../operaciones/GUIA_4474_REPLICAS.md). La entrada inversa es solo un ejemplo de prueba.
- Publicación sobre `developer`, CI en los workflows de ambos repositorios. Sin VPS/staging, el despliegue remoto permanece pendiente. Revisión visual a cargo del usuario.

## 2026-11-13 — T-033 — RÉPLICAS Y BLANCO DEL EXCEL 4474

- `BE@5c8b246 + FE@ec65d68`, solo `developer`. Proteína: 19 entradas, blanco calculado G65, promedio de nitrógeno D70 y proteína final D72. Humedad/Cenizas: 8 entradas; Grasa: 6; Fibra: 3; Carbohidratos y Energía: dependencias automáticas.
- Corregida la selección del catálogo para priorizar los códigos exactos. Cuatro versiones nuevas cargadas en PostgreSQL; preservadas las versiones históricas. Actualización de borradores con confirmación y mediciones anteriores conservadas en auditoría. Orden de ejecución y mensajes de requisitos previos visibles.
- [CI backend 43448661446](https://github.com/JOURT1/Assaylab_Back/actions/runs/43448661446): 95 unitarias y 104 integraciones aprobadas. [CI frontend 43448737961](https://github.com/JOURT1/Assaylab_Front/actions/runs/43448737961): compilación, seguridad y pruebas aprobadas. Comprobación directa de las fórmulas y valores del XLS original en modo de solo lectura; ninguna contraseña incluida en archivos.
- Guía con las entradas: [GUIA_4474_REPLICAS.md](../operaciones/GUIA_4474_REPLICAS.md). API y frontend HTTP 200; revisión visual a cargo del usuario. Despliegue remoto `PENDIENTE_DESPLIEGUE` por ausencia de VPS/staging.

## 2026-11-13 — T-032 — CIERRE DE FIBRA Y PUBLICACIÓN ACUMULADA

- Código publicado solo en `developer`: backend `c46b9e6` y corrección de pruebas/contrato `389e2d8`; frontend `d340e34`. La rama `main` no se modificó.
- Fibra Cruda puede completarse con resultado calculado `0,00 %` cuando las dos pesadas del residuo son iguales. Humedad y Grasa pendientes quedan explícitamente sin valor; para un resultado distinto de cero siguen siendo obligatorias. El aviso de conflicto ya no se duplica.
- El trabajo local acumulado de solicitudes, cotizaciones, fórmulas y órdenes de trabajo también quedó incluido en esos commits. El contrato OpenAPI versionado incorpora la previsualización de correcciones de resultados.
- CI backend [43437192537](https://github.com/JOURT1/Assaylab_Back/actions/runs/43437192537): formato, Release, 94/94 unitarias, 103/103 integraciones PostgreSQL y empaquetado aprobados. CI frontend [43374917656](https://github.com/JOURT1/Assaylab_Front/actions/runs/43374917656): build, seguridad y 194/194 pruebas aprobados.
- API y frontend locales respondieron HTTP 200. No se realizó aceptación visual automatizada por preferencia del usuario. Despliegue remoto: `PENDIENTE_DESPLIEGUE` por ausencia de VPS/staging configurado; localhost, CI y artefactos no equivalen a despliegue.

## 2026-11-10 — T-041 — CONSULTA DE AUDITORÍA Y GUÍA DE ROLES

- Código y contrato publicados en `BE@bb84b28 + FE@067615c`, exclusivamente sobre `developer`; `main` no intervino.
- La auditoría permite filtrar por fechas, usuario, acción, entidad, orden, tema, rol, resultado y correlación; muestra antes/después, resumen, paginación de 20 y exportación CSV con límite de 50.000 eventos.
- ADMIN, DIRECCION_TECNICA y AUDITOR pueden consultar. AUDITOR es de solo lectura. DIRECCION_TECNICA se conserva y es el único rol que autoriza, firma y sella informes finales; ADMIN no sustituye esa responsabilidad.
- Usuarios incorpora una guía obtenida desde permisos efectivos del servidor, con propósito, acciones permitidas, límites y permisos técnicos de cada rol.
- Validación aprobada: backend Release 0 advertencias/errores, 74 unitarias y 98 integraciones en [calidad 42842431514](https://github.com/JOURT1/Assaylab_Back/actions/runs/42842431514), además de [gobierno 42842431444](https://github.com/JOURT1/Assaylab_Back/actions/runs/42842431444); frontend build, seguridad preventiva y 159/159 pruebas en [calidad 42839960002](https://github.com/JOURT1/Assaylab_Front/actions/runs/42839960002).
- La migración `20261110144216_IndicesConsultaAuditoria` fue aplicada en Supabase mediante el asistente oficial y entrada oculta de las credenciales administrativa y migradora. La verificación posterior confirmó `Migracion aplicada.`; API live/ready y frontend devolvieron HTTP 200 en `127.0.0.1:5087` y `127.0.0.1:460`. El despliegue remoto permanece `PENDIENTE_DESPLIEGUE` porque no existe VPS/staging autorizado.
- Cierre: calidad backend [42846665698](https://github.com/JOURT1/Assaylab_Back/actions/runs/42846665698), gobierno backend [42846665750](https://github.com/JOURT1/Assaylab_Back/actions/runs/42846665750) y calidad frontend [42846723084](https://github.com/JOURT1/Assaylab_Front/actions/runs/42846723084) aprobados. GS-33 y GS-34 quedaron Finalizadas con comentario de evidencia verificado.
- Evidencia: [`../evidencias/T-041/README.md`](../evidencias/T-041/README.md).

## 2026-11-06 — T-006 / T-007 / T-051 / T-055 / T-056 — POLÍTICA OPERATIVA E INFRAESTRUCTURA

- Par publicado: `BE@4ecac52 + FE@5270db4` en `developer`; `main` no intervino.
- Se estableció como Definition of Done obligatoria: documentación, commit, push, CI y despliegue/verificación cuando exista un destino autorizado. `localhost`, push y CI no equivalen a despliegue.
- Arquitectura vigente: Angular 20 + .NET 10 + PostgreSQL 17; Supabase solo como PostgreSQL administrado temporal; SMTP genérico con Brevo comprobado. Objetivo: PostgreSQL 17 nativo en VPS, Zoho Mail para buzón corporativo y cuenta Brevo definitiva autenticada sobre `assaylabcenain.com.ec`.
- Validación: gobierno backend [42331422844](https://github.com/JOURT1/Assaylab_Back/actions/runs/42331422844), calidad backend [42331422756](https://github.com/JOURT1/Assaylab_Back/actions/runs/42331422756) con formato, build, 71/71 unitarias y 91/91 integraciones, y calidad frontend [42331462883](https://github.com/JOURT1/Assaylab_Front/actions/runs/42331462883) con seguridad, auditoría de producción sin vulnerabilidades, build y 150/150 pruebas.
- Estado operativo: `PENDIENTE_DESPLIEGUE` porque todavía no existe VPS/staging aprovisionado y autorizado. No se modificaron Supabase, DNS, Zoho, Brevo, Jira, datos ni secretos.
- Evidencia: [`../evidencias/T-006/politica-operativa-infraestructura-20261106.md`](../evidencias/T-006/politica-operativa-infraestructura-20261106.md).

## 2026-11-06 — T-002 / T-003 / T-010 / T-033 — PLANTILLA Y RETIROS HISTÓRICOS

- Par publicado: `BE@b09cf26 + FE@20d10a4` en `developer`; `main` no intervino.
- La importación del catálogo usa una plantilla descargable de tres columnas y el servidor rechaza cambios estructurales, columnas adicionales y códigos duplicados.
- Catálogo, usuarios y fórmulas incorporan doble confirmación y retiro lógico: dejan de utilizarse en procesos nuevos sin alterar documentos ni resultados anteriores.
- Solicitudes, cotizaciones, órdenes e informes conservan transiciones trazables de rechazo, baja, cancelación o anulación; no se agregó borrado físico genérico.
- Verificación: Back build 0/0, 71/71 unitarias y 2/2 pruebas del lector; Front build, seguridad, auditoría de ejecución sin vulnerabilidades y 150/150 pruebas. Recorrido visual con datos sintéticos, sin mutar datos reales.
- No hubo migraciones, cambios de Jira ni uso de credenciales. Evidencia: [`../evidencias/T-010/plantilla-retiros-historicos-20261106.md`](../evidencias/T-010/plantilla-retiros-historicos-20261106.md).

## 2026-11-06 — T-011 / T-012 / T-013 / T-014 — REVISIÓN DE SOLICITUD Y SEGUIMIENTO COMERCIAL

- Par publicado: `BE@7b10840 + FE@2500bed` en `developer`; `main` no intervino.
- Resultado: el cliente puede aprobar, solicitar correcciones con observaciones o rechazar la solicitud; solo las solicitudes aprobadas ingresan a generación de cotización.
- La bandeja de seguimiento distingue espera de respuesta, espera de pago, pagada, rechazada y baja. El cambio entre pestañas usa enrutamiento Angular y conserva la estructura visible durante la consulta.
- Verificación: Back build sin advertencias/errores y 71/71 pruebas unitarias; Front build, control preventivo, auditoría de dependencias de ejecución sin vulnerabilidades y 146/146 pruebas.
- La migración del flujo fue aplicada y verificada en Supabase durante la sesión de implementación. Jira no fue modificado.
- Evidencia: [`../evidencias/T-014/flujo-revision-solicitud-20261106.md`](../evidencias/T-014/flujo-revision-solicitud-20261106.md).

## 2026-11-06 — T-000 / T-042 / T-050 / T-052 — INTEGRACIÓN PUBLICADA Y ESTADO OPERATIVO CONFIRMADO

- Par de código: `BE@066e5b2 + FE@34a41ef`, confirmado directamente en `developer`; `main` no intervino.
- Resultado: fórmulas versionadas con constantes/dependencias/cálculos/casos; solicitudes y resultados universales; reconstrucción histórica separada; firma y sello independientes; correos HTML diferenciados; flujo comercial consolidado, feedback global y dashboard responsive.
- Verificación aprobada: Front `npm ci`, seguridad, auditoría de ejecución sin vulnerabilidades, build y 145/145 pruebas; Back restore bloqueado, build 0/0 y 68/68 unitarias.
- Estado operativo confirmado por el usuario: todas las migraciones de Supabase están aplicadas y al día; Brevo fue comprobado; los recorridos autenticados y las validaciones de fórmulas, firma, sello y PDF fueron completados.
- La sesión de publicación no repitió esas operaciones externas. Docker/Testcontainers no forma parte de la arquitectura operativa actual y su ausencia no reabre trabajo ya terminado.
- No quedan pendientes reportados dentro del alcance de esta entrega.
- Evidencia: [`../evidencias/T-000/cierre-integrado-2026-11-06.md`](../evidencias/T-000/cierre-integrado-2026-11-06.md). Jira no fue modificado.

## 2026-10-28 — T-000 — CONTROL DE COTEJO HISTÓRICO

- Publicado `BE@4637796 + FE@5c4cb86`: una edición de resultados históricos retira la marca de verificación; el servidor exige parámetro y valor en todas las filas antes de confirmarla.
- Verificaciones: build .NET sin advertencias, 64 unitarias, formato, build Angular, 134 pruebas frontend, control de seguridad y auditoría npm de dependencias de ejecución sin vulnerabilidades. La integración HTTP con PostgreSQL quedó compilada, no ejecutada porque el motor Docker local estaba apagado.
- Evidencia: [`../evidencias/T-000/control-verificacion-historica-20261028.md`](../evidencias/T-000/control-verificacion-historica-20261028.md). Los diez PDF y las 86 filas mantienen su estado pendiente de cotejo; no se alteró Jira ni la base de datos.
- Cierre de CI posterior: contrato OpenAPI regenerado en `BE@c4752e1`; QA backend `40907060309` aprobada con 64 unitarias y 86 integraciones PostgreSQL, gobierno `40907060277` aprobado; QA frontend `40740954131` aprobada. No implica validación institucional.

## 2026-10-28 — T-030 / T-032 / T-042 — RECORRIDO SINTÉTICO EN SUPABASE

- Se verificó en la interfaz el proceso `2026-00001` aprobado, se registró una confirmación de pago explícitamente simulada y se creó la OT con dos análisis. No existió transferencia bancaria.
- La sesión ADMIN tomó la OT y registró mediciones sintéticas para HUMEDAD y SODIO. El cálculo servidor V1 produjo `20.00 g/100 g` y `19.67 mg/100 g`; la bandeja pasó por 50 % y 100 % y la OT quedó `Enviada a informe`.
- Se creó la vista previa V1 en estado `En revisión`. No se emitió informe final, se cargó firma ni se enviaron correos. Este recorrido no prueba el trabajo de las cuentas de analista ni acepta el formato institucional.
- Se corrigió la apertura de PDF en la interfaz: la vista previa y los originales históricos se abren en un visor dentro del módulo. La navegación autenticada verificó apertura y cierre; la comparación visual con el formato institucional sigue pendiente.
- Evidencia y límites: [`../evidencias/T-030/recorrido-supabase-20261028.md`](../evidencias/T-030/recorrido-supabase-20261028.md). Jira no fue modificado.

## 2026-10-25 — T-000 / T-050 / T-052 — IMPORTACIÓN HISTÓRICA PREPARADA

- Se implementó un registro separado para informes originales emitidos fuera de AssayLab: PDF en PostgreSQL con SHA-256, fecha/número/muestra originales y cliente asociado. La transcripción de resultados se puede corregir con motivo e historial; el PDF original permanece inmutable.
- La interfaz interna permite registrar clientes con identificación simulada explícita cuando la fuente carece de una verificable, asociar una cuenta CLIENTE ya existente, importar el PDF y editar resultados. El portal solo consulta y descarga informes vinculados a su propia cuenta.
- Se preparó un manifiesto **privado local** de diez informes originales recibidos. Los PDF, nombres y metadatos no forman parte del repositorio ni de esta evidencia. La migración y la importación en Supabase siguen pendientes de ejecución con las credenciales administrativas del usuario; no se afirma que los diez registros estén cargados.
- Verificación local: compilación .NET Release sin errores, 62 pruebas unitarias, compilación Angular, 130 pruebas de frontend, formato .NET, migración EF sin cambios pendientes y control preventivo de seguridad. La prueba de integración de PostgreSQL para aislamiento del portal está implementada, pero no se pudo ejecutar localmente porque Testcontainers requiere un motor Docker disponible.
- Alcance: los PDF históricos conservan su procedencia original. Su registro no equivale a órdenes, resultados o informes emitidos dentro del flujo de AssayLab. La reconstrucción estructurada de cada proceso y la validación humana de resultados/formulaciones permanecen pendientes.

## 2026-10-23 — T-000 / T-042 / T-050 — FUENTES CONVERTIDAS A FLUJO OPERATIVO

- Resultado: los documentos recibidos dejaron de tratarse como una biblioteca visible y pasan a funcionar como especificación del producto. Se retiraron la ruta, interfaz e importador de documentos de referencia.
- Flujo implementado: OT enviada a informe → verificación de resultados completos → bandeja de informes → vista previa PDF con datos reales → emisión inmutable → almacenamiento privado, SHA-256 y descarga verificada.
- Configuración: plantilla versionada para informe de resultados; catálogo con 18 análisis; ocho fórmulas iniciales, incluida la fórmula de sodio comprobada contra el XLSX legible; captura directa permanece disponible para análisis sin fórmula.
- Históricos: los resultados conservan la versión de fórmula utilizada; las cotizaciones conservan precio e IVA; los documentos emitidos conservan su plantilla y archivo original.
- Interfaz: módulo Informes de resultados, acceso desde menú/dashboard, configuración de plantilla de informe y etiqueta explícita IVA (%); no se muestra lenguaje de prototipo.
- Verificación: build .NET sin advertencias; 59/59 unitarias, 2/2 pruebas específicas de PDF y 126/126 Angular aprobadas; OpenAPI actualizado. La regresión PostgreSQL completa no se ejecutó porque Docker/Testcontainers estaba apagado.
- Límites: 10 XLS cifrados requieren apertura segura y validación institucional antes de estructurar sus fórmulas/campos. Revisión/corrección, firma, QR, anulación, correo y publicación en portal continúan pendientes; T-042 y T-050 quedan parciales.
- Jira: no se modificaron incidencias, fechas, estimaciones, sprints ni estados desde esta sesión.

## 2026-10-23 — T-000 — FUENTES REALES IMPORTADAS

- Sesión / equipo / rol: `EQUIPO-01-20261022T1857Z-insumos-oficiales` / EQUIPO-01 / implementación.
- Resultado: migración `DocumentosReferenciaPrivadosT000` aplicada en Supabase; biblioteca interna habilitada e importación idempotente de las fuentes recibidas.
- Datos importados: 21/21 documentos creados, sin duplicados: 10 PDF, 10 XLS y 1 XLSX; 7.874.226 bytes, 21 archivos no vacíos y 21 huellas SHA-256 únicas.
- Seguridad: la contraseña se solicitó como entrada oculta y se eliminó del proceso; los documentos originales no ingresaron a Git. La metadata reside en Supabase y los binarios en el almacenamiento privado local configurado para la API.
- Verificación: `AssayLab.Provisioning` compiló sin advertencias ni errores; 59/59 pruebas unitarias aprobadas; el importador informó 21 creados y 0 existentes.
- Estado real: T-000 continúa parcial porque faltan X02/X03/X04 editables y la validación institucional de sus campos; la carga de las 21 fuentes recibidas sí está completada.
- Jira: sin modificar fechas, estimaciones, sprint ni estado.

## 2026-10-21 — T-040 — COMPLETADA TÉCNICAMENTE

- Sesión / equipo / rol: `EQUIPO-01-20261021T1932Z-cierre-tecnico` / EQUIPO-01 / implementación, QA automática y coordinación.
- Resultado: correcciones con motivo obligatorio e historial inmutable antes/después; cierre bloqueado por pendientes y transición idempotente `Completada → EnviadaAInforme`.
- Par final publicado: `BE@800a152 + FE@c6432d8` en `developer`.
- Pruebas: 59/59 unitarias, 77/77 integraciones PostgreSQL y 119/119 Angular 20; builds, formato y seguridad aprobados.
- CI: backend `39686310893`, gobierno backend `39686310876` y frontend `39687611854`.
- Navegador: recorrido visual con datos sintéticos; persistencia y reglas comprobadas separadamente contra PostgreSQL real. Dos defectos de estado/texto fueron corregidos y reprobados.
- Evidencia: `docs/evidencias/T-040/README.md`, dictamen QA y cuatro capturas sanitizadas.
- Límites: vista previa/PDF pertenecen a T-042; X04 oficial continúa en T-000.
- Jira: GS-30 y GS-31 se concilian a Finalizada sin modificar fechas, estimaciones ni sprint.

## 2026-10-21 — T-034 / R3 — COMPLETADA TÉCNICAMENTE

- Sesión / equipo / rol: `EQUIPO-01-20261021T1241Z-qa-r3` / EQUIPO-01 / QA de release y coordinación.
- Resultado: regresión desde aprobación/pago hasta OT, dos analistas, resultados directo y calculado, auditoría y avance 100 %.
- Par final publicado: `BE@9095a46 + FE@5206d7c` en `developer`; corrección visual funcional en `FE@54ff887`.
- Pruebas: 57/57 unitarias, 77/77 integraciones PostgreSQL y 115/115 Angular 20; builds, formato y seguridad aprobados.
- CI: backend `39661088442`, gobierno backend `39661088410` y frontend `39661448359`.
- Navegador: Docker desde base vacía y Playwright con dos analistas; capturas sanitizadas en `docs/evidencias/T-034/`.
- Defectos corregidos: escala decimal, estado técnico sin separar y autor ausente en la respuesta inmediata de guardado.
- Límites: formatos y fórmulas oficiales continúan en T-000; migraciones posteriores a T-007 todavía deben aplicarse al PostgreSQL compartido con credencial introducida de forma segura.
- Jira: GS-28 y GS-29 quedaron en Finalizada; verificación posterior sin operaciones y sin modificar fechas, estimaciones ni sprint.

## 2026-10-21 — T-032 — COMPLETADA TÉCNICAMENTE

- Sesión / equipo / rol: `EQUIPO-01-20261020T1832Z-resultados` / EQUIPO-01 / implementación y validación automática.
- Resultado: formulario dinámico, borradores con concurrencia optimista, cálculo servidor, auditoría por campo y avance/completado de OT.
- Par final publicado: `BE@fb29e6a + FE@88cae30` en `developer`.
- Pruebas: 57/57 unitarias, 77/77 integraciones PostgreSQL, 114/114 frontend, builds y seguridad aprobados.
- CI: backend `39558651114`, gobierno `39558651104` y frontend `39599217552`, todos aprobados.
- Navegador: Docker limpio, analista asignado, guardado de `7.15`, completado y OT al 100 %; capturas sanitizadas en `docs/evidencias/T-032/`.
- Límites: correcciones/cierre son T-040; regresión completa es T-034; fórmulas oficiales y formatos siguen en T-000.
- Jira: GS-26 y GS-27 se concilian a Finalizada sin modificar fechas, estimaciones ni sprint.

## 2026-10-20 — T-033 — COMPLETADA TÉCNICAMENTE COMO PROTOTIPO

- Sesión / equipo / rol: `EQUIPO-01-20261020T1736Z-formulas` / EQUIPO-01 / implementación y validación automática.
- Resultado: motor decimal seguro, versiones inmutables, activación serializable, permiso administrativo, migración, OpenAPI e interfaz Angular 20.
- Par final publicado: `BE@bdc0602 + FE@6dc642d` en `developer`; funcional `BE@efa0916 + FE@4d2104c`.
- Pruebas: formato/build, 54/54 unitarias, 76/76 integraciones PostgreSQL, 111/111 frontend, build y controles de seguridad aprobados.
- Evidencia: `docs/evidencias/T-033/README.md` y ADR `0002-motor-formulas-versionadas.md`.
- Límites: reglas oficiales y diez casos históricos permanecen en T-000; la interfaz muestra que es un prototipo no válido para emisión.
- QA: backend `39474769949` y frontend `39474938663`, ambos aprobados sobre checkout limpio.
- Jira: GS-64 se concilia a Finalizada sin modificar fechas, estimación ni sprint.

## 2026-10-19 — T-007 — COMPLETADA EN SUPABASE

- Sesión / equipo / rol: `EQUIPO-01-20261019T1453Z-supabase` / EQUIPO-01 / implementación y validación de entorno compartido.
- Resultado: PostgreSQL compartido operativo mediante Session Pooler con TLS, roles separados, propietarios normalizados, migraciones portables y ADMIN persistente.
- Código publicado: `BE@2179fbcd26afefdf9757ba887b874d74ce496c01` en `developer`.
- Pruebas: compilación sin advertencias, 42/42 unitarias, 73/73 integraciones PostgreSQL, readiness HTTP 200, reinicio de API y login ADMIN en Angular 20.
- CI: QA independiente `39291529101` y gobierno `39291528739`, ambos aprobados sobre el SHA funcional exacto.
- Evidencia: `docs/evidencias/T-007/entrega-portabilidad-20261016.md` y `docs/evidencias/T-007/compatibilidad-session-pooler-20261019.md`.
- Seguridad: credenciales introducidas únicamente en prompts enmascarados y `user-secrets`; ningún secreto incorporado a Git, logs o Jira.
- Límites: Supabase es temporal y solo aporta PostgreSQL; VPS, dominio y AWS permanecen en T-055/T-056.
- Jira: GS-75 se concilia a Finalizada sin modificar fechas, estimación ni sprint.

## 2026-10-19 — T-031 — COMPLETADA TÉCNICAMENTE

- Sesión / equipo / rol: `EQUIPO-01-20261019T0408Z-bandejas-analista` / EQUIPO-01 / implementación, QA automática y recorrido Playwright.
- Resultado: bandeja general, bandejas personales editables/completadas, avance, detalle y asignación no exclusiva con auditoría.
- Par publicado: `BE@e3715191a10bf6b65e6edcc2262447d221cc7cd9 + FE@1d28fa0d9669291a1d49034c2a9ee7df11fef5ff` en `developer`.
- Pruebas: 42/42 unitarias, 73/73 integraciones PostgreSQL, 104/104 frontend, build, formato, OpenAPI y seguridad aprobados.
- CI: backend `39268670056`, gobierno `39268670080` y frontend `39268669640`, todos aprobados.
- Navegador: recorrido real solicitud → cotización → aprobación → pago → OT → bandeja general → toma → `Mis editables`.
- Evidencia: `docs/evidencias/T-031/README.md` y tres capturas sanitizadas.
- Límites: captura de resultados y cierre técnico pertenecen a T-032; datos oficiales permanecen en T-000.
- Siguiente trabajo: T-033 puede avanzar; T-032 depende de T-031 y T-033.

## 2026-10-19 — T-044 — COMPLETADA TÉCNICAMENTE COMO PROTOTIPO

- Sesión / equipo / rol: `EQUIPO-01-20261019T0331Z-documento-ot` / EQUIPO-01 / implementación, QA automática y revisión visual PDF.
- Resultado: al crear la OT se genera un PDF versionado e inmutable, asociado uno a uno, con SHA-256 y descarga exclusiva para roles con `OT_BANDEJA`.
- Código publicado: `BE@7243172848f04844e2b11bd36c1d96c40f5c7bd5`; frontend Angular 20 no modificado funcionalmente.
- Pruebas locales: formato/build, 41/41 unitarias, 72/72 integraciones PostgreSQL, migración desde cero, plantilla v1→v2, permisos, idempotencia, integridad y OpenAPI.
- CI: QA backend `39196917345` y gobierno `39196917324` aprobados sobre el SHA funcional exacto.
- PDF: A4 de una página, texto extraíble y render a 150 DPI aprobado; captura en `docs/evidencias/T-044/orden-trabajo-prototipo.png`.
- Evidencia: `docs/evidencias/T-044/README.md`.
- Límites: el formato X03 y la aceptación PR-DOC-02 permanecen en T-000; el documento indica claramente que es un prototipo no válido para emisión.
- Siguiente trabajo: T-031, bandejas general y personal de analistas.

## 2026-10-18 — T-030 — COMPLETADA TÉCNICAMENTE

- Sesión / equipo / rol: `EQUIPO-01-20261018T2250Z-orden-trabajo` / EQUIPO-01 / implementación con QA automática independiente.
- Resultado: el pago confirmado crea en la misma transacción una OT única con el número de la solicitud y un detalle por muestra/análisis cotizado; notifica a analistas y bloquea la rectificación posterior.
- Código publicado: `BE@f6feb697396c17201315f546f37d82bbb28fd913`; frontend Angular 20 no modificado.
- Pruebas: formato y build sin advertencias, 41/41 unitarias, 72/72 integraciones PostgreSQL, concurrencia, permisos y OpenAPI aprobados.
- CI: gobierno `39175053417` y QA backend independiente `39175053398` aprobados.
- Evidencia: `docs/evidencias/T-030/README.md`.
- Límites: T-031 implementará bandejas y colaboración; T-044 generará el documento OT cuando se sustituya el prototipo X03.
- Siguiente trabajo: T-044 y T-031 están técnicamente habilitadas.

## 2026-10-18 — T-027 — R2 COMPLETADA TÉCNICAMENTE

- Sesión / equipo / rol: `EQUIPO-01-20261018T1610Z-qa-r2` / EQUIPO-01 / QA de release y coordinación.
- Resultado: regresión R2 aprobada sobre `BE@dacec8265d3d3a9e7a849ca95713d68be203b942 + FE@d9eb8db744a8d3b34823a7ff9f51c4cee3023f5b`.
- Pruebas: 39/39 unitarias, 72/72 integraciones PostgreSQL, 99/99 frontend, builds, OpenAPI y controles de seguridad aprobados.
- Navegador: activación de cliente, V1 emitida, aprobación, proceso `Aprobada`, confirmación de pago y estado final `Pagada` en una pila Docker limpia.
- Persistencia: API `Pagada` y un único registro en `assaylab.registro_pago`; cero defectos críticos o altos abiertos.
- Evidencia: `docs/evidencias/T-027/README.md` y cinco capturas sanitizadas.
- Limpieza: navegador cerrado; proyecto Compose, volúmenes y cuentas QA efímeras eliminados; cero contenedores de la ejecución restantes.
- Límites: datos sintéticos; T-000 conserva insumos institucionales y T-030 inicia Sprint 3 con la creación de OT.
- Jira: GS-19/GS-20 se concilian a Finalizada sin cambiar fechas, sprint ni estimaciones.

## 2026-10-18 — T-026 — COMPLETADA TÉCNICAMENTE

- Sesión / equipo / rol: `EQUIPO-01-20261017T2330Z-pago` / EQUIPO-01 / implementación, QA automatizada y documentación.
- Resultado: registro y rectificación administrativa de pago sobre cotización aprobada, con permiso, idempotencia, auditoría, notificación y estado visible en Procesos/portal.
- Par publicado: `BE@dacec8265d3d3a9e7a849ca95713d68be203b942 + FE@d9eb8db744a8d3b34823a7ff9f51c4cee3023f5b` en `developer`.
- Pruebas: 39/39 unitarias, 72/72 integraciones PostgreSQL, 99/99 frontend, OpenAPI, builds y controles de seguridad aprobados.
- CI: gobierno backend `39143079920`, QA backend `39143080035` y QA frontend `39143080135`.
- Evidencia autoritativa: backend `docs/evidencias/T-026/README.md`; el manual interno se mantiene en `docs/manuales/manual-interno-sprint-2.md`.
- Límite: T-030 creará la OT y aplicará el bloqueo de rectificación posterior; no existe pasarela ni conciliación bancaria.
- Siguiente trabajo: T-027 para ejecutar la regresión completa y cerrar técnicamente Sprint 2.

## 2026-10-17 — T-024 — COMPLETADA TÉCNICAMENTE

- Sesión / equipo / rol: `EQUIPO-01-20261017T2257Z-procesos` / EQUIPO-01 / implementación, controles automatizados y validación de navegador.
- Resultado: consulta paginada de procesos, filtros por cliente/identificación/orden, estado comercial, apertura de cotización, reenvío idempotente y nueva versión sin alterar el histórico.
- Par publicado: `BE@ac042c2b51690dc7773e7b0ac111ec84617c5347 + FE@978fec5f6a84dddae38aae931829be4fe92ed368` en `developer`.
- Pruebas: 37/37 unitarias, 71/71 integraciones PostgreSQL, 98/98 frontend, builds y controles de seguridad aprobados.
- CI: backend `39078227365`; frontend `39077950127`.
- Navegador: proceso emitido, importe persistido, reenvío confirmado y V2 en borrador comprobados con Playwright.
- Evidencia: `docs/evidencias/T-024/` con tres capturas sanitizadas.
- Límites: datos sintéticos; AWS SES continúa en T-051/T-056 y pago en T-026.
- Siguiente trabajo: T-026 y luego T-027 para cerrar el recorrido completo de Sprint 2.

## 2026-10-17 — T-025 Y T-021 — COMPLETADAS TÉCNICAMENTE

- Sesión / equipo / rol: `EQUIPO-01-20261017T1450Z-notificaciones` / EQUIPO-01 / implementación, controles automatizados y documentación.
- Resultado: notificaciones persistentes por destinatario, publicación por rol, lectura individual idempotente y campana Angular 20. Los eventos de decisión del cliente completan PR-POR-04 y permiten cerrar técnicamente T-021.
- Par publicado: `BE@be66cdd7a043d0c5dd33a735ed18d2c26422477b + FE@ebe88a536c8c6eea82c542222886019c4681a1b5` en `developer`.
- Pruebas: 37/37 unitarias, 70/70 integraciones PostgreSQL, 96/96 frontend, builds y controles de seguridad aprobados.
- CI: backend `39045154863`; frontend `39044694435`.
- Navegador: contador 1, apertura de bandeja, lectura HTTP 204, contador 0 y persistencia tras recarga.
- Evidencia: `docs/evidencias/T-025/` y `docs/evidencias/T-021/`.
- Límites: no se utilizó Supabase; la contraseña expuesta debe rotarse. Los eventos de pago, OT, análisis e informe se incorporarán en sus tareas propietarias.
- Siguiente trabajo: T-024, T-026 y luego T-027 para cerrar el recorrido completo de Sprint 2.

## 2026-10-17 — T-021 — NÚCLEO IMPLEMENTADO Y EN QA

- Sesión / equipo / rol: `EQUIPO-01-20261016T1415Z-portal-cliente` / EQUIPO-01 / implementación, QA independiente y documentación.
- Resultado: cuenta cliente sin contraseña enviada, activación de un uso, aislamiento por cliente, procesos propios, PDF verificado, decisiones idempotentes y portal Angular 20 con rutas separadas.
- Código local: `BE@86cc87753046502889433ed07201e2b3687329aa + FE@38f755747eac43342b3640eb8948c10c32bc6249`.
- Pruebas: backend format/build, 36/36 unitarias y 70/70 integraciones PostgreSQL; frontend seguridad, auditoría producción, build y 94/94; recorrido Playwright real con datos sintéticos.
- QA: frontend aprobado después de corregir cuentas multirrol, sesión previa y contraste. Backend del núcleo aprobado después de agregar y repetir 4/4 escenarios HTTP; PR-POR-04 continúa en T-025.
- Evidencia: `docs/evidencias/T-021/`; manual 1.1-prototipo de 6 páginas con capturas sanitizadas y SHA-256 reproducible.
- Límite: PR-POR-04 exige auditoría y notificación. La auditoría está lista; la notificación interna pertenece a T-025. Por ello T-021/GS-14 no se declara completamente cerrada todavía.
- Publicación: pendiente de autenticación interactiva de GitHub y comprobación de que `origin/developer` no avanzó; no se reescribirá historia.

## 2026-10-16 — T-021 — INICIO DEL PORTAL DEL CLIENTE

- Sesión / equipo / rol: `EQUIPO-01-20261016T1415Z-portal-cliente` / EQUIPO-01 / implementación.
- Base: T-013 cotización, T-022 correo local, T-023 documentos y T-028 manual disponibles; Angular permanece en 20.
- Alcance reservado: enlace de activación de un solo uso, cuenta CLIENTE persistente, aislamiento, procesos propios, documento vigente y respuesta aprobar/rechazar/recotizar.
- Recursos: BE, FE, migraciones y contrato del portal. T-007 liberó esos recursos sin ocultar su validación Supabase pendiente.
- Estado Jira previsto: GS-14/GS-15 pasan a En curso al verificar la reserva publicada; no se alteran fechas, sprint ni estimaciones.

## 2026-10-16 — T-007/T-008 — PUBLICADAS Y EN QA

- Sesión / equipo / rol: `EQUIPO-01-20261016T0605Z-fundacion-portable` / EQUIPO-01 / implementación y coordinación.
- Resultado backend: PostgreSQL 17 portable, historia EF en esquema `assaylab`, roles mínimos, Data Protection compartido, migrador, aprovisionamiento único, respaldo/restauración y Docker local reproducible.
- Resultado frontend: Angular 20 conservado; navegación, dashboard y textos saneados; módulos futuros retirados del menú; estado neutral y contenedor Nginx con proxy a la API.
- Código publicado: `BE@3e66aed6dba2ba8b47da198a90d6aa3b796b8b02 + FE@d8acfac46247ee186e2383e0d9aee857386e78e0`.
- Pruebas: backend 33/33 unitarias y 65/65 integraciones PostgreSQL; frontend 70/70, build, control preventivo y cero vulnerabilidades de producción; Docker desde volumen vacío, login y recorrido Playwright aprobados.
- Evidencia: `docs/evidencias/T-007/`, `docs/evidencias/T-008/` y `docs/operaciones/POSTGRESQL_PORTABLE.md`.
- QA independiente: runs `38910649081` (backend), `38910649145` (gobierno) y `38910643835` (frontend) aprobados sobre los SHAs exactos.
- Límites: Supabase real no se conecta hasta rotar la credencial expuesta; por ello T-007 permanece En QA. T-008 queda completada.
- Jira: GS-76 Finalizada; GS-75 En curso/en-qa. GS-14/15/17/18/19/20 se reconciliaron a Tareas por hacer porque T-021/T-026/T-027 aún no están implementadas; fechas, estimaciones y sprints intactos.
- Siguiente paso: validar T-007 en Supabase con secreto rotado y comenzar T-021.

## 2026-10-15 — T-028 — MANUAL V1 COMPLETADO COMO PROTOTIPO

- Sesión / equipo / rol: `EQUIPO-01-20261015T1730Z-manual-v1` / EQUIPO-01 / documentación y revisión independiente.
- Resultado: fuente Markdown corregida, generador reproducible y PDF de cuatro páginas marcado como prototipo; incluye activación, acceso, cambio de clave, cotización, decisiones y seguridad.
- Código y CI: `BE@fd6442822c9088ce8df6a83ac02b9c7b0e861d84`; QA backend 38778726690 y gobierno 38778726642 aprobadas.
- Pruebas: mismo SHA-256 en dos generaciones; 4/4 páginas renderizadas e inspeccionadas; texto extraíble; sin cifrado, datos reales, URL, IP, correo, secretos ni tokens. GS-60 Finalizada y verificada sin operaciones pendientes.
- Evidencia: `docs/evidencias/T-028/README.md`, capturas sanitizadas y `docs/manuales/manual-cliente-v1-prototipo.pdf`.
- Límites: URL, soporte, capturas reales, aprobación del laboratorio y carga/adjunto quedan vinculados a T-021 y decisiones externas.
- Siguiente paso: reservar e implementar T-021 sobre T-013/T-022/T-023/T-028 ya disponibles.

## 2026-10-15 — T-023 — MOTOR DOCUMENTAL CERRADO TÉCNICAMENTE

- Sesión / equipo / rol: `EQUIPO-01-20261015T1619Z-documentos-pdf` / EQUIPO-01 / implementación, revisión y coordinación.
- Resultado: QuestPDF integrado; plantillas JSON versionadas; PDF de cotización generado al emitir; archivo inmutable fuera del repositorio; metadatos y SHA-256 en PostgreSQL; descarga autorizada; UI Angular 20 para plantillas y descarga.
- Código probado: `BE@c45f4f8f374640dce14aff6c29d036f61e865fe8 + FE@8f700b2c364544f33df739f4d9ff2c74aaaaf15a`.
- Pruebas: CI backend 38775701846 con 33/33 unitarias y 62/62 integraciones PostgreSQL; CI frontend 38775219641 con 66/66; build, formato, seguridad, migraciones, readiness y revisión visual del PDF aprobados.
- Evidencia: `docs/evidencias/T-023/cierre-tecnico-20261015.md`, PDF ficticio, captura renderizada y `docs/adr/0001-motor-pdf-cotizaciones.md`.
- Defectos corregidos: validación hexadecimal, activación atómica, configuración de prueba, contrato de auditoría, recuperación de emisiones previas y rutas físicas únicas.
- Límites: X02 oficial y aceptación de la empresa, portal del cliente, respaldo/restauración del volumen y revisión de licencia comercial siguen trazados en T-000/T-021/T-055.
- Siguiente paso: cerrar T-028 y comenzar T-021 sobre el motor documental ya publicado.

## 2026-10-15 — T-022 — CORREO LOCAL CERRADO TÉCNICAMENTE

- Sesión / equipo / rol: `EQUIPO-01-20261015T1410Z-correo-local` / EQUIPO-01 / implementación y coordinación.
- Resultado: outbox PostgreSQL, plantillas versionadas, contenido protegido, recuperación atómica, worker concurrente, proveedor `.eml` restringido y reintento manual autorizado.
- Código publicado: `BE@0f7880547b1871327e295b516de0a9582f4bb499`.
- Pruebas: formato, build Release sin advertencias, modelo EF alineado, 33/33 unitarias, 61/61 integraciones PostgreSQL y gobierno aprobados en CI del SHA exacto.
- Evidencia: `docs/evidencias/T-022/entrega-en-qa-20261015.md`.
- Límites: SES, adjuntos reales, rebotes y quejas permanecen en T-051.
- Siguiente paso: T-023 tiene migraciones y plantillas liberadas; T-028 puede continuar en paralelo documental.

## 2026-10-15 — T-020 — VERSIONAMIENTO CERRADO TÉCNICAMENTE

- Sesión / equipo / rol: `EQUIPO-01-20261015T0616Z-versionamiento` / EQUIPO-01 / implementación, QA independiente y coordinación.
- Resultado: Vn+1 persistida, snapshot congelado, motivo, concurrencia, idempotencia, historial Angular 20 y reemplazo únicamente al emitir la nueva versión.
- Código probado: `BE@c678e2165bc4784e97a48a5818d6343900391a83 + FE@fbaa720251079114687b3378e2dd1fd1d2bbe3e5`; contrato corregido en `BE@78eef26db31cbbeea7d2d877e32b7a81d289892f`.
- Pruebas: 33/33 unitarias BE, 57/57 integraciones PostgreSQL, 57/57 FE, CI verde, OpenAPI contractual y recorrido real V1 → V2 → recarga con consola limpia.
- Evidencia: `docs/evidencias/T-020/cierre-tecnico-20261015.md` y cuatro capturas sanitizadas.
- Límites: decisiones de aprobación/recotización pertenecen a T-021; documento y hash pertenecen a T-023.
- Siguiente paso: T-022, después T-023/T-028 y T-021.

## 2026-10-15 — T-013/T-014/T-016 — R1 CERRADO TÉCNICAMENTE

- Sesión / equipo / rol: `EQUIPO-01-20261015T0600Z-qa-r1` / EQUIPO-01 / implementación, QA independiente y coordinación.
- Resultado: cotización persistente V1, precios congelados, edición concurrente, emisión idempotente, interfaz Angular 20, recuperación tras recarga y cierre de R1.
- Código probado: `BE@2356c2d52498be190c23dc56407d7dd824d02cf1 + FE@9e8a5cf35b2cf70ca0e50c54232030bbdb4b087c`.
- Pruebas: 30/30 unitarias BE, 54/54 integraciones PostgreSQL, 52/52 FE, builds y controles de seguridad, tres workflows remotos verdes y recorrido Playwright completo con consola limpia.
- Evidencia: `docs/evidencias/T-013/cierre-tecnico-20261015.md`, `T-014/cierre-tecnico-20261015.md`, `T-016/cierre-r1-20261015.md`, dictamen independiente y cuatro capturas sanitizadas.
- Defecto corregido: la UI no reconstruía de forma confiable un borrador o emisión existente al volver a la solicitud; ahora consulta el historial del proceso y recupera la última versión.
- Observaciones no bloqueantes: documentar cabeceras en OpenAPI, uniformar ProblemDetails, acotar idempotencia por cotización y facilitar recarga directa tras 412.
- Límites: precios, impuesto y datos sintéticos; PDF, correo, portal, notificaciones y pago pertenecen a Sprint 2.
- Siguiente paso: T-020 reservada y en implementación; después se avanza T-022/T-023/T-028 y el portal T-021.

## 2026-10-14 — T-011/T-012 — FORMATO S09 IMPLEMENTADO Y RECORRIDO

- Sesión / equipo / rol: `EQUIPO-01-20261011T0039Z-coordinacion` / EQUIPO-01 / coordinación, implementación y QA de navegador.
- Reserva: T-006 continúa activa únicamente hasta conciliar la evidencia publicada con Jira y la copia documental del frontend.
- Resultado: backend S09 completo y aditivo; frontend Angular 20 por secciones; datos de informe independientes; dos muestras; bloques condicionales; análisis; entrega; validación y recarga persistente.
- Código probado: `BE@efdaa165a9f5c7b02092c1f8a6cdbd47ae7fda05 + FE@f7225121404e13d7ff8815aa3c770867109ecfca`.
- Pruebas: backend formato/build aprobados, 27/27 unitarias y 52/52 integraciones PostgreSQL en CI; frontend 42/42, build, seguridad y CI verde. Recorrido Playwright con 0 errores y 0 advertencias de consola.
- Evidencia: `docs/evidencias/T-011/cierre-tecnico-20261011.md` y `docs/evidencias/T-012/cierre-tecnico-20261011.md`, incluidas ocho capturas sanitizadas.
- Defectos encontrados y corregidos: falsa concurrencia 412 después de validar; respuesta 500 para enum ordinal inválido; respuestas tardías del catálogo que podían sobrescribir selección vigente; pérdida de campos S09 en actualización parcial.
- Límites: mínimos de negocio y asignación de análisis por muestra pendientes de confirmación; catálogo y valores sintéticos; documento prototipo no válido para emisión.
- Jira: GS-6 y GS-7 conciliadas en EN_QA mediante simulación, aplicación y verificación idempotente. Solo se añadieron comentarios de evidencia; fechas, estimaciones y sprints no se modificaron.
- Siguiente paso: conciliar GS-6/GS-7 sin ocultar límites e iniciar T-013/T-014 para completar R1 con cotización.

## 2026-10-11 — T-002/T-003/T-006/T-010/T-011/T-012 — CIERRE TÉCNICO LOCAL

- Sesión / equipo / rol: `EQUIPO-01-20261011T0039Z-coordinacion` / EQUIPO-01 / coordinación, implementación y QA automatizada.
- Reserva: T-006 activa para la reconciliación integral; cubre los recursos compartidos de esta ronda.
- Resultado: corregidas identidad/recuperación, gobierno directo en `developer`, permisos y auditoría de catálogo, contrato persistente de solicitudes y reconstrucción Angular 20.
- Código probado: `BE@5ba84cd69063332138173f081d275d71970bdf3e + FE@4980ff19f7a904690a713ddb50c039a6cc4fa1b6`.
- Pruebas: backend build Release 0 advertencias, 24/24 unitarias y 42/42 integraciones PostgreSQL; migraciones desde cero y sin cambios pendientes. Frontend 34/34, build, control preventivo y 0 vulnerabilidades de ejecución altas.
- Evidencia: `docs/evidencias/T-002`, `T-003`, `T-006`, `T-010`, `T-011` y `T-012`.
- Estado real: código y regresión local completos; aún no se declara cierre Jira hasta publicar, comprobar CI y adjuntar el recorrido de navegador.
- Jira: lectura en vivo previa sin escrituras; GS-2, GS-4, GS-6, GS-7, GS-57 y GS-72 continúan En curso. Fechas, estimaciones y sprints intactos.
- Siguiente paso: sincronizar esta planificación, publicar sin fuerza, comprobar CI y capturas, conciliar Jira de forma idempotente y liberar la reserva.

## 2026-10-08 — ROTACIÓN SEMANAL Y AGENTE QA AUTOMÁTICO — FINAL
- Sesión / rol: coordinación de flujo + `AGENTE_QA_AUTOMATICO`; las computadoras dejan de ser dueñas de tareas.
- Reserva: se liberan las reservas activas heredadas; la nueva cola no tiene preasignación y se reserva justo al iniciar.
- Resultado: Justin trabaja la semana 5–11 oct, Jhoel la 12–18 oct y luego alternan; workflows BE/FE emiten dictamen QA automático y artefactos.
- Estado real: política y automatización publicadas. Un verde general no cierra criterios E2E/manuales ausentes.
- Repos, ramas y commits: `developer` en BE y FE, publicados en los commits de esta entrega.
- Pruebas previas al push: YAML y 28/28 pruebas de herramientas correctas; `git diff --check` correcto. La ejecución local de producto quedó bloqueada por falta de SDK .NET 10.0.401 y un binario `esbuild.exe` bloqueado por Windows; el push dispara el agente QA en Linux y su resultado se registra en el cierre posterior.
- Pendientes: seguir `TURNOS_Y_COLA.md`; cerrar cada tarea cuando su prueba específica esté implementada y aprobada.
- Jira actualizado: `GS-2`, `GS-72`, `GS-4`, `GS-57`, `GS-6`, `GS-7` y `GS-60` sin responsable y etiquetadas para QA/cola; GS-2, GS-4, GS-6 y GS-7 reabiertas a En curso por QA técnica pendiente. Sin cambios de fechas, sprints ni estimaciones.

## 2026-10-08 — HISTÓRICO Y ATRIBUCIÓN JIRA — FINAL
- Sesión / equipo / rol: `EQUIPO-02-20261008-coordinacion` / EQUIPO-02 / `COORDINACION` + `DOCUMENTACION`.
- Reserva: no se inicia implementación de producto; conciliación autorizada expresamente por el usuario.
- Resultado: creado `HISTORICO_TAREAS_Y_APORTES.md` con tareas completadas, avances integrados y evidencia de Jhoel Suárez; actualizado el estado del proyecto y la bitácora Jira.
- Estado real de la tarea: conciliación completada. No se declararon completas tareas que aún tienen QA o revisión pendiente.
- Repos, rama(s) y commits publicados: backend `developer` y copia documental de frontend `developer` en los commits de esta entrega.
- Cambios locales NO publicados: ninguno previsto al finalizar la sincronización.
- Pruebas ejecutadas: lectura de `origin/developer`; conteo de autores; verificación Jira antes/después; `git diff --check`; verificación de la copia documental.
- Fallos conocidos / preexistentes: Jira figura Done para GS-4, GS-6 y GS-7 mientras el plan técnico conserva pendientes de QA; la discrepancia quedó documentada, sin reabrir incidencias automáticamente.
- Pendientes: cerrar los criterios técnicos enumerados en el histórico y reconciliar los estados solo con nueva evidencia.
- Siguiente paso exacto: continuar QA de T-003, T-006, T-010, T-011 y T-012; terminar T-028.
- Jira actualizado: sí. GS-72, GS-4, GS-57, GS-6, GS-7 y GS-60 asignadas a Jhoel Suárez; GS-52 conserva responsable y documenta la QA de Jhoel. No se tocaron fechas, estimaciones ni sprints.

## 2026-10-01 — T-002 (GS-2) — PARCIAL (USER-SECRETS Y AUTORIZACION VIGENTE)
- Sesion / equipo / rol: `EQUIPO-01-20261001T1800Z-identidad` / EQUIPO-01 / `IMPLEMENTACION` + coordinacion de evidencia.
- Reserva: T-002 sigue `ACTIVA`; no se integra por falta de dictamen independiente efectivo.
- Resultado: publicada `origin/feat/T-002-identidad@ce39e6f`. La API autoriza contra el usuario y roles vigentes, de modo que un JWT anterior no conserva permisos si el usuario fue deshabilitado o si se le retiraron roles. La semilla local ahora acepta usuarios internos por rol desde `dotnet user-secrets`; se agrego `scripts/configurar-usuarios-locales.ps1`.
- Estado real de la tarea: correccion disponible remotamente; integracion pendiente de QA independiente. Los agentes QA cortos lanzados no respondieron y fueron interrumpidos.
- Repos, rama(s) y commits publicados: BE `origin/feat/T-002-identidad@ce39e6f`.
- Cambios locales NO publicados: ninguno de T-002 en su worktree.
- Pruebas ejecutadas: `dotnet build AssayLab.sln -c Release --no-restore -m:1 -p:UseSharedCompilation=false -nodeReuse:false` OK 0/0; `dotnet format AssayLab.sln --verify-no-changes --no-restore --verbosity minimal` OK; `PermisosTests` 7/7 OK; `AutorizacionVigenteTests` + `RotacionSesionPostgreSqlTests` 3/3 OK con PostgreSQL/Testcontainers.
- Fallos conocidos / preexistentes: faltan auditoria explicita de login/fallos/cambios de rol, CORS, recuperar/restablecer con token real de un solo uso, OpenAPI de seguridad y validaciones mas estrictas.
- Pendientes: QA independiente efectiva de `ce39e6f`; decidir si se integra como incremento parcial o se corrigen antes todos los pendientes de seguridad.
- Siguiente paso exacto: revision independiente corta de `ce39e6f`, luego integracion o nueva correccion.
- Jira actualizado: no; sin cierre por falta de QA.

## 2026-10-01 — T-002/T-003/T-006 — PARCIAL (CORRECCIONES PUBLICADAS, QA PENDIENTE)
- Sesion / equipo / rol: `EQUIPO-01-20261001T1700Z-coordinacion` / EQUIPO-01 / `COORDINACION`.
- Reserva: T-002 y T-003 siguen `ACTIVA`; no se integran por falta de dictamen independiente efectivo. T-006 sigue `ACTIVA` para seguimiento/documentacion.
- Resultado: T-002 quedo publicada en `origin/feat/T-002-identidad@ba470da` con correcciones de refresh; T-003 quedo publicada en `origin/fix/T-003-contrato-usuarios@167407c` con contrato de usuarios alineado (`claveInicial`, `activo`) y limpieza de imports de formularios. Postgres local sigue activo en Docker.
- Estado real de la tarea: correcciones disponibles remotamente; integracion pendiente. Los agentes QA lanzados en esta ronda no respondieron a solicitudes de estado y fueron interrumpidos para no dejar procesos colgados; no se declara aprobacion independiente.
- Repos, rama(s) y commits publicados: BE `origin/feat/T-002-identidad@ba470da`; FE `origin/fix/T-003-contrato-usuarios@167407c`; BE/FE `developer` conservan documentacion de seguimiento publicada.
- Cambios locales NO publicados: ninguno previsto tras publicar esta entrega de documentacion.
- Pruebas ejecutadas por coordinacion: BE T-002 `dotnet build AssayLab.sln -c Release --no-restore -m:1 -p:UseSharedCompilation=false -nodeReuse:false` OK 0/0; `dotnet format AssayLab.sln --verify-no-changes --no-restore --verbosity minimal` OK. FE T-003 `npm run test:ci` OK 12/12; `npx ng build assaylab-front --output-path dist/assaylab-front-verify` OK. Un `npm run build` paralelo previo fallo por EPERM sobre `dist` mientras Karma usaba archivos; se considero incidencia local de concurrencia y se repitio secuencialmente en otra salida.
- Fallos conocidos / preexistentes: T-002 aun requiere invalidacion de JWT ya emitidos por usuario deshabilitado/cambio de roles, auditoria de login/fallos/cambios de rol, CORS, recuperar/restablecer, OpenAPI de seguridad y validaciones. T-003 debe rebasarse/mezclarse con `developer` antes de integrar para conservar la documentacion Angular 20 y probarse contra API integrada.
- Pendientes: QA independiente efectiva de T-002 y T-003; si aprueban, integracion en `developer`; luego semilla local configurable para usuarios por rol sin contrasenas fijas; despues arranque API+SPA para prueba manual.
- Siguiente paso exacto: crear checkout limpio para QA de `ba470da` y `167407c`, con timeout explicito para Testcontainers/Karma; no cerrar Jira hasta integrar y verificar.
- Jira actualizado: no; sin cierre ni cambio de estado por falta de QA completa.

## 2026-10-01 — T-006 (GS-72) — PARCIAL (SEGUIMIENTO OPERATIVO)
- Sesion / equipo / rol: `EQUIPO-01-20261001T1600Z-coordinacion` / EQUIPO-01 / `COORDINACION`.
- Reserva: `ACTIVA`; se conserva porque T-002 y T-003 siguen en correccion y revision.
- Resultado: se agrego `docs/planificacion/SEGUIMIENTO_OPERATIVO.md` con estado ejecutable, Docker/PostgreSQL local, usuarios locales propuestos por rol sin contrasenas fijas, tareas inmediatas, subtareas y bloqueos externos. Se corrigio la guia de desarrollo para mantener Angular 20 como decision vigente.
- Estado real: Postgres local `assaylab-postgres-dev` esta disponible en `127.0.0.1:54329`; la API y el frontend no quedan levantados de forma persistente por el entorno del agente. T-002 tiene correccion publicada para reuso de refresh; T-003 esta corrigiendo contrato `claveInicial`/`activo`.
- Repos, rama(s) y commits publicados: BE `developer` con este cambio de coordinacion.
- Cambios locales NO publicados: ninguno previsto al publicar esta entrega.
- Pruebas ejecutadas: verificacion de contenedor Docker activo; busqueda de referencias desactualizadas a Angular mayor; sin pruebas de producto porque no cambia codigo ejecutable.
- Fallos conocidos / preexistentes: T-002 aun requiere revision independiente, invalidacion de sesiones por usuario deshabilitado/cambio de roles, auditoria de login/fallos/cambios de rol, CORS, recuperacion/restablecimiento, validaciones y OpenAPI de seguridad. T-003 aun requiere build/test limpio e integracion BE+FE.
- Pendientes: sincronizar copia de planificacion en frontend tras publicar el commit; cerrar revision independiente de T-002; terminar y revisar T-003; luego preparar semilla local configurable de usuarios por rol.
- Siguiente paso exacto: ejecutar la sincronizacion de planificacion hacia frontend y continuar revision/correccion de T-002 y T-003.
- Jira actualizado: no; GS-72 sigue pendiente de reconciliacion segura porque la etiqueta `plan-T-006` no esta disponible.

## 2026-09-30 — T-001a (GS-52) — FINAL técnico
- Sesión/equipo: EQUIPO-01-20260930T2023Z-coordinacion; revisión por agente separado EQUIPO-01-20260930T2023Z-qa.
- Resultado: QA independiente desde checkout limpio aprobada e integración publicada en developer, merge d46009d y evidencia d19541d.
- Pruebas: restore/build Release 0 errores y advertencias, 3/3 pruebas, format, HTTP dev/producción local, contrato OpenAPI, correlación y ProblemDetails 404. Ver docs/evidencias/T-001a/qa-independiente-20260930.md.
- Verificación integrada: dotnet test Release 3/3 y dotnet format salida 0. No cambios locales sin publicar de esta tarea.
- Reserva COMPLETADA. Jira: cierre pendiente de reconciliación, no reimplementar.
- No se probó EQUIPO-02 ni Linux; usuario sustituyó ese bloqueo por QA independiente y checkout limpio. CI corresponde a T-001c. No producción.
- Siguiente paso: T-001b reservada en feat/T-001b-persistencia, recursos MIGRACIONES y SHARED-BE.

## 2026-09-29 — T-001a (GS-52) — PARCIAL (ARQUITECTURA APROBADA)
- Sesión / equipo / rol: `EQUIPO-01-20260929T1659Z-codex` / EQUIPO-01 / `ARQUITECTURA`.
- Reserva: `LIBERADA` para que EQUIPO-02 reserve y ejecute la QA pendiente.
- Resultado: ARQ-001/002/003 corregidos y re-revisión aprobada sobre un segundo worktree limpio en BE@`541961f`.
- Estado real de la tarea: `EN_QA`; arquitectura aprobada, todavía no integrada.
- Repos, rama(s) y commits publicados: BE `feat/T-001a-solucion-base@541961f`; dictamen actualizado en `docs/evidencias/T-001a/revision-arquitectura-20260929.md` de `developer`.
- Cambios locales NO publicados (no disponibles para la otra computadora): ninguno.
- Pruebas ejecutadas (comando, commit, resultado): checkout limpio con 0 archivos CRLF; restore OK; build Release 0 advertencias / 0 errores; xUnit 3/3; format OK; paquetes vulnerables 0; contrato OpenAPI igual al documento servido al excluir `servers`; `/health/live` 200 exacto; ProblemDetails 404 con correlación; 0 archivos sin salto final.
- Fallos conocidos / preexistentes: ninguno en el alcance de T-001a. Observación no bloqueante: D-04 sigue pendiente antes de T-011.
- Pendientes: EQUIPO-02 reserva T-001a para QA, repite build/test/health; luego INTEGRACION incorpora en `developer` y cierra Jira/reserva.
- Siguiente paso exacto: EQUIPO-02 crea una reserva `ACTIVA` con rol `QA` sobre `541961f` y ejecuta los comandos de la evidencia.
- Condiciones para transferir: si QA aprueba, transferir a `INTEGRACION`; si falla, devolver a `IMPLEMENTACION` con evidencia.
- Jira actualizado: sí, GS-52 continúa `En curso`, con etiqueta `en-qa` y comentario de aprobación de arquitectura.

## 2026-09-29 — T-001a (GS-52) — PARCIAL (CORRECCIÓN DE REVISIÓN)
- Sesión / equipo / rol: `EQUIPO-01-20260929T1656Z-codex` / EQUIPO-01 / `IMPLEMENTACION`.
- Reserva: `TRANSFERIDA` a `EQUIPO-01-20260929T1659Z-codex` para re-revisión de arquitectura.
- Resultado: corregidos ARQ-001/002/003: política `.gitattributes` reproducible, contrato `contracts/openapi.v1.json` y salto final del proyecto de pruebas.
- Estado real de la tarea: `EN_REVISION`; corrección publicada, todavía no integrada.
- Repos, rama(s) y commits publicados: BE `feat/T-001a-solucion-base@541961f`.
- Cambios locales NO publicados (no disponibles para la otra computadora): ninguno.
- Pruebas ejecutadas (comando, commit, resultado): build Release 0/0; xUnit 3/3; format OK en el worktree de implementación. La prueba determinante se repetirá en checkout nuevo.
- Fallos conocidos / preexistentes: ninguno adicional observado; pendiente confirmar la corrección fuera del worktree original.
- Pendientes: re-revisión limpia y validación física en EQUIPO-02.
- Siguiente paso exacto: ARQUITECTURA crea un worktree nuevo sobre `541961f`, repite restore/build/test/format y contrasta el OpenAPI servido con el contrato.
- Condiciones para transferir: revisión aprobada o nuevos hallazgos documentados.
- Jira actualizado: conserva `en-revision`; comentario final tras la re-revisión.

## 2026-09-29 — T-001a (GS-52) — PARCIAL (REVISIÓN DE ARQUITECTURA)
- Sesión / equipo / rol: `EQUIPO-01-20260929T1653Z-codex` / EQUIPO-01 / `ARQUITECTURA`.
- Reserva: `TRANSFERIDA` a `EQUIPO-01-20260929T1656Z-codex` para corregir los hallazgos.
- Resultado: revisión independiente ejecutada sobre un worktree limpio y detached en BE@`b61bf84`; cambios solicitados antes de integrar.
- Estado real de la tarea: `EN_REVISION`, no aprobada todavía.
- Repos, rama(s) y commits publicados: código revisado BE `feat/T-001a-solucion-base@b61bf84`; dictamen en `docs/evidencias/T-001a/revision-arquitectura-20260929.md` de `developer`.
- Cambios locales NO publicados (no disponibles para la otra computadora): ninguno.
- Pruebas ejecutadas (comando, commit, resultado): restore OK; build Release 0 advertencias / 0 errores; xUnit 3/3; paquetes vulnerables 0; `dotnet format --verify-no-changes` FALLÓ en checkout limpio por finales CRLF incompatibles con `.editorconfig`.
- Fallos conocidos / preexistentes: faltan `.gitattributes`/normalización reproducible, `contracts/openapi.v1.json` y salto final en `tests/AssayLab.UnitTests/AssayLab.UnitTests.csproj`.
- Pendientes: corregir los tres hallazgos, publicar nueva cabeza de rama y repetir la revisión desde otro checkout limpio; EQUIPO-02 sigue pendiente.
- Siguiente paso exacto: la sesión de implementación corrige únicamente los hallazgos y transfiere de nuevo a `ARQUITECTURA`.
- Condiciones para transferir: build/test/format aprobados desde checkout limpio y contrato OpenAPI presente.
- Jira actualizado: pendiente de comentar este dictamen.

## 2026-09-29 — T-001a (GS-52) — PARCIAL
- Sesión / equipo / rol: `EQUIPO-01-20260929T1546Z-codex` / EQUIPO-01 / `IMPLEMENTACION`.
- Reserva: `ACTIVA`, actualizada con la rama y el commit publicados.
- Resultado: solución `AssayLab.sln` en .NET 10 con proyectos Domain, Application, Infrastructure, Api y UnitTests; dependencias de Clean Architecture; `global.json`, `.editorconfig`, `.gitignore` y README; logs JSON; correlación; `ProblemDetails`; OpenAPI solo en desarrollo; `/health/live`; value object `NumeroOrden` y pruebas reales.
- Estado real de la tarea: `EN_REVISION`; implementación terminada en rama, todavía no integrada en `developer`.
- Repos, rama(s) y commits publicados: BE `feat/T-001a-solucion-base` — código `b8d27de`, evidencia `b61bf84`. FE sin cambios de producto.
- Cambios locales NO publicados (no disponibles para la otra computadora): ninguno.
- Pruebas ejecutadas (comando, commit, resultado): BE@`b8d27de`; `dotnet build AssayLab.sln -c Release --no-restore -m:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` — 0 advertencias / 0 errores; `dotnet test AssayLab.sln -c Release --no-build -m:1 -p:UseSharedCompilation=false -nodeReuse:false --logger "console;verbosity=normal"` — 3/3 aprobadas; `dotnet format AssayLab.sln --verify-no-changes --no-restore --verbosity minimal` — OK; verificación manual de salud, OpenAPI, correlación y ProblemDetails — OK. Detalle en `docs/evidencias/T-001a/README.md` de la rama.
- Fallos conocidos / preexistentes: línea base sin solución arrojaba MSB1003, resuelto por esta implementación. Ningún fallo conocido en el resultado publicado.
- Pendientes: revisión de `ARQUITECTURA` por otra sesión; ejecutar build, test y `/health/live` en EQUIPO-02; después integración a `developer`, revalidación y cierre.
- Siguiente paso exacto: una sesión con rol `ARQUITECTURA` revisa `origin/feat/T-001a-solucion-base@b61bf84`; EQUIPO-02 valida los criterios; si ambos aprueban, `INTEGRACION` actualiza la rama contra `origin/developer`, repite pruebas e integra.
- Condiciones para transferir: conservar la reserva T-001a hasta revisión; no iniciar T-001b porque depende de T-001a integrada y completada.
- Jira actualizado: sí, GS-52 asignada, en `En curso`, con etiqueta `en-revision` y comentario de evidencia.

## 2026-09-29 — SINCRONIZACION JIRA (épicas GS-1, GS-5, GS-16, GS-23, GS-32, GS-47) — FINAL
- Sesión / equipo / rol: EQUIPO-01 (Cristian), agente Claude, rol `COORDINACION`.
- Reserva: no aplica (coordinación).
- Resultado: acceso a Jira confirmado; plan aplicado: 50 descripciones ampliadas y etiquetadas, 21 incidencias nuevas GS-51…GS-71, 63 dependencias `Blocks`. Estimaciones, fechas, sprints y estados originales sin cambios (verificado). D-10, D-11 y D-12 resueltas. Guía `PUESTA_EN_MARCHA.md` agregada.
- Incidente: un enlace se creó invertido y la verificación automática lo detectó; se eliminó ese enlace y se recrearon todos con la dirección correcta.
- Repos: BE `developer` (este commit); FE `developer` con la copia resincronizada.
- Cambios locales NO publicados: ninguno.
- Pendientes: revocar el token expuesto (RK-02); D-05 (insumos de la empresa); D-04, D-06, D-14, D-16, D-17, D-20, D-21, D-22.
- Siguiente paso exacto: EQUIPO-02 sigue `PUESTA_EN_MARCHA.md`; EQUIPO-01 reserva T-001a (GS-52); EQUIPO-02 reserva T-005 (GS-56).
- Jira actualizado: sí.

## 2026-09-29 — PLANIFICACION (sin clave Jira) — FINAL
- Sesión / equipo / rol: planificación inicial, agente Claude, computadora no identificada (D-12), rol `COORDINACION` + `ANALISIS` + `ARQUITECTURA` + `DOCUMENTACION`.
- Reserva: no aplica (tarea de planificación previa al registro de reservas).
- Resultado: inventario y lectura completa de las fuentes locales; análisis de ambos repositorios; línea base del frontend; creación de la documentación de `docs/planificacion/` en el backend.
- Estado real: planificación publicada en `origin/developer` del backend (commits `5f0eab3`, `f59c87c` y el de este cambio). D-01 aprobada por el usuario: se crea `developer` en el frontend desde `develop` y se publica la copia sincronizada con manifiesto. Jira sin actualizar (D-10).
- Repos, ramas y commits: BE `developer` (ver `git log origin/developer -- docs/planificacion`). FE `developer` (nueva, desde `develop@0f2e00e`) con la copia y `AGENTS.md`/`CLAUDE.md`.
- Cambios locales NO publicados: ninguno relevante; `node_modules/` y `dist/` generados por la línea base en el clon local del frontend (ignorados por `.gitignore`).
- Pruebas ejecutadas: FE `npm ci` OK; `ng build` OK; `ng test` 2 ejecutadas / 1 fallida (DEF-06, preexistente). BE sin código.
- Fallos conocidos: DEF-01…DEF-07.
- Pendientes: D-10, D-11, D-12, D-05 y resto de decisiones PENDIENTE.
- Siguiente paso exacto: resolver D-10 (Jira) y D-12; luego EQUIPO-01 reserva T-001a y EQUIPO-02 reserva T-005 según el protocolo.
- Condiciones para transferir: ninguna.
- Jira actualizado: no en esta entrega (se hizo en la entrega siguiente, arriba).
## 2026-10-02 — T-002/T-003/T-006 — INTEGRACIÓN TÉCNICA Y GUÍA PUBLICADAS, QA FUNCIONAL PENDIENTE

- Reserva: T-002 y T-003 conservan estado activo para completar QA funcional; la integración técnica no equivale al cierre de Jira.
- Resultado: T-002 se integró en backend `developer` mediante `5839dea` y su corrección de cambio de clave quedó en `aead8d6`; T-003 permanece integrado en frontend `developer` en `0fbd97b`, conservando Angular 20. La guía completa de ejecución y módulos quedó publicada en `d58fdea`.
- Pruebas: backend formato y compilación Release sin advertencias, identidad PostgreSQL 17/17; frontend `npm run test:ci` 12/12, build y control preventivo correctos.
- Validación local: API `/health/live`, `/health/ready` y OpenAPI en 200; SPA y proxy Angular en 200; cinco roles internos y `/api/v1/auth/me` autenticados correctamente. Evidencia: `docs/evidencias/T-002/VALIDACION_INTEGRADA_2026-10-02.md`.
- Limitaciones: faltan solicitud, catálogo, cotización y recorrido E2E completo desde la UI; la base histórica `assaylab` no se modificó por discrepancia de migraciones y la validación usa `assaylab_integrated`.
- Siguiente paso: ejecutar T-010 → T-011/T-012 → T-013/T-014 y cerrar T-016 con el par `BE@aead8d6 + FE@0fbd97b`, adjuntar evidencia y luego sincronizar Jira.
## 2026-10-03 — T-001a (GS-52) — QA FÍSICA EQUIPO-02 APROBADA

- Sesión/equipo/rol: `EQUIPO-02-20261002T2020Z-codex` / EQUIPO-02 / `QA`.
- Resultado: checkout exacto de `541961f` validado; restore, build Release sin advertencias/errores, 3/3 pruebas y `GET /health/live` HTTP 200 con `{"status":"Healthy"}`.
- Integración: `541961f` ya era ancestro de `developer`; no se generó merge duplicado. Evidencia en `docs/evidencias/T-001a/qa-equipo-02-20261003.md`.
- Reserva: T-001a marcada `COMPLETADA` y transferida a `INTEGRACION` para reconciliar GS-52.
- Jira: pendiente de aplicar la transición/comentario con la herramienta de sincronización tras la revisión del estado actual.
## 2026-10-03 — T-010 (GS-57) — IMPLEMENTACIÓN PARCIAL DEVUELTA A CORRECCIÓN

- Sesión/equipo/rol: `EQUIPO-02-20261003T1625Z-codex` / EQUIPO-02 / `IMPLEMENTACION`.
- Publicación: backend `feat/T-010-catalogo@5deda29`, con entidades, migración, API y semilla sintética.
- Verificación: formato, build Release y 19/19 unitarias aprobadas; 30 pruebas de integración no ejecutables por indisponibilidad de Docker en la sesión.
- Revisión independiente: no aprobada para integración. Faltan pruebas API/autorización/422/semilla, validación robusta de precios, resolución de precio vigente por fecha, garantía transaccional de una sola lista activa y UI frontend.
- Decisión: la rama vuelve a IMPLEMENTACIÓN para correcciones; GS-57 permanece en progreso y no se integra a `developer` todavía.
## 2026-10-03 — T-010 (GS-57) — INTEGRACIÓN TÉCNICA PARCIAL

- Integración: backend `developer@55fae1f` incorpora catálogo, migraciones y validaciones de precios desde `feat/T-010-catalogo@08da37c`.
- Verificación: `dotnet format --verify-no-changes`, build Release y 21/21 unitarias aprobadas.
- Estado: GS-57 permanece `EN_PROGRESO`/QA; faltan pruebas HTTP de autorización/422/semilla, integración con PostgreSQL y UI frontend de administración.
- Revisión: independiente aprobó las correcciones de formato y mantuvo los pendientes funcionales; no se declara cierre.
## 2026-10-03 — T-010 (GS-57) — FRONTEND INTEGRADO, QA ABIERTA

- Integración FE: `developer@ac54f50` incorpora administración de catálogo/listas y separación de permisos desde `feat/T-010-catalogo-fe@e752f8a`.
- Verificación FE: 19/19 pruebas, build y control preventivo aprobados; auditoría completa mantiene vulnerabilidades históricas de desarrollo sin usar `--force`.
- Revisión independiente: aprobada para integración técnica; pendiente prueba funcional exclusiva de `PRECIOS_GESTIONAR`, errores HTTP y validación integrada contra PostgreSQL.
- Estado: GS-57 sigue en QA; no se cierra hasta levantar Docker/PostgreSQL y ejecutar autorización, activación 422/404, semilla y recorrido UI.
## 2026-10-03 — T-010 (GS-57) — QA POSTGRESQL/API APROBADA PARCIALMENTE

- Evidencia: `docs/evidencias/T-010/qa-integrada-20261003.md`.
- PostgreSQL Docker aislado `assaylab_t010`: migraciones completas y pruebas de integración **30/30**.
- API: readiness 200, catálogo sin autenticación 401, semilla ADMIN con 1 caso/2 análisis, precio vigente resuelto y activación incompleta 422.
- Estado: queda pendiente recorrido funcional real desde navegador y prueba explícita del rol exclusivo `PRECIOS_GESTIONAR`; GS-57 permanece en QA.
## 2026-10-04 — T-011 (GS-6) — IMPLEMENTACIÓN DEVUELTA A CORRECCIÓN

- Rama: `feat/T-011-solicitud-api@c440809`.
- Verificación: formato, build Release, 24/24 unitarias y 30/30 integraciones existentes aprobadas.
- Revisión independiente: no aprobada funcionalmente. Faltan pruebas HTTP específicas, contrato If-Match/ETag estándar, relación muestra-análisis, permiso explícito de consulta, preservación de campos omitidos y evidencia de auditoría T-011.
- Decisión: permanece en implementación/revisión; no se integra a `developer` ni se cierra GS-6.
## 2026-10-08 — T-012 (GS-7) — FRONTEND DEVUELTO A CORRECCIÓN

- Rama: `feat/T-012-solicitud-ui@bf6f1c5`.
- Verificación: `npm ci`, seguridad preventiva, build y 22/22 pruebas frontend aprobadas; auditoría completa mantiene vulnerabilidades transitorias heredadas.
- Revisión independiente: bloqueada la edición persistente porque vacía datos del cliente y solo lista solicitudes de la sesión; falta prueba del mapeo UUID de muestras.
- Decisión: vuelve a corrección; no se integra a `developer` ni se cierra GS-7 todavía.
## 2026-10-08 — T-012 (GS-7) — INTEGRACIÓN TÉCNICA PARCIAL

- Frontend integrado en `developer` (`b45425d`) desde `feat/T-012-solicitud-ui@2c840d7`.
- Verificación: 23/23 pruebas frontend, build y control preventivo aprobados.
- Revisión independiente: aprobada técnicamente con bloqueo funcional documentado: el backend aún devuelve solo `clienteId`, por lo que una recarga completa no puede rellenar automáticamente todos los datos del cliente.
- Estado: GS-7 permanece en QA; falta cerrar el contrato cliente/tipoServicio y ejecutar recorrido HTTP/UI completo.


## 2026-12-11 — VPS OVH y CI/CD, preparacion de entrega

T-055a…T-055e / GS-66…GS-70. Autorizacion humana para staging `developer` y produccion `main`, Docker y PostgreSQL separados. Infraestructura base, llaves restringidas, SSH reforzado, firewall, Fail2ban y TLS preparados; Github Environments con politicas de ramas y secretos por componente. Par base BE@456b782ef10bee196766cdfccc81e61396ce0715 + FE@8c91be8697d394f70a9fd2b77a060b2c127ea666. Parche Microsoft 10.0.16: 171 unitarias y 251 integraciones aprobadas; frontend: build, 417 pruebas y auditoria runtime sin vulnerabilidades. Validacion de workflows y limites del receptor aprobada. Publicacion y smoke remoto de la aplicacion pendientes de CI para el nuevo SHA. Main aun no contiene una candidata del producto. [Guia](../operaciones/VPS_OVH_CICD.md).

## 2026-12-11 — VPS OVH y CI/CD, staging comprobado

Par desplegado y comprobado: BE@b384173db7760e6ddd66896994d6bd14b0d34b7d + FE@0bf60ba1f40e85f1f670644474affbae07195afa, con CI/CD aprobado en ambos repositorios. HTTPS y login ADMIN correctos, cambio inicial de clave requerido y cookie Secure/HttpOnly/SameSite. Dos PostgreSQL separados; 54 migraciones restauradas en prueba aislada, respaldo diario ejecutado y copia inicial externa verificada por hash. Parches del sistema activos tras un reinicio real; staging, bases, SSH, firewall, Fail2ban y timer recuperados automaticamente. Presupuesto adicional de Actions observado en USD 0 con consumo de pago bloqueado. Copia de planificacion identifica al propietario GitHub actual. [Evidencia y limites](../evidencias/T-055c/2026-12-11-ovh-cicd.md).

Produccion permanece preparada, con PostgreSQL y TLS propios y respuesta de mantenimiento; la primera promocion de codigo a `main` requiere autorizacion expresa. SMTP real, DNS corporativo, copia externa diaria y aceptacion visual/de negocio siguen pendientes. Esta documentacion no declara anticipadamente el resultado del workflow de su propio commit. Jira no se modifico.

## 2026-12-17 — T-055f / GS-71 — Primera produccion autorizada

Autorizacion escrita del usuario registrada para promover frontend, backend, migraciones y plantillas a `main` y ejecutar su CI/CD en la VPS. Candidata funcional BE@807afb09088ac8a86d20cec2d0e1e69ea2354487 + FE@4c5c7b3075a1977ff24fac5e1e61e596bcdf6601, previamente aprobada y desplegada en staging: 171 unitarias y 254 integraciones PostgreSQL en backend, 417 pruebas frontend y cuatro plantillas activas comprobadas. Se mantienen codigo y dependencias; esta entrega agrega documentacion y coordinacion de la promocion.

Preflight: produccion sin tablas de aplicacion, volumen/red PostgreSQL propios, puertos de base no publicados, secretos y llaves de CI independientes y GitHub Environment limitado a `main` en ambos repositorios. Respaldo previo de la base de produccion creado antes de inicializarla. El ADMIN de produccion usa configuracion privada; no se copian las cuentas de staging, catalogo ni datos sinteticos. La calidad y el despliegue del SHA de `main` y la restauracion del respaldo inicial se verifican durante la ejecucion; no se declaran anticipadamente. [Registro](../evidencias/T-055f/2026-12-17-primera-promocion.md). Sin cambios de estado, fechas, estimaciones ni sprints de Jira.
