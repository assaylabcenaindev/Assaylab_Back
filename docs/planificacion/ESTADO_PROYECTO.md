# Estado del proyecto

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

## Marca, acceso de cliente y auditoría — 2026-12-31

Integración de la candidata institucional: logo en pestaña/enlaces, SEO técnico
del acceso público, activación con retorno al expediente, reenvío de acceso
auditado e idempotente y vista previa de revisión sin logos. Local: 172 unitarias,
261 integraciones PostgreSQL, 427 FE y 15 casos HTTP de metadatos aprobados.
Auditoría de la VPS previa: 55 comprobaciones aprobadas. Publicación y CI/CD en
curso; no se declara aún despliegue ni aceptación. Sin migraciones. Orden humano
ratificado: developer/staging antes de main/producción.
[Evidencia](../evidencias/T-053/2026-12-31-marca-acceso-auditoria.md).

## Candidata con expedientes históricos — 2026-12-18

La candidata local incluye la generación bajo demanda de PDF históricos y los
ajustes de bandejas, cotización, órdenes, resultados y portal. La publicación
valida primero el par de repositorios en staging. La carga toma los diez
expedientes de referencia, el catálogo, las listas de precios, las fórmulas, las
plantillas institucionales y los perfiles autorizados. Los borradores y el
expediente del recorrido de prueba quedan fuera de la carga. El proveedor de
correo de los entornos conserva su configuración.

## Regresión y reversión comprobadas — 2026-12-17

Par BE@c07aed3af931 + FE@888e9a1092d2 aprobado por CI/CD y ejecutado en staging. Recorrido HTTPS real de 62 peticiones desde los seis roles hasta informe sintético y QR automático. Reversión a imágenes anteriores y regreso probados con esquema/datos conservados; producción permaneció intacta. [Evidencia](../evidencias/T-055e/2026-12-17-regresion-reversion.md). La etiqueta de candidata identifica los extremos finales validados de la entrega. La aceptación física del QR, SMTP real, respaldo externo/snapshot y revisión documental permanecen diferenciados.

El usuario ratifica que solo existen developer y main en ambos repositorios. Se retiran las siete ramas automáticas, se evita la creación de PR de dependencias y se mantiene auditoría semanal sin crear ramas. [Decisión](DECISIONES_Y_BLOQUEOS.md).

## Aislamiento HTTP y documentación — 2026-12-17

T-006a implementada: 171 unitarias y 256 integraciones PostgreSQL aprobadas tanto con perfil limpio como con secretos sintéticos adversos. La fábrica excluye el perfil personal y mantiene los comportamientos de Development solicitados. Se agrega regresión al CI. [Evidencia](../evidencias/T-006a/2026-12-17-aislamiento-http.md).

Se entrega el [paquete de manuales](../manuales/README.md) con alcance, seis roles, operación y diagramas; la revisión del equipo e incorporación de Capstone siguen pendientes. Se implementa un guion de reversión de imágenes con huella de migraciones y respaldo previo; su prueba operativa se registra aparte. Publicación y validación remota de esta entrega en curso; no se declaran sus resultados anticipadamente.

## Primera produccion autorizada — 2026-12-17

El usuario autoriza expresamente la promocion de `developer` a `main` de frontend y backend y el despliegue completo mediante CI/CD en el ambiente aislado de produccion. Base funcional: BE@807afb09088a + FE@4c5c7b3075a1, con CI/CD de staging aprobado, salud HTTPS y cuatro plantillas activas comprobadas. La base de produccion estaba vacia; se inicializa mediante migraciones, roles, plantillas institucionales y un administrador de secretos, sin importar cuentas ni datos de prueba. La autorizacion esta registrada en [DECISIONES_Y_BLOQUEOS.md](DECISIONES_Y_BLOQUEOS.md). La ejecucion y su verificacion se distinguen del permiso para promover; los workflows de `main` deben aprobar antes de desplegar. [Evidencia de preparacion](../evidencias/T-055f/2026-12-17-primera-promocion.md). SMTP real, DNS corporativo y respaldo externo diario siguen pendientes.

## VPS OVH y CI/CD — 2026-12-11, implementacion

El usuario autorizo Docker Compose, staging sobre `developer` y produccion sobre `main` en ambos repositorios. VPS accesible y endurecido por llave, firewall y Fail2ban; dos PostgreSQL aislados saludables, proxy TLS verificado y secretos separados cargados en los ambientes GitHub con restricciones de rama. Staging desplegado con CI/CD aprobado para BE@b384173db776 + FE@0bf60ba1f40e; login y salud HTTPS 200, cookie protegida, respaldo diario y restauracion aislada de 54 migraciones comprobados. Parches del sistema activados mediante reinicio real y recuperacion automatica comprobada. La correccion del montaje temporal quedo cubierta por pruebas de Compose. Las nuevas revisiones vuelven a pasar calidad antes del despliegue. `main` conserva su inicializacion y no se ha promovido codigo ni datos reales. Proteccion nativa de ramas privadas no disponible en GitHub Free; consumo adicional de Actions bloqueado con presupuesto USD 0. [Operacion y limites](../operaciones/VPS_OVH_CICD.md).


## Reemplazo de imágenes fijas — 2026-12-10

Solo firmas de Informe admiten agregar/quitar, conservando al menos una. El sello de Informe es único y se reemplaza; los logos principales y firma/sello de Solicitud/Cotización tampoco admiten quedar vacíos. Carga fallida conserva la imagen anterior; creación y activación impiden eliminar imágenes ya configuradas. Histórico conservado, sin modificar datos reales ni enviar correo. Release sin advertencias, 171 unitarias y 417 pruebas FE aprobadas; build/seguridad FE correctos. CI aprobado para `BE@a885a7c00945 + FE@6e8749778d92`: 171 unitarias, 251 integraciones PostgreSQL y 417 FE, sin fallos. Jira GS-39/41/59 actualizado sin modificar campos protegidos. **PENDIENTE_DESPLIEGUE**.
[Evidencia](../evidencias/T-050/2026-12-10-reemplazo-imagenes-obligatorias.md).

## Firmas y sellos de Informe seleccionables — 2026-12-10

Colecciones de imágenes institucionales con selección por fotografía y retiro sin pérdida histórica. Diez expedientes preparados (nueve con firma principal, 4706 con firma excepcional), todos En revisión; sin emisión/correo. CI aprobado para `BE@6caacaf104a87 + FE@947600c884d4`: 171 unitarias, 248 integraciones PostgreSQL y 414 FE; compilaciones, formato y seguridad aprobados. Jira GS-39/41/59 y panel actualizados sin cambiar estados, fechas, sprints ni estimaciones. Solicitud y Cotización conservan una sola firma/sello. **PENDIENTE_DESPLIEGUE**.
[Detalle y verificaciones](../evidencias/T-050/2026-12-10-coleccion-firmas-institucionales.md).

## Publicación verificada y Jira actualizado — 2026-12-10

Par publicado `BE@7ae579306811 + FE@fc4171607f4e`, con CI aprobado: 171 unitarias BE, 247 integraciones PostgreSQL y 411 pruebas FE; compilación, formato y controles preventivos aprobados. Solicitud imprime análisis por muestra sin códigos en los diez expedientes. Las 70 variantes están visibles y numeradas sin saltos. Jira y panel actualizados con evidencia: 76 incidencias, 58 finalizadas, ocho en curso y diez pendientes. Servicios locales activos; Docker de pruebas cerrado. **PENDIENTE_DESPLIEGUE**; no se declara aceptación manual ni producción.
[Cierre verificable](../evidencias/T-006/2026-12-10-publicacion-conjunta.md). Las notas locales anteriores son históricas.

## Publicación autorizada — 2026-12-09

Autorizados commit/push de cambios acumulados, actualización de Jira y panel local. Solicitud imprime análisis por muestra con nombres y sin códigos; diez expedientes comprobados por HTTP y reproducción histórica conservada. 171 unitarias BE y 411 FE aprobadas. CI pendiente de confirmar para el SHA de publicación. Las menciones anteriores «sin commit/push» son históricas. **PENDIENTE_DESPLIEGUE**.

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


## Lista de laboratorio y cotizaciones — 2026-12-08, local

Lista adjunta importada con 287 códigos únicos y precios vigentes, incluidos
11 valores cero y las 13 preferencias de la cotización 4474. Treinta y tres
variantes documentadas quedaron disponibles en los códigos nuevos. Nueve
cotizaciones correctivas V3 están en borrador y el borrador 4722 se actualizó;
`DetSA` permanece sin precio fuente. Las V2 emitidas, informes y resultados
históricos se conservaron sin emisión ni correo. Descuento general en monto o
porcentaje disponible. API/frontend locales HTTP 200, sin commit/push ni
despliegue remoto. **PENDIENTE_DESPLIEGUE**.
[Evidencia y límites](../evidencias/T-010/2026-12-08-lista-laboratorio-y-cotizaciones.md).

## Solicitud sin Servicio y oferta / historial comercial — 2026-12-08, local

Solicitud de cuatro pasos: Facturación, Datos del informe, Muestra y Análisis.
Tipo de servicio y número de oferta no se capturan ni se exigen; se conservan
los valores históricos. Cotización incorpora Finalizadas / Historial:
el pago o avance a OT prima sobre una respuesta pendiente o un borrador.
El PDF se consulta desde el archivo emitido de la versión vinculada al trabajo,
sin regenerarlo. Comentarios y recotización continúan en seguimiento.

164 unitarias BE, 369 FE y 60 seleccionadas BE (18 OpenAPI, 8 de bandejas/SQL,
34 documentos) aprobadas, también repetidas en Release. Builds Debug/Release/FE,
formato, seguridad y auditorías de dependencias correctos.
API Release actualizada sin correo/semillas; API y frontend HTTP 200.
Nuevas aserciones HTTP compilan, pero PostgreSQL completo sigue pendiente por
falta de Docker. Sin emisión/correo reales, navegador automatizado ni commit/push.
Aceptación humana y despliegue remoto pendientes. **PENDIENTE_DESPLIEGUE**.
[Evidencia y reglas](../evidencias/T-014/2026-12-08-solicitud-sin-servicio-historial-cotizaciones.md).

## Matriz validada del laboratorio — 2026-12-08, implementación local

Captura progresiva de identificación en Solicitud/Cotización/OT, cuatro
condiciones de recepción exclusivas de OT y resultados organolépticos técnicos.
Fuente canónica única, guardado por sección con versión de Solicitud y permisos
actuales, sincronización final obligatoria con huella de origen. Recepción,
inicio, fin y emisión tienen eventos automáticos separados; PDF/históricos
conservados. No se agregan campos de negocio ni migraciones.

162 unitarias BE, 364 pruebas FE, 34 de documentos y 17 OpenAPI aprobadas;
build Debug/Release y frontend, formato, seguridad y dependencias correctos.
Repetidas en Release: 162 unitarias y 51 seleccionadas (documentos + OpenAPI).
API local actualizada con correo/semillas apagados y readiness HTTP 200.
Frontend local HTTP 200 en puerto 460; sin recorrido visual.
Las pruebas HTTP PostgreSQL nuevas compilan, pero no se ejecutaron:
Docker/Testcontainers no disponible. Aceptación humana y despliegue remoto
pendientes. Sin commit/push, emisión/correo ni navegador automatizado.
**PENDIENTE_DESPLIEGUE**.
[Matriz completa y evidencia](../evidencias/T-050/2026-12-08-matriz-validada-flujo-compartido.md).

## Estándar de colores de la interfaz — 2026-12-07, solo local

Títulos, subtítulos, etiquetas y encabezados en verde institucional #246f24;
texto ingresado/seleccionado en negro #000000 en todos los controles compartidos,
incluidas fechas, readonly y foco. Placeholders grises, errores/advertencias
semánticos y acciones blancas sobre verde conservados. El dashboard oscuro
usa verde claro en su título para mantener contraste.
Reglas centralizadas en `src/styles/colores.css`, aplicables a módulos,
portal y diálogos sin cambiar lógica ni datos.

355 pruebas frontend, build, seguridad y audit aprobados (0 vulnerabilidades).
Sin cambios de backend, plantillas almacenadas, PDF ni datos; sin emisión/correo,
commit/push o navegador automatizado. Aceptación humana y despliegue remoto
pendientes. `PENDIENTE_DESPLIEGUE`.
[Evidencia](../evidencias/T-008/2026-12-07-estandar-colores-interfaz.md).

## Logo SAE opcional en informe — 2026-12-07, aplicación local

La cabecera admite `logoSaeBase64` a la derecha de la descripción, también
en anexos y continuaciones. Sin imagen vuelve al diseño anterior sin
reservar espacio para SAE. Carga, eliminación y distribución disponibles en
Plantillas → Informe de resultados → Logo del documento.
Por petición expresa se cargó la imagen de un formato original en una nueva
plantilla activa **V4**; se conservan V3, snapshots y PDF anteriores.
Ensayo PostgreSQL con rollback y control posterior idempotente aprobados.
Sin emisión ni correos.

347 pruebas FE, 150 unitarias BE y 21 de documentos/plantillas aprobadas;
build, Release, formato y seguridad correctos. Tres PDF sintéticos de cuatro
páginas cotejados, con SAE/sin SAE/sin logos. API y frontend HTTP 200.
Sin commit/push ni navegador automatizado. Aceptación institucional y
despliegue remoto pendientes. `PENDIENTE_DESPLIEGUE`.
[Evidencia](../evidencias/T-023/2026-12-07-logo-sae-opcional.md).

## Fechas por selección, sin escritura — 2026-12-07, solo local

Todos los controles compartidos de fecha abren un selector con clic, sin
captura de texto ni borrado por teclado. Tres precisiones: Fecha completa,
Mes y año y Fecha completa + hora. Primero se elige fecha y luego hora,
minutos y am/pm; solo se cambia el modelo al confirmar. Se retiraron
«Dato documental» y la captura libre del período de ensayos.
Presentación: `DD-MM-YYYY`, `MM-YYYY`, `DD-MM-YYYY / hh:mm am/pm`; contrato ISO
sin inventar días ni horas. El formato se aplica también a PDF nuevos,
sin modificar documentos emitidos ni históricos.

345 pruebas frontend, 150 unitarias backend y 11 de generación de documentos
aprobadas; Release sin advertencias, build frontend y seguridad correctos.
API nueva con readiness 200. Sin commit/push, emisión/correo ni navegador
automatizado. Pendientes aceptación humana, suite HTTP PostgreSQL completa
y despliegue remoto. `PENDIENTE_DESPLIEGUE`.
[Evidencia](../evidencias/T-012/2026-12-07-selector-fechas-sin-escritura.md).

## Paso 4 «Muestra» única y simplificada — 2026-12-07, solo local

El paso 4 se llama **Muestra** y admite una sola ficha, sin agregar ni quitar.
Se retiró la guía «Así se corresponden tus datos con el informe» y los campos
marca, cantidad prevista, conservación prevista, observaciones, tipo de envase,
contenido declarado, información sanitaria, muestreo de superficie, validación
de desinfectante y recepción/ejecución del laboratorio. La ficha queda en una
columna con el orden muestra, descripción, lote/identificación, fechas de
elaboración y vencimiento, fecha/hora de toma, lugar de toma, responsable,
muestra tomada por y fecha de recepción; ningún campo es obligatorio.
**Características organolépticas** solo pide el parámetro en modo muestra.
`Faltantes()` ya no exige cantidad ni conservación. Toda la SPA muestra e
ingresa fechas como **DD-MM-AAAA** con formato global, pipe `fechaApp` y
`app-fecha-input`; el contrato sigue en ISO.

130 unitarias backend y 327 frontend aprobadas, build Release y seguridad
correctos. La integración PostgreSQL quedó bloqueada porque
Docker/Testcontainers no está disponible. Sin cambios operativos, migraciones,
emisión/correo ni navegador automatizado. Sin commit/push; aceptación humana,
suite HTTP completa y despliegue remoto pendientes. `PENDIENTE_DESPLIEGUE`.
[Evidencia](../evidencias/T-012/2026-12-07-paso4-muestra-unica.md).

## Solicitud sin paso de entrega — 2026-12-07, solo local

El asistente de solicitud termina en **Análisis** (cinco pasos). Se retiró el
paso 6 «Forma prevista de entrega»; la acción final es **Generar solicitud de
análisis**, que valida, guarda y envía al cliente. La entrega digital sigue
como valor por defecto del contrato sin pedirse en pantalla. El panel de correo
de revisión se movió a un bloque visible al editar una revisión.

327 pruebas frontend aprobadas, build correcto y bundle sin los textos del paso
retirado; seguridad y audit de producción con 0 vulnerabilidades. Sin cambios
operativos, migraciones, emisión/correo ni navegador automatizado. Sin
commit/push; aceptación humana, suite HTTP completa y despliegue remoto
pendientes. `PENDIENTE_DESPLIEGUE`.
[Evidencia](../evidencias/T-012/2026-12-07-solicitud-sin-paso-entrega.md).

## Paso 5 de Solicitud: solo código y nombre — 2026-12-07, solo local

El catálogo del paso 5 y la lista de análisis seleccionados muestran
únicamente `Código — Nombre`; se retiraron método y unidad de la presentación.
La búsqueda por código o nombre, la paginación, la selección por muestra, las
secciones y los metadatos internos se conservan sin cambios de contrato.

325 pruebas frontend aprobadas, build correcto, control de seguridad y audit
de producción con 0 vulnerabilidades. Sin cambios operativos, migraciones,
emisión/correo ni navegador automatizado. Sin commit/push; aceptación humana,
suite HTTP completa y despliegue remoto pendientes. `PENDIENTE_DESPLIEGUE`.
[Evidencia](../evidencias/T-012/2026-12-07-paso5-solo-codigo-nombre.md).

## Ficha y comparación de fórmulas al cotizar — 2026-12-07, solo local

El selector identifica nombre, versión y tipo de variante. Ficha con expresión
final, método, límite y unidad; comparador plegable para revisar todas antes de
elegir. Resultado directo, fórmula calculada y constante legada se distinguen
sin ejecutar expresiones. Las versiones históricas se consultan por su ID
dentro del producto, sin convertirlas en opciones activas ni alterar snapshots.

130 unitarias, 93 backend seleccionadas y 324 frontend aprobadas; OpenAPI
actualizado/cotejado y build/seguridad frontend correctos. Sin cambios operativos
de precios, fórmulas, cotizaciones o documentos, sin migraciones ni emisión/correo.
Se mantienen TN comercial, retiros y plantillas/pie anteriores.
Consulta real READ ONLY: tres productos y 21 variantes activas, versión histórica
y aislamiento por producto comprobados. 859 filas y 40 archivos intactos.
Debug/Release/formato correctos y API 5587 restaurada con correo/semillas seguros.
Sin commit/push ni navegación automatizada. Aceptación humana, suite HTTP
completa y despliegue remoto pendientes. `PENDIENTE_DESPLIEGUE`.
[Evidencia](../evidencias/T-023/2026-12-07-ficha-formulas-cotizacion.md).

## Tabla Nutricional unificada en TN — 2026-12-07, solo local

Se reutiliza TN existente a USD 5 sin IVA y se creó su fórmula directa V1 con
método INEN 1334-2, unidad/límite vacíos y Solo cotización. TAB-NUT y su fórmula
quedan retirados del uso activo, conservados solo como trazabilidad. TNFDA intacto.
La única línea duplicada estaba en el borrador 4474: ya usa TN, conservando
las otras doce líneas, subtotal 186,00 y total 213,90. No se agregó el servicio
a otros expedientes. Preparación oficial usa TN; la creación de OT lo excluye
por código además de la marca congelada. API impide configurarlo como ensayo.

Rollback y aplicación real comprobados; segunda ejecución sin cambios.
130 unitarias, 86 backend seleccionadas y 317 frontend aprobadas, builds/formato/OpenAPI
correctos. 859 filas históricas, 40 archivos, resultados, informes y plantillas
intactos. Sin migraciones nuevas, emisión/correo ni commit/push. API 5587 y
frontend 460 disponibles; aceptación humana y suite HTTP completa pendientes.
`PENDIENTE_DESPLIEGUE`.
[Evidencia](../evidencias/T-023/2026-12-07-unificacion-tabla-nutricional-tn.md).

## Plantillas simplificadas y TAB-NUT localizable — 2026-12-07, solo local

Corrección posterior del pie abreviado del informe: dirección y contactos
completos confirmados por el usuario en la plantilla activa V3, en ambos campos
de pie. Diez PDF privados verifican el texto íntegro en 24 páginas. Históricos,
logos, credenciales y cotizaciones intactos; sin emisión/correo ni cambios de
código o nuevas migraciones.

Identidades fijas Oferta de servicios/Informe de resultados, sin nombre editable.
Ambos tipos separan Textos, Logo del documento y Firma/sello institucionales;
cinco campos de cotización y dos de informe. Retirado el bloque de preparación
de Tabla Nutricional de Plantillas. El buscador de cotización muestra los
productos existentes como «Ya agregado», sin duplicarlos y sin distinguir tildes.

Dos nuevas versiones de plantilla con logo/sello blanco y negro y firma de la
fuente en cotización, logo a color de la fuente en informe; credenciales del
informe intactas. Cabecera repetida en continuaciones de anexos. Las referencias
de informes anteriores siguen congeladas; no se reescriben documentos.

121 unitarias, 86 backend seleccionadas y 316 frontend aprobadas; builds,
formato y controles frontend correctos, audit producción 0 vulnerabilidades.
20 PDF privados cotejados con logos personalizados en cada página. 859 filas
históricas y 40 archivos intactos, sin correos nuevos; diez cotizaciones e
informes sin cambios. API Release 5587, frontend 460 y panel 461 disponibles.
Sin nuevas migraciones, commit/push, navegador automatizado ni cambios de Jira.
Pendientes DetSA, aceptación humana, suite HTTP completa Docker y despliegue.
`PENDIENTE_DESPLIEGUE`.
[Evidencia](../evidencias/T-023/2026-12-07-ajuste-plantillas-y-tabla-nutricional.md).

## Cotización oficial y plantillas institucionales — 2026-12-07, solo local

Flujo completar datos → vista previa interna → emisión explícita; fórmula,
método/límite congelados y método no editable por el analista. Plantillas con
pestañas Cotización/Informe, textos e imágenes versionados; credenciales fuera
de la bandeja. Reenvío oficial exige nueva revisión comercial.

Dos migraciones aplicadas desde terminal segura autorizada. Diez nuevos
borradores V2, sin emitir/enviar; 81 revisiones documentales y fórmula comercial
TAB-NUT, excluida de OT/informe. 4474 muestra 4474-00-FQ1, 13 productos,
subtotal USD 186,00, IVA 27,90 y total 213,90, sin cambiar la tarifa general.
DetSA en 4722 carece de precio vigente: Por confirmar y emisión bloqueada.

121 unitarias BE, 80 backend seleccionadas y 309 frontend aprobadas;
builds/formato/OpenAPI/seguridad frontend/diff check correctos, audit producción
0 vulnerabilidades. Diez PDF cotejados por texto/geometría: nueve de dos páginas,
4486 de tres. 859 filas históricas y 40 archivos intactos, informes/resultados
sin cambios ni correos nuevos. Segunda preparación idempotente: 0 fórmulas nuevas.

API Release 5587, frontend 460 y panel 461 HTTP 200; salud directa/proxy 200,
documentos y preparación protegidos anónimos 401. ArchivoLocal, worker/semillas
apagados. No se usó navegador automatizado ni se declara aceptación visual.

Base BE `b27034f382ad` + FE `8df26a2e8125`, más cambios locales conservados;
sin commit/push ni modificaciones de Jira. Copia frontend sigue la planificación
publicada. Pendientes precio DetSA, adecuación/regresión HTTP completa aislada
con Docker, aceptación humana, QA de commits publicados y despliegue remoto.
`PENDIENTE_DESPLIEGUE`.
[Evidencia y acceso](../evidencias/T-023/2026-12-06-cotizacion-oficial.md).

## UI/UX responsive transversal — 2026-12-01, solo local

Detalle de Auditoría en diálogo nativo sobre la cabecera, con cierre/pie
visibles y desplazamiento del cuerpo; eventos y comparaciones como tarjetas
móviles. Acceso único al perfil sin desbordar, menú móvil accesible cerrado al
navegar y layout sin scroll anidado. Ajustes compartidos de foco, controles,
formularios, tablas y portal, sin cambios de reglas ni datos de negocio.

299 pruebas frontend, build, control preventivo y diff check aprobados;
audit de producción con 0 vulnerabilidades. DOM/CSS sintético en 320, 375, 768,
1024 y 1440 px; diálogos en 320×640, 812×375 y 1440×900. No sustituye aceptación
visual humana ni una revisión integral de todas las pantallas.

API Release 5800 y frontend 460 restaurados: salud directa/proxy y shell SPA
HTTP 200; identidad/auditoría anónimas 401. Proxy temporal, ArchivoLocal,
worker de correo y semillas deshabilitados, sin migraciones. 859 filas y 40
archivos intactos, versiones sin cambios ni nuevos correos. Diez informes en
revisión sin autorizar/emitir. Sin commit/push ni cambios de Jira.
Docker HTTP aislado, aceptación visual y despliegue remoto pendientes.
`PENDIENTE_DESPLIEGUE`.
[Evidencia](../evidencias/T-041/2026-12-01-ui-responsive-transversal.md).

## Perfil propio y cambio de correo sin perder el portal — 2026-11-30, solo local

Usuarios permite editar nombre/correo con los límites de administración
existentes. Mi perfil está disponible para todos los roles, incluidos clientes:
nombre, correo y contraseña opcional, confirmados con la contraseña actual.
Correo/contraseña renuevan el sello de seguridad, invalidan JWT/refresh y tokens
previos, eliminan la cookie propia y exigen reingreso con aviso.

Se mantienen el ID de usuario y los vínculos del portal. El contacto vigente
alimenta el directorio y nuevas solicitudes/comunicaciones sin modificar las
fichas de origen ni los snapshots/documentos anteriores. Sin migración ni
confirmación ficticia del nuevo buzón; EmailConfirmed queda falso al cambiarlo.

Debug/Release y formato correctos; 110 unitarias, 94 backend seleccionadas y
285 frontend aprobadas. PostgreSQL con rollback comprobó los seis roles,
correo/contraseña anteriores inválidos, revocación JWT/refresh y conservación
del portal/snapshot; sin datos sintéticos persistidos. HTTP aislado con Docker,
revisión visual/aceptación institucional y despliegue remoto pendientes.
API Release 5800 verificada con lecturas y validación inválida sin cambiar
ninguna cuenta real. 859 filas y 40 archivos intactos, diez informes sin cambios;
sin emisión, versiones nuevas ni correos. Correo ArchivoLocal y semillas falsas.
Sin commit/push ni cambios de Jira. `PENDIENTE_DESPLIEGUE`.
[Evidencia](../evidencias/T-002-perfil-cuenta-20261130.md).

## Roles personalizados y auditoría granular — 2026-11-30, solo local

Usuarios permite crear roles con nombre y 27 permisos agrupados por módulo,
casillas y requisitos automáticos. Identity/RoleClaims conserva permisos
efectivos sin migración; servidor y asignación bloquean delegación superior.
Auditoría separa acciones/cambios y 21 módulos, con filtros AND, búsqueda por
persona/contenido/número de informe, roles individuales y fechas de Ecuador.
Comparación por campo y detalle técnico cerrado/protegido; CSV seguro.

Debug/Release/formato correctos; 110 unitarias, 84 pruebas seleccionadas de
backend y 276 frontend aprobadas. Builds, controles preventivos y consultas de
vulnerabilidades sin hallazgos informados. PostgreSQL real con rollback:
claims/asignación/permisos/revocación/auditoría comprobados, sin datos de prueba
persistidos. API real verificada en 5800; frontend 460 y panel 461 HTTP 200.
859 filas y 40 archivos íntegros; diez informes sin cambios, autorización,
emisión ni correo. API con ArchivoLocal y semillas deshabilitadas.

Solo cambios locales sobre BE `b27034f382ad` + FE `8df26a2e8125`, sin commit/push
ni cambios de Jira. HTTP aislado con Docker, aceptación visual/institucional y
cotejo de la edición SAE vigente pendientes; no se certifica cumplimiento.
La copia frontend de planificación sigue el último commit publicado, no esta
ampliación local. `PENDIENTE_DESPLIEGUE`.
[Evidencia](../evidencias/T-041/2026-11-30-roles-personalizados-auditoria-granular.md).

## Cada anexo con firma y sello propios — 2026-11-30, solo local

La vista previa con credenciales conserva logo en la cabecera y agrega
Responsable/firma/sello al final de cada anexo. Cada anexo empieza en una página
nueva; los extensos se firman una sola vez al terminar. La opción sin imágenes
permanece sin firma ni sello. También se aplica a futuras emisiones, sin emitir.

Release/formato correctos, 110 unitarias y 29 contrato/PDF/revisión aprobadas.
Seis PDF sintéticos (incluidos tres anexos y uno de 80 filas) y diez descargas
reales de los cinco casos con anexo, con/sin credenciales, cotejados.
859 filas y 40 archivos sin cambios; diez EnRevision, sin nuevas versiones,
autorización, emisión ni correo. Frontend sin cambios. API local 5800 activa.
Sin commit/push; Docker aislado y aceptación humana siguen pendientes.
`PENDIENTE_DESPLIEGUE`.
[Detalle](../evidencias/T-050/2026-11-30-editor-datos-compartidos.md).

## Editor y PDF de revisión corregidos — 2026-11-30, solo local

Retirados los campos adicionales de recepción y «Notas del anexo», conservando
los datos legados. Nutriente incorpora «Otro (escribir)» con nombre/unidad libres
y reapertura persistente. El PDF continúa el cierre tras resultados, conserva
filas completas, agrupa firma/sello y une cada cabecera de grupo con su primera
fila. La procedencia administrativa de carga no se imprime.

Nueve borradores renovados sin sincronizar el origen: ocho en v3 y 4486 en v4,
con sus versiones anteriores intactas; 4474 sigue en v2. Se conservan 77 filas,
cuatro anexos, fechas mensuales del 4722 y carbohidratos 0,18 del 4491.
Diez casos vigentes EnRevision, sin autorizar, emitir ni correo.
Páginas internas 29 → 20; con firma/sello 29 → 21, incluidos los anexos.
829 filas previas y 30 archivos anteriores íntegros; solo diez versiones/PDF/
revisiones nuevos para los nueve casos, contando el ajuste adicional del 4486.

Release/formato correctos; 110 unitarias BE, 27 contrato/PDF/revisión y 258 FE
aprobadas. Dependencias sin vulnerabilidades conocidas; 18 PDF reales cotejados
por texto, geometría y renderizado privado. API/frontend/proxy/panel HTTP 200.
HTTP aislado sin Docker y aceptación humana siguen pendientes.
Sin commit/push ni despliegue remoto. `PENDIENTE_DESPLIEGUE`.
[Detalle y límites](../evidencias/T-050/2026-11-30-editor-datos-compartidos.md).

## Verificación de los 17 datos del informe — 2026-11-30, activa localmente

Editor exclusivo por informe, seis secciones, campos multilínea con PrimeNG,
fechas compartidas, ayudas pequeñas y cada texto en su propia fila. Opción
«Otro» también en Parámetros de Muestras, con persistencia de características
libres. Sincronización auditada de destinatario/muestra única con doble huella
de concurrencia, sin tocar facturación, resultados ni documentos anteriores.
Mes/año se conserva sin inventar día.

Builds correctos; 110 unitarias BE, 17 contrato/PDF/revisión y 256 FE aprobadas.
HTTP PostgreSQL aislado pendiente de Docker; aceptación visual humana pendiente.
El usuario autorizó entrada oculta de la clave en una terminal: las dos
migraciones aditivas se aplicaron y comprobaron sin guardar la contraseña ni
alterar privilegios. API/frontend/proxy/panel HTTP 200; los diez editores y
orígenes consultados, conflictos 409 y conservación de versiones/resultados
verificados. 4474 admite la revisión explícita de su origen Finalizada sin
reabrirlo. No se hicieron guardados de prueba sobre expedientes históricos.
Solo local, sin commit/push. [Detalle, límites y SQL](../evidencias/T-050/2026-11-30-editor-datos-compartidos.md).

## Carga operativa histórica y variantes — 2026-11-27, solo local

Actualización posterior autorizada: identificación visible del 4474 corregida
a `4474-00-FQ1` mediante complementos versionados (versión 2, `EnRevision`).
Solo cambió el número del informe: doce resultados, un anexo, versión anterior
y OT interna conservados. Los diez casos siguen en revisión, sin emitir.
Build, formato, 102 unitarias y 16 contrato/PDF/revisión aprobadas; validación
HTTP local correcta. Sin commit/push ni cambios frontend. La conservación
integral del 4474 indicada a continuación corresponde al control previo a
esta corrección expresamente solicitada.

Los nueve expedientes pendientes fueron preparados como Secretaría y sus
resultados capturados alternando los dos analistas. La bandeja contiene
**diez casos vigentes EnRevision, sin autorizar ni emitir**, incluido el 4474
conservado. Nueve fuentes PDF íntegras, 77 filas y cuatro anexos cotejados.
Aceptaciones previas confirmadas por el responsable con actor real, sin
decisiones ficticias del portal ni correo a destinatarios generados.

Variantes con información previa de salida y consulta paginada de usos.
Corregido el encadenamiento con dependencias redondeadas: el 4491 reproduce
0,18 sin modificar mediciones. Builds, formato, 102 unitarias BE,
16 pruebas de contrato/PDF/revisión y 246 FE aprobadas; seguridad de
dependencias sin hallazgos. Validaciones HTTP operativas y control de
integridad anterior correctos. Integración PostgreSQL aislada pendiente
por Docker y aceptación visual a cargo del usuario. Sin commit/push ni
despliegue; copia frontend de planificación sigue en el último commit publicado.
[Evidencia](../evidencias/T-033/preparacion-nueve-informes-20261127.md).

## Características organolépticas en el formato 4474 - 2026-11-16

El PDF muestra `INFORME` destacado y centrado, seguido siempre por la tabla de características para Color, Olor, Sabor, Textura, Aspecto, Estado y Apariencia. Usa los valores registrados y marca `No consta` cuando falten, sin inventarlos. El rótulo de condiciones ambientales queda alineado a la izquierda. Los informes antiguos recuperan los datos desde la muestra al abrirse; el marcador v4 evita reemisiones repetidas. Se retiró el botón manual `Actualizar formato PDF`. [Implementación y QA visual](../evidencias/T-050/2026-11-16-organolepticos-formato-4474.md).

## Reemisión auditada del formato 4474 - 2026-11-15

Administración y Dirección Técnica pueden generar una versión nueva de un informe final con el formato institucional vigente. El archivo anterior no se sobrescribe: queda anulado y conservado con su historial; la nueva versión recibe PDF, QR, huella y registro de auditoría propios. Los 19 datos se presentan en un bloque compacto y centrado, y la hoja de notas y responsables repite encabezado, pie y numeración. [Evidencia de implementación y QA visual](../evidencias/T-050/2026-11-15-reemision-formato-4474.md).

## Formato de informe 4474 - 2026-11-15

Las vistas previas y los informes finales nuevos muestran los 19 datos de identificación y trazabilidad, la tabla de parámetros y resultados, rótulos de textos adicionales en negrita y un único aviso de alcance de las muestras. El pie institucional y la numeración se imprimen en cada página. [Evidencia de PDF](../evidencias/T-050/2026-11-15-formato-informe-4474.md).

## Solicitud de análisis — 2026-11-14

El paso de análisis mantiene las selecciones al limpiar la búsqueda y muestra las secciones creadas. Entrega conserva la ronda de revisión al reenviar el aviso y diferencia cola, fallo y aceptación SMTP. [Verificación local](../evidencias/T-011/2026-11-14-secciones-y-reenvio.md).

## Bandejas de órdenes con filtros y alcance por rol — 2026-11-13

Disponibles, Mis análisis y Finalizadas comparten tabla y filtros aplicados en PostgreSQL. Administración consulta todas las finalizadas. El analista consulta las que ayudó a completar o envió a informe. [Validación local con Supabase](../evidencias/T-031/2026-11-13-bandejas-filtros-finalizadas.md).

## Flujo local de revisión y emisión de informes — 2026-11-13

La bandeja distingue las observaciones por atender, la revisión de ensayos y el regreso desde Órdenes de trabajo. Los cambios en el borrador crean una versión nueva. Administración y Dirección Técnica pueden previsualizar y emitir con o sin logo, firma y sello institucionales. Ambos formatos muestran un QR por página en la previsualización interna y reciben el código único de verificación al emitirse. [Validación local, permisos y pasos para probar](../evidencias/T-052/2026-11-13-flujo-revision-emision-local.md).

## Carga rápida y paginación local — 2026-11-13

Auditoría, órdenes, fórmulas y los principales listados sirven páginas de 20 desde PostgreSQL. Auditoría carga por separado sus eventos, métricas, opciones y cambios. Se conserva el historial y se amplía la cobertura de escrituras de AssayLab. Las lecturas autenticadas con cuatro peticiones concurrentes alcanzaron un p95 de 2.061 ms en Auditoría, 388 ms en Fórmulas y 1.659 ms en el detalle de la orden 2026-00001. La [evidencia de rendimiento](../evidencias/T-031/2026-11-13-carga-rapida-paginacion.md) registra arranques en frío, validaciones, carga sintética y pasos de revisión.

## Cambio local: corregido bucle de variantes al abrir Mis análisis — 2026-11-13

Causa reproducida: el agrupamiento recreaba las filas en cada comprobación de Angular; un selector de variante propio con NgModel provocaba otra comprobación y repetía el ciclo (NG0103). Se conservan los grupos y se identifican secciones/análisis por claves estables, incluso al actualizar desde la API. La variante elegida permanece y los cambios de responsable se reflejan. Retirados contador, mensaje de veinte segundos y botón técnico de cancelación; la carga solo indica «Cargando orden…» y el diálogo conserva su cierre.

La API sí devuelve los doce análisis para la identidad exacta reportada (aproximadamente 1,13 s); el fallo reproducido era de renderizado. Regresión fallida antes/correcta después y 220 pruebas frontend aprobadas; build, seguridad y auditoría de dependencias aprobados. Frontend/API HTTP 200 y módulo local actualizado comprobados. [Causa, comprobaciones y límites](../evidencias/T-031/2026-11-13-bucle-variantes.md). Sin cambios de datos ni migraciones, sin commit, push ni deploy. La solución anterior de acotar esperas no se considera corrección de esta causa.

## Cambio local: apertura de órdenes y validación de acceso acotadas — 2026-11-13

La validación de usuario/roles consulta datos vigentes con un contexto nuevo por intento, cancelación de la petición y presupuesto total de seis segundos. No confía en permisos antiguos del JWT. Un agotamiento de conexión se clasifica como 503 recuperable. Las lecturas de órdenes conservan reintentos limitados con contexto nuevo y un presupuesto de doce segundos, incluido el tiempo entre intentos. No se amplían los reintentos de escrituras.

La apertura del detalle termina a los veinte segundos, muestra el tiempo transcurrido, permite Cancelar y ofrece Reintentar al fallar; una respuesta vacía tampoco deja una ventana sin salida. Se cancelan las cargas de bandeja/refresco al abrir una orden. El refresco consulta solo el detalle abierto o la pestaña visible cada quince segundos, pausa pestañas ocultas y espacia los intentos fallidos hasta sesenta segundos, conservando el último contenido. Cambiar de pestaña actualiza sus datos.

Verificación: 218 pruebas frontend, 95 unitarias backend y 17 comprobaciones locales de contrato/cancelación/roles/lectura aprobadas; formato, compilaciones y seguridad frontend correctos. Lecturas reales secuenciales y concurrentes como analista asignado: HTTP 200 y doce análisis; permisos actuales rechazan un cliente con claims elevados (403). Cancelación HTTP y lectura posterior comprobadas. [Evidencia y límites](../evidencias/T-031/2026-11-13-espera-orden-acceso.md). API/frontend activos; sin migraciones, Docker, automatización de navegador, commit, push ni deploy. El fallo intermitente no se presenta como una garantía de disponibilidad de Supabase.

## Cambio local: guía ilustrada del cliente 2.0 — 2026-11-13

Guía vigente de nueve páginas, con esquemas vectoriales identificados como orientativos y datos ficticios. Explica cuenta y correos iniciales, acceso/recuperación, múltiples procesos, solicitud y correcciones, cotización/pago, porcentaje real de análisis, vista previa, observaciones, informe final, QR/comparación del PDF, avisos y ayuda. Los mensajes de activación/revisión/documentos se ajustan al recorrido actual; sus enlaces de guía usan el mismo origen del portal. La ruta pública estable distribuye el PDF 2.0 sin caché persistente; las fuentes 1.x quedan como historial.

Release sin errores/advertencias; formato y 17 pruebas de contrato/correos aprobadas. Nueve páginas renderizadas, texto y márgenes revisados, generación reproducible y descarga real HTTP 200 con hash idéntico. Frontend y API siguen HTTP 200. [Guía y evidencia](../evidencias/T-028/2026-11-13-guia-cliente-v2.md). Sin enviar correos de prueba, migraciones, commit, push ni deploy; ampliación solo local de GS-60, que continúa Finalizada en Jira.

## Cambio local: seguimiento del cliente y autenticidad del informe — 2026-11-13

El portal muestra cinco etapas (solicitud, cotización, pago, análisis e informe), la siguiente acción y su responsable. El avance usa los análisis realmente completados de la orden, distingue por empezar/preparación/ejecución y se actualiza cada veinte segundos. En la orden real consultada: 11 de 12 completados, uno en ejecución y 92 %. No se exponen mediciones, fórmulas ni resultados parciales. Un 100 % de análisis no significa informe final emitido.

La vista previa solo queda accesible al propietario cuando el laboratorio la comparte explícitamente; el cliente puede enviar observaciones, que reabren la revisión, notifican al laboratorio y se auditan. El informe emitido conserva descarga privada y verificaciones de integridad. Para nuevas emisiones, su QR aparece en cada página, incluidos anexos, y abre una consulta pública con identidad del documento y comparación SHA-256 del PDF en el navegador, sin subir el archivo. Las vistas previas no llevan QR de autenticidad y los PDF ya emitidos no se reescriben.

Verificación local: 95 unitarias backend, 19 pruebas de seguimiento/contrato/PDF y 213 frontend aprobadas; compilaciones, formato y seguridad correctos. API y frontend HTTP 200; consulta autenticada real del portal HTTP 200. [Evidencia, alcance y límites](../evidencias/T-052/2026-11-13-portal-trazabilidad-local.md). Sin migraciones, commit, push ni deploy por instrucción del usuario. Copia generada frontend pendiente de próxima publicación autorizada. Revisión visual del portal a cargo del usuario; no se automatizó el navegador.

## Cambio local: tabla de pendientes de cotización — 2026-11-13

Tabla de solicitudes aprobadas pendientes de cotización, filtros de cliente/identificación/orden y paginación real de veinte en servidor. Se mantiene el editor existente y la apertura desde seguimiento. Backend y frontend compilados, nueve pruebas OpenAPI y 207 pruebas frontend aprobadas; lectura autenticada local HTTP 200. Regresión PostgreSQL añadida y compilada, pendiente de ejecución en el próximo CI autorizado. [Evidencia y límites](../evidencias/T-014/2026-11-13-tabla-pendientes-local.md). Por instrucción explícita del usuario: sin commit, push ni deploy; la documentación y el código son cambios locales, aún sin sincronizar la copia frontend desde un commit nuevo.

## Carga recuperable de órdenes — 2026-11-13

El detalle de la orden consulta metadatos de variantes sin multiplicar cinco colecciones. Las lecturas reintentan cortes transitorios con contexto nuevo y límite de tiempo. La interfaz permite cerrar/reintentar una apertura, cancela respuestas antiguas y limita la restauración de sesión, mostrando su preparación en lugar de una pantalla vacía. Comprobado el detalle real mediante la API en el puerto 460: HTTP 200, 12 análisis, 14 variantes, aproximadamente 1,2–1,4 segundos. 95 unitarias, 14 verificaciones locales de integración/contrato y 201 pruebas frontend aprobadas. Evidencia: [T-031](../evidencias/T-031/2026-11-13-carga-orden.md). Despliegue remoto PENDIENTE_DESPLIEGUE por ausencia de VPS/staging; revisión visual del usuario.

## Sodio y recuperación de reservas — 2026-11-13

SODIO usa una entrada de cloruro de sodio y las constantes 22,990 y 35,453; calcula el peso molecular y convierte el resultado final a mg/100 g. La carga prioriza el código SODIO y conserva la versión anterior. Las etiquetas de Proteína/Energía y la presentación de fórmulas históricas omiten coordenadas de celdas. Los valores fijos son visibles en el formulario.

La reserva de un análisis reintenta cortes transitorios de PostgreSQL con contexto y transacción nuevos; repetir la operación por el mismo usuario mantiene la reserva sin duplicar el evento. Si se agotan los intentos, la API responde 503 con un mensaje en español. La interfaz limita la espera, libera el indicador «Reservando…» y muestra el problema dentro del detalle de la orden. Datos de prueba para Sodio: [guía 4474](../operaciones/GUIA_4474_REPLICAS.md). Despliegue remoto pendiente de VPS/staging.

La respuesta 503 se limita a excepciones que contienen un fallo transitorio Npgsql. JSON inválido y valores de enumeración no permitidos mantienen HTTP 400; no se confunden con una interrupción de conexión. La regresión detectada en el CI 43456336903 queda cubierta por una prueba específica de esa distinción.

Verificación local: 95 unitarias, 9 pruebas del contrato OpenAPI y 3 pruebas específicas de plantillas/corte de conexión aprobadas; compilación backend y Angular y control de seguridad frontend correctos. Cargadas tres nuevas versiones: SODIO V4, PROTEINA V3 y ENERGIA V5; las dos últimas actualizan las etiquetas. No se cambiaron las mediciones ni los resultados completados. La API responde HTTP 200. La cifra 0,0508421052631579 para reproducir Sodio 20 es un dato de demostración calculado, no una pesada original recuperada.

## Réplicas y blanco del formato 4474 — 2026-11-13

La carga de formatos prioriza los códigos exactos del catálogo (incluidos HUMEDAD, PROTEINA, GRASA-TOTAL y ENERGIA). Proteína incorpora 19 entradas: dos réplicas de siete campos y cinco entradas del blanco; calcula G65 y D70 y usa D72 como resultado final. Se mantienen Humedad y Cenizas con ocho entradas, Grasa con seis, Fibra con tres y Carbohidratos/Energía sin entradas manuales. La orden presenta los análisis en secuencia de cálculo; el formulario explica sus dependencias de la misma muestra. Los borradores con versión retirada pueden actualizarse con confirmación y auditoría de las mediciones anteriores; los resultados calculados/completados permanecen protegidos.

La carga local creó cuatro versiones y verificó las configuraciones activas en PostgreSQL. Fuente, campos y valores: [guía de réplicas 4474](../operaciones/GUIA_4474_REPLICAS.md). Par publicado `BE@5c8b246 + FE@ec65d68`. [CI backend](https://github.com/JOURT1/Assaylab_Back/actions/runs/43448661446): 95 unitarias y 104 integraciones aprobadas; [CI frontend](https://github.com/JOURT1/Assaylab_Front/actions/runs/43448737961): compilación, seguridad y pruebas aprobadas. La prueba específica se reforzó además con las pesadas y los resultados de Humedad, Cenizas y Grasa del 4474. API y frontend HTTP 200. Aceptación visual a cargo del usuario; despliegue remoto `PENDIENTE_DESPLIEGUE`.

## Cierre de Fibra con residuo nulo — 2026-11-13

Cuando las pesadas de papel con residuo y papel con ceniza son idénticas, el numerador de Fibra Cruda es cero. La API permite completar ese resultado calculado como **0,00 %**, aun cuando la Humedad o la Grasa de la misma muestra sigan pendientes. Solo se omiten esas dependencias en este caso comprobado: se conservan sin valor y no se inventa una medición. Para cualquier resultado distinto de cero continúan siendo obligatorias. La interfaz explica que las otras pruebas siguen pendientes y evita avisos duplicados ante un conflicto.

Verificación: 94/94 pruebas unitarias y 103/103 pruebas de integración PostgreSQL en el CI del backend [43437192537](https://github.com/JOURT1/Assaylab_Back/actions/runs/43437192537), con formato, compilación Release y paquete de API aprobados. El CI del frontend [43374917656](https://github.com/JOURT1/Assaylab_Front/actions/runs/43374917656) aprobó compilación, seguridad y 194/194 pruebas. La API y el frontend locales devolvieron HTTP 200. La aceptación visual corresponde al usuario; no se automatizó el navegador para esta revisión. Todo el código quedó publicado en `developer`; no existe todavía un destino remoto de staging o producción autorizado: `PENDIENTE_DESPLIEGUE`.

## Reserva visible de análisis — trabajo local del 2026-11-12

Al tomar un análisis, la bandeja abre inmediatamente el registro de resultados si la variante ya está definida. Cuando existen varias variantes sin elegir, conserva la reserva y exige seleccionar una antes de abrir el formulario. El resumen de la orden identifica al responsable por nombre y rol para todos los usuarios con acceso; la reserva propia muestra ambos datos y el botón de registrar resultado ocupa todo el ancho de las acciones. La revisión visual corresponde al usuario.

## Desglose y cálculo de fórmulas derivadas — ajuste local del 2026-11-12

El formulario de resultados ahora expone, en orden, cada cálculo intermedio de la versión de fórmula seleccionada, su valor cuando ya se calculó y la expresión final. Para Carbohidratos No Fibrosos se muestra primero la suma de humedad, cenizas, proteína, grasa y fibra, luego `100 - totalComponentes`, y finalmente la referencia al resultado de carbohidratos. Los nombres técnicos se presentan con las etiquetas que definió el laboratorio.

La captura y la previsualización de correcciones evalúan los cálculos intermedios antes de la expresión final, con la misma lógica de la simulación de fórmulas. La consulta de la versión activa carga también sus cálculos derivados. Con las mediciones de ejemplo 1,87; 1,08; 0,67; 0,10 y 0,00, el resultado calculado es **96,28 %**. Los errores de validación de la API se muestran con su mensaje concreto en lugar del texto genérico.

Verificación local: 89 pruebas unitarias .NET aprobadas, API y Angular compiladas sin errores. La revisión visual de la interfaz queda a cargo del usuario según la política del proyecto. No se realizó commit, push ni despliegue remoto.

## Corrección guiada y entrada decimal — ajuste local del 2026-11-12

La corrección de un resultado completado sigue las mismas etapas visibles del registro inicial: editar mediciones, **Calcular resultado** o **Preparar resultado**, revisar el texto y los datos que saldrán en el informe, indicar el motivo, abrir el resumen final y confirmar. La nueva previsualización de la API calcula sin guardar; únicamente la confirmación registra la corrección con historial y auditoría. El resumen muestra mediciones, resultado anterior y nuevo, unidad, método, referencia, observación y motivo. Se conservan las reglas de autor o rol superior y el bloqueo después de enviar la orden al informe.

Los campos numéricos decimales de fórmulas, pruebas, catálogo y cotización aceptan coma o punto; la interfaz normaliza la entrada antes de validarla y enviarla. Las mediciones de resultados y las simulaciones de fórmulas continúan como texto para conservar la precisión y la notación, y la API interpreta ambos separadores al calcular. Los campos narrativos del informe conservan la coma que el usuario escriba para su presentación.

Validación local: compilación Release de la API y Angular sin errores; 88/88 pruebas unitarias .NET y 193/193 pruebas frontend. La API y el frontend responden HTTP 200 en `127.0.0.1:5587/health/ready`, `127.0.0.1:460/health/ready` y la raíz del frontend. No se realizó commit, push ni despliegue remoto.

## Corrección de resultados por su autor — ajuste local del 2026-11-12

Un análisis completado sigue visible para los analistas con acceso a la orden. El analista que lo completó puede corregir sus propios valores y datos de presentación mientras la orden no se haya enviado al informe; ADMIN y DIRECCION_TECNICA pueden corregir cualquier resultado completado. Los otros analistas solo lo consultan. La API comprueba el responsable original del análisis o el permiso superior vigente en cada corrección, con independencia de los controles de la pantalla. Toda corrección requiere motivo, versión actual del resultado y conserva el antes/después, el autor y la fecha en el historial y la auditoría. Después del envío al informe, se bloquean las correcciones.

La orden ofrece **Ver o corregir resultado** solo cuando el usuario puede corregirlo; en los demás casos ofrece **Ver resultado completo**. La vista del resultado muestra el botón de corrección únicamente a quienes tienen ese derecho. El formulario de la API informa `correccionPermitida` según el usuario que consulta, además del estado de la orden.

Validación local: compilación Release de la API y del proyecto de integración sin advertencias, 88/88 pruebas unitarias .NET y 192/192 pruebas frontend aprobadas; Angular compiló correctamente. La prueba HTTP de autor, analista ajeno, Dirección Técnica, historial y auditoría quedó preparada y compilada, pero no se ejecutó porque su fixture depende de Docker/Testcontainers y este entorno usa Supabase localmente. API y frontend respondieron HTTP 200 en `127.0.0.1:5587/health/ready`, `127.0.0.1:460/health/ready` y la raíz del frontend. No se hizo commit, push ni despliegue remoto. La copia generada de documentación del frontend se actualizará después de publicar el cambio autoritativo del backend, según el procedimiento de sincronización del proyecto.

## Salida de una orden tomada por un analista — ajuste local del 2026-11-12

Un analista que tomó una orden puede elegir **Dejar orden de trabajo** desde su detalle. La acción exige confirmación y retira únicamente su propia asignación; la orden y las asignaciones de los demás analistas permanecen. Si todavía conserva algún análisis, la interfaz identifica cuáles debe liberar y la API rechaza la salida con conflicto. Cada análisis pendiente debe liberarse primero mediante **Dejar de tomar**; los análisis completados conservan permanentemente su responsable y no admiten liberación ni salida de la orden por esa vía. La API comprueba la regla dentro de una transacción serializable para cubrir cambios simultáneos y registra `ORDEN_TRABAJO_DEJADA` en la auditoría de negocio, además de la eliminación auditada de la asignación.

Validación local: solución .NET compilada sin errores ni advertencias, 88 pruebas unitarias backend, 9 pruebas de contrato OpenAPI, compilación Angular y 189 pruebas frontend aprobadas. La prueba HTTP de salida, bloqueo y evento de auditoría está preparada, pero su ejecución requiere el fixture PostgreSQL de Testcontainers; no se inició Docker. La API se reinició con la compilación Release nueva y `/health/ready` respondió HTTP 200 tanto en `127.0.0.1:5587` como a través del frontend en `127.0.0.1:460`; la raíz del frontend también respondió HTTP 200. No se hizo commit, push ni despliegue remoto.

## Resultados de análisis — ajuste local del 2026-11-12

Al confirmar un análisis, la interfaz vuelve a la misma orden de trabajo y abre su detalle para continuar con los demás análisis. Si era el último análisis, muestra la orden en «Finalizadas» sin pedir tomarla otra vez. Un resultado completado se consulta en modo lectura con resultado, unidad, método, referencia, observación y responsable. En este ajuste inicial solo ADMIN y DIRECCION_TECNICA podían iniciar una corrección antes del envío de la orden a informe; la sección «Corrección de resultados por su autor» documenta la ampliación posterior al analista que lo completó. Cada corrección exige un motivo y conserva los valores y la presentación anterior y nueva en su historial; la auditoría registra la operación. La API comprueba el permiso vigente, además de la restricción de la interfaz.

Validación local: frontend compilado y 187 pruebas aprobadas; backend compilado en Debug y Release, 85 pruebas unitarias y 10 pruebas de la matriz de permisos aprobadas. Las pruebas HTTP integradas con PostgreSQL quedaron sin ejecutar porque su fixture depende de Docker, que no está disponible en esta máquina. La API y el frontend responden HTTP 200 en `127.0.0.1:5587/health/ready` y `127.0.0.1:460/health/ready`; el script de inicio de la API usa ahora el puerto 5587 que configura el proxy del frontend. No se realizó commit, push ni despliegue remoto.

## Jira y panel local — asignaciones verificadas el 2026-11-12

Las 76 incidencias GS ya tienen un responsable (54 Cristian Justin Gomezcoello Londoño; 22 Jhoel Suárez) y exactamente uno de los cinco sprints (22/15/10/9/20). El panel local y su copia HTML offline fueron regenerados desde Jira. El estado permanece en 55 finalizadas, seis en curso y 15 pendientes. Ver [REGISTRO_CAMBIOS_JIRA.md](REGISTRO_CAMBIOS_JIRA.md) para las cuatro asignaciones de sprint y el motivo de GS-72 en Sprint 2. No se hizo commit, push ni despliegue remoto.

## Control de Jira, infraestructura y CI — preparación local del 2026-11-12

El número 27 del resumen capturado en Jira no representa el backlog histórico: el propio resumen limita los elementos finalizados a las últimas dos semanas. La línea base académica fue de 50 incidencias y la conciliación posterior verificó 71. Una consulta paginada de todo el proyecto GS el 2026-11-12 confirmó **76 incidencias: 55 Finalizada, 6 En curso y 15 Tareas por hacer (72,4 % finalizadas)**. Se preparó [CONTROL_BACKLOG_Y_DESPLIEGUE.md](CONTROL_BACKLOG_Y_DESPLIEGUE.md) con JQL, panel local y nuevas historias/tareas de CI/CD. Se guardaron cuatro filtros favoritos en Jira para todo el proyecto y sus tres categorías de estado; no se modificaron incidencias, sprints ni estimaciones. El dominio confirmado por el usuario es `assaylabcenain.com.ec`, ya comprado; siguen pendientes el buzón Zoho, acceso DNS y VPS contratada por el laboratorio. Supabase continúa únicamente como PostgreSQL temporal y Brevo como SMTP actual. Los workflows locales ahora contemplan validación de cambios dirigidos a `developer` y empaquetado por SHA; todavía no se han ejecutado en GitHub Actions. No se hizo commit, push o despliegue.

Se amplió [dashboard_avance_jira.html](dashboard_avance_jira.html) para cargar un JSON completo con metadatos de 76 incidencias, filtros combinados, detalle y dos Gantt. Jira devolvió fechas de los cinco sprints y fechas de inicio/vencimiento para 50 incidencias. El panel informa cuándo se consultó Jira y cuál fue la última modificación; genera una copia HTML autónoma para usar sin Internet. Los datos personales quedan en archivos locales excluidos de Git. [ACTUALIZAR_PANEL_JIRA.md](ACTUALIZAR_PANEL_JIRA.md) documenta la descarga y la actualización posterior a cambios manuales de estado. Se validó la instantánea 76/55/6/15 por código, sin estados desconocidos. La línea base histórica de 50 y la conciliación de 71 se conservan en la documentación, separadas del estado vigente.

## Confirmaciones integradas en la interfaz — trabajo local del 2026-11-12

Todas las confirmaciones de la aplicación se presentan ahora dentro de la interfaz de AssayLab; se retiraron las llamadas nativas del navegador que mostraban encabezados como `127.0.0.1:460 says`. Un servicio global encola las decisiones para evitar que dos acciones simultáneas se sobrescriban y el diálogo común admite título, explicación, detalle, texto específico de cada botón y tratamiento visual de acciones peligrosas.

Se reemplazaron 13 confirmaciones en los flujos de solicitudes, revisión del cliente, cotizaciones, publicación y aprobación de fórmulas, y reconstrucción de informes históricos. Los borrados de borradores mantienen dos pasos de confirmación dentro de AssayLab. El diálogo se puede cancelar con el botón, al pulsar fuera o con `Escape`, incluye semántica accesible y respeta la preferencia de movimiento reducido.

Validación local: búsqueda estática con cero usos de `alert`, `confirm` o `prompt` en `src`, compilación Angular correcta y 183/183 pruebas frontend aprobadas. No se utilizó Playwright ni se realizó commit, push o despliegue remoto.

## Responsable visible de cada análisis — trabajo local del 2026-11-12

Las respuestas de detalle y bandeja de órdenes incluyen el rol de cada persona asignada; el detalle incluye también el rol de quien reservó cada análisis. Los datos provienen de los roles vigentes de Identity y se consultan junto con los nombres sin modificar la exclusividad de la reserva. Validación local: compilación de API sin advertencias, contrato OpenAPI actualizado y prueba de contrato correcta; API y frontend respondieron HTTP 200 en `127.0.0.1:5587/health/ready` y `127.0.0.1:460/ordenes-analista`. No se realizó commit, push o despliegue remoto.

## Generación y revisión de la solicitud por el cliente — trabajo local del 2026-11-12

El sexto paso de **Solicitud** registra únicamente la forma prevista de entrega, con **Digital** como valor inicial. Los responsables y fechas de envío/recepción dejaron de solicitarse durante la creación porque corresponden a la entrega efectiva del informe final. La acción **Generar solicitud de análisis** guarda los seis pasos, valida los obligatorios y envía la revisión al cliente en una sola operación visible; cuando se atiende una corrección, la misma acción actualiza y reenvía la nueva revisión.

El servicio existente de revisión reutiliza la cuenta CLIENTE vinculada al correo o la crea automáticamente cuando aún no existe, genera un enlace personal para definir la contraseña y encola el correo de revisión con la guía de uso. El portal presenta ahora una vista completa de los datos de facturación, datos del informe, forma prevista de entrega, muestras y análisis antes de permitir **aprobar para cotizar**, **solicitar corrección** con observación obligatoria o **rechazar/dar de baja**. La aprobación conserva el flujo ya implementado hacia cotización; el pago confirmado crea la orden de trabajo y el proceso continúa hasta el informe final.

Validación local: solución .NET compilada sin advertencias ni errores, 83/83 pruebas unitarias backend, build Angular y 172/172 pruebas frontend aprobadas. Las integraciones `PortalHttpTests` no se ejecutaron porque su fixture histórico depende de Docker/Testcontainers y Docker está apagado; no se levantó Docker porque la operación local vigente usa Supabase. Windows reserva actualmente el rango `5041–5140`, por lo que la API local quedó en `127.0.0.1:5587` y el proxy de la SPA en `127.0.0.1:460` fue alineado a ese puerto; ambos readiness respondieron HTTP 200. No se utilizó Playwright ni se realizó commit, push o despliegue remoto.

## Conteo de fórmulas configuradas — trabajo local del 2026-11-12

La pestaña **Editar fórmulas** muestra ahora el total de análisis con fórmula, el total de variantes disponibles y su comparación con todos los análisis activos del catálogo. La lista continúa limitada a 20 tarjetas, pero informa cuántas se muestran y cuántas coinciden con la búsqueda; al filtrar conserva visible el total general. Validación local: build Angular aprobado y 18/18 pruebas enfocadas del módulo de fórmulas correctas. Sin commit, push ni despliegue remoto.

## Catálogo paginado en la solicitud — trabajo local del 2026-11-12

El paso 5 de **Solicitud de análisis** presenta una única **Lista de análisis**; ya no divide visualmente el catálogo entre fisicoquímicos y microbiológicos. La API filtra únicamente análisis activos con una variante activa, permite buscar por código o nombre y devuelve páginas de 20 registros. La interfaz muestra el rango visible, total y navegación anterior/siguiente, conservando las selecciones de cada muestra y sección al buscar o cambiar de página.

Validación local: backend y frontend compilaron sin errores, 24 pruebas frontend enfocadas en la solicitud y el cliente HTTP aprobaron, el contrato OpenAPI versionado coincide con la API y `/health/ready` respondió `Healthy`. El frontend continúa disponible en `127.0.0.1:460`; no se realizó commit, push ni despliegue remoto.

## Secciones opcionales por muestra en la solicitud — trabajo local del 2026-11-12

El antiguo selector obligatorio de «Caso de estudio» confundía el catálogo interno `ALIMENTOS` con los encabezados de los informes. El paso 5 permite ahora crear secciones con nombre libre por muestra y asignarles análisis activos con una variante publicada; los análisis sin encabezado permanecen en «Sin sección». Cada análisis se asigna una sola vez a la muestra. La solicitud conserva el nombre y el orden de sus secciones y la orden de trabajo las presenta agrupadas, mientras el PDF utiliza los encabezados elegidos sin inventarlos a partir del tipo fisicoquímico o microbiológico.

La migración `20261112063014_SeccionesAnalisisPorMuestra` añade `seccion` y `orden_seccion` a `solicitud_analisis`, conservando nulos para el historial anterior. El historial EF confirma `Migracion aplicada.`, la API respondió HTTP 200 en `/health/ready` y los roles de Identity se sincronizaron con la conexión de aplicación. El asistente original se interrumpió después de aplicar el esquema porque intentó sincronizar roles con la conexión del migrador; se corrigió para ejecutar primero `permisos-finalizar` y después `roles-sin-migrar`. La finalización administrativa se ejecutó mediante `-SoloFinalizar`, con la clave introducida de forma oculta, y la comprobación posterior confirmó nuevamente la migración y los roles. El código local compiló en backend y frontend, con 83 pruebas unitarias backend y 168 pruebas frontend aprobadas. No hay commit, push ni despliegue remoto por la instrucción vigente del usuario.

> **Estado verificado el 2026-11-06.** Las secciones históricas de abajo conservan sus fechas y evidencias originales. La situación operativa actual se registra primero para evitar confundir software implementado con datos ya procesados. Comprobar siempre Jira, CI y `RESERVAS.json` remoto antes de cambiar un estado.

## Gobierno e infraestructura vigentes — 2026-11-06

Todo cambio ordinario se realiza y publica únicamente en `developer` de backend y frontend; `main` permanece intocable salvo promoción final autorizada. La nueva Definition of Done exige documentación, commit, push, CI y despliegue/verificación del mismo SHA cuando exista un destino autorizado. Como todavía no hay VPS/staging aprovisionado en los repositorios, el estado remoto correcto es `PENDIENTE_DESPLIEGUE`; ejecutar en `localhost`, publicar o aprobar CI no equivale a desplegar. Ver [`../operaciones/CICLO_CAMBIO_DESPLIEGUE.md`](../operaciones/CICLO_CAMBIO_DESPLIEGUE.md).

La operación actual usa Supabase únicamente como PostgreSQL administrado temporal y Brevo mediante el adaptador SMTP genérico. No usa Supabase Auth, Storage, Realtime ni Data API. El objetivo es migrar a PostgreSQL 17 nativo en VPS y cambiar a una cuenta Brevo definitiva después de crear el buzón corporativo en Zoho Mail y autenticar el dominio público `assaylabcenain.com.ec`. Antes de tocar DNS se debe confirmar acceso y titularidad. Detalle en [`../operaciones/ARQUITECTURA_OPERATIVA_ACTUAL.md`](../operaciones/ARQUITECTURA_OPERATIVA_ACTUAL.md).

## Consulta de auditoría y responsabilidades — 2026-11-10

T-041 implementa la consulta de la trazabilidad que ya capturaba T-004. La API expone consulta paginada, catálogo de filtros y exportación CSV; permite buscar por usuario, acción, entidad, proceso, fechas, tema, resultado, rol y correlación. La interfaz presenta resumen, 20 eventos por página y el estado anterior/posterior sin permitir editar el historial. El acceso real corresponde a ADMIN, DIRECCION_TECNICA y AUDITOR; este último conserva un perfil estrictamente de lectura.

El módulo Usuarios obtiene del backend una guía de responsabilidades y permisos efectivos para los seis roles. DIRECCION_TECNICA se mantiene porque representa la responsabilidad técnica institucional y es el único rol que autoriza el informe final y aplica firma/sello. ADMIN conserva administración, revisión y auditoría, pero ya no recibe `INFORME_AUTORIZAR` ni `INFORME_FIRMAR`.

Validación aprobada: backend Release sin advertencias, 74 pruebas unitarias y 98 integraciones en CI, incluido el contrato HTTP de acceso, filtros, detalle y CSV; frontend build, control preventivo y 159/159 pruebas. La migración `20261110144216_IndicesConsultaAuditoria`, que agrega índices y retira los dos claims obsoletos de ADMIN, fue aplicada con el asistente oficial y credenciales introducidas de forma oculta. La verificación devolvió `Migracion aplicada.`; API live/ready y frontend respondieron HTTP 200 en `127.0.0.1:5087` y `127.0.0.1:460`. Sin VPS/staging, el despliegue remoto continúa `PENDIENTE_DESPLIEGUE`.

## Variantes de cálculo por análisis — trabajo local del 2026-11-09

El módulo de fórmulas admite dos configuraciones nuevas por análisis: **fórmula calculada**, mediante el asistente de campos, cálculo y simulación, y **resultado directo**, que al configurarse solicita únicamente la unidad de medición. Un análisis puede conservar varias variantes activas. Solicitudes ofrece el análisis una sola vez cuando posee al menos una configuración activa; la variante no se elige en la solicitud. En la orden de trabajo una variante única se resuelve automáticamente y varias variantes obligan al analista asignado a seleccionar una antes de capturar el resultado.

Para una variante de resultado directo, el valor nunca queda fijado en la configuración: cada orden y muestra conserva el valor introducido por el analista, la unidad, el usuario, la fecha y el `formula_version_id` aplicado. Por ejemplo, dos órdenes pueden registrar `10` y `11` con la misma variante sin sobrescribirse. Las correcciones posteriores conservan instantáneas anterior/posterior y motivo. Las antiguas versiones de valor constante permanecen reconocibles únicamente por compatibilidad histórica; la API rechaza crear otras nuevas y dirige al flujo de resultado directo.

La migración `20261109233000_VariantesFormulaPorAnalisis` reemplaza la restricción de una sola fórmula activa por análisis y quedó aplicada en Supabase mediante el migrador seguro, sin mostrar ni conservar credenciales. El cambio local fue validado con build backend sin advertencias, 73 pruebas unitarias, 9 controles OpenAPI, build Angular, 155 pruebas frontend y readiness saludable. Por instrucción del usuario este bloque permanece sin commit, push ni despliegue hasta agrupar los siguientes cambios.

La revisión visual posterior separa variante e historial mediante `variante_id`: **Ver y editar** obliga a elegir la variante cuando existe más de una y el editor muestra únicamente sus versiones. Una nueva versión reemplaza solo la versión activa de su misma variante; las demás continúan disponibles. El selector de tipo recibió fondo claro, texto oscuro y contraste reforzado. La migración `AgruparHistorialPorVarianteFormula` quedó aplicada en Supabase, conserva las versiones históricas previas y agrupa la cadena original sin reescribir resultados ya registrados. Validación local: backend sin advertencias, 74 pruebas unitarias, 9 controles OpenAPI y 156 pruebas frontend.

La corrección posterior detectó un registro legado que compartía `variante_id` entre una fórmula calculada y un valor fijo. La migración `20261110030307_SepararHistorialesVariantesFormula` quedó aplicada en Supabase y separó cada tipo bajo su propia identidad; la comprobación posterior confirmó cero grupos mezclados. La API rechaza crear una versión de tipo distinto dentro de una variante existente con `FORMULA_TIPO_VARIANTE_INMUTABLE`: para cambiar entre fórmula calculada y resultado directo se debe crear otra variante. El modelo histórico todavía interpreta las constantes antiguas sin reescribir resultados emitidos.

## Cobertura de los diez informes de referencia — trabajo local del 2026-11-12

La carga idempotente de formatos reales reúne **41 configuraciones activas**: fórmulas calculadas, variantes por factor o unidad y capturas directas. Incluye proteína con factores 6,25 y 6,38; sodio en mg/100 g y mg/kg; acidez láctica y sulfúrica; pérdida por secado; unidades históricas de mohos/levaduras; ocratoxina en ppb; detecciones cualitativas de *Staphylococcus aureus*, *Salmonella spp.* y *Escherichia coli*; y el perfil lipídico con cuatro resultados independientes. Cada variante conserva su propio `variante_id` e historial.

Los resultados cualitativos se capturan como texto en la orden de trabajo y los numéricos continúan validados como decimales. El perfil lipídico se cotiza como un solo análisis, pero en la orden solicita saturados, monoinsaturados, poliinsaturados y TRANS, y el informe final genera una fila por parámetro. La detección de *Staphylococcus aureus* no estaba en la lista Excel recibida: se incorpora desde `INF RES 4722-00-FQ1M1` con método USP 2022 y queda pendiente únicamente de precio comercial; no se inventó un valor para cotización.

## Plantillas institucionales fijas — trabajo local del 2026-11-09

Se retiró del frontend el módulo administrativo **Plantillas de documentos**, incluidos su acceso lateral, tarjeta del dashboard, ruta, componente y cliente HTTP. Cotizaciones, órdenes de trabajo e informes usan desde ahora las plantillas institucionales fijas definidas por el sistema; el usuario no puede crear versiones ni cambiar cuál está activa desde la aplicación.

El motor documental y sus registros internos no se eliminaron: conservan la configuración con la que se generaron documentos anteriores y evitan alterar su trazabilidad. El cambio fue validado con build Angular, 151 pruebas frontend y disponibilidad HTTP 200 de frontend y API. Permanece sin commit, push ni despliegue por instrucción expresa del usuario.

## Bandejas de solicitudes — trabajo local del 2026-11-09

El módulo **Solicitud** separa el formulario de seis pasos y el archivo persistente en las pestañas **Crear solicitud** y **Solicitudes guardadas**. La segunda vista permite buscar por número, cliente o identificación; filtrar borradores/correcciones, completas, en revisión, aprobadas/en flujo y cerradas; y navegar en páginas de 20 registros. **Continuar borrador** abre el formulario editable con sus datos persistidos, mientras **Ver solicitud** conserva el modo de solo lectura para estados bloqueados. Iniciar otra solicitud limpia el formulario solo después de advertir si hay cambios sin guardar.

El endpoint paginado acepta `grupoEstado` y el contrato OpenAPI versionado fue regenerado. Validación local: build backend y frontend aprobados, 155 pruebas frontend y 9 controles OpenAPI. El cambio permanece sin commit, push ni despliegue por instrucción del usuario.

## Identidad visual verde y experiencia transversal — trabajo local del 2026-11-09

La identidad visual de la SPA, el portal del cliente, los estados globales, formularios, pestañas, bandejas y módulos administrativos usa `#44AD33` como verde principal. Los fondos, bordes, focos y textos auxiliares se derivan de esa base para conservar contraste y jerarquía. El sistema incorpora entrada suave de vistas, respuesta visual en botones y campos, realce de filas y tarjetas, animaciones de acceso y dashboard, y una alternativa sin movimiento mediante `prefers-reduced-motion`.

Las plantillas HTML de correo también usan `#44AD33` en títulos, botones, enlaces, separadores y avisos. Las plantillas institucionales de cotización, orden de trabajo e informe adoptan el mismo color mediante una nueva versión automática cuando la configuración activa todavía usa una identidad anterior; los documentos ya emitidos conservan su versión histórica. Este alcance permanece local y sin commit, push ni despliegue hasta instrucción expresa del usuario.

## Plantilla controlada y retiros históricos — 2026-11-06

El par `BE@b09cf26 + FE@20d10a4` añadió la plantilla oficial descargable de Lista AssayLab, validación estricta de sus tres columnas y retiro lógico versionado del catálogo. Usuarios permite eliminar acceso sin borrar su cuenta ni sus documentos, y fórmulas permite retirar la versión activa sin afectar cálculos anteriores. Todas estas acciones requieren dos confirmaciones y explican qué historial se conserva.

Solicitudes, cotizaciones, órdenes de trabajo e informes no reciben borrado físico: deben usar rechazo, baja, cancelación o anulación con motivo y auditoría. Esta decisión preserva numeración, relaciones y evidencia técnica. No se requirió migración ni se modificaron Supabase, Jira o `main`. Evidencia en [`../evidencias/T-010/plantilla-retiros-historicos-20261106.md`](../evidencias/T-010/plantilla-retiros-historicos-20261106.md).

## Integración publicada y estado operativo confirmado — 2026-11-06

El flujo comercial más reciente quedó publicado en `BE@7b10840 + FE@2500bed`: la solicitud requiere decisión del cliente antes de cotizar, las correcciones conservan observaciones, solo lo aprobado llega a generación de cotización y el seguimiento clasifica respuesta, pago, rechazo y baja. La navegación entre las dos vistas de cotización ya no fuerza una recarga completa. La evidencia está en [`../evidencias/T-014/flujo-revision-solicitud-20261106.md`](../evidencias/T-014/flujo-revision-solicitud-20261106.md).

El cierre local quedó confirmado en `BE@066e5b2 + FE@34a41ef`, ambos sobre `developer`. La entrega incorpora fórmulas versionadas completas, captura universal de solicitudes y resultados, reconstrucción separada de procesos históricos, firma y sello independientes para informes finales, plantillas HTML diferenciadas para recuperación/configuración de usuario, navegación comercial consolidada, feedback global y un dashboard responsive con recursos institucionales legibles.

Controles ejecutados antes de publicar: Front restaurado con `npm ci`, control preventivo aprobado, auditoría de dependencias de ejecución con 0 vulnerabilidades, build aprobado y 145/145 pruebas aprobadas. Back restaurado en modo bloqueado, build con 0 advertencias/0 errores y 68/68 pruebas unitarias aprobadas.

El usuario confirmó el 2026-11-06 que todas las migraciones de Supabase están aplicadas y al día, que Brevo ya fue comprobado y que los recorridos y validaciones del alcance integrado fueron completados. Docker/Testcontainers no forma parte de la arquitectura operativa actual, basada en Supabase, Brevo y ejecución local, por lo que no constituye un requisito pendiente. No quedan pendientes operativos reportados dentro de `T-000`, `T-042`, `T-050` y `T-052`. Jira no fue modificado durante esta corrección documental. Detalle en [`../evidencias/T-000/cierre-integrado-2026-11-06.md`](../evidencias/T-000/cierre-integrado-2026-11-06.md).

## Verificación operativa del 2026-10-28

El control de transcripciones históricas se reforzó en `BE@4637796 + FE@5c4cb86`: editar una fila o las observaciones obliga a repetir el cotejo; el servidor no acepta confirmar filas sin parámetro o valor. El contrato OpenAPI se actualizó en `BE@c4752e1`. La QA backend `40907060309` aprobó 64 pruebas unitarias y 86 de integración PostgreSQL; la QA frontend `40740954131` aprobó. Esto no valida por sí mismo las 86 filas históricas ni altera sus datos en Supabase.

Se reanudaron la API local conectada a Supabase y la SPA Angular; `/health/ready` respondió HTTP 200. Con la sesión ADMIN se recorrió en la interfaz la solicitud **sintética** `2026-00001`, previamente aprobada por Cliente 2. La confirmación administrativa del pago quedó identificada con la referencia `DEMO-SIN-TRANSACCION` y la observación explícita de que no hubo pago real. Esa transición creó una OT pendiente con HUMEDAD y SODIO. ADMIN la tomó para la comprobación técnica, de modo que este recorrido **no** prueba intervención de cuentas de analista.

Se guardaron mediciones inventadas solo para esa muestra de práctica: HUMEDAD = `20.00 g/100 g` y SODIO = `19.67 mg/100 g`, calculadas por el servidor con sus fórmulas V1. La bandeja mostró 50 % y luego 100 % (2 de 2 análisis); la orden pasó de `Completada` a `Enviada a informe` y desapareció de la bandeja general. En **Informes de resultados** se creó la vista previa V1 y quedó `En revisión`. No se completaron campos de recepción sin fuente, no se atribuyó firma institucional, no se autorizó, no se emitió PDF final ni se envió correo. Los diez PDF históricos siguen separados, con su transcripción pendiente de revisión del laboratorio. Ver [`../evidencias/T-030/recorrido-supabase-20261028.md`](../evidencias/T-030/recorrido-supabase-20261028.md).

El catálogo importado el 27 de octubre conserva 288 análisis, 270 pendientes y la lista de precios recibida inactiva. Faltan datos técnicos y respuestas comerciales de las filas indicadas en `REVISION_LISTA_ANALISIS_2026-10-27.md`; no corresponde publicar los 268 análisis nuevos para cotización ni reemplazar la lista vigente con precios incompletos. Sigue pendiente la comparación visual y aceptación institucional de cada variante de informe.

## Verificación operativa del 2026-10-27

La nueva `Lista de Analisis Lab.xlsx` se importó mediante la sesión ADMIN contra la API conectada a Supabase el 2026-10-27. La pantalla confirmó 275 filas, 267 precios positivos sin IVA, 6 valores en cero, 2 vacíos y una lista inactiva identificada con sufijo de hash `e813f2a2`. Se crearon 268 análisis pendientes; 7 filas se vincularon a fichas existentes (Sodio, Proteína, pH, Humedad, Grasa total, Energía y Azúcares totales). El catálogo quedó con 288 análisis, 270 pendientes, y la lista referencial anterior continuó activa. Esta verificación cubre la carga y su estado, no certifica método, unidad, referencia, fórmula, caso de estudio ni aprobación comercial de las filas nuevas. Las dudas para el laboratorio están en [`../insumos/REVISION_LISTA_ANALISIS_2026-10-27.md`](../insumos/REVISION_LISTA_ANALISIS_2026-10-27.md).

La adaptación del informe de resultados al formato recibido incorpora membrete, tipografía serif, tablas variables, captura de complementos en revisión e historial de ediciones. La prueba PDF y el build locales comprueban el artefacto técnico; **aún falta el cotejo y aceptación del laboratorio frente a cada una de las diez variantes**, además de un recorrido integrado con una orden de trabajo completa. Los PDF históricos importados no se convierten por ello en órdenes emitidas desde la plataforma.

| Componente | Evidencia actual | Límite |
| --- | --- | --- |
| API y SPA locales | `/health/ready` responde `Healthy`; login frontend responde HTTP 200. | No equivale a despliegue público ni a regresión completa. |
| PostgreSQL en Supabase | 10 informes históricos importados; los 10 PDF guardados coinciden por SHA-256 con los originales; 86 filas transcritas; 8 versiones de fórmula. | Ninguna de las 86 filas está marcada como verificada por el laboratorio. No atribuir aprobaciones, pagos ni órdenes inexistentes a esos PDF. |
| Flujo nuevo de demostración | Solicitud `2026-00001` y cotización V1 emitida para un cliente sintético, con HUMEDAD y SODIO y precios referenciales señalados como demostración. | No existe aún respuesta del cliente, pago, OT, resultado ni informe emitido por AssayLab. La bandeja de OT muestra cero por la regla del flujo, no por pérdida de las diez fuentes históricas. |
| Correo | Outbox y adaptador SMTP/TLS publicados; el usuario confirmó Brevo comprobado en el entorno actual. | Falta crear Zoho Mail y la cuenta Brevo definitiva, autenticar dominio/remitente, rotar secretos y ejecutar PR-MAIL-03 en staging. |
| Interfaz de órdenes | FE `e040204` explica cómo nace una orden y ofrece rutas al flujo; build, 130 pruebas y revisión de seguridad aprobados. | La prueba extremo a extremo con Cliente 2, pago administrativo y OT está pendiente. |
| Entrega | CI de backend y frontend ya existe en GitHub Actions. | CD a staging/VPS, respaldo, reversión y aceptación institucional siguen pendientes. |

Los diez informes originales se consultan en **Informes de resultados** como históricos. La solicitud sintética es un proceso nuevo y separado. La guía de correo y cambio de proveedor está en [`../operaciones/CORREO_SMTP.md`](../operaciones/CORREO_SMTP.md).

## 1. Resumen

| Aspecto | Estado |
|---|---|
| Fase | R1, Sprint 2/R2 y Sprint 3/R3 cerrados técnicamente; T-040 y T-041 implementadas. T-041 espera migración Supabase y despliegue remoto. |
| Sprint en curso (Jira) | Sprint 1 completado; Sprint 2 activo con fechas originales 12–30 oct 2026 y 9/9 elementos en Finalizada. |
| Backend | .NET 10: build sin advertencias ni errores y 68/68 unitarias aprobadas; informes versionados con revisión, firma y sello privados, autorización, emisión idempotente, PDF final, QR opaco, SHA-256, anulación, adjunto de correo y portal aislado. |
| Frontend | Angular 20: build y 145/145 pruebas aprobadas; bandeja de revisión/autorización/emisión, gestión independiente de firma y sello, portal de informes y dashboard responsive disponibles por permiso. |
| Jira | Sprint 2 está activo y conserva 9/9 elementos en Finalizada, incluida GS-23 después de comprobar que GS-24…GS-31 están finalizadas. Fechas, estimaciones y pertenencia se conservaron. |
| Reservas activas | La reserva de gobierno/infraestructura 2026-11-06 quedó completada en `BE@4ecac52 + FE@5270db4`; consultar siempre `RESERVAS.json` remoto antes de iniciar otra intervención. |
| Copia de documentación en frontend | Ver §5 |
| Bloqueos | Sin bloqueos reportados para T-000/T-042/T-050/T-052. Para despliegue remoto faltan VPS/staging, acceso DNS, Zoho Mail, cuenta Brevo definitiva, PostgreSQL 17 nativo, respaldo/restauración y autorización de producción. |

## 2. Trabajo inmediato

| Prioridad | Tarea | Repo | Toma | Condición |
|---|---|---|---|---|
| 0 | T-007 (GS-75) Persistencia compartida portable | BE | Completada | `BE@2179fbc`; Supabase, ADMIN persistente, readiness, QA independiente y migración portable aprobados |
| 0 | T-008 (GS-76) Saneamiento UX | FE | Completada | Publicada en `d8acfac`; Angular 20, 70 pruebas, navegador y QA independiente aprobados |
| 1 | T-002 (GS-2) Identidad | BE/FE | Completada técnicamente | API, recuperación, permisos y cinco roles comprobados |
| 1 | T-003 (GS-4) Login, guardas y menú | FE | Completada técnicamente | Menús y acceso directo por URL comprobados por rol |
| 1 | T-006 (GS-72) Gobierno y automatización | BE/FE | Completada | CI backend y frontend verde; Jira verificado sin operaciones pendientes |
| 1 | T-010 (GS-57) Catálogo y precios | BE/FE | Completada técnicamente | `BE@b09cf26 + FE@20d10a4`: plantilla estricta, retiro versionado, doble confirmación y conservación histórica comprobados |
| 1 | T-011 (GS-6) API de solicitudes | BE | Completada técnicamente | S09 sintético; alcance institucional cubierto por el cierre confirmado de T-000 |
| 1 | T-012 (GS-7) Interfaz de solicitudes | FE | Completada técnicamente | Recorrido UI persistente y capturas aprobados |
| 1 | T-020 (GS-12/GS-13) Versionamiento | BE/FE | Completada técnicamente | Vn+1, reemplazo, historial, concurrencia, OpenAPI y UI Angular 20 aprobados |
| 2 | T-022 (GS-58) Correo local | BE | Completada | Outbox, plantillas, proveedor local, reintentos y recuperación aprobados |
| 2 | T-023 (GS-59) Motor documental | BE/FE | Completada técnicamente | PDF, plantillas, SHA-256, descarga y validación del alcance confirmados |
| 2 | T-028 (GS-60) Manual del cliente v1 | BE docs | Completada técnicamente | Fuente, generador, PDF v1 y revisión visual completados dentro del alcance confirmado |
| 2 | T-000 (GS-51) Insumos de negocio | BE/FE/Docs | Completada técnicamente | Las fuentes se integraron como especificación de catálogo, fórmulas y estructura de informe; Supabase, recorridos y validación institucional confirmados al día por el usuario |

## 3. Estado por tarea

Estados del plan (protocolo §12). "LISTA" = dependencias satisfechas.

| Tarea | Jira | Estado | Motivo |
|---|---|---|---|
| T-000 | GS-51 (sub. de GS-5) | COMPLETADA_TECNICAMENTE | Los PDF, XLS y XLSX se convirtieron en reglas estructuradas: catálogo, fórmulas, captura directa y plantilla de informe. La ruta, interfaz e importador de referencias fueron retirados; validación institucional confirmada por el usuario. |
| T-001a | GS-52 (sub. de GS-3) | COMPLETADA | Integrada en developer `d46009d`, evidencia `d19541d`; QA física de EQUIPO-02 aprobada y registrada en `e83f6e7`. |
| T-001b | GS-53 (sub. de GS-3) | COMPLETADA | Integrada en backend `developer` (`54b3ab3`), revisión independiente y verificación combinada: 12/12 pruebas |
| T-001c | GS-54 (sub. de GS-3) | COMPLETADA | Integrada en backend `developer`; revisión independiente y ejecución remota Calidad del backend 36822097709 correctas |
| T-004 | GS-55 (sub. de GS-3) | COMPLETADA | Integrada en backend `developer` (`766a74a`), revisión independiente y 30/30 pruebas correctas; privilegios operativos pendientes por entorno |
| T-002 | GS-2 | COMPLETADA_TECNICAMENTE | Brechas corregidas, CI publicado y evidencia real por cinco roles en `docs/evidencias/Sprint-1/`. |
| T-005 | GS-56 (sub. de GS-4) | COMPLETADA | Integrado en frontend `developer` (`dd878c3`), revisión independiente y ejecución remota Calidad frontend 36822209444 correctas |
| T-005b | GS-73 (sub. de GS-4) | CANCELADA | El usuario confirmó mantener Angular 20; migración de prueba revertida en `d25fa69` |
| T-006 | GS-72 (tarea de GS-1) | COMPLETADA | Flujo directo en `developer`; 8/8 pruebas de gobierno, 20/20 de planificación, CI `38748788205`/`38748788213`/`38748041632` y conciliación Jira idempotente aprobados. |
| T-007 | GS-75 (sub. de GS-3) | COMPLETADA | `BE@2179fbc`; roles, migraciones, permisos, ADMIN persistente, login y readiness en Supabase aprobados; QA independiente `39291529101` y gobierno `39291528739` verdes. |
| T-008 | GS-76 (sub. de GS-4) | COMPLETADA | `FE@d8acfac`; Angular 20, saneamiento UX, contenedor, 70/70 pruebas, recorrido Playwright y QA independiente `38910643835` aprobados. |
| T-003 | GS-4 | COMPLETADA_TECNICAMENTE | Restauración, guardas y menú por permisos; Angular 20 y recorrido por cinco roles aprobados. |
| T-010 | GS-57 (sub. de GS-9) | COMPLETADA_TECNICAMENTE | `BE@b09cf26 + FE@20d10a4`; plantilla de tres columnas, lector estricto, retiro lógico versionado, doble confirmación y conservación histórica comprobados. |
| T-011 | GS-6 | COMPLETADA_TECNICAMENTE | Contrato S09, PostgreSQL, concurrencia y recorrido persistente aprobados; datos oficiales cubiertos por el cierre de T-000. |
| T-012 | GS-7 | COMPLETADA_TECNICAMENTE | Angular 20, CI y E2E real con recarga, dos muestras y estado COMPLETA; aceptación institucional confirmada en T-000. |
| T-015 | GS-9 | COMPLETADA | Integrada en backend `developer` (`e606c4b`) tras revisión independiente; 26/26 pruebas correctas |
| T-013 | GS-8 | COMPLETADA | Backend `2356c2d`, CI verde, PostgreSQL y revisión independiente aprobados. |
| T-014 | GS-8 | COMPLETADA | Angular 20 `9e8a5cf`, 52/52 pruebas, CI y recorrido real aprobados. |
| T-016 | GS-10, GS-11 | COMPLETADA | R1 verificado sobre el par exacto, reporte y capturas publicadas, cero defectos críticos o altos. |
| T-020 | GS-12, GS-13 | COMPLETADA_TECNICAMENTE | `BE@c678e21` + `FE@fbaa720`; OpenAPI `BE@78eef26`; CI, QA y E2E aprobados. |
| T-022 | GS-58 (sub. de GS-14) | COMPLETADA | Código `0f78805`; CI `38765809034`/`38765809267`, 33/33 unitarias y 61/61 integraciones PostgreSQL aprobadas. La operación Brevo definitiva queda en T-051/T-056. |
| T-023 | GS-59 (sub. de GS-15) | COMPLETADA_TECNICAMENTE | `BE@c45f4f8` + `FE@8f700b2`; CI, PostgreSQL, Angular 20, PDF renderizado, hash e inmutabilidad aprobados. GS-59 Finalizada; validación institucional de X02 confirmada en T-000. |
| T-028 | GS-60 (sub. de GS-14) | COMPLETADA_TECNICAMENTE | `BE@fd64428`; manual v1, PDF de 6 páginas, capturas sanitizadas, hash, revisión visual y actualización institucional completados. |
| T-021 | GS-14, GS-15 | COMPLETADA_TECNICAMENTE | `BE@be66cdd` + `FE@ebe88a5`; activación, aislamiento, proceso, documento, decisiones, auditoría y notificación probados. |
| T-024 | GS-61 (sub. de GS-12) | COMPLETADA_TECNICAMENTE | `BE@ac042c2` + `FE@978fec5`; 37 unitarias, 71 integraciones, 98 frontend, CI y Playwright aprobados. |
| T-025 | GS-62 (sub. de GS-14) | COMPLETADA_TECNICAMENTE | `BE@be66cdd` + `FE@ebe88a5`; 37 unitarias, 70 integraciones, 96 frontend, CI y Playwright aprobados. |
| T-026 | GS-17, GS-18 | COMPLETADA_TECNICAMENTE | `BE@dacec82` + `FE@d9eb8db`; 39/72/99 pruebas y CI BE/FE aprobadas. |
| T-027 | GS-19, GS-20 | COMPLETADA_TECNICAMENTE | `BE@dacec82` + `FE@d9eb8db`; 39/72/99 pruebas, CI y Docker + Playwright hasta `Pagada`. |
| T-030 | GS-21, GS-22 | COMPLETADA_TECNICAMENTE | `BE@f6feb69`; creación atómica e idempotente de OT, 41/72 pruebas y QA remota aprobadas. |
| T-044 | GS-63 (sub. de GS-22) | COMPLETADA_TECNICAMENTE | `BE@7243172`; PDF OT automático, plantilla versionada, hash, permisos y revisión visual. Validación institucional de X03 confirmada en T-000. |
| T-031 | GS-24, GS-25 | COMPLETADA_TECNICAMENTE | `BE@e371519` + `FE@1d28fa0`; 42/73/104 pruebas, CI y Playwright real aprobados. |
| T-033 | GS-64 (sub. de GS-27) | COMPLETADA_TECNICAMENTE | `BE@bdc0602 + FE@6dc642d`; motor versionado, edición como nueva versión, prueba, activación y aceptación institucional de fórmulas confirmadas. |
| T-032 | GS-26, GS-27 | COMPLETADA_TECNICAMENTE | `BE@fb29e6a + FE@88cae30`; 57/77/114 pruebas, CI, PostgreSQL desde cero y Playwright aprobados. |
| T-034 | GS-28, GS-29 | COMPLETADA_TECNICAMENTE | Flujo colaborativo por orden con reserva exclusiva por análisis, liberación voluntaria, identificación del analista activo, control concurrente PostgreSQL y actualización periódica de la bandeja. La ampliación local 2026-11-12 quedó cubierta por 84 unitarias BE, 176 FE y contrato OpenAPI; sin commit ni despliegue por instrucción del usuario. |
| T-040 | GS-30, GS-31 | COMPLETADA_TECNICAMENTE | `BE@800a152 + FE@c6432d8`; 59/77/119 pruebas, CI y recorrido visual aprobados. |
| T-041 | GS-33, GS-34 | COMPLETADA_TECNICAMENTE / PENDIENTE_DESPLIEGUE | Consulta, filtros, detalle, CSV y guía de roles en `BE@bb84b28 + FE@067615c`; CI BE/FE aprobado, migración Supabase aplicada y entorno local saludable. |
| T-042 | GS-35, GS-36 | COMPLETADA_TECNICAMENTE | Snapshot versionado, vista previa sin membrete, envío con adjunto, corrección e historial implementados; migración Supabase y recorrido integrado confirmados. |
| T-056 | GS-65 (sub. de GS-43) | BLOQUEADA | Requiere acceso DNS, Zoho Mail, cuenta Brevo definitiva y autorización de corte. |
| T-045 | GS-37, GS-38 | PENDIENTE | R4 |
| T-050 | GS-39, GS-40, GS-41 | COMPLETADA_TECNICAMENTE | Firma y sello privados, autorización, PDF final inmutable, QR opaco, SHA-256, idempotencia, anulación/versionado y correo con adjunto implementados; migración Supabase, Brevo y recorrido integrado confirmados. |
| T-051 | GS-42, GS-43 | IMPLEMENTADA / PENDIENTE_MIGRACION_CORREO_CORPORATIVO | SMTP/TLS, adjuntos, allowlist y outbox implementados; T-056 completa cuenta, dominio y prueba de staging definitivos. |
| T-052 | GS-44, GS-45 | COMPLETADA_TECNICAMENTE | Portal aislado lista y descarga informes emitidos con verificación de hash; QR redirige al proceso con autenticación. Migración Supabase y recorrido integrado confirmados. |
| T-053 | GS-46 | PENDIENTE | R5 |
| T-054 | GS-48, GS-49 | EN_CURSO | Guías, alcance y evidencias publicados; faltan manuales definitivos, secciones Capstone y revisión final tras T-053. Jira conciliado el 2026-11-26. |
| T-055a | GS-66 (sub. de GS-50) | PENDIENTE | T-053 |
| T-055b | GS-67 (sub. de GS-50) | PENDIENTE | T-055a |
| T-055c | GS-68 (sub. de GS-50) | BLOQUEADA | D-21, D-22 |
| T-055d | GS-69 (sub. de GS-50) | PENDIENTE | T-055c |
| T-055e | GS-70 (sub. de GS-50) | PENDIENTE | T-055d |
| T-055f | GS-71 (sub. de GS-50) | BLOQUEADA | Autorización humana explícita |

## 4. Resultados por release

| Release | Par probado (BE@sha + FE@sha) | Pruebas ejecutadas | % aprobadas | Defectos (crít/alto/medio/bajo) | Corregidos y re-probados |
|---|---|---|---|---|---|
| R1 | `BE@2356c2d52498be190c23dc56407d7dd824d02cf1 + FE@9e8a5cf35b2cf70ca0e50c54232030bbdb4b087c` | 30 unitarias BE, 54 integraciones PostgreSQL, 52 FE, CI BE/FE y recorrido Playwright de cotización | 100 % en controles ejecutados | 0/0/4/0; cuatro observaciones técnicas no bloqueantes registradas | Recuperación de cotización tras recarga corregida y reprobada |
| R2 | `BE@dacec8265d3d3a9e7a849ca95713d68be203b942 + FE@d9eb8db744a8d3b34823a7ff9f51c4cee3023f5b` | 39 unitarias, 72 integraciones PostgreSQL, 99 FE; CI BE/FE y recorrido Docker + Playwright de activación, aprobación y pago | 100 % en controles ejecutados | 0/0/0/0 | Flujo comercial hasta confirmación administrativa del pago aprobado; evidencia T-027 publicada |
| R3 | `BE@9095a46d7d9c733413eff66fa54f58e23cb9a9f8 + FE@5206d7c070e2018951dacb5ef94cc49493e7c689` | 57 unitarias BE, 77 integraciones PostgreSQL, 115 FE; CI BE/FE y recorrido Docker + Playwright con dos analistas | 100 % en controles ejecutados | 0/0/2/1; todos corregidos | Precisión decimal, autor del guardado y estado legible corregidos y reprobados |
| R4 | — | — | — | — | — |
| R5 | — | — | — | — | — |

## 5. Sincronización de documentación

Trabajo local 2026-11-26: muestras por etapas y navegación de detalles, sin
commit/push ni cambios de Jira por instrucción del usuario. Implementación y
pruebas sin PostgreSQL aprobadas; **pendiente integración aislada con Docker y
revisión humana**. No es una nueva entrega publicada ni desplegada.
[Detalle](../evidencias/T-011/muestras-etapas-navegacion-local-20261126.md).

Conciliación Jira y correo (2026-11-26): **76 incidencias, 58 finalizadas,
8 en curso y 10 pendientes (76,3 %)**. Firma GS-41 y descarga GS-44/GS-45
cerradas con evidencia; épicas GS-32/GS-47 y documentación GS-48/GS-49 en curso.
GS-39/GS-40 conservan la prueba móvil; GS-42/GS-43, el correo corporativo en
staging. Quedan nueve informes, regresión/UAT final, GS-74, documentación
definitiva y configuración/migración a VPS. Dos destinatarios solicitados
habilitados en la allowlist SMTP local sin eliminar los anteriores ni publicar
datos personales. Panel `461` actualizado desde Jira y API reiniciada.
[Evidencia](../evidencias/T-006/correo-jira-panel-20261126.md).
Estado remoto: `PENDIENTE_DESPLIEGUE`.

Corrección de unidades del 4474 (2026-11-26): el informe en revisión `2026-00001`,
sus resultados, OT y doce variantes activas usan las unidades literales de las fotos:
`g/100g`, `mg/100g` y `mg/kg`. Valores y versiones retiradas conservados; HTTP 200
y doce filas del PDF comprobadas. [Evidencia](../evidencias/T-050/2026-11-26-unidades-4474.md).
No cambia código de aplicación; despliegue remoto `PENDIENTE_DESPLIEGUE`.

La corrección local de fórmulas contrastada con los formatos Excel (Fibra con tres pesadas, dependencias entre análisis y resultados intermedios de Proteína y Energía) se documenta en [TRAZABILIDAD_FORMULAS_EXCEL](../operaciones/TRAZABILIDAD_FORMULAS_EXCEL.md). Sus cambios aún están en el árbol de trabajo; la migración `MarcarResultadosIntermediosFormula` requiere comprobación en la base actual antes de considerar la entrega operativa. Por instrucción del usuario, estos cambios permanecen sin commit, push ni despliegue.

El catálogo rotula el campo comercial como **Nombre** y el módulo de fórmulas solicita **Nombre de la fórmula** al crear o versionar cualquier variante. El nombre se guarda por versión en `formula_version.nombre` (máximo 200 caracteres), se copia a `ot_analisis.descripcion_analisis` al crear la orden o cambiar de variante y alimenta la columna **PARÁMETROS** del informe; si una versión histórica no lo tiene, el informe conserva la descripción del análisis. La migración `20261123011421_AgregarNombreFormulaVersion` quedó aplicada en Supabase mediante el migrador seguro y el backfill de las doce variantes y sus órdenes se verificó en base de datos. El `500` de **Vista previa del formato** se originó en un snapshot con acentos codificados incorrectamente que QuestPDF rechazó por glifos ausentes; el snapshot de `2026-00001` se corrigió con SQL UTF-8. El endpoint autenticado devuelve `200`, el PDF resultante tiene tres páginas, muestra los doce parámetros y conserva el anexo al final con una sola firma y sello. Validación local y en CI: build backend sin advertencias, 98 pruebas unitarias y 133 integraciones PostgreSQL en el workflow [45113428462](https://github.com/JOURT1/Assaylab_Back/actions/runs/45113428462); build frontend, 225 pruebas, control de seguridad y auditoría de dependencias sin vulnerabilidades altas, con calidad frontend [45113470044](https://github.com/JOURT1/Assaylab_Front/actions/runs/45113470044) aprobada. [Evidencia](../evidencias/T-050/2026-11-23-nombres-formula-vista-previa.md). Publicado en `developer`; despliegue remoto `PENDIENTE_DESPLIEGUE` por ausencia de destino autorizado.

Contacto del 4474 y PDF vigentes (2026-12-08): el PDF del 4474 muestra el
correo y el teléfono indicados por el usuario y conserva los importes de la
referencia (total USD 213,90). Nueve expedientes se reemitieron como versión 2
con la plantilla V5 y sus PDF anteriores quedan reemplazados e intactos; 4722
sigue en borrador por el precio DetSA «por confirmar» y solo tiene una vista
previa privada. Se amplió la columna «Método» de la tabla comercial. 164 pruebas
unitarias BE, 61 seleccionadas BE y 370 FE aprobadas; OpenAPI regenerado; API
Release con readiness 200. Sin correos, commit, push ni despliegue.
**PENDIENTE_DESPLIEGUE**.
[Evidencia](../evidencias/T-023/2026-12-08-contacto-4474-y-pdf-vigentes.md).

| Destino | Commit de origen | Estado |
|---|---|---|
| `Assaylab_Front/docs/planificacion/` (rama `developer`) | Ver `MANIFIESTO_SINCRONIZACION.json` en el frontend | Sincronizar tras cada cambio de planificación; comprobar con `sincronizar_copia.py verificar` |
