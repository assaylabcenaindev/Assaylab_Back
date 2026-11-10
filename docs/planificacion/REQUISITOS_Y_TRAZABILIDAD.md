# Requisitos y trazabilidad

Cadena de trazabilidad: **Fuente → requisito → tarea del plan / clave Jira → implementación → prueba → evidencia**.

- Fuentes (`S01`…`S13`, `R-BE`, `R-FE`, `J`): `INVENTARIO_FUENTES.md`.
- Tareas (`T-xxx`) y su clave Jira: `TASKS.md`.
- Pruebas (`PR-xxx`): `PLAN_PRUEBAS.md`.
- Estado al 2026-09-29 UTC: **ningún requisito está implementado**. Las columnas "Implementación" y "Evidencia" se completan al cerrar cada tarea (ruta de código + commit; enlace a reporte de prueba).
- Abreviaturas de ubicación: `l.` línea de un TXT, `RF-xx`/`RNF-xx`/`Tabla n`/`§` sección de S03, `p.` página de un PDF, `diap.` diapositiva.

## 1. Actores y roles

| Rol (código) | Descripción | Permisos base | Fuente |
|---|---|---|---|
| `ADMIN` | Administrador del sistema | Administración integral y consulta de auditoría; no autoriza, firma ni sella el informe final | S02 l.21; S03 §2 C4; D-14 |
| `SECRETARIA` | Secretaria / recepción / personal administrativo | Todo, excepto cambiar formatos, fórmulas y aplicar firmas | S02 l.22; S03 C4 |
| `ANALISTA` | Analista de laboratorio | Solo órdenes de trabajo, bandejas y resultados | S02 l.23; S03 RF-05 |
| `DIRECCION_TECNICA` | Dra. Vivien Hernández (responsable técnico / gerente) | Todos los permisos y acceso a todos los apartados; **todas sus acciones se auditan**; firma de informes (D-14) | S02 l.14, l.24; S03 C4 "Responsable técnico" |
| `AUDITOR` | Auditor | Solo lectura del registro de cambios y trazabilidad (D-28) | S02 l.25; S03 RF-07 |
| `CLIENTE` | Cliente externo | Portal propio: sus cotizaciones, decisiones, estado e informes | S02 l.5, l.17; S03 RF-03 |
| Sistema de correo | Actor externo | Envío de activación, cotizaciones, vistas previas e informes | S03 C4; S01 §15; D-17 |

## 2. Flujo de negocio objetivo (resumen verificable de S02)

1. El cliente contacta a la empresa y llena el formato de la empresa (S09). El proceso entra al sistema solo cuando se tiene la información (S02 l.3).
2. La secretaria registra la **solicitud de análisis** con los datos del formato, elige el caso de estudio y marca los análisis a realizar (S02 l.5).
3. Si faltan datos, la solicitud queda editable/pendiente; completa → se genera la **cotización** con ítems y costos (S02 l.5).
4. Al emitir la primera cotización se crea una cuenta inactiva y se envían un enlace de activación de un solo uso, el manual y la cotización. D-17 sustituye la contraseña por correo descrita en S02 l.5.
5. El cliente aprueba, rechaza definitivamente o pide recotización con comentario (S02 l.5).
6. La empresa busca el proceso en **Procesos** (nombre, cédula/RUC, número de orden), reedita y reenvía la cotización sin contraseña ni token de activación (S02 l.6; D-17). Una **campana** notifica los eventos (S02 l.8).
7. Aprobada la cotización, la secretaria gestiona el pago fuera del sistema y marca **"ya pagó" Sí/No**; con Sí se crea la **orden de trabajo** (S02 l.10).
8. Los analistas trabajan desde la **bandeja general** (todas las OT por hacer) y su **bandeja personal**; una OT puede ser editada por varios analistas y permanece en la general hasta completarse (S02 l.12).
9. Opcionalmente se envía al cliente una **vista previa** sin encabezado ni logos, solo por correo (S02 l.14).
10. La Dra. Vivien aplica la **firma** (imagen de firma física) y se genera un **QR** que redirige al portal; el informe final se envía por correo y queda en el portal (S02 l.14).

## 3. Requisitos

### 3.1 Acceso y roles (ACC)

| ID | Requisito | Fuentes |
|---|---|---|
| REQ-ACC-01 | Todo usuario (interno o cliente) debe autenticarse para acceder; 100 % de accesos autenticados. | S03 RNF-01; S05 p.11 |
| REQ-ACC-02 | Existen los roles de §1 con los permisos indicados. | S02 l.20-25; S03 §2 |
| REQ-ACC-03 | El backend autoriza cada operación crítica por permiso; pruebas de acceso no autorizado no pueden modificar solicitudes, cotizaciones, órdenes, resultados, informes, fórmulas ni precios. | S03 RNF-01 |
| REQ-ACC-04 | Los usuarios no se eliminan físicamente; se deshabilitan para conservar trazabilidad. | S03 §4.1.4.1 (Fig. 11) |
| REQ-ACC-05 | Recuperación y cambio de contraseña. | S03 Fig. 8; S02 l.5 |
| REQ-ACC-06 | Vista inicial y menú según rol. | S03 §4.1.4.1 (Fig. 10) |
| REQ-ACC-07 | Un cliente solo accede a sus propios procesos y documentos. | S03 RF-03 |

### 3.2 Solicitud de análisis (SOL)

| ID | Requisito | Fuentes |
|---|---|---|
| REQ-SOL-01 | Registrar la solicitud con los datos del formato real: datos para facturación (empresa/razón social, dirección, RUC/CI, teléfono, celular, correo de facturación electrónica); datos para el informe (empresa, dirección, destinatario, RUC/CI, teléfono, correo de envío del informe); información de la muestra (nombre, marca, lote, cantidad enviada, fecha de elaboración, fecha de vencimiento, conservación ambiente/refrigeración/congelación, número de oferta de servicios); datos condicionales de notificación sanitaria/estabilidad/información nutricional (tipo de empaque, tamaños de presentación, tiempo de vida útil, tamaño de porción); datos condicionales de superficies (descripción, tipo viva/inerte, dimensión del área, diluciones); validaciones de desinfectantes (tiempos de acción); observaciones; análisis requeridos fisicoquímicos y microbiológicos; forma de entrega de informes (físico, digital, físico y digital); entregado por, recibido por, fecha de recepción, fecha de envío. | S09 p.1-4; S02 l.5; S03 RF-01 |
| REQ-SOL-02 | La secretaria selecciona un caso de estudio y el sistema muestra los análisis/fórmulas asociados para marcar los que se realizarán. | S02 l.5 |
| REQ-SOL-03 | Hay campos de estudio sin fórmula: el valor ingresado va directamente al informe. | S02 l.5 |
| REQ-SOL-04 | Validar información mínima; la solicitud incompleta queda pendiente y editable y no avanza a cotización. | S02 l.5; S03 RF-01 |
| REQ-SOL-05 | Identificador único y número de orden que se conserva en solicitud, cotización y orden de trabajo (D-04). | S02 l.6; S03 RF-01, RF-04 |
| REQ-SOL-06 | Toda modificación de la solicitud queda registrada con historial. | S03 RF-01 |

### 3.3 Cotización (COT)

| ID | Requisito | Fuentes |
|---|---|---|
| REQ-COT-01 | Generar la cotización desde una solicitud completa, agregando ítems con costos según el formato de la empresa. | S02 l.5; S03 RF-02 |
| REQ-COT-02 | Los precios provienen de valores vigentes configurados por usuarios autorizados; cambiarlos no altera cotizaciones emitidas. | S03 RF-02, RNF-06; S02 l.5 |
| REQ-COT-03 | Cálculo de subtotales y total (impuestos/descuentos según D-06). | S03 GS-9 |
| REQ-COT-04 | La recotización crea una nueva versión; las versiones anteriores se conservan sin cambios. | S03 RF-02, §4.1.4.3 |
| REQ-COT-05 | Documento de cotización según el formato de la empresa (X02). | S02 l.28-32 |
| REQ-COT-06 | Estados: borrador, enviada, aprobada, rechazada, en recotización, reemplazada. | S03 RF-02 |
| REQ-COT-07 | Desde "Procesos" se puede editar y reenviar la cotización; el reenvío incluye cotización y manual guía, sin contraseña ni token de activación. | S02 l.6; D-17 |

### 3.4 Portal del cliente (POR)

| ID | Requisito | Fuentes |
|---|---|---|
| REQ-POR-01 | Al emitir la primera cotización se crea la cuenta inactiva del cliente con usuario = correo; el cliente define su contraseña mediante activación de un solo uso con vencimiento. | S02 l.5; D-17 aprobada |
| REQ-POR-02 | Correo inicial con enlace de activación, manual y cotización. Nunca se genera ni envía una contraseña; emisiones posteriores no incluyen activación salvo reenvío explícito, vigente y auditado. | S02 l.5-6 sustituida por D-17 |
| REQ-POR-03 | El cliente aprueba o rechaza; el rechazo es definitivo o con recotización; la recotización exige describir lo que falta. | S02 l.5; S03 RF-03 |
| REQ-POR-04 | Cada decisión queda registrada (usuario, fecha) y genera notificación interna. | S03 RF-03; S02 l.8 |
| REQ-POR-05 | El portal muestra la trazabilidad del proceso, las cotizaciones y los informes finales. | S02 l.17; S03 §4.1.4.3 |
| REQ-POR-06 | Descarga segura del informe final. | S03 GS-44, GS-45 |
| REQ-POR-07 | El QR del informe final redirige al portal del cliente para ver el proceso completo. | S02 l.14 |

### 3.5 Procesos y notificaciones (PRO, NOT)

| ID | Requisito | Fuentes |
|---|---|---|
| REQ-PRO-01 | Sección "Procesos": búsqueda por nombre, cédula/RUC y número de orden; muestra avance y estado de la cotización. | S02 l.6; S03 §2 |
| REQ-NOT-01 | Campana de notificaciones internas con los eventos de D-26. | S02 l.8; S03 §2 |
| REQ-NOT-02 | Cada envío de correo registra estado y evidencia; ante error se identifica el problema y se puede reintentar. | S03 RNF-08; S03 §4.1.4.7 |

### 3.6 Pago (PAG)

| ID | Requisito | Fuentes |
|---|---|---|
| REQ-PAG-01 | Registro administrativo "ya pagó" Sí/No (D-09). | S02 l.10; S07 p.1; S03 §2 |
| REQ-PAG-02 | Con pago = Sí se crea la orden de trabajo. | S02 l.10 |

### 3.7 Órdenes de trabajo y bandejas (OT)

| ID | Requisito | Fuentes |
|---|---|---|
| REQ-OT-01 | No se genera una OT sin cotización aprobada y pago confirmado; la OT conserva el número de orden y contiene análisis, datos de muestra, observaciones y estado inicial. | S03 RF-04; S02 l.6 |
| REQ-OT-02 | Bandeja general visible para todos los analistas con todas las OT por hacer y su avance parcial consistente. | S02 l.12 |
| REQ-OT-03 | Al abrir una OT se pregunta si agregarla a la bandeja personal; con Sí pasa a la bandeja personal sin salir de la general. | S02 l.12 |
| REQ-OT-04 | Una OT puede ser editada por uno o varios analistas; otro analista puede tomarla desde la general. | S02 l.12; S03 RF-05 |
| REQ-OT-05 | La OT permanece en la general hasta completar todos los estudios y enviarse a la fase de informe. | S02 l.12; S03 RF-04 |
| REQ-OT-06 | La bandeja personal muestra OT editables y OT completadas/enviadas. | S02 l.12 |
| REQ-OT-07 | Documento de orden de trabajo según formato de la empresa (X03). | S02 l.28-32 |

### 3.8 Resultados (RES)

| ID | Requisito | Fuentes |
|---|---|---|
| REQ-RES-01 | Registrar resultados por análisis y guardar avances. | S03 RF-05 |
| REQ-RES-02 | Aplicar fórmulas configuradas; campos sin fórmula se registran como texto/valor directo. | S02 l.5; S03 §4.1.4.5 |
| REQ-RES-03 | Se registra qué usuario editó y guardó cada dato (valor anterior y nuevo). | S02 l.12; S03 RF-05 |
| REQ-RES-04 | Correcciones con motivo e historial. | S03 §4.1.4.5 |
| REQ-RES-05 | No se envía a informe si existen análisis pendientes. | S03 RF-05, RF-06 |
| REQ-RES-06 | Fórmulas versionadas; cambiar una fórmula no altera resultados ni informes previos. | S03 RNF-06; S05 p.8; S06 p.6 |

### 3.9 Informes (INF)

| ID | Requisito | Fuentes |
|---|---|---|
| REQ-INF-01 | Vista previa sin encabezado ni logos, enviada solo por correo cuando el cliente la pide; no se publica en el portal (D-15). | S02 l.14 |
| REQ-INF-02 | Revisión técnica, solicitud de correcciones y autorización del informe final. | S03 RF-06 |
| REQ-INF-03 | Informe final con encabezado, imagen de la firma física de la Dra. Vivien y QR generado automáticamente que redirige al portal. | S02 l.14; S07 p.1; S03 RF-06 |
| REQ-INF-04 | El informe final se envía por correo y queda disponible en el portal. | S02 l.14 |
| REQ-INF-05 | El informe final se genera solo con todos los análisis completos; la firma solo la aplican usuarios autorizados (D-14). | S03 RF-06 |
| REQ-INF-06 | Documentos emitidos inmutables: cambios posteriores en precios, clientes, resultados o plantillas no los alteran; corrección = anulación + nueva versión trazable. | S01 §13; S03 RNF-06 |

### 3.10 Administración y auditoría (ADM, AUD)

| ID | Requisito | Fuentes |
|---|---|---|
| REQ-ADM-01 | Gestionar usuarios, roles y permisos. | S03 RF-07 |
| REQ-ADM-02 | Cambiar precios y formatos con versionamiento. | S02 l.5; S03 RF-07 |
| REQ-ADM-03 | Gestionar catálogos (casos de estudio, análisis, métodos, unidades) y fórmulas. | S03 RF-07 |
| REQ-ADM-04 | Gestionar la imagen de firma de su titular. | S02 l.14; S07 |
| REQ-AUD-01 | Registrar usuario, fecha, hora, acción, elemento afectado y resultado en el 100 % de las acciones críticas. | S03 RNF-02 |
| REQ-AUD-02 | Auditoría consultable por usuarios autorizados; el auditor no altera información operativa. | S03 RF-07 |
| REQ-AUD-03 | Las acciones de la Dirección Técnica siempre se auditan. | S02 l.24 |
| REQ-AUD-04 | Los registros de auditoría no se pierden ni se modifican. | S03 RNF-02 |

### 3.11 No funcionales y operación (RNF, OPS)

| ID | Requisito | Fuentes |
|---|---|---|
| REQ-RNF-03 | Al menos 80 % de usuarios de prueba completan los flujos principales sin errores críticos. | S03 RNF-03 |
| REQ-RNF-04 | Sin pérdida de datos guardados ante cierre de sesión o cambio de usuario. | S03 RNF-04 |
| REQ-RNF-05 | Operaciones frecuentes en 3–5 s en condiciones normales. | S03 RNF-05 |
| REQ-RNF-07 | Chrome, Edge y Firefox; escritorio y móvil; Windows y Android/iOS; sin instalación local. | S03 RNF-07 |
| REQ-OPS-01 | Respaldos: lógico diario, físico semanal, snapshot semanal, verificación mensual de restauración. | S05 p.11; S03 Tabla 29 |
| REQ-OPS-02 | Staging y producción separados (bases, usuarios, credenciales, volúmenes). | S01 §14; S03 §5.7 |
| REQ-OPS-03 | Integración continua: compilación y pruebas en GitHub Actions. | S03 §5.6 |
| REQ-OPS-04 | HTTPS obligatorio y CORS restringido a dominios autorizados. | S05 p.11 |
| REQ-OPS-05 | Despliegue reproducible en VPS Linux con Nginx, servicios sin privilegios, PostgreSQL 17 nativo, secretos por entorno, salud y reversión; Docker no es requisito operativo. | Instrucción del usuario 2026-11-06; D-38 |
| REQ-OPS-06 | Correo transaccional por SMTP/Brevo con dominio/remitente autenticados, DKIM y DMARC; buzón corporativo en Zoho Mail. | Instrucción del usuario 2026-11-06; D-03, D-39 |
| REQ-OPS-07 | Cada cambio actualiza documentación, se publica en `developer`, espera CI y se despliega/verifica cuando exista un destino autorizado; sin destino queda `PENDIENTE_DESPLIEGUE`. | Instrucción del usuario 2026-11-06; D-38 |

### 3.12 Exclusiones (no se implementan)

Fuente: S03 §4.1.3 y §4.2; S07.
App móvil nativa; facturación electrónica/SRI; pasarela de pagos; captura desde equipos; contabilidad, inventario, compras, mantenimiento de equipos; reemplazo del criterio técnico; otorgamiento de acreditación; migración histórica; firma electrónica certificada; totalidad de análisis del laboratorio (solo los priorizados con los 10 informes de referencia); IA; integraciones distintas al correo; multiempresa/multisucursal. Funciones de la propuesta comercial S05/S06 no recogidas en S02/S03/S07 (D-25).

## 4. Matriz de trazabilidad

| Requisito | Tarea(s) del plan | Jira | Implementación | Prueba(s) | Evidencia |
|---|---|---|---|---|---|
| REQ-ACC-01 | T-002, T-003 | GS-2, GS-3, GS-4 | — | PR-ACC-01 | — |
| REQ-ACC-02 | T-002, T-003 | GS-2, GS-4 | — | PR-ACC-02 | — |
| REQ-ACC-03 | T-002 (+ cada tarea de API) | GS-2 | — | PR-ACC-03 (matriz rol × endpoint) | — |
| REQ-ACC-04 | T-002 | GS-2 | — | PR-ACC-04 | — |
| REQ-ACC-05 | T-002, T-003, T-021 | GS-2, GS-4, GS-14 | — | PR-ACC-05 | — |
| REQ-ACC-06 | T-003 | GS-4 | — | PR-ACC-06 | — |
| REQ-ACC-07 | T-021, T-052 | GS-14, GS-45 | — | PR-POR-05 | — |
| REQ-SOL-01 | T-011, T-012 | GS-6, GS-7 | `BE@efdaa16`, `FE@f722512`; contrato S09, migración e interfaz por secciones | PR-SOL-01: persistencia, recarga y comparación E2E | `docs/evidencias/T-011`, `docs/evidencias/T-012` |
| REQ-SOL-02 | T-010, T-012 | GS-9 (subtarea), GS-7 | Caso y análisis asociados, agrupados en Angular 20 | PR-SOL-02: selección, guardado y recarga E2E | `docs/evidencias/T-012/capturas/evidencia-analisis-limpia.png` |
| REQ-SOL-03 | T-010, T-032, T-042 | GS-9, GS-27, GS-36 | — | PR-RES-03 | — |
| REQ-SOL-04 | T-011, T-012 | GS-6, GS-7 | Validación de mínimos y estados INCOMPLETA/COMPLETA | PR-SOL-03: guardar, validar, editar y revalidar | `docs/evidencias/T-012/cierre-tecnico-20261011.md` |
| REQ-SOL-05 | T-011 | GS-6 | Numeración atómica PostgreSQL y UUID estables | PR-SOL-04: 50 altas concurrentes y recorrido `2026-00001` | `docs/evidencias/T-011/cierre-tecnico-20261011.md` |
| REQ-SOL-06 | T-004, T-011 | GS-3 (subtarea), GS-6 | Auditoría transversal y control optimista por versión/ETag | PR-AUD-01 y pruebas HTTP de concurrencia | `docs/evidencias/T-004`, `docs/evidencias/T-011` |
| REQ-COT-01 | T-013, T-014 | GS-8, GS-9 | — | PR-COT-01 | — |
| REQ-COT-02 | T-010, T-013 | GS-9 | — | PR-COT-02 | — |
| REQ-COT-03 | T-015 | GS-9 | — | PR-COT-03 | — |
| REQ-COT-04 | T-020 | GS-12, GS-13 | — | PR-COT-04 | — |
| REQ-COT-05 | T-023 | GS-15 (subtarea) | PDF prototipo inmutable, versionado y asociado a la cotización | Integración de emisión, versión de plantilla, SHA-256, alteración y descarga | `docs/evidencias/T-023/cierre-tecnico-20261015.md`; PR-DOC-01 oficial pendiente |
| REQ-COT-06 | T-013, T-020 | GS-8, GS-13 | — | PR-COT-05 | — |
| REQ-COT-07 | T-020, T-024 | GS-12 | — | PR-COT-06 | — |
| REQ-POR-01 | T-021 | GS-14, GS-15 | — | PR-POR-01 | — |
| REQ-POR-02 | T-021, T-022, T-028 | GS-14 | Manual v1 de prototipo generado y revisado; correo/portal aún pendientes | Revisión de contenido, render, hash y ausencia de datos sensibles; adjunto se prueba en T-021 | `docs/evidencias/T-028/README.md` |
| REQ-POR-03 | T-021 | GS-14, GS-15 | — | PR-POR-03 | — |
| REQ-POR-04 | T-021, T-025 | GS-14 | Decisión auditada y notificación persistente a destinatarios internos en `BE@be66cdd` + `FE@ebe88a5` | 70 integraciones PostgreSQL, 96 pruebas frontend y recorrido Playwright de la campana | `docs/evidencias/T-021/README.md`; `docs/evidencias/T-025/README.md` |
| REQ-POR-05 | T-021, T-052 | GS-15, GS-45 | — | PR-POR-05 | — |
| REQ-POR-06 | T-052 | GS-44, GS-45 | — | PR-POR-06 | — |
| REQ-POR-07 | T-050, T-052 | GS-40, GS-45 | — | PR-INF-03 | — |
| REQ-PRO-01 | T-024 | GS-12 (subtarea) | Consulta paginada por nombre, identificación y orden; estado y última cotización; reenvío idempotente y recotización | 37 unitarias, 71 integraciones PostgreSQL, 98 frontend, CI BE/FE y recorrido Playwright | `docs/evidencias/T-024/README.md` |
| REQ-NOT-01 | T-025 | GS-14 (subtarea) | Campana Angular 20, contador, consulta de 50 elementos, lectura individual idempotente y eventos comerciales disponibles | 37 unitarias, 70 integraciones, 96 frontend, CI BE/FE y recorrido Playwright | `docs/evidencias/T-025/README.md` |
| REQ-NOT-02 | T-022, T-051 | GS-14 (subtarea), GS-43 | — | PR-MAIL-02 | — |
| REQ-PAG-01 | T-026 | GS-17, GS-18 | Registro Sí/No, fecha, usuario, referencia/observación opcionales, permiso, auditoría e idempotencia | 39 unitarias, 72 integraciones PostgreSQL y 99 frontend; CI BE/FE aprobado | `docs/evidencias/T-026/README.md` |
| R2-MVP-02 | T-027 | GS-19, GS-20 | Regresión del flujo comercial desde solicitud/cotización hasta aprobación y pago, con recotización/V2 cubierta automáticamente | 39 unitarias, 72 integraciones PostgreSQL, 99 frontend, CI y Docker + Playwright | `docs/evidencias/T-027/README.md` |
| REQ-PAG-02 | T-030 | GS-21, GS-22 | Pago Sí crea la OT en la misma transacción PostgreSQL y bloquea rectificación posterior | PR-OT-01 aprobada; 72/72 integraciones | `docs/evidencias/T-030/README.md` |
| REQ-OT-01 | T-030 | GS-21, GS-22 | OT única por solicitud, mismo número, estado Pendiente y detalle congelado por muestra/análisis | PR-OT-01 y PR-OT-02 aprobadas; QA `39175053398` | `docs/evidencias/T-030/README.md` |
| REQ-OT-02 | T-031 | GS-24, GS-25 | Bandeja general de OT no enviadas a informe con estado, prioridad, muestras y avance | PR-OT-03 aprobada; 73 integraciones y recorrido real | `docs/evidencias/T-031/README.md` |
| REQ-OT-03 | T-031 | GS-24, GS-25 | Confirmación Sí/No y toma que conserva la OT en la bandeja general | PR-OT-04 aprobada; Playwright real | `docs/evidencias/T-031/README.md` |
| REQ-OT-04 | T-031 | GS-24, GS-25 | Asignación no exclusiva e idempotente para múltiples analistas | PR-OT-05 aprobada; concurrencia PostgreSQL | `docs/evidencias/T-031/README.md` |
| REQ-OT-05 | T-031, T-040 | GS-25, GS-31 | La OT permanece en la general hasta que todos sus análisis están completos y se envía a informe; entonces sale de la general | PR-OT-06 aprobada con PostgreSQL e idempotencia | `docs/evidencias/T-031/README.md`; `docs/evidencias/T-040/README.md` |
| REQ-OT-06 | T-031, T-040 | GS-25, GS-31 | Bandejas personales editables y completadas; una OT enviada a informe permanece visible como completada | PR-OT-06 aprobada y recorrido visual | `docs/evidencias/T-031/README.md`; `docs/evidencias/T-040/README.md` |
| REQ-OT-07 | T-044 | GS-22 (subtarea) | PDF OT prototipo automático, versionado, inmutable, con descarga interna autorizada y sin datos comerciales | 41 unitarias, 72 integraciones PostgreSQL, hash, permisos y render visual; PR-DOC-02 oficial pendiente de X03 | `docs/evidencias/T-044/README.md` |
| REQ-RES-01 | T-032 | GS-26, GS-27 | Formulario por análisis, borrador persistente, completar y avance de OT | PR-RES-01 aprobada; 77 integraciones y Playwright | `docs/evidencias/T-032/README.md` |
| REQ-RES-02 | T-033, T-032 | GS-27 | Variables de fórmula o campo directo; cálculo solo en servidor y versión congelada | PR-RES-02/03 aprobadas con datos sintéticos; fórmula oficial pendiente de T-000 | `docs/evidencias/T-032/README.md` |
| REQ-RES-03 | T-004, T-032 | GS-27 | Auditoría por resultado/campo con editor y antes/después | PR-RES-04 aprobada; seis eventos comprobados en recorrido QA | `docs/evidencias/T-032/README.md` |
| REQ-RES-04 | T-040 | GS-30, GS-31 | Corrección con motivo obligatorio, concurrencia y snapshot JSON inmutable antes/después, actor y fecha | PR-RES-05 aprobada con PostgreSQL y UI | `docs/evidencias/T-040/README.md` |
| REQ-RES-05 | T-040 | GS-31 | El cierre rechaza OT con análisis pendientes y permite transición idempotente cuando todos están completos | PR-RES-06 aprobada con PostgreSQL | `docs/evidencias/T-040/README.md` |
| REQ-RES-06 | T-033 | GS-27 (subtarea) | — | PR-RES-07 | — |
| REQ-INF-01 | T-042 | GS-35, GS-36 | Vista previa A4 con estructura contrastada frente al PDF 01: membrete, muestra, organolépticos, resultados y notas; mismo diseño base en final | Generador PDF y render visual local; cotejo institucional de X04 pendiente | `docs/insumos/especificacion-informe-resultados.md` |
| REQ-INF-02 | T-042, T-050 | GS-35, GS-39 | Complementos editables antes de autorizar, snapshot anterior auditado, nueva vista previa y control de concurrencia por huella | Build y pruebas locales; E2E con OT real pendiente | `docs/insumos/especificacion-informe-resultados.md` |
| REQ-INF-03 | T-050 | GS-39, GS-40, GS-41 | — | PR-INF-03 | — |
| REQ-INF-04 | T-050, T-051, T-052 | GS-39, GS-43, GS-45 | — | PR-INF-04 | — |
| REQ-INF-05 | T-050 | GS-39 | — | PR-INF-05 | — |
| REQ-INF-06 | T-020, T-050 | GS-13, GS-39 | — | PR-INF-06, PR-COT-04 | — |
| REQ-ADM-01 | T-002 | GS-2 | — | PR-ACC-02 | — |
| REQ-ADM-02 | T-010, T-023 | GS-9, GS-15 | Catálogo/precios y plantillas documentales administrables por permiso | PR-COT-02; creación/activación/versionado de plantilla y rechazo sin permiso | `docs/evidencias/T-010`; `docs/evidencias/T-023/cierre-tecnico-20261015.md` |
| REQ-ADM-03 | T-010, T-033 | GS-9, GS-27 | — | PR-RES-07 | — |
| REQ-ADM-04 | T-050 | GS-41 | — | PR-INF-03 | — |
| REQ-AUD-01, REQ-AUD-03, REQ-AUD-04 | T-004 | GS-3 (subtarea) | — | PR-AUD-01, PR-AUD-02 | — |
| REQ-AUD-02 | T-041 | GS-33, GS-34 | `EndpointsAuditoria`, `AuditoriaComponent`, guía efectiva de roles | Build BE/FE, 74 unitarias, 7 permisos y 159 frontend; integración HTTP compilada para CI | `docs/evidencias/T-041/README.md` |
| REQ-RNF-03 | T-053 | GS-46 | — | PR-UAT-01 | — |
| REQ-RNF-04 | T-032, T-053 | GS-27, GS-46 | — | PR-RES-08 | — |
| REQ-RNF-05 | T-053 | GS-46 | — | PR-PERF-01 | — |
| REQ-RNF-07 | T-053 | GS-46 | — | PR-COMP-01 | — |
| REQ-OPS-01 | T-055d | GS-50 (subtarea) | — | PR-OPS-02 | — |
| REQ-OPS-02 | T-055c | GS-50 (subtarea) | — | PR-OPS-01 | — |
| REQ-OPS-03 | T-001c, T-005 | GS-3 (subtarea), GS-4 (subtarea) | — | PR-CI-01 | — |
| REQ-OPS-04 | T-002, T-055c | GS-2, GS-50 | — | PR-SEC-01 | — |
| REQ-OPS-05 | T-055a…T-055f | GS-50 | — | PR-OPS-01…PR-OPS-04 | — |
| REQ-OPS-06 | T-051, T-056 | GS-43 | — | PR-MAIL-03 | — |

Cobertura: los 69 requisitos de §3 tienen al menos una tarea y una prueba asignada. Ninguno tiene implementación ni evidencia.
