# Estado del proyecto

> **Estado verificado el 2026-11-06.** Las secciones históricas de abajo conservan sus fechas y evidencias originales. La situación operativa actual se registra primero para evitar confundir software implementado con datos ya procesados. Comprobar siempre Jira, CI y `RESERVAS.json` remoto antes de cambiar un estado.

## Gobierno e infraestructura vigentes — 2026-11-06

Todo cambio ordinario se realiza y publica únicamente en `developer` de backend y frontend; `main` permanece intocable salvo promoción final autorizada. La nueva Definition of Done exige documentación, commit, push, CI y despliegue/verificación del mismo SHA cuando exista un destino autorizado. Como todavía no hay VPS/staging aprovisionado en los repositorios, el estado remoto correcto es `PENDIENTE_DESPLIEGUE`; ejecutar en `localhost`, publicar o aprobar CI no equivale a desplegar. Ver [`../operaciones/CICLO_CAMBIO_DESPLIEGUE.md`](../operaciones/CICLO_CAMBIO_DESPLIEGUE.md).

La operación actual usa Supabase únicamente como PostgreSQL administrado temporal y Brevo mediante el adaptador SMTP genérico. No usa Supabase Auth, Storage, Realtime ni Data API. El objetivo es migrar a PostgreSQL 17 nativo en VPS y cambiar a una cuenta Brevo definitiva después de crear el buzón corporativo en Zoho Mail y autenticar el dominio público `assaylabcenain.com.ec`. Antes de tocar DNS se debe confirmar acceso y titularidad. Detalle en [`../operaciones/ARQUITECTURA_OPERATIVA_ACTUAL.md`](../operaciones/ARQUITECTURA_OPERATIVA_ACTUAL.md).

## Consulta de auditoría y responsabilidades — 2026-11-10

T-041 implementa la consulta de la trazabilidad que ya capturaba T-004. La API expone consulta paginada, catálogo de filtros y exportación CSV; permite buscar por usuario, acción, entidad, proceso, fechas, tema, resultado, rol y correlación. La interfaz presenta resumen, 20 eventos por página y el estado anterior/posterior sin permitir editar el historial. El acceso real corresponde a ADMIN, DIRECCION_TECNICA y AUDITOR; este último conserva un perfil estrictamente de lectura.

El módulo Usuarios obtiene del backend una guía de responsabilidades y permisos efectivos para los seis roles. DIRECCION_TECNICA se mantiene porque representa la responsabilidad técnica institucional y es el único rol que autoriza el informe final y aplica firma/sello. ADMIN conserva administración, revisión y auditoría, pero ya no recibe `INFORME_AUTORIZAR` ni `INFORME_FIRMAR`.

Validación local: backend Release sin advertencias, 74 pruebas unitarias y 7 pruebas de la matriz de permisos; frontend build, control preventivo y 159/159 pruebas. La prueba HTTP PostgreSQL de acceso, filtros, detalle y CSV quedó compilada para CI. La migración `20261110144216_IndicesConsultaAuditoria` agrega índices y retira los dos claims obsoletos de ADMIN. No se aplicó con la conexión operativa: Supabase rechazó DDL con `42501`, como exige la separación de privilegios. Debe ejecutarse con la identidad migradora/administrativa introducida de forma oculta. Sin VPS/staging, el despliegue remoto continúa `PENDIENTE_DESPLIEGUE`.

## Variantes de cálculo por análisis — trabajo local del 2026-11-09

El módulo de fórmulas admite dos configuraciones por análisis: fórmula calculada con el asistente existente y valor fijo con valor/unidad, sin simulación. Un análisis puede conservar varias variantes activas. Solicitudes solo ofrece análisis que poseen al menos una configuración activa; en la orden de trabajo una variante única se resuelve automáticamente y varias variantes obligan a seleccionar una antes de capturar el resultado. El valor constante se completa sin campos de medición y conserva la versión elegida en el resultado histórico.

La migración `20261109233000_VariantesFormulaPorAnalisis` reemplaza la restricción de una sola fórmula activa por análisis y quedó aplicada en Supabase mediante el migrador seguro, sin mostrar ni conservar credenciales. El cambio local fue validado con build backend sin advertencias, 73 pruebas unitarias, 9 controles OpenAPI, build Angular, 155 pruebas frontend y readiness saludable. Por instrucción del usuario este bloque permanece sin commit, push ni despliegue hasta agrupar los siguientes cambios.

La revisión visual posterior separa variante e historial mediante `variante_id`: **Ver y editar** obliga a elegir la variante cuando existe más de una y el editor muestra únicamente sus versiones. Una nueva versión reemplaza solo la versión activa de su misma variante; las demás continúan disponibles. El selector de tipo recibió fondo claro, texto oscuro y contraste reforzado. La migración `AgruparHistorialPorVarianteFormula` quedó aplicada en Supabase, conserva las versiones históricas previas y agrupa la cadena original sin reescribir resultados ya registrados. Validación local: backend sin advertencias, 74 pruebas unitarias, 9 controles OpenAPI y 156 pruebas frontend.

La corrección posterior detectó un registro legado que compartía `variante_id` entre una fórmula calculada y un valor fijo. La migración `20261110030307_SepararHistorialesVariantesFormula` quedó aplicada en Supabase y separó cada tipo bajo su propia identidad; la comprobación posterior confirmó cero grupos mezclados. La API ahora rechaza crear una versión de tipo distinto dentro de una variante existente con `FORMULA_TIPO_VARIANTE_INMUTABLE`: para cambiar entre fórmula calculada y valor fijo se debe crear otra variante. El cierre local aprobó build backend sin advertencias, 74 pruebas unitarias, 9 controles OpenAPI y 151 pruebas frontend.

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
| T-006 | GS-72 (tarea de GS-1) | COMPLETADA | Flujo directo en `developer`; 8/8 pruebas de gobierno, 20/20 de planificación, CI `38748788205`/`38748788212`/`38748041632` y conciliación Jira idempotente aprobados. |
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
| T-034 | GS-28, GS-29 | COMPLETADA_TECNICAMENTE | `BE@9095a46 + FE@5206d7c`; 57/77/115 pruebas, CI, PostgreSQL desde cero y Playwright con dos analistas hasta 100 %. |
| T-040 | GS-30, GS-31 | COMPLETADA_TECNICAMENTE | `BE@800a152 + FE@c6432d8`; 59/77/119 pruebas, CI y recorrido visual aprobados. |
| T-041 | GS-33, GS-34 | IMPLEMENTADA_Y_VALIDADA_LOCALMENTE / PENDIENTE_MIGRACION_SUPABASE / PENDIENTE_DESPLIEGUE | Consulta, filtros, detalle, CSV y guía de roles en `BE@31ae0e4 + FE@b226cc0`; CI y migración administrativa pendientes. |
| T-042 | GS-35, GS-36 | COMPLETADA_TECNICAMENTE | Snapshot versionado, vista previa sin membrete, envío con adjunto, corrección e historial implementados; migración Supabase y recorrido integrado confirmados. |
| T-056 | GS-65 (sub. de GS-43) | BLOQUEADA | Requiere acceso DNS, Zoho Mail, cuenta Brevo definitiva y autorización de corte. |
| T-045 | GS-37, GS-38 | PENDIENTE | R4 |
| T-050 | GS-39, GS-40, GS-41 | COMPLETADA_TECNICAMENTE | Firma y sello privados, autorización, PDF final inmutable, QR opaco, SHA-256, idempotencia, anulación/versionado y correo con adjunto implementados; migración Supabase, Brevo y recorrido integrado confirmados. |
| T-051 | GS-42, GS-43 | IMPLEMENTADA / PENDIENTE_MIGRACION_CORREO_CORPORATIVO | SMTP/TLS, adjuntos, allowlist y outbox implementados; T-056 completa cuenta, dominio y prueba de staging definitivos. |
| T-052 | GS-44, GS-45 | COMPLETADA_TECNICAMENTE | Portal aislado lista y descarga informes emitidos con verificación de hash; QR redirige al proceso con autenticación. Migración Supabase y recorrido integrado confirmados. |
| T-053 | GS-46 | PENDIENTE | R5 |
| T-054 | GS-48, GS-49 | PENDIENTE | T-053 |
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

| Destino | Commit de origen | Estado |
|---|---|---|
| `Assaylab_Front/docs/planificacion/` (rama `developer`) | Ver `MANIFIESTO_SINCRONIZACION.json` en el frontend | Sincronizar tras cada cambio de planificación; comprobar con `sincronizar_copia.py verificar` |
