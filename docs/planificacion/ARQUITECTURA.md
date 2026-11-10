# Arquitectura

Estado: **IMPLEMENTADA Y EVOLUTIVA**. El monolito modular, Angular 20, PostgreSQL y SMTP genérico están integrados; la infraestructura remota continúa pendiente. Decisiones vigentes en `DECISIONES_Y_BLOQUEOS.md`. Cualquier cambio de estilo arquitectónico requiere una decisión nueva con evidencia, alternativas e impacto.

Actualización 2026-09-30: base .NET 10 integrada en developer; SDK EQUIPO-01 10.0.401 verificado. El frontend se mantiene en Angular 20, conforme a la documentación académica y D-30 vigente. Activación de clientes mediante enlace de un solo uso (D-17), no envío de contraseña. Las tablas siguientes conservan línea base/modelo propuesto: los campos de credenciales se adaptarán a activación en T-002/T-021, sin inventar que estén implementados. PostgreSQL/EF continúan en T-001b. Consulte ESTADO_PROYECTO para implementación actual.

## 1. Estilo y justificación

- **Monolito modular** (S03 §2, matriz 4,50/5 vs 3,05/5): una sola API ASP.NET Core .NET 10, una sola base PostgreSQL, un solo contexto transaccional. Justificación de S03: el flujo solicitud → cotización → pago → OT → resultados → informe es secuencial y exige consistencia e historial.
- **Frontend SPA Angular 20** en repositorio separado, conforme al anteproyecto, la línea base R-FE y la decisión vigente D-30.
- **Sin** API Gateway, microservicios ni bases separadas por dominio (propuesta comercial S05/S06, fuera del Capstone).
- Clean Architecture dentro del backend (S03 §2): Dominio ← Aplicación ← Infraestructura/API.

## 2. Tecnologías y versiones

| Componente | Tecnología | Versión | Fuente | Verificación pendiente |
|---|---|---|---|---|
| Frontend | Angular | 20.3.x | S03 y R-FE; D-30 vigente | Verificar package-lock, build, pruebas y CI del SHA integrado. |
| UI | PrimeNG + PrimeIcons + @primeuix/themes | 20.x / 7.x / 1.x | R-FE | Mantener versiones compatibles con Angular 20 y registrar evidencia. |
| Lenguaje FE | TypeScript | 5.9 | R-FE | — |
| Runtime FE (build) | Node.js | Rango declarado por `engines`; `.nvmrc` 22.14.0 | R-FE, compatibilidad oficial Angular 20 | Confirmar `npm ci` con la versión fijada en el SHA integrado. |
| Pruebas FE | Karma + Jasmine | 6.4 / 5.9 | R-FE | E2E: Playwright (propuesta, T-016). |
| Backend | .NET / ASP.NET Core | 10.0; SDK 10.0.401 fijado por `global.json` | S03, S04, S05; T-001a | Verificado en EQUIPO-01; comprobar al incorporar EQUIPO-02 y en CI. |
| ORM | Entity Framework Core + Npgsql | 10.x | S03 ("EF Core"); implementación | Verificado en el proyecto y CI. |
| Identidad | ASP.NET Core Identity + JWT Bearer | .NET 10 | S03, S05 | — |
| Base de datos | PostgreSQL | 17 | S01, S03; D-36 | Supabase solo como PostgreSQL administrado temporal; migración a PostgreSQL 17 nativo en VPS pendiente. |
| Pruebas BE | xUnit + Testcontainers (PostgreSQL real) | — | Propuesta | T-001a/T-001b. |
| PDF | QuestPDF + configuración JSON versionada | 2026.9.1 | ADR-0001 / D-23 | Prototipo T-023; formato oficial pendiente de la empresa. |
| QR | Biblioteca QR para .NET | — | S03 GS-40 | Elegir en T-050. |
| Correo | MailKit + SMTP; Brevo actual; Zoho Mail para buzón corporativo futuro | configurable | implementación, confirmación del usuario 2026-11-06; D-03 | Cuenta Brevo definitiva, Zoho Mail y autenticación DNS en T-051/T-056. |
| Proxy | Nginx | — | S03 §2, S05 | Fase final en VPS. |
| Ejecución VPS | `systemd` + publicación .NET + SPA estática | — | D-38; instrucción 2026-11-06 | Docker no es requisito operativo. |
| CI | GitHub Actions | — | S03 §5.6 | T-001c, T-005. |
| Servidor | VPS OVH Linux | Plan no definido (D-22) | S01 | — |

## 3. C4 Nivel 2 — Componentes de ejecución (objetivo final)

```
[Cliente externo]  [Personal Assaylab: ADMIN, SECRETARIA, ANALISTA, DIRECCION_TECNICA, AUDITOR]
        \                   /
         HTTPS (navegador)
              |
        [Nginx]  TLS, cabeceras de seguridad, sirve el build estático del SPA, proxy /api -> API
          |                         \
 [SPA Angular 20]                 [API AssayLab .NET 10]  --- SQL (Npgsql/EF Core) --->  [PostgreSQL]
 (archivos estáticos)              - módulos de negocio                                   (datos, auditoría, bandeja de salida)
                                   - worker de bandeja de salida (BackgroundService)
                                   - renderizado PDF/QR
                                        |                 \
                                  [Volumen de archivos]   SMTP/TLS -> [Brevo] ------> correo del cliente
                                  (PDF emitidos, firmas,
                                   adjuntos, plantillas)
[Respaldo] -> copia lógica de PostgreSQL + volumen de archivos -> almacenamiento externo
```

Un conjunto por entorno (staging y producción) con bases, usuarios, directorios y secretos distintos (REQ-OPS-02). Solo Nginx expone puertos (80/443). PostgreSQL escucha únicamente en la interfaz/red necesaria y no se publica a Internet.

## 4. C4 Nivel 3 — Módulos del backend

Estructura de solución propuesta (T-001a):

```
Assaylab_Back/
  global.json
  AssayLab.sln
  src/
    AssayLab.Domain/            entidades, value objects, reglas y máquinas de estado (sin dependencias)
    AssayLab.Application/       casos de uso por módulo, puertos (interfaces), DTO, validación
    AssayLab.Infrastructure/    EF Core + Npgsql, migraciones, SMTP, almacenamiento, PDF, QR, reloj, numeración
    AssayLab.Api/               host ASP.NET Core, endpoints, autenticación/autorización, OpenAPI, ProblemDetails
  tests/
    AssayLab.UnitTests/
    AssayLab.IntegrationTests/  (Testcontainers PostgreSQL)
  docs/planificacion/           (esta documentación, autoritativa)
```

Cada capa organiza el código por módulo (`Modules/<Modulo>/`). Regla de dependencias: un módulo solo usa otro a través de interfaces de aplicación públicas; no escribe directamente en tablas de otro módulo.

| Módulo | Responsabilidad | Requisitos |
|---|---|---|
| Identidad | Usuarios, roles, permisos, login, refresh, cambio y recuperación de contraseña, deshabilitar | ACC-* , ADM-01 |
| Auditoría | Registro append-only de acciones críticas; consulta y exportación | AUD-* |
| Numeración | Asignación transaccional del número de orden (D-04) | SOL-05 |
| Clientes | Datos de facturación e informe; identificación RUC/CI; vínculo con cuenta de portal | SOL-01, POR-01 |
| Catálogo | Casos de estudio, análisis, métodos/normas, unidades, referencias, listas de precios versionadas | SOL-02, COT-02, ADM-02, ADM-03 |
| Fórmulas | Definición de variables y expresión; versiones con vigencia; evaluador seguro | RES-02, RES-06 |
| Solicitudes | Registro según formato S09, validación de mínimos, estados, historial | SOL-* |
| Cotizaciones | Líneas con precio congelado, totales, versiones, emisión, respuesta del cliente | COT-* , POR-03 |
| Portal | Casos de uso del cliente autenticado; creación de cuenta; línea de tiempo del proceso | POR-* |
| Procesos | Consulta transversal por nombre, RUC/CI, número de orden | PRO-01 |
| Pagos | Registro Sí/No con evidencia mínima | PAG-* |
| Órdenes de trabajo | Creación idempotente al pagar; bandeja general; asignaciones múltiples; estados | OT-* |
| Resultados | Captura por análisis, cálculo, guardado de avances, concurrencia, correcciones, cierre técnico | RES-* |
| Documentos | Plantillas versionadas, renderizado PDF, almacenamiento de archivos con SHA-256 | COT-05, OT-07, INF-* |
| Informes | Vista previa, revisión, autorización, firma, QR, emisión inmutable, anulación | INF-* |
| Notificaciones | Campana interna; bandeja de salida de correo; worker de envío con reintentos | NOT-* |

## 5. Modelo de datos (nivel lógico)

Convenciones: claves `uuid` (v7) internas; número de orden legible separado; `created_at`/`updated_at` en UTC; `row_version` (`xmin` de PostgreSQL) para concurrencia optimista; borrado lógico donde aplique; ningún documento emitido se actualiza.

| Entidad | Atributos principales | Reglas |
|---|---|---|
| `usuario` | email único, nombre, activo, rol(es), bloqueo, `requiere_cambio_clave` | No se elimina (ACC-04). |
| `rol`, `permiso`, `rol_permiso` | códigos de §7 | Semilla en migración. |
| `cliente` | tipo identificación (RUC/CI), identificación, razón social, dirección, teléfonos, correos (facturación, informe) | Identificación única por tipo. |
| `cuenta_portal` | usuario (rol CLIENTE), cliente, `activacion_enviada_en`, `activada_en` | Cuenta inactiva hasta consumir enlace de un solo uso; guardar hash y vencimiento del token, nunca contraseña enviada (D-17, POR-02). |
| `secuencia_orden` | año, último número | Bloqueo de fila al asignar (D-04). |
| `solicitud` | número de orden, cliente, datos de facturación e informe (copiados), estado, forma de entrega de informes, recibido por, fechas de recepción/envío, observaciones | Número inmutable; estados §6.1. |
| `muestra` | solicitud, nombre, marca, lote, cantidad, fechas elaboración/vencimiento, conservación, número de oferta de servicios, bloques condicionales (notificación sanitaria, superficie, desinfectantes) | 1..n por solicitud (D-29). |
| `caso_estudio`, `analisis`, `caso_estudio_analisis` | análisis: código, nombre, tipo (fisicoquímico/microbiológico), método/norma, unidad, referencia, `tiene_formula` | Catálogo administrable. |
| `lista_precio`, `precio_analisis` | versión, vigente desde/hasta, precio | Precio vigente único por análisis y fecha. |
| `solicitud_analisis` | solicitud, muestra, análisis seleccionado | Marcado por la secretaria (SOL-02). |
| `cotizacion` | número de orden, versión, estado, subtotal, descuento, impuesto, total, vigencia, observaciones, emitida en/por, `documento_id`, `reemplaza_a` | Versión emitida es inmutable (COT-04). |
| `cotizacion_linea` | análisis, descripción, cantidad, precio unitario **congelado**, subtotal | Copia del precio al emitir (COT-02). |
| `respuesta_cotizacion` | cotización, decisión (aprobar, rechazo definitivo, recotizar), comentario, usuario, fecha | Comentario obligatorio al recotizar (POR-03). |
| `pago` | solicitud, pagado (sí/no), fecha, usuario, referencia opcional, observación | D-09. |
| `orden_trabajo` | número de orden, estado, creada en, prioridad | Única por solicitud; creación idempotente. |
| `ot_analisis` | OT, muestra, análisis, estado (pendiente, en proceso, completado) | Base del avance. |
| `ot_asignacion` | OT, analista, tomada en, activa | Varios analistas por OT (OT-04). |
| `formula_version` | análisis, versión, variables (nombre, unidad, tipo), expresión, vigente desde, estado | Nunca se edita una versión usada. |
| `resultado` | ot_analisis, variable, valor, unidad, calculado (sí/no), `formula_version_id`, `row_version`, editado por/en | Concurrencia optimista (RK-05). |
| `correccion` | resultado, valor anterior, valor nuevo, motivo, usuario, fecha | RES-04. |
| `plantilla_documento` | tipo (cotización, OT, informe previo, informe final, correo), versión, contenido, estado, vigente desde | Plantilla usada queda referenciada. |
| `informe` | número de orden, versión, tipo (previo/final), estado, `datos_snapshot` (JSON), plantilla_version, `documento_id`, sha256, autorizado por/en, firmado por, `qr_token`, anulado por/motivo | Emitido = inmutable (INF-06). |
| `archivo` | categoría (§8), ruta relativa, sha256, tamaño, tipo MIME, propietario, creado por/en | Binario fuera de la base (D-13). |
| `firma_usuario` | usuario titular, archivo, vigente | Solo la titular la aplica (D-14). |
| `notificacion` | destinatario (usuario o rol), evento, entidad, leída | D-26. |
| `correo_salida` | tipo, destinatario, asunto, plantilla, adjuntos, `clave_idempotencia` única, estado, intentos, próximo intento, id del proveedor, último error | Patrón bandeja de salida (outbox). |
| `auditoria_evento` | fecha UTC, usuario, rol, acción, entidad, id entidad, antes/después (JSON), resultado, IP, id de correlación | Solo inserción; sin UPDATE/DELETE (AUD-04). |

## 6. Máquinas de estado

### 6.1 Solicitud / proceso
`BORRADOR → INCOMPLETA ⇄ COMPLETA → COTIZADA → APROBADA → PAGADA → EN_ANALISIS → EN_INFORME → FINALIZADA`; desde `COTIZADA`: `→ RECOTIZACION → COTIZADA` y `→ CERRADA_RECHAZADA` (terminal, D-16).

### 6.2 Cotización (por versión)
`BORRADOR → EMITIDA → {APROBADA | RECHAZADA | RECOTIZACION_SOLICITADA}`; al emitir la versión siguiente, la anterior pasa a `REEMPLAZADA`. Solo una versión vigente por número de orden.

### 6.3 Orden de trabajo
`PENDIENTE → EN_PROCESO → COMPLETADA → ENVIADA_A_INFORME`. `COMPLETADA` exige todos los `ot_analisis` completados (RES-05).

### 6.4 Informe
`BORRADOR → EN_REVISION ⇄ CORRECCION_SOLICITADA → AUTORIZADO → EMITIDO`; `EMITIDO → ANULADO` crea una nueva versión `BORRADOR` enlazada. La vista previa (`tipo = PREVIO`) no pasa a `EMITIDO` y no se publica en el portal.

Toda transición se valida en el dominio, se ejecuta en una transacción y genera `auditoria_evento`.

## 7. Autenticación y autorización

- Identity + JWT de vida corta (p. ej. 15 min) en memoria del SPA; refresh token rotativo en cookie `HttpOnly; Secure; SameSite=Strict` (D-08). Sin secretos en el SPA (DEF-02).
- Contraseñas con el hasher de Identity; bloqueo tras intentos fallidos; cambio obligatorio al primer ingreso de cuentas creadas por el sistema (D-17).
- Autorización por **permisos** (políticas) en cada endpoint; el frontend solo oculta opciones, nunca es la barrera de seguridad.
- CORS restringido a los orígenes del entorno; HTTPS obligatorio fuera de desarrollo.

Matriz inicial rol × permiso (fuente §1 de `REQUISITOS_Y_TRAZABILIDAD.md`):

| Permiso | ADMIN | SECRETARIA | ANALISTA | DIRECCION_TECNICA | AUDITOR | CLIENTE |
|---|---|---|---|---|---|---|
| `USUARIOS_GESTIONAR` | ✔ | | | ✔ | | |
| `CATALOGO_GESTIONAR` (casos, análisis) | ✔ | | | ✔ | | |
| `PRECIOS_GESTIONAR` | ✔ | | | ✔ | | |
| `FORMULAS_GESTIONAR` | ✔ | | | ✔ | | |
| `PLANTILLAS_GESTIONAR` (formatos) | ✔ | | | ✔ | | |
| `SOLICITUD_REGISTRAR` / `EDITAR` | ✔ | ✔ | | ✔ | | |
| `COTIZACION_EMITIR` / `REENVIAR` | ✔ | ✔ | | ✔ | | |
| `PROCESOS_CONSULTAR` | ✔ | ✔ | | ✔ | ✔ (lectura) | |
| `PAGO_REGISTRAR` | ✔ | ✔ | | ✔ | | |
| `OT_BANDEJA` / `OT_TOMAR` / `RESULTADO_REGISTRAR` | ✔ | | ✔ | ✔ | | |
| `RESULTADO_CORREGIR` / `OT_CERRAR` | ✔ | | ✔ | ✔ | | |
| `INFORME_REVISAR` | ✔ | | | ✔ | | |
| `INFORME_AUTORIZAR` | | | | ✔ (responsabilidad técnica institucional) | | |
| `INFORME_FIRMAR` | | | | ✔ (solo titular de la firma, D-14) | | |
| `VISTA_PREVIA_ENVIAR` | ✔ | ✔ | | ✔ | | |
| `AUDITORIA_CONSULTAR` | ✔ | | | ✔ | ✔ | |
| `NOTIFICACIONES_VER` | ✔ | ✔ | ✔ (solo OT) | ✔ | | |
| `PORTAL_PROPIO` (ver y decidir sus cotizaciones, ver sus informes) | | | | | | ✔ |

La matriz se valida con la prueba PR-ACC-03. Cambiarla es un cambio de contrato (regresión de seguridad).

## 8. Documentos, archivos y PostgreSQL

Principio (S01 §13): los datos estructurados de negocio viven en PostgreSQL y los documentos se generan desde ellos; lo **emitido** se congela.

| Categoría | Dónde | Mutabilidad | Permisos | Trazabilidad | Retención / respaldo |
|---|---|---|---|---|---|
| Datos editables (solicitud en borrador, resultados en curso, catálogos) | PostgreSQL | Editables con auditoría | Según §7 | `auditoria_evento` antes/después | Respaldo diario de la base |
| Versiones emitidas (cotización emitida, informe emitido) | PostgreSQL: `datos_snapshot` JSON + filas congeladas | Inmutables; corrección = anulación + nueva versión | Lectura según rol; cliente solo lo suyo | Emisor, fecha, plantilla, SHA-256 del archivo | Sin eliminación física (D-19) |
| Plantillas versionadas | PostgreSQL (`plantilla_documento`) | Nueva versión, nunca edición de una usada | `PLANTILLAS_GESTIONAR` | Versión referenciada por cada documento | Respaldo de la base |
| Archivos generados (PDF de cotización, OT, informe previo/final) | Volumen de archivos; metadatos + SHA-256 en `archivo` | El PDF emitido **se conserva tal cual**: regenerar no garantiza el mismo archivo (RK-08) | Descarga autorizada por endpoint; sin URL pública directa | Hash verificado al descargar | Respaldo diario del volumen, copia externa |
| Adjuntos originales (si se reciben) | Volumen de archivos | Inmutables | Según proceso | Quién subió y cuándo | No se eliminan suponiendo reconstrucción |
| Firma (imagen) y documentos firmados | Volumen de archivos, acceso restringido | La imagen se versiona; el PDF firmado es inmutable | Solo titular aplica; ADMIN no descarga la imagen | Quién firmó, cuándo, qué versión de firma | Respaldo cifrado |
| Vista previa enviada | Volumen + `correo_salida` | Inmutable como evidencia | Interno | Evidencia de envío | Igual que generados |

El QR contiene una URL con un token opaco no adivinable (`qr_token`) que lleva al portal; la consulta del documento completo exige autenticación del cliente propietario (REQ-POR-07 → REQ-INF-03). Si se requiere verificación pública sin login, es una decisión nueva.

## 9. Contratos frontend–backend

- REST JSON bajo `/api/v1`. OpenAPI generado por la API y publicado en `Assaylab_Back/contracts/openapi.v1.json` en cada cambio de contrato.
- Errores: `application/problem+json` (RFC 9457) con `errors` por campo; compatible con `error.interceptor.ts` de R-FE (usa `error.errors` y `error.message`).
- Concurrencia: `ETag`/`If-Match` con `row_version` → `412` o `409` si cambió.
- Idempotencia: cabecera `Idempotency-Key` en operaciones que emiten documentos, envían correos, registran pagos o crean OT.
- Paginación: `?page=&pageSize=`; respuesta con `items`, `total`.
- Fechas en ISO 8601 UTC; zona de presentación `America/Guayaquil`.
- Cambio de contrato = tarea que declara el recurso `CONTRATO:<módulo>` en su reserva y actualiza FE y BE en commits registrados juntos (ver `PROTOCOLO_MULTIAGENTE.md` §8).

## 10. Validaciones, errores y transacciones

- Validación en dos niveles: formato en el SPA (experiencia) y reglas en Application/Domain (autoridad).
- Un caso de uso = una transacción. El envío de correo se registra en `correo_salida` dentro de la misma transacción y lo procesa el worker (no hay correo sin dato confirmado, ni dato confirmado sin correo encolado).
- Número de orden: `SELECT … FOR UPDATE` sobre `secuencia_orden` del año dentro de la transacción de creación.
- Creación de OT al pagar: restricción única `orden_trabajo(solicitud_id)` + idempotencia.

## 11. Procesos en segundo plano

- `BackgroundService` que procesa `correo_salida`: toma lotes con `FOR UPDATE SKIP LOCKED`, entrega mediante `IProveedorCorreo` (SMTP/Brevo en el entorno actual), marca `ENVIADO` o reprograma con retroceso exponencial; tras N intentos queda `FALLIDO` y genera notificación interna (REQ-NOT-02).
- Rebotes, bloqueos y quejas: revisión en Brevo y procedimiento documentado; automatización por webhook/API se evalúa en T-051 sin acoplar los casos de uso al proveedor.
- Sin colas externas en el MVP.

## 12. Auditoría y observabilidad

- `auditoria_evento` escrito por un interceptor de `SaveChanges` para entidades auditables y por los casos de uso para acciones de negocio (aprobar, emitir, firmar, enviar, consultar documento). El usuario de base de datos de la aplicación no tiene `UPDATE`/`DELETE` sobre esa tabla.
- Logs estructurados JSON a stdout con id de correlación; separados de la auditoría funcional (S06 p.9).
- `/health/live` y `/health/ready` (base de datos y dependencias críticas; el proveedor SMTP se valida con un smoke test controlado, no enviando desde readiness).
- Alertas mínimas en la fase final: servicio caído, disco > 80 %, respaldo fallido y correos fallidos.

## 13. Configuración por entorno y secretos

| Entorno | Backend | Frontend | Base | Correo |
|---|---|---|---|---|
| Development | `appsettings.Development.json` + `dotnet user-secrets` | proxy local desde `http://127.0.0.1:460` | PostgreSQL en Supabase; Testcontainers opcional para pruebas | Archivo local o Brevo con lista permitida |
| Staging | Gestor de secretos del entorno | build `staging` con `/api` | PostgreSQL 17 y usuario propios | Brevo definitivo con lista de destinatarios permitidos |
| Production | Gestor de secretos del entorno | build `production` | PostgreSQL 17 y usuario propios | Brevo definitivo con dominio/remitente autenticados |

Secretos (cadenas de conexión, firma JWT, clave SMTP de Brevo, DNS, VPS y token Jira) nunca en archivos versionados; `.env.example` sin valores. En local se usa `.NET User Secrets` de `AssayLab.Api.csproj`; los agentes no imprimen secretos en logs, commits, Jira ni respuestas.

## 14. Pruebas y entrega

Ver `PLAN_PRUEBAS.md` (niveles y evidencias), `../operaciones/CICLO_CAMBIO_DESPLIEGUE.md` y `PLAN_MAESTRO_IMPLEMENTACION.md` §6 (staging, respaldo, reversión y producción autorizada).
