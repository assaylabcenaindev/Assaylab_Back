# Decisiones, contradicciones, bloqueos y riesgos

## Instrucción de publicación ratificada — 2026-12-31

El usuario confirma por chat que developer corresponde a staging y main a
producción. Autoriza corregir marca, primer acceso y auditoría, publicar primero
en developer de ambos repositorios, comprobar CI/staging y después promover main
con su CI/despliegue/verificación. No se crean ramas adicionales ni migraciones
sin cambio de esquema. Se recupera escritura con credencial del propietario,
guardada fuera de Git; no se debilitan controles ni se fuerza historia.

Fuente autoritativa: este archivo en `Assaylab_Back`, rama `developer`, `docs/planificacion/`.
Identificadores de fuentes: ver `INVENTARIO_FUENTES.md`.

Confirmación expresa del usuario por chat, 2026-12-17: ambos repositorios conservan únicamente `developer` (staging) y `main` (producción). Se retiran las ramas automáticas y PR de Dependabot, conservando referencias recuperables. Los límites de PR automáticos pasan a cero y las actualizaciones se incorporan directamente en developer, con CI y auditoría semanal de lectura. Los hooks pre-push rechazan publicar otras ramas. Las etiquetas de candidata son referencias de versión, no ramas. Esta confirmación ratifica D-35 y también se aplica a automatizaciones.

Estados de una decisión: `PENDIENTE` (requiere respuesta humana), `PROPUESTA` (el plan la adopta por defecto; puede objetarse), `APROBADA` (confirmada por una persona; registrar quién y cuándo), `DESCARTADA`.

Regla: un agente **no** cambia el estado de una decisión a `APROBADA` sin una confirmación humana explícita registrada (quién, fecha, medio).

## 1. Jerarquía de fuentes aplicada

1. Instrucciones explícitas del usuario — gobiernan flujo de trabajo, autorizaciones, VPS, PostgreSQL, Brevo/Zoho Mail y ramas; la instrucción más reciente sustituye una alternativa anterior cuando la contradice expresamente.
2. Requisitos documentados: S02 (flujo acordado con la empresa, más reciente y más detallado) > S07 (carta de auspicio, alcance firmado) > S03/S04 (anteproyecto) > S05/S06 (propuesta comercial, no aprobada como alcance del Capstone).
3. Jira `GS` (estado operativo; fechas y estimaciones **no se modifican**, por instrucción de S01).
4. Código (R-BE vacío, R-FE maquetas).
5. Propuestas técnicas de este plan (marcadas `PROPUESTA`).

Cuando S02 y S03 difieren en detalle funcional, prevalece S02 porque declara corregir lo anterior ("cambian varias cosas", S02 l.1), salvo que S02 contradiga la carta firmada S07.

## 2. Decisiones

### Resoluciones aprobadas el 2026-11-06

- D-38 APROBADA: cada cambio terminado actualiza documentación, se publica con commit y push en `developer`, espera sus controles CI y se despliega/verifica cuando exista un entorno autorizado. `main` no se toca en el trabajo ordinario. Sin VPS/staging autorizado, el estado correcto es `PENDIENTE_DESPLIEGUE`; local, push y CI no equivalen a despliegue.
- D-39 APROBADA: Brevo continúa como entrega SMTP transaccional mediante el adaptador genérico existente. El objetivo corporativo es alojar el buzón del dominio en Zoho Mail y migrar a una cuenta Brevo definitiva con dominio/remitente autenticados; no se implementa Amazon SES ni un servidor de buzones en la VPS.

### Resolución aprobada el 2026-10-11

- D-35 APROBADA: todo trabajo se realiza directamente en `developer`; no se crean ramas de tarea y `main` queda intocable hasta la promoción final. Un escritor por repositorio, backend y frontend en paralelo, QA independiente sobre el SHA exacto. D-34 queda sustituida: no existe rotación semanal ni dependencia respecto de otra persona. Las fechas, sprints y estimaciones de Jira permanecen intactas.

### Resoluciones aprobadas el 2026-10-15

- D-36 APROBADA: Supabase se utiliza temporalmente y únicamente como PostgreSQL de integración. No se adoptan Auth, Storage, Realtime, Data API ni funciones propietarias; el destino final es PostgreSQL 17 en la VPS.
- D-37 APROBADA: las cuentas son persistentes y migrables. No se regeneran contraseñas al iniciar ni se publican credenciales; el ADMIN inicial se aprovisiona una sola vez y los demás usuarios se invitan o administran desde el producto.

### Resoluciones aprobadas el 2026-09-30

El usuario aprobó expresamente el plan integral en esta fecha. Estas resoluciones prevalecen sobre alternativas históricas de la tabla:

- D-17 APROBADA: enlace de activación con vencimiento y un solo uso; no enviar contraseñas. Actualizar cuenta_portal y contratos en T-002/T-021/T-022; almacenar evidencia de activación, nunca secreto en logs.
- D-30 APROBADA: mantener Angular 20 como versión oficial del frontend por coherencia con la documentación académica. T-005b/GS-73 queda cancelada y la migración de prueba fue revertida.
- D-32 APROBADA: ejecutar desde EQUIPO-01 sin esperar a Jhoel; revisar por otro agente real y checkout limpio. EQUIPO-02 se verifica al incorporarse, no es condición de integración actual.
- D-33 APROBADA: prototipos versionados, datos sintéticos y correo local permiten desarrollo; formatos/fórmulas reales siguen pendientes de aceptación del laboratorio. No fabricar aprobación, firma ni métricas.
- D-24 RESUELTA en EQUIPO-01: SDK 10.0.401 disponible y probado. No se certifica instalación en EQUIPO-02.
- D-31 ampliada: prohibición de menciones/atribuciones de proveedores de IA en mensajes y metadatos nuevos; hooks rechazan, no reescriben. No nueva autorización para reescribir historial.

T-006/GS-72 y T-005b/GS-73 se crearon sin estimación; GS-73 queda cancelada sin alterar fechas ni estimaciones. D-18 se conserva. D-05 continúa bloqueando validación de negocio, no todo el desarrollo técnico. No editar el Word ni desplegar producción en esta fase.

| ID | Tema | Estado | Opciones y evidencia | Recomendación | Tareas afectadas / bloqueadas |
|---|---|---|---|---|---|
| D-01 | Rama de integración del frontend | **APROBADA** por el usuario el 2026-09-29 (respuesta en la sesión de planificación): opción B | S01 exige `developer` en ambos repos. R-FE solo tenía `develop` (README: integración/staging). A) Usar `develop`. B) Crear `developer` desde `develop`. | Se creó `developer` en el frontend desde `develop` (`0f2e00e`). `developer` es la rama de integración en **ambos** repos. `develop` queda en desuso: ningún agente integra en ella ni la elimina; su retiro lo decide una persona. El README del frontend se actualiza en T-005. | Todas las tareas FE. |
| D-02 | Estilo arquitectónico | APROBADA | S03 elige monolito modular y su C4 muestra SPA Angular 20 + API. S05/S06 proponen microservicios fuera del Capstone. | SPA Angular 20 + API REST monolítica modular ASP.NET Core .NET 10 con Clean Architecture y una sola base PostgreSQL. Sin API Gateway ni microservicios. | T-001…T-005 y todo el diseño. |
| D-03 | Correo | **APROBADA por el usuario el 2026-11-06; sustituye la selección histórica de SES** | El sistema ya posee outbox y SMTP genérico; el usuario confirmó Brevo y definió Zoho Mail para el buzón corporativo futuro. | Brevo entrega correo transaccional; Zoho Mail aloja el buzón del dominio. El cambio de cuenta se hace por secretos/configuración y no acopla casos de uso al proveedor. | T-022, T-051, T-056. |
| D-04 | Número de orden único | PENDIENTE (no bloquea: formato configurable) | S02 l.6: el mismo número de orden en registro de análisis, cotización y orden de trabajo. S03 RF-04: "mismo número o identificador". Prototipos S03 usan códigos distintos (`SOL-`, `COT-`, `OT-`, `ORD-`, `INF-`). S09 tiene "Número de oferta de servicios". | Asignar el número al crear la solicitud, correlativo anual sin huecos por transacción (`AAAA-NNNNN`), inmutable. Cotización = número + versión (`V1`, `V2`). OT e informe reutilizan el número. Formato parametrizable hasta confirmación. | T-011, T-013, T-020, T-030, T-050. |
| D-05 | Insumos de negocio de la empresa | **PARCIAL (bloqueo reducido)** | S14 aporta 10 informes PDF y una referencia XLSX de sodio; 10 registros XLS están cifrados. Siguen faltando precios/catálogo validados, cotización, OT y plantilla editable de informe con/sin encabezado. | Mantener originales fuera de Git; obtener clave o copias descifradas de XLS y solicitar X02/X03/X04 editables. Usar `docs/evidencias/T-000/README.md` como inventario sanitizado. | T-042/T-050 pueden avanzar como prototipo estructural; datos y emisión oficiales siguen bloqueados hasta aceptación. |
| D-06 | Impuestos, descuentos, vigencia y condiciones de la cotización | PENDIENTE | No definido en ninguna fuente. El prototipo muestra "vigencia comercial 15 días" sin respaldo documental. | Modelar líneas, subtotal, descuento opcional, impuesto parametrizable y vigencia parametrizable; confirmar valores con la empresa. | T-015, T-013. |
| D-07 | Angular SSR | PROPUESTA | R-FE usa SSR con Express. Las pantallas son autenticadas y `app.routes.server.ts` ya fuerza render en cliente en la mayoría. SSR agrega un proceso Node en producción. | Desactivar SSR y servir el build estático detrás de Nginx; conservar SSR solo si el usuario lo pide. | T-005, T-055a. |
| D-08 | Mecanismo de autenticación | PROPUESTA | S05: JWT, contraseñas cifradas. S03: ASP.NET Identity. R-FE: tokens en `localStorage`, `clientSecret` embebido. | ASP.NET Core Identity para usuarios y hash; token de acceso JWT corto en memoria; refresh token rotativo en cookie `HttpOnly; Secure; SameSite=Strict`; sin secretos en el SPA; bloqueo por intentos fallidos. | T-002, T-003. |
| D-09 | Datos del registro de pago | PROPUESTA | S02 y S07: solo "pagado sí/no". Prototipos: comprobante, banco, monto. | Obligatorios: estado Sí/No, fecha, usuario. Opcionales: referencia y observación. Sin montos bancarios obligatorios. | T-026. |
| D-10 | Acceso a Jira | **RESUELTA** 2026-09-29: sitio `https://udla-team-q2p0la5a.atlassian.net`, cuenta de Cristian Gomezcoello (correo institucional); cambios aplicados (`REGISTRO_CAMBIOS_JIRA.md`) | Falta URL del sitio Atlassian y correo de la cuenta dueña del token. | Proveer `JIRA_BASE_URL` y `JIRA_EMAIL`; guardar el token solo en variable de entorno `JIRA_API_TOKEN` en cada computadora. **Revocar el token que se pegó en el chat y en S01 y emitir uno nuevo**. | Aplicar `REGISTRO_CAMBIOS_JIRA.md`. |
| D-11 | "Documento de Tita" | **RESUELTA** 2026-09-29 por el usuario: es `Gomezcoello-Suárez.docx` (S03), ya leído completo | S01 lo menciona como fuente de tecnologías y versiones; no hay un archivo con ese nombre. | Indicar qué archivo es o entregarlo. Mientras tanto, tecnologías y versiones se toman de S03, S04 y R-FE. | ARQUITECTURA §2. |
| D-12 | Identidad de las computadoras | **RESUELTA** 2026-09-29 por el usuario: EQUIPO-01 = computadora de Cristian Gomezcoello; EQUIPO-02 = computadora del compañero (Jhoel Suárez) | S01 usa `EQUIPO-01` / `EQUIPO-02`. | Asignar: EQUIPO-01 = computadora de …, EQUIPO-02 = computadora de …; registrarlo en `PROTOCOLO_MULTIAGENTE.md` §2. | Reservas. |
| D-13 | Documentos desde datos e imágenes persistidas | **ACTUALIZADA POR EL USUARIO** 2026-12-09 | PDF de Solicitud, Cotización, OT e Informe se reconstruyen al consultarlos o adjuntarlos. | PostgreSQL conserva snapshot, plantilla versionada, origen y huellas; no se guardan nuevos bytes PDF generados. Fotos, logos, sellos y firmas sí persisten. Los originales históricos importados se conservan como fuente y las revisiones anteriores siguen verificándose. Respaldo/restauración pendiente en T-055d. | T-023, T-042, T-050, T-055d. |
| D-14 | Firma institucional y usuario autorizador | **ACTUALIZADA POR EL USUARIO** 2026-12-10 | Solo las firmas de Informe admiten colección seleccionable. El sello de Informe, los logos principales y las firmas/sellos de Solicitud y Cotización se reemplazan sin quedar vacíos. | Los usuarios con los permisos de autorización/firma seleccionan una firma disponible y utilizan el sello institucional vigente. Debe quedar al menos una firma. Reemplazar guarda la imagen nueva y retira la anterior de futuros usos en una operación; un fallo conserva la anterior. Se registra el usuario real que autoriza, independientemente de la imagen elegida. Retirar una imagen impide nuevas emisiones y no modifica las anteriores. | T-023, T-050. |
| D-15 | Vista previa | PROPUESTA | S02 l.14: solo por correo, sin encabezado ni logos, no en el portal. S03: revisión técnica de vista previa en el sistema. | Vista previa interna para revisión + envío por correo al cliente solo cuando lo solicite; se guarda copia interna y evidencia de envío; no se publica en el portal. | T-042. |
| D-16 | Rechazo definitivo | PENDIENTE | S02 l.5 y S03 RF-03: el proceso puede cerrarse. No se define reapertura. | Cierre definitivo sin reapertura; un nuevo requerimiento crea una nueva solicitud. Confirmar. | T-021. |
| D-17 | Activación del acceso del cliente | APROBADA por el usuario el 2026-09-30 | S02 l.5 proponía contraseña aleatoria por correo, con riesgo de exposición. | Enlace de activación con vencimiento y un solo uso; el cliente define su contraseña. Guardar hash del token y no registrar/enviar contraseñas. | T-002, T-021, T-022. |
| D-18 | Fechas y estimaciones de Jira | APROBADA por S01 | S01: "los tiempos tienes que dejarles tal y cual". | No modificar fechas de sprint, fechas de vencimiento ni estimaciones originales de GS-1…GS-50. Las subtareas nuevas se crean **sin estimación** para no alterar el total de 616 h. | Todo Jira. |
| D-19 | Retención de registros | PENDIENTE | ISO/IEC 17025 exige conservar registros según los procedimientos del laboratorio (S10: pirámide documental). No hay plazo en las fuentes. | Por defecto: no se elimina físicamente ningún registro ni documento emitido; plazo a definir por el laboratorio. | T-050, T-055d. |
| D-20 | Servicio de correo en la VPS | **APROBADA por el usuario el 2026-11-06** | El usuario definió Zoho Mail para el buzón y Brevo para envío transaccional. | No instalar servidor de correo ni buzones en la VPS. La VPS aloja SPA, API, PostgreSQL y documentos; correo permanece en proveedores administrados. | T-055*, T-056. |
| D-21 | Dominio y subdominios | **PARCIALMENTE RESUELTA el 2026-11-06** | El sitio público vigente es `assaylabcenain.com.ec` y el usuario indicó que el dominio ya pertenece al proyecto. Falta comprobar acceso DNS antes de cualquier cambio. | Usar el dominio corporativo solo después de validar control DNS. Propuesta: raíz o `app.` para producción, `staging.` para staging y `/api` bajo el mismo origen. | T-055c, T-056. |
| D-22 | Especificación de la VPS | PENDIENTE | Se requiere VPS, pero todavía no hay proveedor/plan, recursos ni acceso confirmados. | Proveer plan contratado; staging y producción aislados con servicios, bases, usuarios, directorios y secretos separados. Nginx + `systemd` + PostgreSQL 17 nativo; Docker no es requisito operativo. | T-055*. |
| D-23 | Motor de PDF y plantillas | **ACEPTADA PARA PROTOTIPO** 2026-10-15 (`ADR-0001`) | S02: formatos cambiables por admin; S03 RNF-06: cambios sin alterar históricos. | QuestPDF 2026.9.1 y configuración JSON versionada con campos administrables y validados. Se conserva la fuente congelada, plantilla versionada y SHA-256 para reconstruir el PDF exacto bajo demanda; el formato oficial se incorpora como una nueva versión (D-13 actualizada por el usuario el 2026-12-09). | T-023, T-042, T-050. |
| D-24 | SDK .NET 10 en ambas computadoras | ACCIÓN | La computadora de planificación solo tiene SDK 7.0.410 y 9.0.201. | Instalar SDK .NET 10 y fijarlo con `global.json` en T-001a. | T-001a. |
| D-25 | Funciones de la propuesta comercial no incluidas en el Capstone | PROPUESTA | S05/S06: análisis subcontratados, normas aplicables, estimación de tiempos, muestreo con GPS, aprobación formal de fórmulas, "hasta 10 tipos de informe". | Fuera del MVP salvo las que S02/S03/S07 recogen (fórmulas versionadas, formatos configurables). Registrar como trabajo futuro. | — |
| D-26 | Eventos de la campana de notificaciones | PROPUESTA | S02 l.8; S03 "Notificaciones y eventos". | Eventos mínimos: cotización enviada, aprobada, rechazada, recotización solicitada, pago confirmado, OT creada, OT tomada, análisis completado, informe listo para autorizar, informe emitido, error de envío de correo. | T-025. |
| D-27 | Visibilidad del analista | PROPUESTA | S02 l.23: analista solo ve órdenes de trabajo. | El analista ve datos de muestra y análisis de la OT; no ve precios, cotizaciones ni datos de facturación. | T-031, T-032. |
| D-28 | Alcance del auditor | PROPUESTA | S02 l.25: registro de cambios. S03: trazabilidad, documentos, bitácora. | Solo lectura sobre auditoría, estados y documentos emitidos; sin acciones operativas. | T-041. |
| D-29 | Muestras por solicitud | PROPUESTA | S09 describe una muestra por formato; S02 no lo limita. | Modelo 1..n muestras por solicitud; la interfaz inicia con una y permite agregar. Confirmar con la empresa. | T-011, T-012, T-030. |
| D-31 | Atribución de agentes de IA en Git | **APROBADA** por el usuario el 2026-09-29 | Los commits de planificación llevaban `Co-Authored-By: Claude` y GitHub mostraba "and claude". El usuario pidió que solo figuren JustinGomezcoello y JOURT1, desde ahora y para siempre en el proyecto. | Sin trailers de IA en commits ni PR (configuración `.claude/settings.json`, hook `.githooks/commit-msg`, regla en `AGENTS.md`). Excepción única autorizada al "sin force push": reescritura de mensajes de los commits de planificación del 2026-09-28/29 en `developer` de ambos repos, con `--force-with-lease`, contenido idéntico y respaldo local `backup/developer-antes-reescritura`. Hashes antiguos → nuevos (BE): `d0eabc2`→`746c5bb`, `26c280d`→`7e6f8f4`, `b315476`→`0e01d94`, `758ce98`→`f59c87c`, `6103341`→`5f0eab3`. | Todas. |
| D-30 | Versión del frontend | APROBADA por el usuario el 2026-09-30 | R-FE y S03/S05 fijan Angular 20; el usuario confirmó expresamente que debe mantenerse para conservar coherencia documental. | Mantener Angular 20 y sus dependencias compatibles. Se revierte la prueba de migración y se cancela T-005b/GS-73. Una actualización futura exige decisión humana y actualización documental previa. | T-005, T-055a. |
| D-34 | Rotación semanal y QA independiente | **SUSTITUIDA por D-35 el 2026-10-11** | La rotación fue una organización temporal y no debe convertirse en dependencia ni quedar como requisito operativo. | Se conserva la revisión independiente; se elimina la rotación semanal y toda espera respecto de otra persona. | Todas. |
| D-35 | Flujo Git directo en `developer` | **APROBADA por el usuario el 2026-10-11** | Ambos repositorios deben conservar solamente `main` y `developer`; `main` no se toca hasta la promoción final. | Implementar y publicar directamente en `developer`, sin ramas de tarea. Un escritor por repositorio; BE y FE pueden avanzar en paralelo. QA revisa el SHA exacto en checkout temporal o detached. Antes de cada push: actualizar, probar y comprobar que el remoto no avanzó. Nunca reescribir historia para corregir un fallo posterior. | Todas. |
| D-36 | Base compartida temporal | **APROBADA por el usuario el 2026-10-15** | El usuario creó un proyecto Supabase para avanzar antes de adquirir la VPS y pidió que la migración posterior sea directa. | Usar solo PostgreSQL estándar en el esquema `assaylab`; Session Pooler con TLS para integración; roles mínimos; respaldo lógico y restauración periódica en PostgreSQL 17. | T-007, T-055*. |
| D-37 | Identidades persistentes | **APROBADA por el usuario el 2026-10-15** | El usuario pidió las mismas cuentas en ambas computadoras y continuidad al migrar a la VPS. | Conservar ASP.NET Core Identity y hashes; aprovisionar ADMIN una vez; invitar usuarios con activación; deshabilitar en lugar de eliminar; no semillas repetitivas ni claves débiles. | T-002, T-007, T-021. |
| D-38 | Cierre de cambios | **APROBADA por el usuario el 2026-11-06** | El usuario pidió que cada cambio se documente, confirme, publique y despliegue, siempre en `developer`. | Aplicar `docs/operaciones/CICLO_CAMBIO_DESPLIEGUE.md`; no declarar despliegue sin destino y smoke test verificables. | Todas. |
| D-39 | Proveedores de correo corporativo | **APROBADA por el usuario el 2026-11-06** | Brevo está comprobado actualmente; el buzón corporativo se creará en Zoho Mail y después se migrará a otra cuenta Brevo. | Mantener SMTP genérico; rotar cuenta/clave por configuración; autenticar dominio, DKIM y DMARC; probar con lista permitida antes del corte. | T-051, T-056. |

## 3. Contradicciones registradas

| ID | Contradicción | Fuentes | Resolución |
|---|---|---|---|
| C-01 | Microservicios (propuesta comercial) vs monolito modular (anteproyecto) | S05, S06 vs S03 §2 | D-02. |
| C-02 | MVC/Razor (texto de S03) vs Angular SPA (C4 N2 de S03, prototipos de S03 tomados de R-FE, R-FE) | S03 texto vs S03 figuras, R-FE | D-02: Angular SPA + API. |
| C-03 | Brevo vs SMTP vs Amazon SES | S05, GS-43, S04, S01 y confirmación 2026-11-06 | D-03/D-39: SMTP genérico con Brevo; Zoho Mail para buzón corporativo; SES descartado. |
| C-04 | Hostinger vs VPS genérica vs OVH | S05, S03, S01 | OVH por S01. |
| C-05 | Números distintos por documento vs número de orden único | Prototipos S03 vs S02 l.6, S03 RF-04 | D-04. |
| C-06 | Fechas de sprint de S03 tabla 24 (p. ej. S1 21/09–30/10, S2 21/09–20/11) vs Jira (S1 21 sep–9 oct, S2 12–30 oct…) | S03 vs S11 | Prevalece Jira (D-18). S03 tabla 26 coincide aproximadamente con Jira. |
| C-07 | 14 meses (propuesta) vs 5 sprints sep 2026–ene 2027 (Capstone) | S05/S06 vs S03, S11 | Prevalece el plan Capstone. |
| C-08 | Registro público de usuarios (R-FE) vs cuentas de cliente creadas por el sistema | R-FE `register` vs S02 l.5 | Eliminar registro público (T-005). |
| C-09 | Campos del formulario de solicitud de R-FE (GPS, toma de muestra, costo, forma de pago, cierre) vs formato real S09 | R-FE vs S09 | Prevalece S09 + S02 (T-012). |
| C-10 | "Responsable técnico" (S03) vs "Doctora Vivian" con todos los permisos (S02) | S03 vs S02 | Rol `DIRECCION_TECNICA` con todos los permisos y auditoría completa; firma según D-14. |
| C-11 | Correo en Sprint 5 (GS-42/43) vs correos necesarios desde Sprint 2 (credenciales y cotización) | S11 vs S02 | T-022 implementó bandeja y proveedor; T-051/T-056 cierran operación Brevo definitiva y dominio corporativo. |
| C-12 | Manual guía requerido en el primer correo (Sprint 2) vs manuales en Sprint 5 (GS-49) | S02 l.5 vs S11 | Subtarea T-028 (versión 1 del manual del cliente) en Sprint 2. |
| C-13 | Auditoría consultable en Sprint 4 (GS-33) vs toda acción crítica auditada desde el inicio (RNF-02) | S11 vs S03 | Captura de auditoría en T-004 (Sprint 1); consulta en T-041 (Sprint 4). |
| C-14 | Rama `developer` (S01) vs `develop` (R-FE) | S01 vs R-FE | D-01 aprobada: `developer` en ambos repos. |

## 4. Bloqueos activos

| ID | Bloqueo | Qué impide | Quién lo resuelve |
|---|---|---|---|
| ~~B-01~~ | Acceso a Jira — **resuelto 2026-09-29** | — | — |
| B-02 | Insumos de negocio (D-05) | Datos reales de catálogo, fórmulas y plantillas; cierre de T-010, T-033, T-044, T-042, T-050 | Usuario con la empresa |
| ~~B-03~~ | Rama del frontend (D-01) — **resuelto 2026-09-29** | — | — |
| B-04 | Acceso VPS/DNS, Zoho Mail y cuenta Brevo definitiva (D-21, D-22, D-39) | T-055c…T-055f y T-056 | Usuario |

## 5. Defectos detectados en el código existente

| ID | Defecto | Ubicación | Severidad | Tarea |
|---|---|---|---|---|
| DEF-01 | Credenciales `admin`/`admin` embebidas que otorgan sesión de administrador sin servidor | `Assaylab_Front/src/app/core/services/auth.service.ts` (`isDemoAdminCredentials`, `loginAsDemoAdmin`) | Alta (seguridad) | T-003 |
| DEF-02 | `clientSecret` OAuth embebido en el SPA | `Assaylab_Front/src/environments/*.ts` | Media | T-005 |
| DEF-03 | Formulario de solicitud no corresponde al formato real | `Assaylab_Front/src/app/modules/solicitud` | Media | T-012 |
| DEF-04 | Números de solicitud/orden aleatorios generados en el cliente | `solicitud.component.ts` | Alta (trazabilidad) | T-011/T-012 |
| DEF-05 | Registro público de usuarios | `Assaylab_Front/src/app/modules/register` | Media | T-005 |
| DEF-06 | Prueba unitaria fallida `App should render title` | `Assaylab_Front/src/app/app.spec.ts` | Baja | T-005 |
| DEF-07 | Guardas sin autorización por rol | `Assaylab_Front/src/app/core/guards/auth.guard.ts` | Alta | T-003 |

## 6. Riesgos

| ID | Riesgo | Probabilidad / impacto | Mitigación |
|---|---|---|---|
| RK-01 | Las fuentes originales no están versionadas; la otra computadora puede no tenerlas | Media / Media | Hallazgos trazables en este repositorio; compartir la carpeta de documentos por un canal privado. No versionar documentos con datos personales. |
| RK-02 | Token de Atlassian expuesto en S01 y en el chat (el 2026-09-29 se usó para aplicar el plan leyéndolo del archivo local, sin copiarlo) | Alta / Alta | Revocarlo y emitir uno nuevo por persona; guardarlo solo en `JIRA_API_TOKEN`; borrarlo de `Nuevo promt claude jira.txt`. |
| RK-03 | Sprint 1 termina el 9 oct 2026 con backend vacío y sin SDK .NET 10 en la computadora de planificación | Alta / Alta | Empezar T-001a y T-005 en paralelo de inmediato. |
| RK-04 | Insumos de negocio tardíos | Alta / Alta | Modelo de catálogo y fórmulas genérico con datos de prueba; datos reales al llegar D-05. |
| RK-05 | Varios analistas editan la misma OT | Media / Alta | Concurrencia optimista por línea de resultado + auditoría por campo (T-032). |
| RK-06 | La compra de Zoho Mail, acceso DNS o activación/autenticación de la cuenta Brevo definitiva puede retrasar el corte | Media / Alta | Preparar registros, lista permitida, smoke test y reversión en T-056; no retirar la cuenta actual antes de verificar entrega. |
| RK-07 | Staging y producción en la misma VPS compiten por recursos | Media / Media | Límites de recursos por contenedor; staging apagable; monitoreo (T-055c). |
| RK-08 | Documentos emitidos regenerados no reproducen el mismo archivo | Media / Alta | Conservar el PDF exacto emitido con SHA-256 (T-050). |
| RK-09 | Dos agentes toman la misma tarea | Media / Media | Reservas por Git con push no forzado (`PROTOCOLO_MULTIAGENTE.md` §5). |


## Autorizacion operativa del 2026-12-11

El usuario autoriza el VPS OVH, dos ambientes Docker Compose, PostgreSQL propio en cada uno, `developer` como staging y `main` como produccion, con CI/CD automatico despues de las pruebas. Esta instruccion sustituye la preferencia previa de instalacion nativa en ese servidor. No autoriza copiar datos operativos de Supabase ni promover implicitamente la rama inicial `main`. Se conservan los pendientes de DNS corporativo, SMTP y respaldo externo. El estado y la operacion se documentan en [VPS_OVH_CICD.md](../operaciones/VPS_OVH_CICD.md).

## Autorizacion expresa de primera produccion — 2026-12-17

El usuario solicita en esta conversacion promover todo el frontend y backend de la rama de desarrollo a `main`, incluidas migraciones y plantillas, y activar el ambiente de produccion de la VPS con su propia base. Confirma ademas que produccion debe tener CI/CD. Esta autorizacion escrita habilita T-055f y sustituye el aplazamiento de la primera promocion registrado el 2026-12-11; no solicita copiar cuentas ni datos de prueba de staging.

Candidata funcional comprobada en staging: BE@807afb09088ac8a86d20cec2d0e1e69ea2354487 + FE@4c5c7b3075a1977ff24fac5e1e61e596bcdf6601. Los commits posteriores de esta promocion solo registran autorizacion, operacion, evidencia y coordinacion; no cambian el codigo funcional de esa candidata. La promocion adelanta `main` por fast-forward en ambos repositorios, conservando la historia publicada. Cada SHA promovido debe superar el workflow de calidad de `main` antes de que su job de produccion reciba la llave restringida.

Produccion inicializa su esquema con las migraciones, los roles del sistema, cuatro plantillas institucionales y una cuenta administradora configurada en secretos. Semillas de catalogo/formulas de desarrollo permanecen deshabilitadas. No se importa el PostgreSQL de staging ni Supabase; JWT, certificados, claves de base, volumenes y redes son propios. Dominio corporativo, SMTP real y copia externa diaria permanente conservan sus pendientes hasta disponer de su configuracion y verificarlos.
