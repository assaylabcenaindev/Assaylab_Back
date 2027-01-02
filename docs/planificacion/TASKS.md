# Backlog ejecutable (TASKS)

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

## Actualización transversal — 2026-12-31

Corrección de T-021/T-050/T-052 y regresión T-053, trazada en GS-39/GS-46:
marca pública de plataforma, primer acceso contextual, reenvío de activación
auditado y vista previa sin logos. Candidata local aprobada con 172 unitarias,
261 integraciones PostgreSQL y 427 FE. Integración y CI/CD en curso, sin declarar
cierre de historias agrupadas ni aceptación externa.
[Evidencia](../evidencias/T-053/2026-12-31-marca-acceso-auditoria.md).

> **Publicación 2026-12-10:** cambios acumulados publicados y comprobados en `developer`; [par de código, CI y evidencia de Jira](../evidencias/T-006/2026-12-10-publicacion-conjunta.md). Solicitud PDF con nombres sin códigos, 70 variantes sin saltos y pruebas completas aprobadas. La aceptación externa y el despliegue siguen pendientes; no se alteran estimaciones, fechas o sprints.

> **Definiciones, no tablero vivo.** Línea base del 2026-09-29 ampliada el 2026-09-30 a 48 tareas y 73 incidencias. T-001a integrada con QA independiente; T-005/T-006 iniciadas. Consultar Jira y RESERVAS.json remoto para estado operativo. Criterios vigentes de acceso: enlace de activación (D-17) y Angular 20 (D-30). No contraseñas temporales por correo ni tokens en logs, aunque aparezcan en descripciones históricas posteriores.

> **Ampliación propuesta el 2026-11-12:** T-057…T-060 y dos historias nuevas se definen en [CONTROL_BACKLOG_Y_DESPLIEGUE.md](CONTROL_BACKLOG_Y_DESPLIEGUE.md). No tienen aún clave Jira, sprint, estimación ni estado remoto; el token expuesto no se utilizó. Las tareas de VPS y correo ya existentes siguen siendo T-055c y T-056, sin duplicar su cierre.

- Hitos = releases de S03 (R1…R5) sobre los sprints de Jira. Fechas y estimaciones de Jira **no se modifican** (D-18).
- `T-xxx` = identificador del plan. "Jira" = clave de la incidencia; GS-51…GS-71 fueron creadas por esta planificación sin estimación (ver `REGISTRO_CAMBIOS_JIRA.md`). Cada incidencia lleva la etiqueta `plan-T-xxx`.
- Clasificación del trabajo existente (S01 §9): ver §1.
- Reglas comunes a todas las tareas: §2. Cada tarea solo detalla lo específico.

## 1. Clasificación inicial histórica (ver ESTADO_PROYECTO para cambios)

| Elemento | Clasificación | Evidencia |
|---|---|---|
| Backend (R-BE) | Pendiente de implementación (vacío) | Commit `151723e` sin archivos |
| Login y sesión FE | Defectuoso (DEF-01, DEF-07) | `auth.service.ts`, `auth.guard.ts` |
| Pantallas del flujo FE (13) | Incompleto: maquetas estáticas reutilizables como referencia visual | `modules/flujo-laboratorio` |
| Formulario de solicitud FE | Defectuoso respecto del formato real (DEF-03, DEF-04) | `modules/solicitud` |
| Registro público FE | Contradictorio con las fuentes (C-08) | `modules/register` |
| Componentes compartidos FE | Validado por compilación; sin pruebas propias | `shared/components` (build OK) |
| Prueba unitaria FE | Defectuoso (DEF-06) | `app.spec.ts` |
| GS-1…GS-50 en Jira | Vigentes pero incompletos (solo título, estimación y fechas visibles; sin criterios verificables en las capturas). Ninguno implementado. | S11 |

## 2. Reglas comunes (aplican a todas las tareas)

- **Inicio:** protocolo de arranque y reserva (`PROTOCOLO_MULTIAGENTE.md` §3 y §5). Línea base de pruebas del área tocada antes de cambiar nada; fallos preexistentes al registro.
- **Ciclo:** requisitos → inspeccionar código → línea base → implementar → probar → revisión (código, seguridad, datos, contrato) → regresión según `PLAN_PRUEBAS.md` §4 → QA → integrar en la rama de integración → verificar el integrado → evidencias y estado.
- **Auditoría:** toda acción crítica nueva registra `auditoria_evento` (T-004) y tiene su prueba en PR-AUD-01.
- **Permisos:** todo endpoint nuevo declara su permiso (ARQUITECTURA §7) y se agrega a PR-ACC-03.
- **Cierre:** definición de terminado del protocolo §13. Entrega en `ENTREGAS.md` con el formato del §11.
- **Traspaso:** si la sesión se corta, entrega `INTERRUMPIDA` con rama remota, commits, pruebas y siguiente paso exacto; lo no publicado se declara no disponible.
- **Documentación:** actualizar `ESTADO_PROYECTO.md`, la matriz de `REQUISITOS_Y_TRAZABILIDAD.md` (implementación y evidencia) y, si cambió un contrato, `contracts/openapi.v1.json`.
- **Prohibido en todas:** tocar `main`, `push --force`, secretos en archivos, desplegar producción.

## 3. Hitos, orden y paralelismo

| Hito | Sprint Jira (fechas) | Tareas | Entregable verificable |
|---|---|---|---|
| H0 Fundación | S1 (21 sep–9 oct 2026) | T-000, T-001a, T-001b, T-001c, T-004, T-005, T-007, T-008 | Backend compila y prueba en CI con PostgreSQL portable; FE saneado con CI y lenguaje de producto |
| H1 = R1 | S1 | T-002, T-003, T-010, T-011, T-012, T-015, T-013, T-014, T-016 | Login por rol, solicitud y cotización base (MVP 1) |
| H2 = R2 | S2 (12–30 oct) | T-020, T-022, T-023, T-028, T-021, T-024, T-025, T-026, T-027 | Flujo comercial-administrativo integrado (MVP 2) |
| H3 = R3 | S3 (2–20 nov) | T-030, T-044, T-031, T-033, T-032, T-034 | Ejecución técnica registrada (MVP 3) |
| H4 = R4 | S4 (23 nov–11 dic) | T-040, T-041, T-042, T-056, T-045 | Cierre técnico, auditoría y vista previa (MVP 4) |
| H5 = R5 | S5 (14 dic 2026–8 ene 2027) | T-050, T-051, T-052, T-053, T-054 | Informe final, correo real, portal completo, documentación |
| H6 Entrega final | S5 | T-055a…T-055f | Empaquetado VPS, staging, respaldo, candidata y producción autorizada |

Grafo de dependencias (sin ciclos; `A → B` = B depende de A):

```
T-001a → T-001b → T-004 → T-002 → T-003
T-001a → T-001c
T-005 → T-003
T-001b, T-002, T-004 → T-007
T-003, T-005 → T-008
T-001b → T-010 ; T-000 ⇢ T-010 (datos reales)
T-002, T-004, T-010 → T-011 → T-012
T-015 → T-013 ; T-011, T-010 → T-013 → T-014
T-003, T-012, T-014 → T-016
T-013 → T-020
T-001b → T-022
T-013 → T-023 ; T-000 ⇢ T-023 (formato real)
T-013, T-022, T-023, T-028 → T-021
T-020, T-021 → T-024
T-021 → T-025
T-021 → T-026
T-016, T-020, T-021, T-024, T-025, T-026 → T-027
T-026 → T-030 → T-031
T-030, T-023 → T-044
T-010 → T-033 ; T-000 ⇢ T-033
T-031, T-033 → T-032 → T-034 (con T-030, T-044)
T-032 → T-040
T-004 → T-041
T-040, T-023 → T-042
T-042 → T-045 (con T-040, T-041)
T-042 → T-050 → T-052
T-022 → T-051 ; T-056 → T-051 (envío real)
T-050, T-051, T-052 → T-053 → T-055a → T-055b → T-055c → T-055d → T-055e → T-055f
T-053 → T-054
```

Pares compatibles para las dos computadoras (sin recursos exclusivos compartidos):
- S1: EQUIPO-A `T-001a → T-001b → T-004 → T-002` (BE) ‖ EQUIPO-B `T-005 → T-003` (FE, contra contrato de T-002) y luego `T-012` (FE contra contrato de T-011). `T-001c` y `T-015` son cortas y se intercalan.
- S2: `T-020` (BE cotizaciones) ‖ `T-022` (BE correo) no comparten `MIGRACIONES` si se serializa la creación de migraciones (una migración por vez; ver protocolo §6). `T-028` (documentación) es paralela a todo.
- S3: `T-030/T-031` (BE+FE bandejas) ‖ `T-033` (motor de fórmulas, dominio puro hasta su migración).
- S4: `T-041` (auditoría) ‖ `T-040`; `T-056` (humano + DNS) paralela a todo.
- S5: `T-051` ‖ `T-050`; `T-054` paralela.

---

## 4. Tareas

### T-000 — Insumos de negocio de la empresa
- **Jira:** GS-51 (Tarea en la épica GS-5, sin estimación) · Sprint 1 · **Estado:** EN_PROGRESO / ENTREGA PARCIAL (2026-10-21) · Complejidad: M (gestión) · Riesgo: alto (bloqueante parcial)
- **Resultado:** Carpeta privada compartida con: 10 informes de referencia, lista de precios vigente, catálogo caso de estudio → análisis → método/norma → unidad → referencia → fórmula, formatos de cotización, orden de trabajo, informe con y sin encabezado; y respuestas a D-04, D-06, D-14, D-16, D-17, D-29.
- **Requisitos / fuentes:** S07 p.1-2; S02 l.28-32; D-05.
- **Alcance:** solicitar, recibir, inventariar (agregar a `INVENTARIO_FUENTES.md` como S14…), extraer catálogo estructurado a una hoja de datos sin datos personales. **Exclusiones:** implementar código; versionar documentos con datos personales.
- **Repos / componentes:** BE `docs/planificacion/` (inventario) y, anonimizados, `docs/insumos/` (catálogo y formatos vacíos).
- **Dependencias:** ninguna. Bloquea datos reales de T-010, T-023, T-033, T-044, T-042, T-050.
- **Responsable / revisor:** persona del equipo + rol `ANALISIS`; revisa `COORDINACION`.
- **Pasos:** 1) Enviar a la empresa la lista de este resultado. 2) Registrar fecha de solicitud. 3) Al recibir: inventario con hash, anonimizar, extraer catálogo a `docs/insumos/catalogo_analisis.csv` (columnas: caso, código análisis, nombre, tipo, método/norma, unidad, referencia, tiene_fórmula, variables, expresión, precio). 4) Validar con la Dra. Vivien. 5) Cerrar decisiones asociadas en `DECISIONES_Y_BLOQUEOS.md`.
- **Reglas / datos:** no versionar cédulas, correos, firmas ni resultados de clientes reales; usar identificadores ficticios.
- **Contratos:** el CSV es insumo de la semilla de T-010 y de las pruebas PR-RES-02.
- **Casos:** entrega parcial → registrar qué falta y marcar las tareas afectadas como parcialmente bloqueadas. El ZIP recibido contiene 10 informes PDF, 10 XLS cifrados y una referencia XLSX de sodio; ver `docs/evidencias/T-000/README.md`.
- **Criterios de aceptación:** los 10 informes están inventariados; el catálogo cubre todos los análisis de esos informes; D-04/D-06 respondidas.
- **Pruebas:** revisión cruzada catálogo vs informes (manual).
- **Evidencias:** entradas S14+ en el inventario; commit del CSV anonimizado.
- **Riesgos:** retraso de la empresa (RK-04) → T-010/T-033 avanzan con datos de prueba.
- **Documentación:** INVENTARIO_FUENTES, DECISIONES_Y_BLOQUEOS.
- **Conflictos:** ninguno técnico.
- **Traspaso:** estado de la solicitud a la empresa y lista de faltantes.

### T-001a — Solución backend base .NET 10
- **Jira:** GS-52 (subtarea de GS-3, sin estimación) · Sprint 1 · **Estado:** COMPLETADA · Complejidad: M · Riesgo: bajo
- **Resultado:** `Assaylab_Back` con solución .NET 10 compilable (`dotnet build`), proyectos de ARQUITECTURA §4, proyecto de pruebas unitarias con una prueba real, endpoint `/health/live`, OpenAPI en desarrollo, ProblemDetails global, logging JSON, `global.json`, `.editorconfig`, `.gitignore`, `README.md` con cómo compilar y probar.
- **Requisitos / fuentes:** REQ-OPS-03; S03 §2 (Clean Architecture, .NET 10); D-02, D-24.
- **Alcance:** esqueleto y convenciones. **Exclusiones:** base de datos (T-001b), autenticación (T-002), Docker.
- **Repos / componentes:** BE: raíz, `src/*`, `tests/AssayLab.UnitTests`.
- **Dependencias:** SDK .NET 10 instalado en la computadora que ejecuta (D-24).
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `ARQUITECTURA` (otra sesión).
- **Pasos:** 1) Instalar/verificar SDK 10 (`dotnet --list-sdks`). 2) `dotnet new sln`, `classlib` ×3, `webapi` (sin plantilla de ejemplo), `xunit`. 3) Referencias Domain ← Application ← Infrastructure ← Api. 4) `global.json` con la versión exacta del SDK usada. 5) Middleware de ProblemDetails y correlación. 6) `/health/live`. 7) Prueba unitaria de ejemplo del dominio (p. ej. un value object `NumeroOrden` con formato de D-04). 8) README.
- **Reglas:** ninguna de negocio salvo el value object.
- **Contratos:** `/health/live` → 200 `{"status":"Healthy"}`.
- **Casos:** SDK distinto al de `global.json` → error explícito de `dotnet`.
- **Criterios de aceptación:** `dotnet build`, `dotnet test` y formato desde checkout limpio por agente independiente; `GET /health/live` 200; estructura igual a ARQUITECTURA §4. Usuario sustituyó el requisito de ambas computadoras el 2026-09-30; la incorporación de EQUIPO-02 no bloquea esta tarea. CI se incorpora en T-001c después de integrar la base.
- **Pruebas:** U (value object); ejecución manual del endpoint.
- **Evidencias:** salida de `dotnet --info` (versión), `dotnet test`, commit.
- **Riesgos:** versión de SDK distinta entre computadoras → `global.json` con `rollForward: latestFeature`.
- **Documentación:** README del BE; ESTADO_PROYECTO.
- **Conflictos:** es la base de todo el BE; nadie más toca la raíz del BE mientras esté activa.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-006 — Gobierno y automatización del desarrollo
- **Jira:** GS-72 (Tarea en GS-1, sin estimación). Recursos: GOBIERNO. No altera fechas ni estimaciones originales.
- **Estado:** COMPLETADA. Gobierno directo en `developer` publicado, probado y conciliado en Jira; la verificación posterior fue idempotente.
- **Resultado:** reglas permanentes, contribución en español, validación de commits sin reescritura silenciosa, automatización Jira idempotente y evidencia de Scrum/documentación.
- **Alcance:** AGENTS, protocolo, CONTRIBUTING, hooks/CI de gobierno y herramientas con pruebas. No cambia código de producto ni Word; coordinación concentra escrituras Jira y reservas.
- **Aceptación:** reglas coherentes en ambos repos, ejemplos válidos, hook y CI rechazan atribución/mensajes inválidos; sincronizador simula por defecto, limita GS, preserva campos protegidos, evita duplicados y exige evidencia para cerrar. Pruebas de errores/timeouts/cierre inválido y revisión independiente; verificar ejecución real del workflow y actualización Jira antes de cerrar.
- **Dependencias:** ninguna para gobierno; ambas ramas developer para cierre conjunto. Sincronizar copia frontend solo desde commit backend publicado.
- **Reversión:** revertir el commit concreto tras inspección, sin reescribir historial ni datos Jira humanos.

### T-006a — Aislar pruebas HTTP de User Secrets del host
- **Jira:** GS-74 · **Estado:** COMPLETADA_TECNICAMENTE, validación remota de la entrega en curso.
- **Resultado:** bootstrap de pruebas sin secretos personales, configuración controlada y entornos explícitos conservados; ejecutor reproducible con perfiles desechables limpio/adverso y regresión en CI.
- **Pruebas:** 171 unitarias y 256 integraciones aprobadas en cada perfil, sin omitidas. Los conteos 24/33 del reporte original son históricos.
- **Evidencia:** [aislamiento HTTP](../evidencias/T-006a/2026-12-17-aislamiento-http.md). El cierre Jira se realiza después de validar el SHA publicado.

### T-007 — PostgreSQL compartido, identidad persistente y migración portable
- **Jira:** GS-75 (subtarea de GS-3, sin estimación) · **Estado:** COMPLETADA · Complejidad: L · Riesgo: alto · Recursos: `SHARED-BE`, `MIGRACIONES`, `CONTRATO:identidad`, `INFRA`, `CI:BE`.
- **Resultado:** Supabase utilizado exclusivamente como PostgreSQL temporal de integración; esquema e historial EF portables; roles de propietario, migración y aplicación; Data Protection compartido por entorno; aprovisionamiento único de ADMIN; respaldo y restauración comprobados en PostgreSQL 17 limpio.
- **Alcance:** backend, persistencia, secretos, herramientas operativas y documentación. **Exclusiones:** Supabase Auth/Storage/Realtime/Data API; VPS productiva; datos reales sin autorización.
- **Dependencias:** T-001b, T-002, T-004. La rotación de la contraseña de propietario expuesta es una precondición humana para la conexión compartida, no para implementar y probar localmente.
- **Pasos:** 1) retirar semillas débiles y JWT versionado; 2) fijar esquema `assaylab` también para `__EFMigrationsHistory`; 3) añadir roles y privilegios idempotentes; 4) persistir Data Protection sin secretos; 5) crear herramienta de aprovisionamiento; 6) migración de una sola ejecución; 7) respaldo/restauración y manifiesto de documentos; 8) guía para dos computadoras.
- **Criterios:** cero secretos en Git; administrador no se sobrescribe; hashes Identity sobreviven restauración; dos instancias comparten Data Protection; usuario operativo no altera auditoría; migraciones desde cero y sobre base existente; restauración conserva conteos y restricciones.
- **Pruebas:** unitarias de aprovisionamiento, integraciones PostgreSQL, migración desde historial en `public`, privilegios, Data Protection entre proveedores y restauración en PostgreSQL 17.
- **Evidencias:** `docs/evidencias/T-007/`; comandos sanitizados, SHAs, resultados, limitaciones y simulación Supabase→VPS.
- **Reversión:** commits nuevos y migraciones hacia delante; nunca downgrade destructivo automático.

### T-008 — Saneamiento UX y lenguaje de producto
- **Ajuste local 2026-12-07:** estándar de títulos, etiquetas y encabezados
  verdes y texto de campos negro mediante reglas globales; mensajes semánticos
  y contraste de acciones conservados. 355 pruebas frontend, build y seguridad
  aprobados. Sin cambios de datos o lógica.
  [Evidencia](../evidencias/T-008/2026-12-07-estandar-colores-interfaz.md).
- **Jira:** GS-76 (subtarea de GS-4, sin estimación) · **Estado:** EN_PROGRESO · Complejidad: M · Riesgo: medio · Recursos: `SHARED-FE`, `CI:FE`.
- **Resultado:** paneles por rol con contenido operativo; sin permisos, conteos de roles, comentarios técnicos, textos de prototipo ni notificaciones ficticias; Angular 20 se mantiene.
- **Alcance:** layout, dashboard, navegación, estados de carga/vacío/error y textos. **Exclusiones:** implementar módulos de Sprint 2 todavía pendientes y rediseño total de identidad visual.
- **Dependencias:** T-003 y T-005.
- **Pasos:** inventariar contenido técnico/fijo; sustituir métricas por pendientes reales o vacíos honestos; eliminar contadores falsos; separar progresivamente el portal del layout interno; conservar guardas y rutas; probar cada rol.
- **Criterios:** ninguna pantalla expone permisos o jerga interna; sin botones engañosos; rutas existentes siguen funcionando; pruebas y build Angular 20 verdes; capturas por rol sanitizadas.
- **Pruebas:** unitarias de navegación y contenido por rol, build, seguridad de dependencias y recorrido Playwright de login/dashboard.
- **Evidencias:** `docs/evidencias/T-008/` y capturas seleccionadas; los crudos permanecen en `output/playwright/T-008/`.

### T-005b — Actualización mayor del frontend (cancelada)
- **Jira:** GS-73 (Subtarea de GS-4, sin estimación). Recursos liberados: SHARED-FE, CI:FE.
- **Estado:** CANCELADA por instrucción explícita del usuario el 2026-09-30: el proyecto conserva Angular 20 por coherencia con su documentación académica.
- **Resultado:** no se aplica una migración mayor ni se mezclan dependencias incompatibles con Angular 20. El commit de prueba de migración fue revertido en `d25fa69`; T-005 de saneamiento permanece como trabajo independiente.
- **Reapertura:** requiere nueva decisión humana, revisión de la documentación académica, compatibilidad de PrimeNG/Node/TypeScript y una tarea nueva o reactivación explícita de GS-73.

### T-001b — PostgreSQL, EF Core, migraciones y pruebas de integración
- **Jira:** GS-53 (subtarea de GS-3, sin estimación) · Sprint 1 · **Estado:** COMPLETADA · Complejidad: M · Riesgo: medio · Recursos: `MIGRACIONES`, `SHARED-BE`
- **Resultado:** `DbContext` con Npgsql, primera migración, `/health/ready` que verifica la base, proyecto `AssayLab.IntegrationTests` con Testcontainers que levanta PostgreSQL real y aplica migraciones, script/guía para PostgreSQL local de desarrollo.
- **Requisitos / fuentes:** S03 (PostgreSQL + EF Core); REQ-RNF-04; ARQUITECTURA §5, §13.
- **Alcance:** infraestructura de persistencia, convenciones (UUID v7, UTC, `xmin` como token de concurrencia, snake_case). **Exclusiones:** entidades de negocio (cada módulo las agrega).
- **Repos / componentes:** BE `Infrastructure/Persistence`, `tests/AssayLab.IntegrationTests`.
- **Dependencias:** T-001a.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `SEGURIDAD_DATOS`.
- **Pasos:** 1) Confirmar versión de PostgreSQL y Npgsql compatibles (documentación oficial) y registrar en ARQUITECTURA §2. 2) `DbContext`, convenciones, interceptor de fechas UTC. 3) Migración inicial. 4) Cadena de conexión por `user-secrets`/variables. 5) Testcontainers + prueba que migra y hace ida y vuelta. 6) `/health/ready`. 7) Documentar PostgreSQL local de desarrollo (contenedor solo para desarrollo, no despliegue).
- **Reglas / datos:** ningún secreto en `appsettings*.json` versionados.
- **Contratos:** `/health/ready` 200/503.
- **Casos:** base caída → 503; migración pendiente → la app no arranca en Staging/Production sin aplicar (política definida en el README).
- **Criterios:** `dotnet test` ejecuta pruebas de integración contra PostgreSQL real; migración aplicable a una base vacía.
- **Pruebas:** I (ida y vuelta, migración).
- **Evidencias:** salida de `dotnet test` con conteos; versión de PostgreSQL usada.
- **Riesgos / reversión:** migración inicial se puede recrear mientras no haya datos compartidos.
- **Documentación:** ARQUITECTURA §2 (versiones confirmadas), README.
- **Conflictos:** `MIGRACIONES` exclusivo.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-001c — CI del backend
- **Jira:** GS-54 (subtarea de GS-3, sin estimación) · Sprint 1 · **Estado:** COMPLETADA · Complejidad: S · Riesgo: bajo · Recursos: `CI:BE`
- **Resultado:** workflow de GitHub Actions que en PR y push a `developer` ejecuta restore, build y `dotnet test` (incluidas integraciones con PostgreSQL de servicio o Testcontainers) y publica el reporte de pruebas como artefacto; ignora commits de solo documentación/reservas.
- **Requisitos:** REQ-OPS-03; S03 §5.6.
- **Alcance:** CI. **Exclusiones:** CD, imágenes Docker (fase final).
- **Repos:** BE `.github/workflows/ci.yml`.
- **Dependencias:** T-001a (T-001b para pruebas de integración).
- **Responsable / revisor:** `INTEGRACION`; revisa `IMPLEMENTACION`.
- **Pasos:** 1) Workflow con `actions/setup-dotnet` usando `global.json`. 2) `paths-ignore: docs/**`. 3) Artefacto `.trx`. 4) Verificar una ejecución real en GitHub.
- **Criterios:** ejecución visible y verde en un PR a `developer`; un fallo de prueba pone el check en rojo.
- **Pruebas:** PR-CI-01.
- **Evidencias:** URL de la ejecución.
- **Riesgos:** repos privados con minutos limitados de Actions → registrar consumo.
- **Documentación:** README (insignia/estado CI).
- **Conflictos:** `CI` exclusivo.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-004 — Auditoría transversal (captura)
- **Jira:** GS-55 (subtarea de GS-3, sin estimación) · Sprint 1 · **Estado:** COMPLETADA · Complejidad: M · Riesgo: alto · Recursos: `SHARED-BE`, `MIGRACIONES`
- **Resultado:** tabla `auditoria_evento` append-only, servicio `IAuditoria` para acciones de negocio e interceptor de `SaveChanges` para entidades marcadas `[Auditable]` con antes/después; usuario de base sin `UPDATE/DELETE` sobre la tabla.
- **Requisitos:** REQ-AUD-01, REQ-AUD-03, REQ-AUD-04, REQ-SOL-06, REQ-RES-03; C-13.
- **Alcance:** captura. **Exclusiones:** pantalla de consulta (T-041).
- **Repos:** BE `Infrastructure/Auditoria`, `Application/Abstractions`.
- **Dependencias:** T-001b. Bloquea T-002 y todos los módulos.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `SEGURIDAD_DATOS`.
- **Pasos:** 1) Entidad y migración. 2) Interceptor con serialización JSON de propiedades cambiadas (excluyendo contraseñas/tokens). 3) Contexto de usuario, rol, IP y correlación. 4) Rol de base de datos restringido (script en migración o documentación para el entorno). 5) Pruebas.
- **Reglas / datos:** nunca registrar secretos ni contraseñas; fechas UTC; resultado `OK/RECHAZADO`.
- **Casos:** fallo al auditar → la transacción de negocio falla (no hay acción crítica sin auditoría).
- **Criterios:** una modificación de entidad auditable genera un evento con antes/después; `UPDATE` sobre auditoría con el usuario de la app falla.
- **Pruebas:** PR-AUD-01 (parcial, con entidad de prueba), PR-AUD-02.
- **Evidencias:** salida de pruebas.
- **Riesgos:** volumen de auditoría → índice por (entidad, id) y fecha.
- **Documentación:** ARQUITECTURA §12 si cambia algo.
- **Conflictos:** `SHARED-BE`, `MIGRACIONES`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-002 — Identidad, roles, permisos y gestión de usuarios (API)
- **Perfil local 2026-11-30:** nombre/correo administrables y perfil propio reautenticado; misma identidad/portal, revocación de JWT/refresh y tokens al cambiar credenciales. Contacto vigente para nuevas solicitudes/comunicaciones sin reescribir snapshots. Sin migración; 110 unitarias, 94 backend seleccionadas y PostgreSQL con rollback para seis roles aprobados. HTTP aislado pendiente de Docker; sin commit/push. [Evidencia](../evidencias/T-002-perfil-cuenta-20261130.md).
- **Ampliación local 2026-11-30:** creación de roles protegida por `USUARIOS_GESTIONAR`, catálogo de permisos/requisitos y claims persistidos sin migración. Autorización y sesión resuelven permisos vigentes; creación/asignación/administración impiden delegación superior. PostgreSQL con rollback y suites de lógica/contrato aprobados; regresiones HTTP compiladas, pendientes de Docker. Sin commit/push ni cambio de Jira. [Evidencia](../evidencias/T-041/2026-11-30-roles-personalizados-auditoria-granular.md).
- **Jira:** GS-2 (US 1.1) + parte de GS-3 · Sprint 1 · **Estado:** COMPLETADA TÉCNICAMENTE (2026-10-15; pruebas API y recorrido por cinco roles) · Complejidad: L · Riesgo: alto · Recursos: `SHARED-BE`, `MIGRACIONES`, `CONTRATO:identidad`
- **Resultado:** Identity con roles de §1 de requisitos y permisos de ARQUITECTURA §7 sembrados; endpoints: login, refresh (cookie HttpOnly), logout, `me`, cambio de clave, activación/recuperación con token de un uso. Antes de T-022, el proveedor local escribe archivos `.eml` privados fuera de Git con permisos restringidos; nunca imprime enlaces, contraseñas ni tokens en logs. Incluye CRUD de usuarios (crear, editar, deshabilitar; sin eliminar), asignación de roles, bloqueo por intentos, políticas por permiso y CORS por configuración.
- **Requisitos:** REQ-ACC-01…06, REQ-ADM-01, REQ-OPS-04; D-08, D-17.
- **Alcance:** API. **Exclusiones:** UI (T-003), cuentas de cliente automáticas (T-021).
- **Repos:** BE `Modules/Identidad`, `Api/Auth`.
- **Dependencias:** T-004.
- **Responsable / revisor:** `IMPLEMENTACION`; revisan `SEGURIDAD_DATOS` y `ARQUITECTURA`.
- **Pasos:** 1) Publicar contrato OpenAPI de identidad antes de implementar (permite a T-003 avanzar). 2) Identity + JWT (clave desde secreto). 3) Semilla de roles/permisos y de un ADMIN inicial desde variables de entorno (sin contraseña fija en código). 4) Endpoints. 5) Políticas por permiso. 6) Auditoría de login, fallos, cambios de rol. 7) Pruebas de matriz.
- **Reglas:** `requiere_cambio_clave` para cuentas creadas por el sistema; contraseñas con política mínima; no revelar si un correo existe en recuperación.
- **Contratos:** `POST /api/v1/auth/login` → `{accessToken, expiresIn, usuario:{id, nombre, email, roles, permisos, requiereCambioClave}}` + cookie refresh; `POST /api/v1/auth/refresh`; `POST /api/v1/auth/logout`; `GET /api/v1/auth/me`; `POST /api/v1/auth/cambiar-clave`; `POST /api/v1/auth/recuperar`, `POST /api/v1/auth/restablecer`; `GET/POST/PUT /api/v1/usuarios`, `POST /api/v1/usuarios/{id}/deshabilitar`.
- **Casos:** credenciales erróneas → 401 genérico; usuario deshabilitado → 401; bloqueo → 423/401 con mensaje genérico; refresh reutilizado → revocar la familia.
- **Criterios:** PR-ACC-01…05 aprobadas en A; no existe endpoint de eliminación de usuarios.
- **Pruebas:** U (políticas), A (matriz), I (bloqueo, refresh).
- **Evidencias:** reporte de pruebas; OpenAPI publicado.
- **Riesgos / reversión:** cambios de esquema de Identity son costosos → revisión de `SEGURIDAD_DATOS` antes de integrar.
- **Documentación:** ARQUITECTURA §7 (si cambia la matriz), `contracts/openapi.v1.json`.
- **Conflictos:** `CONTRATO:identidad` con T-003 (consumidor).
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-005 — Saneamiento del frontend y CI FE
- **Jira:** GS-56 (subtarea de GS-4, sin estimación) · Sprint 1 · **Estado:** COMPLETADA · Complejidad: M · Riesgo: medio · Recursos: `SHARED-FE`, `CI:FE`
- **Resultado:** FE sin restos del proyecto anterior ni registro público; sin `clientSecret`; prueba unitaria corregida; decisión D-07 aplicada (SSR desactivado si se aprueba); `engines`/`.nvmrc`; workflow de CI FE (build + test headless) sobre `developer`; `README` con el flujo de ramas `main`/`developer` (D-01) indicando que `develop` está en desuso.
- **Requisitos:** C-08, DEF-02, DEF-05, DEF-06, REQ-OPS-03, D-07.
- **Alcance:** limpieza y CI. **Exclusiones:** login real (T-003); rediseño visual.
- **Repos:** FE `src/app/modules/register`, `parametros`, `core/services/parametro.service.ts`, `environments/*`, `app.spec.ts`, `angular.json`, `server.ts`, `.github/workflows/ci.yml`.
- **Dependencias:** ninguna.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa otra sesión.
- **Pasos:** 1) Línea base (build + test). 2) Eliminar `register` y su ruta; eliminar `parametros` heredado si no se reutiliza (o dejarlo fuera de rutas con nota). 3) Quitar configuración OAuth del SPA. 4) Aplicar D-07. 5) Corregir `app.spec.ts` para lo que realmente renderiza la app. 6) CI. 7) Verificar build + test.
- **Criterios:** `ng build` OK; `ng test` 100 % aprobadas; no hay textos "Foodie/Restaurante/Beneficios" en `src/`; no hay `clientSecret`; CI verde en un PR.
- **Pruebas:** UF; PR-CI-01 (FE).
- **Evidencias:** salida de build/test antes y después.
- **Riesgos:** desactivar SSR cambia `angular.json`/`server.ts` → revertir es un solo commit.
- **Documentación:** README FE.
- **Conflictos:** `SHARED-FE` con T-003 (serializar: T-005 primero).
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-003 — Login real, guardas y menú por rol (FE) + UI de usuarios
- **UI/UX local 2026-12-01:** perfil sin desbordamiento, menú móvil en diálogo nativo con foco/cierre y navegación accesible; layout, portal, tablas y formularios responsive. 299 frontend, build, seguridad y audit de producción (0 vulnerabilidades) aprobados; cinco anchos DOM/CSS sintéticos, no aceptación visual. Frontend 460/API 5800 disponibles con proxy temporal y correo/semillas seguros. Sin commit/push. [Evidencia](../evidencias/T-041/2026-12-01-ui-responsive-transversal.md).
- **Perfil local 2026-11-30:** Mi perfil para todos los roles, incluido portal; edición administrativa de correo, contraseña actual para cambios propios, reingreso con aviso al renovar credenciales y protección ante refresh tardío. 285 frontend aprobadas, build/control preventivo correctos; aceptación visual pendiente. [Evidencia](../evidencias/T-002-perfil-cuenta-20261130.md).
- **Ampliación local 2026-11-30:** pestaña Crear rol con nombre, responsabilidad, casillas por módulo, requisitos automáticos y bloqueos de delegación; conserva el formulario de usuario y ofrece el perfil sin asignarlo automáticamente. Navegación del auditor personalizado y corrección por permisos efectivos. 276 frontend aprobadas, incluidas comprobaciones DOM; aceptación visual pendiente. Solo local. [Evidencia](../evidencias/T-041/2026-11-30-roles-personalizados-auditoria-granular.md).
- **Jira:** GS-4 (Tarea 1.1.2) + UI de GS-2 · Sprint 1 · **Estado:** COMPLETADA TÉCNICAMENTE (2026-10-15; guardas, menús y URL directa por rol) · Complejidad: L · Riesgo: alto · Recursos: `SHARED-FE`
- **Resultado:** login contra la API real; eliminación de `admin/admin` (DEF-01); token de acceso en memoria y refresh por cookie; interceptor de refresh; guardas por permiso en cada ruta (DEF-07); menú y dashboard inicial por rol; pantalla de cambio obligatorio de clave; pantallas de administración de usuarios (listar, crear, editar, deshabilitar, asignar roles).
- **Requisitos:** REQ-ACC-01, 02, 05, 06; REQ-ADM-01.
- **Alcance:** FE. **Exclusiones:** portal del cliente (T-021).
- **Repos:** FE `core/services/auth.service.ts`, `core/guards`, `core/interceptors`, `layout/main-layout`, `modules/login`, nuevo `modules/admin/usuarios`.
- **Dependencias:** T-005; contrato de T-002 (se puede avanzar con mock); integración real requiere T-002 integrada.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `SEGURIDAD_DATOS`.
- **Pasos:** 1) Línea base. 2) Reescribir `AuthService` según contrato. 3) Guardas `permisoGuard('X')`. 4) Menú declarativo por permiso. 5) Pantallas de usuarios con componentes `shared`. 6) Pruebas UF. 7) E2E de login por rol cuando T-002 esté integrada.
- **Casos:** 401 → refresh una vez → login; 403 → mensaje; clave temporal → forzar cambio.
- **Criterios:** no existe login sin backend; cada rol ve solo su menú; acceso directo por URL a una ruta sin permiso redirige; PR-ACC-06 aprobada.
- **Pruebas:** UF (servicio, guardas, menú), E (login por rol).
- **Evidencias:** reporte de pruebas; par `BE@sha + FE@sha` probado.
- **Riesgos:** cookies entre `localhost:4200` y `:5000` en desarrollo → proxy de desarrollo de Angular (`proxy.conf.json`) para mismo origen.
- **Documentación:** README FE (proxy de desarrollo).
- **Conflictos:** `SHARED-FE`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-010 — Catálogo: casos de estudio, análisis y precios versionados
- **Jira:** GS-57 (subtarea de GS-9, sin estimación) · Sprint 1 · **Estado:** COMPLETADA TÉCNICAMENTE (2026-10-15; permisos positivos/negativos y UI comprobados) · Complejidad: L · Riesgo: medio · Recursos: `MIGRACIONES`, `CONTRATO:catalogo`
- **Resultado:** entidades `caso_estudio`, `analisis`, `caso_estudio_analisis`, `lista_precio`, `precio_analisis`; API de consulta (para secretaria) y administración (ADMIN/DIRECCION_TECNICA); UI mínima de administración de análisis y lista de precios (nueva versión, activar); semilla de datos **de prueba** y cargador desde `docs/insumos/catalogo_analisis.csv` cuando exista (T-000).
- **Requisitos:** REQ-SOL-02, REQ-SOL-03, REQ-COT-02, REQ-ADM-02, REQ-ADM-03.
- **Alcance:** catálogo y precios. **Exclusiones:** fórmulas (T-033), plantillas (T-023).
- **Repos:** BE `Modules/Catalogo`; FE `modules/admin/catalogo`.
- **Dependencias:** T-001b, T-002; datos reales T-000.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `ARQUITECTURA`.
- **Pasos:** contrato → dominio (precio vigente único por fecha) → migración → API → UI → semilla → pruebas.
- **Reglas:** una lista de precios nueva no modifica la anterior; solo una vigente a la vez; análisis con `tiene_formula=false` se marca como "valor directo al informe".
- **Contratos:** `GET /api/v1/catalogo/casos-estudio`, `GET /api/v1/catalogo/casos-estudio/{id}/analisis`, `GET/POST/PUT /api/v1/catalogo/analisis`, `GET/POST /api/v1/catalogo/listas-precio`, `POST /api/v1/catalogo/listas-precio/{id}/activar`.
- **Casos:** activar lista con análisis sin precio → 422.
- **Criterios:** la secretaria obtiene análisis por caso; el precio vigente se resuelve por fecha; activar una lista nueva no altera nada emitido (verificado en T-013).
- **Pruebas:** U (vigencia), I, A (permisos), UF.
- **Evidencias:** reporte; semilla aplicada.
- **Riesgos:** estructura real del catálogo desconocida (D-05) → modelo revisable al llegar T-000.
- **Documentación:** ARQUITECTURA §5 si cambia el modelo.
- **Conflictos:** `MIGRACIONES`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-011 — Solicitud de análisis: dominio, API y número de orden
- **Jira:** GS-6 (US 1.2) · Sprint 1 · **Estado:** COMPLETADA TÉCNICAMENTE (formato S09 y reglas sintéticas; validación institucional queda en T-000) · Complejidad: L · Riesgo: medio · Recursos: `MIGRACIONES`, `CONTRATO:solicitudes`
- **Resultado:** entidades `cliente`, `solicitud`, `muestra`, `solicitud_analisis`, `secuencia_orden`; asignación transaccional del número de orden (D-04, formato parametrizable); estados `BORRADOR/INCOMPLETA/COMPLETA`; validación de mínimos con lista de faltantes; edición con auditoría.
- **Requisitos:** REQ-SOL-01, 04, 05, 06; DEF-04; D-04, D-29.
- **Alcance:** API y dominio. **Exclusiones:** UI (T-012); cotización (T-013).
- **Repos:** BE `Modules/Clientes`, `Modules/Solicitudes`, `Modules/Numeracion`.
- **Dependencias:** T-002, T-004, T-010.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `ARQUITECTURA`.
- **Pasos:** 1) Contrato OpenAPI (campos exactos de REQ-SOL-01). 2) Dominio y reglas de mínimos (definir la lista mínima con la secretaria: por defecto datos de facturación, datos de informe, nombre de muestra y al menos un análisis). 3) Numeración con bloqueo de fila. 4) Migración. 5) Endpoints. 6) Pruebas, incluida concurrencia.
- **Reglas / permisos:** `SOLICITUD_REGISTRAR/EDITAR`; cliente reutilizado por RUC/CI; bloques condicionales obligatorios solo si aplica el tipo (notificación sanitaria, superficies, desinfectantes).
- **Contratos:** `POST /api/v1/solicitudes`, `GET /api/v1/solicitudes/{id}`, `PUT /api/v1/solicitudes/{id}` (If-Match), `POST /api/v1/solicitudes/{id}/validar` → `{completa, faltantes[]}`, `GET /api/v1/clientes?identificacion=`.
- **Casos:** normal (completa); alternativo (incompleta, luego completada); error (edición concurrente → 412; RUC/CI con formato inválido → 422).
- **Criterios:** PR-SOL-01, 03, 04 aprobadas; el número no cambia al editar; toda edición deja evento de auditoría.
- **Pruebas:** U, I (concurrencia de numeración), A.
- **Evidencias:** reporte; OpenAPI.
- **Riesgos / migración:** formato de número por confirmar → guardar número como texto + año + secuencia.
- **Documentación:** matriz de trazabilidad.
- **Conflictos:** `MIGRACIONES`; `CONTRATO:solicitudes` con T-012.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-012 — Solicitud de análisis: interfaz según formato real
- **Cambio local posterior 2026-12-08:** se retira Servicio y oferta por petición
  expresa. Quedan cuatro pasos; backend ya no exige tipo de servicio y conserva
  los metadatos antiguos. Se amplía Cotización con historial de pagadas y PDF
  emitido conservado. No modifica estados de Jira ni sustituye integración HTTP.
  [Evidencia T-012/T-014/T-020/T-024](../evidencias/T-014/2026-12-08-solicitud-sin-servicio-historial-cotizaciones.md).
- **Ampliación local 2026-12-08 (matriz respondida):** identificación compartida
  hasta OT, recepción exclusiva de OT, parámetros organolépticos sin resultados
  comerciales y fechas automáticas por evento. Sincronización final con huella
  de origen y versiones conservadas. 162 unitarias BE, 364 FE, 34 documentos y
  17 OpenAPI aprobadas; HTTP PostgreSQL pendiente por Docker no disponible.
  No modifica estados históricos de Jira ni equivale a despliegue.
  [Matriz y evidencia transversal T-011/T-012/T-014/T-030/T-031/T-050](../evidencias/T-050/2026-12-08-matriz-validada-flujo-compartido.md).
- **Ajuste local 2026-12-07 (fechas):** selectores compartidos sin escritura,
  confirmación explícita, tres precisiones sin «Dato documental». Presentación
  `DD-MM-YYYY`, `MM-YYYY` o `DD-MM-YYYY / hh:mm am/pm`, también en informes PDF
  nuevos. 345 pruebas FE, 150 unitarias BE y 11 de generación aprobadas.
  [Evidencia](../evidencias/T-012/2026-12-07-selector-fechas-sin-escritura.md).
- **Jira:** GS-7 (Tarea 1.2.1) · Sprint 1 · **Estado:** COMPLETADA TÉCNICAMENTE (recorrido S09 persistente y capturas; aceptación institucional queda en T-000) · Complejidad: L · Riesgo: medio
- **Resultado:** formulario por secciones que replica el formato S09 (rev. 01, 16/01/2024), con bloques condicionales, selector de caso de estudio y marcado de análisis, guardado como borrador, validación con faltantes resaltados, listado de solicitudes con filtros y edición.
- **Requisitos:** REQ-SOL-01…04; DEF-03, DEF-04; C-09.
- **Alcance:** FE. **Exclusiones:** cotización.
- **Repos:** FE `modules/solicitud` (reescritura), servicios `core/services/solicitudes.service.ts`.
- **Dependencias:** T-003; contrato T-011 (mock permitido); integración con T-011 y T-010 integrados.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `QA` con la secretaria (validación de campos).
- **Pasos:** línea base → modelo según contrato → formulario reactivo con `shared/components` → caso de estudio y análisis → borrador/validar → listado → UF → E.
- **Casos:** faltan datos → se guarda como incompleta y se indican campos; cambio de caso de estudio con análisis marcados → confirmar antes de limpiar.
- **Criterios:** todos los campos de REQ-SOL-01 presentes; ningún número generado en el cliente; PR-SOL-01/02 en E aprobadas.
- **Pruebas:** UF, E.
- **Evidencias:** capturas sin datos reales; par BE+FE.
- **Riesgos:** formulario largo → secciones plegables y guardado de borrador.
- **Documentación:** manual de usuario (insumo para T-054).
- **Conflictos:** ninguno exclusivo.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.
- **Ajuste 2026-12-07:** el paso 5 muestra solo `Código — Nombre` en catálogo y
  seleccionados, sin método ni unidad; búsqueda, paginación, secciones y
  metadatos internos se conservan. 325 pruebas frontend aprobadas.
  [Evidencia](../evidencias/T-012/2026-12-07-paso5-solo-codigo-nombre.md).
- **Ajuste 2026-12-07:** se retiró el paso 6 de entrega; el asistente termina en
  Análisis con «Generar solicitud de análisis», que valida, guarda y envía al
  cliente. Entrega digital por defecto sin pedirla; correo de revisión visible
  al editar. 327 pruebas frontend aprobadas.
  [Evidencia](../evidencias/T-012/2026-12-07-solicitud-sin-paso-entrega.md).
- **Ajuste 2026-12-07:** el paso 4 pasa a llamarse **Muestra** y admite una sola
  ficha, sin agregar ni quitar. Se retiraron la guía «Así se corresponden tus
  datos con el informe», marca, cantidad prevista, conservación prevista,
  observaciones, tipo de envase, contenido declarado, información sanitaria,
  muestreo de superficie, validación de desinfectante y los campos de recepción
  y ejecución. La ficha queda en una columna con el orden muestra, descripción,
  lote/identificación, fechas de elaboración y vencimiento, fecha/hora de toma,
  lugar de toma, responsable, muestra tomada por y fecha de recepción; ningún
  campo es obligatorio. **Características organolépticas** solo pide el
  parámetro en modo muestra. `Faltantes()` deja de exigir cantidad y
  conservación. Además, todas las fechas de la SPA se muestran e ingresan como
  **DD-MM-AAAA** con formato global, pipe `fechaApp` y `app-fecha-input`.
  [Evidencia](../evidencias/T-012/2026-12-07-paso4-muestra-unica.md).

### T-015 — Motor de cálculo de la cotización
- **Jira:** GS-9 (Tarea 1.3.1) · Sprint 1 · **Estado:** COMPLETADA · Complejidad: S · Riesgo: medio
- **Resultado:** servicio de dominio puro que calcula subtotal por línea, descuento, impuesto y total con `decimal` y redondeo definido; parametrizable según D-06.
- **Requisitos:** REQ-COT-03; D-06.
- **Alcance:** dominio. **Exclusiones:** persistencia.
- **Repos:** BE `Domain/Cotizaciones`.
- **Dependencias:** T-001a.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `QA`.
- **Pasos:** casos de prueba primero (tabla de ejemplos) → implementación → propiedades (total = suma de líneas − descuento + impuesto).
- **Casos:** cantidad 0 o negativa → error; descuento > subtotal → error.
- **Criterios:** PR-COT-03 aprobada; sin `double`.
- **Pruebas:** U.
- **Evidencias:** reporte.
- **Riesgos:** reglas tributarias sin confirmar → parámetros con valor por defecto 0 hasta D-06.
- **Documentación:** DECISIONES D-06 si se confirma.
- **Conflictos:** ninguno.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-013 — Cotización: generación, emisión y estados (API)
- **Jira:** GS-8 (US 1.3) · Sprint 1 · **Estado:** COMPLETADA (`2356c2d`, QA y CI aprobados) · Complejidad: L · Riesgo: alto · Recursos: `MIGRACIONES`, `CONTRATO:cotizaciones`
- **Resultado:** `cotizacion` y `cotizacion_linea` con precio congelado; crear borrador desde solicitud `COMPLETA` precargando análisis marcados; agregar/quitar ítems; emitir (congela, versión `V1`, estado `EMITIDA`, solicitud `COTIZADA`); consulta por número de orden.
- **Requisitos:** REQ-COT-01, 02, 06; REQ-OT-01 (regla base).
- **Alcance:** API. **Exclusiones:** PDF (T-023), envío de correo y portal (T-021), recotización (T-020).
- **Repos:** BE `Modules/Cotizaciones`.
- **Dependencias:** T-011, T-010, T-015.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `SEGURIDAD_DATOS` (inmutabilidad).
- **Pasos:** contrato → dominio y máquina de estados (ARQUITECTURA §6.2) → migración → endpoints → pruebas de inmutabilidad.
- **Contratos:** `POST /api/v1/solicitudes/{id}/cotizaciones` (borrador), `PUT /api/v1/cotizaciones/{id}` (solo borrador), `POST /api/v1/cotizaciones/{id}/emitir` (Idempotency-Key), `GET /api/v1/cotizaciones/{id}`, `GET /api/v1/procesos/{numeroOrden}/cotizaciones`.
- **Casos:** solicitud incompleta → 422; editar emitida → 409; doble emisión → misma respuesta (idempotencia).
- **Criterios:** PR-COT-01, 02, 05 aprobadas; cambiar un precio tras emitir no altera la emitida.
- **Pruebas:** U, I, A.
- **Evidencias:** reporte.
- **Riesgos:** snapshot incompleto → incluir en `cotizacion` los datos de cliente usados.
- **Documentación:** OpenAPI.
- **Conflictos:** `MIGRACIONES`; `CONTRATO:cotizaciones` con T-014, T-020.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-014 — Cotización: interfaz de armado
- **Jira:** GS-8 (US 1.3, parte UI) · Sprint 1 · **Estado:** COMPLETADA (`9e8a5cf`, QA, CI y navegador aprobados) · Complejidad: M · Riesgo: medio
- **Resultado:** pantalla para armar la cotización "haciendo clic y agregando" ítems del catálogo con costos, ver totales en vivo, guardar borrador y emitir; reutiliza la maqueta `cotizacion` como referencia visual.
- **Requisitos:** REQ-COT-01, 03.
- **Repos:** FE `modules/cotizacion` (nuevo; retira la pantalla estática correspondiente de `flujo-laboratorio`).
- **Dependencias:** contrato T-013; T-012.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `QA`.
- **Pasos:** línea base → servicio → pantalla → UF → E con BE integrado.
- **Casos:** emitir sin ítems → deshabilitado + 422 del servidor; conflicto de edición → recargar.
- **Criterios:** totales iguales a los del servidor; emitida queda de solo lectura.
- **Pruebas:** UF, E (PR-COT-01).
- **Evidencias:** par BE+FE.
- **Conflictos:** ninguno exclusivo.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-016 — Calidad MVP 1
- **Jira:** GS-10 (US 1.4) + GS-11 (Tarea 1.4.1) · Sprint 1 · **Estado:** COMPLETADA (reporte R1 y dictamen independiente publicados) · Complejidad: M · Riesgo: medio
- **Resultado:** release R1 verificado: suites U/I/A/UF completas, E de login por rol → solicitud → cotización emitida, checklist de release (S03 Tabla 32), defectos registrados; configuración de Playwright para E2E.
- **Requisitos:** R1 de S03 Tabla 25; PR-ACC-*, PR-SOL-*, PR-COT-01…03, 05.
- **Alcance:** pruebas y reporte. **Exclusiones:** corregir defectos (se crean tareas `fix`).
- **Repos:** FE `e2e/` (o repo de pruebas dentro del FE), BE pruebas.
- **Responsable / revisor:** `QA` (sesión distinta a las implementadoras); revisa `COORDINACION`.
- **Pasos:** fijar par `BE@sha + FE@sha` → ejecutar todo → reporte en `ESTADO_PROYECTO.md` §4 → defectos a Jira.
- **Criterios:** sin defectos críticos abiertos; reporte publicado.
- **Evidencias:** reporte con conteos y commits.
- **Conflictos:** ninguno.
- **Traspaso:** reporte parcial en `ENTREGAS.md`.

### T-020 — Versionamiento y recotización
- **Jira:** GS-12 (US 2.1) + GS-13 (Tarea 2.1.1) · Sprint 2 · **Estado:** COMPLETADA TÉCNICAMENTE (`c678e21`, `fbaa720`, corrección contractual `78eef26`, CI, QA y E2E aprobados) · Complejidad: L · Riesgo: alto · Recursos: `MIGRACIONES`, `CONTRATO:cotizaciones`
- **Resultado:** crear versión `Vn+1` desde una versión `RECOTIZACION_SOLICITADA` (o por decisión interna), copiando líneas editables; al emitir la nueva, la anterior pasa a `REEMPLAZADA`; historial de versiones con motivo; una sola vigente por número de orden.
- **Requisitos:** REQ-COT-04, 06, 07; REQ-INF-06 (principio de inmutabilidad).
- **Alcance:** API + UI de historial (la maqueta `versiones-cotizacion` como referencia). **Exclusiones:** envío del correo (T-021/T-022).
- **Repos:** BE `Modules/Cotizaciones`; FE `modules/cotizacion/versiones`.
- **Dependencias:** T-013.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `SEGURIDAD_DATOS`.
- **Pasos:** contrato → reglas de versión → restricción única parcial (una vigente) → endpoints → UI → pruebas.
- **Contratos:** `POST /api/v1/cotizaciones/{id}/nueva-version` (motivo obligatorio), `GET /api/v1/procesos/{numeroOrden}/cotizaciones` (historial).
- **Casos:** nueva versión desde `APROBADA` → 409; dos nuevas versiones concurrentes → una falla (409).
- **Criterios de aceptación:** PR-COT-04 aprobada (versión anterior idéntica, incluido el hash de su PDF cuando T-023 exista).
- **Pruebas:** U, I, A, UF.
- **Evidencias:** reporte de pruebas con commits.
- **Riesgos / migración:** agrega columnas a `cotizacion` → migración aditiva; reversión = migración `Down` sin datos de producción.
- **Documentación:** OpenAPI; matriz.
- **Conflictos:** `MIGRACIONES`, `CONTRATO:cotizaciones`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-022 — Bandeja de salida de correo y plantillas de correo
- **Jira:** GS-58 (subtarea de GS-14, sin estimación) · Sprint 2 · **Estado:** COMPLETADA (`0f78805`; CI `38765809034`/`38765809267`, 33/33 unitarias y 61/61 integraciones) · Complejidad: M · Riesgo: alto · Recursos liberados: `SHARED-BE`, `MIGRACIONES`
- **Resultado:** tabla `correo_salida`, puerto `IProveedorCorreo` con implementación de desarrollo (escribe `.eml` en una carpeta privada fuera de Git y registra solo metadatos no sensibles), worker `BackgroundService` con reintentos exponenciales y `FOR UPDATE SKIP LOCKED`, clave de idempotencia única, plantillas versionadas (activación, cotización, recotización, vista previa, informe final y recuperación), reintento manual y notificación ante `FALLIDO`.
- **Requisitos:** REQ-NOT-02, REQ-POR-02 (mecanismo); C-11; D-03.
- **Alcance:** mecanismo. **Exclusiones:** cuenta/dominio Brevo definitivos y operación corporativa (T-051/T-056).
- **Repos:** BE `Modules/Notificaciones/Correo`.
- **Dependencias:** T-001b, T-004.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `SEGURIDAD_DATOS` (datos sensibles en correos).
- **Pasos:** entidad y migración → worker → proveedor de desarrollo → plantillas → endpoint de reintento (`POST /api/v1/correos/{id}/reintentar`) → pruebas.
- **Reglas:** fuera de producción solo se envía a destinatarios de una lista permitida; los adjuntos se referencian por `archivo_id`.
- **Casos:** proveedor caído → reintentos → `FALLIDO` + notificación; misma clave de idempotencia → no duplica.
- **Criterios de aceptación:** PR-MAIL-01 y PR-MAIL-02 aprobadas.
- **Pruebas:** I.
- **Evidencias:** reporte.
- **Riesgos:** envío de correos reales desde desarrollo → proveedor de desarrollo por defecto.
- **Documentación:** ARQUITECTURA §11 si cambia.
- **Conflictos:** `SHARED-BE`, `MIGRACIONES`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-023 — Motor documental: plantillas versionadas, PDF y archivos (cotización)
- **Ajuste local 2026-12-07 (informe/SAE):** logo SAE opcional a la derecha de
  la cabecera, repetido en anexos; sin imagen se conserva el diseño anterior.
  Editor de carga/eliminación y distribución; recurso solicitado cargado en
  plantilla activa de informe V4, sin reescribir históricos. 347 pruebas FE,
  150 unitarias BE y 21 de documentos/plantillas aprobadas.
  [Evidencia](../evidencias/T-023/2026-12-07-logo-sae-opcional.md).
- **Jira:** GS-59 (subtarea de GS-15, sin estimación) · Sprint 2 · **Estado:** COMPLETADA_TECNICAMENTE (formato real de T-000 pendiente) · Complejidad: XL · Riesgo: alto · Recursos: `PLANTILLAS`, `SHARED-BE`, `MIGRACIONES`
- **Resultado:** ADR del motor PDF (D-23) con prueba de concepto; `plantilla_documento` versionada; `archivo` con almacenamiento en volumen y SHA-256; renderizado del PDF de cotización al emitir (asociado a `cotizacion.documento_id`); descarga autenticada; UI de administración para cargar y activar versiones de plantilla (`PLANTILLAS_GESTIONAR`).
- **Requisitos:** REQ-COT-05, REQ-ADM-02, REQ-INF-06; D-13, D-23.
- **Alcance:** motor + plantilla de cotización. **Exclusiones:** plantillas de OT (T-044) e informes (T-042, T-050).
- **Repos:** BE `Modules/Documentos`, `Infrastructure/Almacenamiento`, `Infrastructure/Pdf`; FE `modules/admin/plantillas`.
- **Dependencias:** T-013; formato de cotización (X02) para la versión real (mientras tanto, plantilla provisional marcada "BORRADOR – NO OFICIAL").
- **Responsable / revisor:** `ARQUITECTURA` (ADR) + `IMPLEMENTACION`; revisa `SEGURIDAD_DATOS`.
- **Pasos:** ADR con criterios (fidelidad, editabilidad por admin, peso en contenedor, licencia) → implementación → PDF de cotización → pruebas de inmutabilidad y hash.
- **Casos:** plantilla con error de sintaxis → 422 al activar; archivo alterado en disco → hash no coincide → descarga bloqueada y alerta.
- **Criterios de aceptación:** PDF de cotización generado al emitir; cambiar la plantilla no cambia PDFs previos (PR-DOC-03, PR-INF-06 parcial); PR-DOC-01 pendiente de aprobación de la empresa.
- **Pruebas:** I, A, M.
- **Evidencias:** ADR, reporte, PDF de ejemplo con datos ficticios.
- **Riesgos:** motor pesado en contenedor → evaluar en el ADR el impacto en T-055a.
- **Documentación:** `docs/adr/0001-motor-pdf-cotizaciones.md`; `docs/evidencias/T-023/cierre-tecnico-20261015.md`; ARQUITECTURA §8.
- **Ampliación local 2026-12-07, sin publicar:** plantilla aportada implementada,
  editor/vista previa, módulo institucional versionado y diez borradores V2
  preparados tras dos migraciones autorizadas. 4474 total USD 213,90; DetSA de
  4722 Por confirmar, emisión bloqueada. 121 unitarias, 80 backend seleccionadas
  y 309 frontend aprobadas; diez PDF cotejados por texto/geometría. Históricos
  intactos, sin emisión/correo. Pendientes adecuación/regresión HTTP Docker,
  aceptación humana y despliegue. No cambia el estado histórico de Jira.
  [Evidencia](../evidencias/T-023/2026-12-06-cotizacion-oficial.md).
- **Corrección posterior solicitada:** identidad fija Oferta de servicios/Informe
  de resultados, cinco/dos textos editables y subsecciones separadas de logo y
  firma/sello para ambos. TAB-NUT fuera de Plantillas y visible como Ya agregado
  en el buscador comercial. Recursos institucionales de fuentes oficiales cargados
  en dos versiones nuevas sin reescribir históricos. 121/86/316 pruebas aprobadas,
  20 PDF privados cotejados. Sin emisión/correo ni commit/push.
  [Detalle y pendientes](../evidencias/T-023/2026-12-07-ajuste-plantillas-y-tabla-nutricional.md).
- **Ajuste del pie del informe:** texto completo confirmado por el usuario en
  nueva plantilla V3, sin cambiar logos ni credenciales. Diez PDF privados,
  24 páginas con el pie íntegro; históricos intactos. Solo configuración,
  sin nueva migración ni emisión/correo.
- **Código comercial vigente:** por corrección posterior del usuario se usa
  **TN**, no TAB-NUT. Fórmula directa/comercial TN V1, una línea sustituida en
  4474 y duplicado/fórmula retirados del uso activo, con históricos y TNFDA
  intactos. OT excluye TN por código y marca; no agregarlo a otros expedientes
  automáticamente. [Evidencia](../evidencias/T-023/2026-12-07-unificacion-tabla-nutricional-tn.md).
- **Ficha de variantes al cotizar:** selector y comparador con nombre/versión,
  tipo, expresión final, método y límite; consulta histórica por ID sin
  modificar snapshots. 130/93/324 pruebas aprobadas; sin guardar/emitir al
  consultar ni cambiar precios. [Evidencia](../evidencias/T-023/2026-12-07-ficha-formulas-cotizacion.md).
- **Contacto del 4474 y PDF vigentes (2026-12-08):** el documento 4474 usa el
  correo y teléfono indicados por el usuario y conserva los importes de la
  referencia (total USD 213,90). Nueve expedientes reemitidos como V2 con la
  plantilla V5; los PDF V1 quedan reemplazados e intactos. 4722 sigue bloqueado
  por el precio DetSA. Se amplió la columna «Método». 164 unitarias, 61
  seleccionadas BE y 370 FE aprobadas; OpenAPI regenerado. Sin correos ni
  commit/push. [Evidencia](../evidencias/T-023/2026-12-08-contacto-4474-y-pdf-vigentes.md).
- **Conflictos:** `PLANTILLAS`, `SHARED-BE`, `MIGRACIONES`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-028 — Manual guía del cliente v1
- **Jira:** GS-60 (subtarea de GS-14, sin estimación) · Sprint 2 · **Estado:** COMPLETADA / AMPLIACION_LOCAL_SIN_PUBLICAR · Complejidad: S · Riesgo: bajo
- **Resultado:** guía cliente 2.0 de nueve páginas con acceso, solicitud, cotización/pago, avance, revisión del informe, descarga y autenticidad. Esquemas identificados como orientativos, no capturas. El enlace estable de guía se incluye en los correos de activación, solicitud, cotización y documentos. Actualización del 2026-11-13 verificada solo localmente; Jira GS-60 permanece Finalizada.
- **Requisitos:** REQ-POR-02.
- **Alcance:** contenido v1. **Exclusiones:** manuales internos (T-054).
- **Repos:** BE `docs/manuales/manual-cliente-v2.md` (fuente), generador reproducible y PDF v2 empaquetado por API. V1 se conserva como historial; T-021 distribuye el enlace público.
- **Dependencias:** ninguna (las capturas se actualizan cuando exista el portal).
- **Responsable / revisor:** `DOCUMENTACION`; revisa una persona del equipo.
- **Criterios de aceptación:** revisado por el equipo; versión identificada; sin datos reales.
- **Pruebas / evidencias:** `docs/evidencias/T-028/2026-11-13-guia-cliente-v2.md`; nueve páginas, SHA-256, generación reproducible, extracción y revisión visual, anonimización, 17 pruebas de contrato/correos y descarga real HTTP 200. Evidencia histórica en README.
- **Conflictos:** ninguno.
- **Traspaso:** fuente, generador y PDF integrados directamente en `developer`; capturas definitivas se actualizan con T-021.

### T-021 — Portal del cliente: cuenta, correo inicial, revisión y decisión
- **Jira:** GS-14 (US 2.2) + GS-15 (Tarea 2.2.1) · Sprint 2 · **Estado:** COMPLETADA_TECNICAMENTE (`BE@be66cdd` + `FE@ebe88a5`; T-025 completó PR-POR-04) · Complejidad: XL · Riesgo: alto · Recursos: `CONTRATO:portal`, `MIGRACIONES`
- **Resultado:** al enviar la primera solicitud a revisión para un correo nuevo se crea `usuario` CLIENTE inactivo + `cuenta_portal` y se encola un enlace de activación de un solo uso con vencimiento, manual y solicitud. El cliente define su contraseña al activar; nunca se genera ni envía una contraseña. El portal presenta la solicitud completa y permite aprobar para cotizar, solicitar corrección con comentario obligatorio o rechazar/dar de baja. Las cotizaciones posteriores se incorporan al mismo proceso y conservan las decisiones de aprobación / rechazo definitivo / recotización.
- **Requisitos:** REQ-POR-01…05, REQ-ACC-05, REQ-ACC-07, REQ-COT-06; D-16, D-17.
- **Alcance:** API + FE del portal. **Exclusiones:** informes en el portal (T-052).
- **Repos:** BE `Modules/Portal`; FE `modules/portal` (rutas separadas del panel interno, layout propio).
- **Dependencias:** T-013, T-022, T-023, T-028.
- **Responsable / revisor:** `IMPLEMENTACION`; revisan `SEGURIDAD_DATOS` (aislamiento entre clientes) y `QA`.
- **Pasos:** contrato → creación o reutilización de cuenta al enviar la solicitud a revisión (idempotente por correo) → correo de activación/revisión → endpoints filtrados por cliente → decisión sobre la solicitud → cotización y decisiones comerciales → pruebas de aislamiento.
- **Contratos:** `POST /api/v1/solicitudes/{id}/enviar-revision`; `GET /api/v1/portal/procesos`; `GET /api/v1/portal/procesos/{numeroOrden}`; `POST /api/v1/portal/solicitudes/{id}/respuesta` `{decision: APROBAR|CORREGIR|RECHAZAR, comentario}`; `GET /api/v1/portal/cotizaciones/{id}/documento`; `POST /api/v1/portal/cotizaciones/{id}/respuesta` `{decision: APROBAR|RECHAZAR|RECOTIZAR, comentario}`.
- **Casos:** el correo ya pertenece a un usuario interno → error explícito y notificación; respuesta sobre versión reemplazada → 409; recotizar sin comentario → 422.
- **Criterios de aceptación:** PR-POR-01…05 aprobadas; enlace con vencimiento, consumo único y almacenamiento del token solo mediante hash; enlace/token nunca aparece en logs ni auditoría; activación usada o expirada se rechaza de forma genérica.
- **Pruebas:** I, A, UF, E.
- **Evidencias:** `docs/evidencias/T-021/README.md`; 36 unitarias, 70 integraciones PostgreSQL, 94 frontend, recorrido Playwright y capturas sanitizadas.
- **Riesgos:** envío de contraseñas por correo (D-17).
- **Documentación:** manual del cliente (capturas), OpenAPI.
- **Conflictos:** `MIGRACIONES`, `CONTRATO:portal`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-024 — Procesos: búsqueda y reenvío de cotización
- **Jira:** GS-61 (subtarea de GS-12, sin estimación) · Sprint 2 · **Estado:** COMPLETADA_TECNICAMENTE (`BE@ac042c2` + `FE@978fec5`; CI y Playwright aprobados) · Complejidad: M · Riesgo: medio
- **Resultado:** sección "Procesos" con búsqueda por nombre (parcial), cédula/RUC (exacta) y número de orden; avance del proceso y estado de la cotización; acciones: editar (nueva versión) y reenviar cotización + manual, sin contraseña ni token de activación.
- **Requisitos:** REQ-PRO-01, REQ-COT-07.
- **Alcance:** consulta y acciones. **Exclusiones:** reportes estadísticos.
- **Repos:** BE `Modules/Procesos` (consulta de lectura); FE `modules/procesos`.
- **Dependencias:** T-020, T-021.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `QA`.
- **Contratos:** `GET /api/v1/procesos?nombre=&identificacion=&numeroOrden=&page=`, `POST /api/v1/cotizaciones/{id}/reenviar` (Idempotency-Key).
- **Casos:** sin resultados; varios clientes con el mismo nombre; reenvío repetido con la misma clave → un solo correo.
- **Criterios de aceptación:** PR-PRO-01 y PR-COT-06 aprobadas; respuesta < 3 s con datos de prueba.
- **Pruebas:** A, UF, E.
- **Evidencias:** `docs/evidencias/T-024/README.md`; 37 unitarias, 71 integraciones PostgreSQL, 98 frontend, CI BE/FE y recorrido Playwright.
- **Riesgos:** consultas lentas → índices por identificación y número de orden.
- **Documentación:** manual de usuario (insumo T-054).
- **Conflictos:** ninguno exclusivo.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-025 — Notificaciones internas (campana)
- **Jira:** GS-62 (subtarea de GS-14, sin estimación) · Sprint 2 · **Estado:** COMPLETADA_TECNICAMENTE (`BE@be66cdd` + `FE@ebe88a5`) · Complejidad: M · Riesgo: bajo · Recursos: `MIGRACIONES`, `SHARED-FE` (encabezado)
- **Resultado:** `notificacion` por usuario o rol; publicación desde los casos de uso de los eventos de D-26; campana en el encabezado con contador, lista y marcar leída (consulta periódica; sin WebSocket en el MVP).
- **Requisitos:** REQ-NOT-01, REQ-POR-04; D-26.
- **Alcance:** mecanismo y eventos existentes en S2. **Exclusiones:** eventos de sprints posteriores (se agregan en sus tareas).
- **Repos:** BE `Modules/Notificaciones`; FE `layout/components/header`.
- **Dependencias:** T-021.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa otra sesión.
- **Contratos:** `GET /api/v1/notificaciones?noLeidas=true`, `POST /api/v1/notificaciones/{id}/leer`.
- **Casos:** notificación a un rol → la ven todos los usuarios del rol; marcar leída es por usuario.
- **Criterios de aceptación:** PR-NOT-01 aprobada para los eventos existentes.
- **Pruebas:** A, UF.
- **Evidencias:** reporte.
- **Riesgos:** consultas periódicas frecuentes → intervalo configurable.
- **Documentación:** D-26 si cambia la lista.
- **Conflictos:** `SHARED-FE`, `MIGRACIONES`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-026 — Confirmación administrativa del pago
- **Jira:** GS-17 (US 2.3) + GS-18 (Tarea 2.3.1) · Sprint 2 · **Estado:** COMPLETADA_TECNICAMENTE (`BE@dacec82` + `FE@d9eb8db`) · Complejidad: S · Riesgo: medio · Recursos: `MIGRACIONES`
- **Resultado:** en procesos con cotización `APROBADA`, registrar "ya pagó cliente" Sí/No con fecha y usuario (referencia y observación opcionales); evento de notificación; listo para disparar la OT (T-030).
- **Requisitos:** REQ-PAG-01; D-09.
- **Alcance:** registro. **Exclusiones:** pasarela de pagos, montos bancarios.
- **Repos:** BE `Modules/Pagos`; FE pantalla dentro de Procesos (sustituye maquetas `confirmacion-pago` y `pago-orden`).
- **Dependencias:** T-021.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa otra sesión.
- **Contratos:** `POST /api/v1/procesos/{numeroOrden}/pago` `{pagado, fecha, referencia?, observacion?}` (Idempotency-Key).
- **Casos:** cotización no aprobada → 409 (PR-PAG-01); cambiar de Sí a No después de crear la OT → 409.
- **Criterios de aceptación:** PR-PAG-01 aprobada; auditoría del registro.
- **Pruebas:** U, A, UF.
- **Evidencias:** backend `docs/evidencias/T-026/README.md`; 39 unitarias, 72 integraciones PostgreSQL, 99 frontend y CI BE/FE aprobadas.
- **Riesgos:** registro accidental → confirmación en UI y auditoría.
- **Documentación:** manual de usuario.
- **Conflictos:** `MIGRACIONES`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-027 — Calidad MVP 2
- **Jira:** GS-19 (US 2.4) + GS-20 (Tarea 2.4.1) · Sprint 2 · **Estado:** COMPLETADA_TECNICAMENTE (`BE@dacec82` + `FE@d9eb8db`) · Complejidad: M · Riesgo: medio
- **Resultado:** R2 verificado: regresión de R1 + E del flujo solicitud → cotización → correo (proveedor de desarrollo) → portal → recotización → V2 → aprobación → pago; reporte y defectos.
- **Requisitos / pruebas:** R2 de S03 Tabla 25; PR-COT-04, 06; PR-POR-*; PR-PRO-01; PR-NOT-01; PR-MAIL-01, 02; PR-PAG-01.
- **Responsable / revisor:** `QA` (sesión distinta de las implementadoras); revisa `COORDINACION`.
- **Criterios / evidencias:** sin defectos críticos abiertos; reporte con par de commits en `ESTADO_PROYECTO.md` §4.
- **Cierre:** 39 unitarias, 72 integraciones PostgreSQL y 99 pruebas Angular 20; CI BE/FE aprobado y recorrido Docker + Playwright hasta estado `Pagada`. Evidencia: `docs/evidencias/T-027/README.md`.

### T-030 — Orden de trabajo: creación y reglas
- **Jira:** GS-21 (US 3.1) + GS-22 (Tarea 3.1.1) · Sprint 3 · **Estado:** COMPLETADA_TECNICAMENTE · Complejidad: M · Riesgo: alto · Recursos: `MIGRACIONES`, `CONTRATO:ot`
- **Resultado:** al registrar pago = Sí, en la misma transacción se crea la OT (una por solicitud, mismo número de orden) con un `ot_analisis` por cada análisis de la cotización aprobada y muestra; estado `PENDIENTE`; notificación a analistas.
- **Requisitos:** REQ-OT-01, REQ-PAG-02.
- **Alcance:** creación y reglas. **Exclusiones:** bandejas (T-031).
- **Repos:** BE `Modules/OrdenesTrabajo`.
- **Dependencias:** T-026.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `ARQUITECTURA`.
- **Pasos:** reglas (solicitud completa + cotización aprobada + pago Sí) → restricción única → creación → pruebas de concurrencia.
- **Contratos:** `GET /api/v1/ot/{id}`; creación implícita en el registro de pago.
- **Casos:** doble confirmación concurrente → una sola OT (PR-OT-02).
- **Criterios de aceptación:** PR-OT-01 y PR-OT-02 aprobadas.
- **Pruebas:** U, I, A.
- **Evidencias:** `docs/evidencias/T-030/README.md`; 41/41 unitarias, 72/72 integraciones PostgreSQL y QA automática `39175053398` aprobadas sobre `BE@f6feb69`.
- **Riesgos:** OT sin análisis por cotización vacía → bloqueado por regla de emisión (T-013).
- **Documentación:** ARQUITECTURA §6.3.
- **Conflictos:** `MIGRACIONES`, `CONTRATO:ot`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-044 — Documento de orden de trabajo
- **Jira:** GS-63 (subtarea de GS-22, sin estimación) · Sprint 3 · **Estado:** COMPLETADA COMO PROTOTIPO (`BE@7243172`; X03/aceptación en T-000) · Complejidad: S · Riesgo: medio · Recursos: `PLANTILLAS`
- **Resultado:** plantilla y PDF de la OT generados al crearla, descargables por roles internos.
- **Requisitos:** REQ-OT-07.
- **Alcance / exclusiones:** solo documento de OT.
- **Repos:** BE `Modules/Documentos`, `Modules/OrdenesTrabajo`.
- **Dependencias:** T-030, T-023, T-000 (formato).
- **Responsable / revisor:** `IMPLEMENTACION`; valida la empresa.
- **Criterios de aceptación:** PR-DOC-02 aprobada por la empresa.
- **Pruebas / evidencias:** I, M; PDF con datos ficticios.
- **Conflictos:** `PLANTILLAS`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-031 — Bandejas general y personal del analista
- **Jira:** GS-24 (US 3.2) + GS-25 (Tarea 3.2.1) · Sprint 3 · **Estado:** COMPLETADA_TECNICAMENTE (`BE@e371519` + `FE@1d28fa0`) · Complejidad: L · Riesgo: medio · Recursos: `CONTRATO:ot`
- **Resultado:** bandeja general (todas las OT no enviadas a informe, con avance %); al abrir una OT, diálogo "¿Deseas agregar este análisis a tu bandeja para poder editarlo?" Sí/No; bandeja personal con "Editables" y "Completadas"; varias asignaciones activas por OT; la OT permanece en la general hasta `ENVIADA_A_INFORME`.
- **Requisitos:** REQ-OT-02…06; D-27.
- **Alcance:** bandejas. **Exclusiones:** captura de resultados (T-032).
- **Repos:** BE `Modules/OrdenesTrabajo`; FE `modules/bandejas` (sustituye la maqueta `ordenes-analista` y `flujo-tecnico`).
- **Dependencias:** T-030.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `QA`.
- **Contratos:** `GET /api/v1/ot/bandeja-general`, `GET /api/v1/ot/bandeja-personal?estado=`, `POST /api/v1/ot/{id}/tomar`.
- **Casos:** analista sin OT → vacío; OT tomada por otro → también puede tomarla (no exclusiva).
- **Criterios de aceptación:** PR-OT-03…06 aprobadas; el analista no ve precios (D-27).
- **Pruebas:** A, UF, E con dos analistas.
- **Evidencias:** reporte, par BE+FE.
- **Riesgos:** confusión por múltiples analistas → mostrar quién tiene la OT en su bandeja.
- **Documentación:** manual de analista.
- **Conflictos:** `CONTRATO:ot`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-033 — Motor de fórmulas versionadas
- **Jira:** GS-64 (subtarea de GS-27, sin estimación) · Sprint 3 · **Estado:** COMPLETADA_COMO_PROTOTIPO (`BE@bdc0602 + FE@6dc642d`; fórmulas oficiales siguen en T-000) · Complejidad: L · Riesgo: alto · Recursos: `MIGRACIONES`
- **Resultado:** `formula_version` (variables con unidad y tipo, expresión, vigencia, estado); evaluador seguro (sin ejecución de código arbitrario; biblioteca de expresiones con lista blanca de funciones) con precisión decimal; administración de versiones (`FORMULAS_GESTIONAR`); casos de prueba tomados de los 10 informes de referencia.
- **Requisitos:** REQ-RES-02, REQ-RES-06, REQ-ADM-03.
- **Alcance:** motor y administración. **Exclusiones:** formulario de captura (T-032).
- **Repos:** BE `Modules/Formulas`; FE `modules/admin/formulas`.
- **Dependencias:** T-010; T-000 para datos y validación.
- **Responsable / revisor:** `IMPLEMENTACION`; revisan `ARQUITECTURA` y `QA`.
- **Pasos:** elegir biblioteca de expresiones (ADR `0002`) → dominio → evaluador → pruebas con datos de referencia → administración.
- **Casos:** división por cero o variable faltante → error explicado, sin guardar valor calculado.
- **Criterios de aceptación:** PR-RES-02 (con datos reales) y PR-RES-07 aprobadas.
- **Pruebas:** U, I.
- **Evidencias:** reporte con los casos de referencia (anonimizados).
- **Riesgos:** fórmulas reales complejas (curvas, diluciones) → registrar casos no soportados como decisión.
- **Documentación:** ADR 0002 y `docs/evidencias/T-033/README.md`.
- **Ampliación documental local 2026-12-07:** método obligatorio y límite opcional
  por versión; 81 revisiones documentales nuevas para cotizar, sin sustituir las
  fórmulas de los resultados conservados. TAB-NUT exclusivamente comercial,
  USD 5 sin IVA y unidad vacía; método del analista solo lectura. Preparación
  idempotente y controles de integridad aprobados; aceptación institucional y
  suite HTTP completa pendientes. Sin commit/push ni cambio de Jira.
  [Evidencia compartida](../evidencias/T-023/2026-12-06-cotizacion-oficial.md).
- **Conflictos:** `MIGRACIONES`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-032 — Registro de resultados (formulario dinámico)
- **Jira:** GS-26 (US 3.3) + GS-27 (Tarea 3.3.1) · Sprint 3 · **Estado:** COMPLETADA TÉCNICAMENTE (2026-10-21) · Complejidad: XL · Riesgo: alto · Recursos liberados
- **Resultado:** formulario generado desde la definición del análisis (variables de la fórmula vigente o campo directo sin fórmula); cálculo en servidor; guardado de avances por línea con `If-Match`; auditoría por campo; avance % de la OT; marcar análisis completado.
- **Requisitos:** REQ-RES-01…03, REQ-SOL-03, REQ-RNF-04.
- **Alcance:** captura. **Exclusiones:** correcciones con motivo y cierre (T-040).
- **Repos:** BE `Modules/Resultados`; FE `modules/resultados` (sustituye la maqueta `registro-resultados`).
- **Dependencias:** T-031, T-033.
- **Responsable / revisor:** `IMPLEMENTACION`; revisan `QA` y `SEGURIDAD_DATOS`.
- **Contratos:** `GET /api/v1/ot/{id}/analisis/{otAnalisisId}/formulario`, `PUT /api/v1/resultados/{id}` (If-Match), `POST /api/v1/ot/{id}/analisis/{otAnalisisId}/completar`.
- **Casos:** edición concurrente → 412 con valores actuales (PR-RES-04); sesión cerrada a mitad → datos intactos (PR-RES-01, PR-RES-08).
- **Criterios de aceptación:** PR-RES-01, 03, 04, 08 aprobadas.
- **Pruebas:** U, I, A, UF, E.
- **Evidencias:** `docs/evidencias/T-032/README.md`; `BE@fb29e6a + FE@88cae30`; 57/77/114 pruebas, CI y recorrido Docker + Playwright aprobados.
- **Riesgos:** pérdida de datos por conflicto → nunca sobrescribir sin `If-Match`.
- **Documentación:** manual de analista.
- **Conflictos:** `MIGRACIONES`, `CONTRATO:resultados`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-034 — Calidad MVP 3
- **Jira:** GS-28 (US 3.4) + GS-29 (Tarea 3.4.1) · Sprint 3 · **Estado:** COMPLETADA (`EQUIPO-01-20261021T1241Z-qa-r3`) · Complejidad: M
- **Resultado:** R3 verificado: regresión R1–R2 + E pago → OT → bandejas con dos analistas → resultados con y sin fórmula; reporte.
- **Responsable / revisor:** `QA` (sesión distinta); revisa `COORDINACION`.
- **Criterios / evidencias:** par `BE@9095a46 + FE@5206d7c`; 57/77/115 pruebas, CI BE/FE, PostgreSQL 17 desde cero y recorrido Playwright 0 % → 50 % → 100 % aprobados. Ver `docs/evidencias/T-034/`.

### T-040 — Correcciones y cierre técnico
- **Jira:** GS-30 (US 4.1) + GS-31 (Tarea 4.1.1) · Sprint 4 · **Estado:** COMPLETADA TÉCNICAMENTE (`BE@800a152` + `FE@c6432d8`; 59/77/119 pruebas y CI aprobados) · Complejidad: M · Riesgo: medio · Recursos liberados
- **Resultado:** corrección de resultado con motivo obligatorio (`correccion`); bloqueo de "enviar a informe" mientras haya análisis pendientes; cierre técnico de la OT (`COMPLETADA → ENVIADA_A_INFORME`) que la saca de la bandeja general y la deja en "Completadas" de la personal.
- **Requisitos:** REQ-RES-04, REQ-RES-05, REQ-OT-05, REQ-OT-06.
- **Repos:** BE `Modules/Resultados`, `Modules/OrdenesTrabajo`; FE `modules/resultados` (sustituye la maqueta `correcciones-tecnicas`).
- **Dependencias:** T-032.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `QA`.
- **Contratos:** `POST /api/v1/resultados/{id}/correcciones`, `POST /api/v1/ot/{id}/enviar-a-informe`.
- **Casos:** corrección sin motivo → 422; enviar con pendientes → 409.
- **Criterios de aceptación:** PR-RES-05, PR-RES-06, PR-OT-06 aprobadas.
- **Pruebas:** U, A, UF, E.
- **Evidencias:** reporte.
- **Conflictos:** `MIGRACIONES`.
- **Traspaso:** evidencia y capturas sanitizadas en `docs/evidencias/T-040/`; QA automática aprobada en backend `39686310893` y frontend `39687611854`.

### T-041 — Consulta de auditoría
- **UI/UX local 2026-12-01:** detalle en capa modal nativa sobre cabecera, cuerpo desplazable, cierre/pie visibles y tarjetas móviles de eventos/cambios. 299 frontend aprobadas; DOM/CSS sintético de cinco anchos y tres tamaños de diálogo. Integridad: 859 filas, 40 archivos y versiones intactos, sin nuevos correos. Sin navegación automatizada ni commit/push; aceptación visual y despliegue pendientes. [Evidencia](../evidencias/T-041/2026-12-01-ui-responsive-transversal.md).
- **Ampliación local 2026-11-30:** filtros AND por persona, módulo granular, operación, tipo de registro, rol individual y fechas Ecuador; búsqueda JSONB/número de informe; comparación por campos y detalle técnico cerrado/protegido. Usuarios incorpora roles personalizados con permisos efectivos y delegación limitada. Debug/Release/formato, 110 unitarias, 84 backend seleccionadas, 276 frontend, PostgreSQL con rollback y consultas API reales aprobados. Sin commit/push; Docker aislado y aceptación institucional pendientes. [Evidencia](../evidencias/T-041/2026-11-30-roles-personalizados-auditoria-granular.md).
- **Jira:** GS-33 (US 4.2) + GS-34 (Tarea 4.2.1) · Sprint 4 · **Estado:** COMPLETADA_TECNICAMENTE / PENDIENTE_DESPLIEGUE_REMOTO · Complejidad: M · Riesgo: medio
- **Resultado:** pantalla de auditoría con filtros combinables (texto, usuario, acción, entidad, identificador, número de orden, rol, tema, resultado, correlación y rango de fechas), resumen, paginación de 20, detalle antes/después y exportación CSV; acceso `AUDITORIA_CONSULTAR` para ADMIN, DIRECCION_TECNICA y AUDITOR; el auditor solo lectura. Usuarios muestra la guía efectiva de los seis roles. Dirección Técnica conserva la responsabilidad exclusiva de autorizar, firmar y sellar; ADMIN administra y audita, pero no sustituye esa responsabilidad.
- **Requisitos:** REQ-AUD-02; D-28.
- **Repos:** BE `Modules/Auditoria` (consulta); FE `modules/auditoria` (sustituye la maqueta).
- **Dependencias:** T-004.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `SEGURIDAD_DATOS`.
- **Contratos:** `GET /api/v1/auditoria?...&pagina=`, `GET /api/v1/auditoria/opciones`, `GET /api/v1/auditoria/exportar?...`, `GET /api/v1/usuarios/roles`.
- **Criterios de aceptación:** PR-AUD-03 aprobada en build y pruebas locales; la medición < 3 s con volumen representativo queda para el entorno que aplique la migración de índices.
- **Pruebas:** A, UF, E.
- **Evidencias:** `docs/evidencias/T-041/README.md`.
- **Conflictos:** `MIGRACIONES`, `CONTRATO:auditoria`, `CONTRATO:identidad`.
- **Traspaso:** código `BE@31ae0e4 + FE@b226cc0`; la migración `20261110144216_IndicesConsultaAuditoria` requiere la identidad administrativa/migradora de Supabase introducida de forma oculta. La conexión operativa `assaylab_app` rechazó DDL como corresponde.

### T-042 — Vista previa del informe y revisión técnica
- **Jira:** GS-35 (US 4.3) + GS-36 (Tarea 4.3.1) · Sprint 4 · **Estado:** IMPLEMENTADA_Y_VALIDADA / PENDIENTE_DESPLIEGUE_REMOTO · Complejidad: L · Riesgo: alto · Recursos: `PLANTILLAS`, `MIGRACIONES`
- **Resultado:** `informe` (tipo PREVIO/FINAL) con `datos_snapshot`; PDF de vista previa **sin encabezado ni logos**; envío por correo solo a pedido (queda evidencia; no se publica en el portal); revisión `EN_REVISION ⇄ CORRECCION_SOLICITADA` por la Dirección Técnica; los valores sin fórmula se imprimen tal cual.
- **Requisitos:** REQ-INF-01, REQ-INF-02, REQ-SOL-03; D-15.
- **Repos:** BE `Modules/Informes`; FE `modules/informes` (sustituye la maqueta `autorizacion-informe`).
- **Dependencias:** T-040, T-023, T-000 (formato).
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `SEGURIDAD_DATOS`.
- **Contratos:** `POST /api/v1/ot/{id}/informes/vista-previa`, `POST /api/v1/informes/{id}/enviar-vista-previa`, `POST /api/v1/informes/{id}/solicitar-correccion`.
- **Criterios de aceptación:** PR-INF-01 y PR-INF-02 (hasta autorización) aprobadas.
- **Pruebas:** I, A, M.
- **Evidencias:** PDF de ejemplo con datos ficticios; evidencia de envío con proveedor de desarrollo.
- **Conflictos:** `PLANTILLAS`, `MIGRACIONES`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-056 — Dominio, Zoho Mail y Brevo listos para producción
- **Jira:** GS-65 (subtarea de GS-43, sin estimación; conservar título histórico en Jira hasta autorización) · Sprint 5 · **Estado:** BLOQUEADA por acceso DNS, compra de Zoho Mail y cuenta Brevo definitiva · Complejidad: M · Riesgo: alto · Recursos: `INFRA`
- **Resultado:** control de `assaylabcenain.com.ec` confirmado; Zoho Mail Lite activo con buzón corporativo y MX verificados; cuenta Brevo definitiva separada; dominio/remitente autenticados con código Brevo, DKIM y DMARC; clave SMTP en secretos; staging y producción separados; procedimiento de rebotes/bloqueos, rotación y reversión documentado.
- **Requisitos:** REQ-OPS-06; D-03, D-20, D-21, D-39.
- **Acciones humanas:** contratar Zoho Mail, acceder a DNS, crear/validar las cuentas definitivas y autorizar el corte.
- **Acciones automatizables:** verificar DNS, configuración no secreta, envío de prueba, cabeceras y recepción.
- **Criterios de aceptación:** PR-MAIL-03 aprobada en staging; credenciales solo como secretos; la cuenta anterior no se retira hasta verificar la nueva.
- **Riesgos:** propagación DNS, conflicto de registros y activación de proveedores (RK-06).
- **Traspaso:** lista de pasos humanos pendientes en la entrega.

### T-045 — Calidad MVP 4
- **Jira:** GS-37 (US 4.4) + GS-38 (Tarea 4.4.1) · Sprint 4 · **Estado:** PENDIENTE · Complejidad: M
- **Resultado:** R4 verificado: regresión R1–R3 + E cierre técnico → vista previa → corrección → auditoría; reporte.
- **Responsable / revisor:** `QA` (sesión distinta); revisa `COORDINACION`.

### T-050 — Informe final: autorización, firma, QR y emisión inmutable
- **Corrección 2026-12-10:** solo firmas de Informe como colección. Sello único reemplazable; logos y firma/sello de Solicitud/Cotización no admiten vaciado. Se conserva el último valor válido y el histórico. [Evidencia](../evidencias/T-050/2026-12-10-reemplazo-imagenes-obligatorias.md).
- **Ampliación 2026-12-10:** colección institucional de firmas/sellos, elección de imágenes al emitir, retiro para usos futuros e históricos conservados. Preparación de los diez expedientes con las dos imágenes aportadas, sin emisión ni envío. [Evidencia](../evidencias/T-050/2026-12-10-coleccion-firmas-institucionales.md).
- **Jira:** GS-39 (US 5.1) + GS-40 (Tarea 5.1.1) + GS-41 (Tarea 5.1.2) · Sprint 5 · **Estado:** IMPLEMENTADA_Y_VALIDADA / PENDIENTE_DESPLIEGUE_REMOTO · Complejidad: XL · Riesgo: alto · Recursos: `PLANTILLAS`, `MIGRACIONES`
- **Resultado:** gestión de la imagen de firma por su titular (`firma_usuario`); autorización del informe por Dirección Técnica; emisión: snapshot final, PDF con encabezado, firma y QR (`qr_token` opaco que abre el portal), SHA-256, estado `EMITIDO` inmutable; anulación con motivo que crea nueva versión; encolado del correo "informe final" y publicación en el portal.
- **Requisitos:** REQ-INF-02…06, REQ-ADM-04; D-13, D-14, D-19.
- **Repos:** BE `Modules/Informes`, `Infrastructure/Qr`; FE `modules/informes`, `modules/admin/firma` (sustituye la maqueta `informe-final`).
- **Dependencias:** T-042, T-022, T-023.
- **Responsable / revisor:** `IMPLEMENTACION`; revisan `SEGURIDAD_DATOS` y `QA`.
- **Contratos:** `POST /api/v1/firmas` (multipart, titular), `POST /api/v1/informes/{id}/autorizar`, `POST /api/v1/informes/{id}/emitir` (Idempotency-Key), `POST /api/v1/informes/{id}/reemitir-formato` (idempotente por versión de composición), `POST /api/v1/informes/{id}/anular`, `GET /api/v1/informes/{id}/documento`.
- **Casos:** emitir con análisis pendientes → 409 (PR-INF-05); firmar sin permiso → 403; imagen retirada, no disponible o selección ambigua → 409; cambiar plantilla después de emitir → PDF emitido intacto (PR-INF-06).
- **Criterios de aceptación:** PR-INF-02, 03, 05, 06 aprobadas; QR escaneado desde un móvil abre el portal.
- **Pruebas:** U, I, A, M.
- **Evidencias:** reporte; PDF de ejemplo ficticio; hash.
- **Riesgos:** firma expuesta → almacenamiento restringido y sin descarga para otros roles.
- **Documentación:** ARQUITECTURA §8.
- **Conflictos:** `PLANTILLAS`, `MIGRACIONES`.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-051 — Integración SMTP transaccional con Brevo
- **Jira:** GS-42 (US 5.2) + GS-43 (Tarea 5.2.1; conservar título histórico en Jira) · Sprint 5 · **Estado:** IMPLEMENTADA / PENDIENTE_MIGRACION_CORREO_CORPORATIVO (T-056) · Complejidad: M · Riesgo: alto
- **Resultado:** `IProveedorCorreo` SMTP con TLS, adjuntos MIME, identificación del proveedor, allowlist fuera de producción, distinción de errores y reintentos mediante outbox. Brevo actual fue comprobado; la cuenta definitiva, dominio corporativo y procedimiento operativo de rebotes/bloqueos se completan en T-056.
- **Requisitos:** REQ-NOT-02, REQ-OPS-06, REQ-INF-04.
- **Repos:** BE `Infrastructure/Correo`.
- **Dependencias:** T-022; T-056 para envío real.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `SEGURIDAD_DATOS`.
- **Criterios de aceptación:** PR-MAIL-02 aprobada; PR-MAIL-03 con la cuenta Brevo definitiva pendiente de T-056; ningún correo de staging llega a clientes reales.
- **Pruebas:** I, M.
- **Evidencias:** reporte; cabeceras de un correo recibido (sin datos personales).
- **Conflictos:** ninguno exclusivo.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-052 — Portal: informes finales, descarga segura y QR
- **Jira:** GS-44 (US 5.3) + GS-45 (Tarea 5.3.1) · Sprint 5 · **Estado:** IMPLEMENTADA_Y_VALIDADA / PENDIENTE_DESPLIEGUE_REMOTO · Complejidad: M · Riesgo: alto
- **Resultado:** el portal lista informes finales emitidos del cliente; descarga con verificación de hash y de propietario; registro de descarga en auditoría. Ampliación local del 2026-11-13: pipeline de cinco etapas, avance real agregado de análisis, vista previa compartida con observaciones auditadas y QR público de autenticidad en cada página nueva. La verificación pública muestra identificación, versión, emisión y huella; los resultados y descargas siguen restringidos al propietario. Comparación del PDF por SHA-256 sin subir el archivo. Sin publicar por instrucción del usuario.
- **Requisitos:** REQ-POR-05, REQ-POR-06, REQ-POR-07, REQ-ACC-07, REQ-INF-04.
- **Repos:** BE `Modules/Portal`; FE `modules/portal`.
- **Dependencias:** T-050, T-021.
- **Responsable / revisor:** `IMPLEMENTACION`; revisa `SEGURIDAD_DATOS`.
- **Contratos:** `GET /api/v1/portal/informes`, `GET /api/v1/portal/informes/{id}/documento`, `GET /api/v1/qr/{token}` → redirección pública; `GET /api/v1/public/informes/verificar/{token}`, `GET /api/v1/portal/informes/{id}/vista-previa`, `POST /api/v1/portal/informes/{id}/correccion`; seguimiento agregado en listado/detalle de procesos.
- **Criterios de aceptación:** PR-POR-05, PR-POR-06, PR-INF-04 aprobadas.
- **Pruebas:** A, UF, E.
- **Evidencias:** reporte.
- **Traspaso:** SHA exacto en `developer`; QA desde checkout temporal o detached.

### T-053 — Pruebas finales MVP 5, regresión completa y aceptación
- **Jira:** GS-46 (Tarea 5.3.2) · Sprint 5 · **Estado:** PENDIENTE · Complejidad: L
- **Resultado:** regresión completa (PLAN_PRUEBAS §6), E de extremo a extremo con escenarios basados en los 10 informes, PR-UAT-01 con usuarios de la empresa, PR-PERF-01, PR-COMP-01, PR-SEC-01; reporte por iteración para el documento Capstone.
- **Responsable / revisor:** `QA` + `SEGURIDAD_DATOS` (sesiones distintas de las implementadoras).
- **Criterios de aceptación:** sin defectos críticos ni altos abiertos; métricas RNF reportadas con evidencia.

### T-054 - Documentación técnica, manuales y documento Capstone
- **Jira:** GS-48 (US 5.4) + GS-49 (Tarea 5.4.1) · Sprint 5 · **Estado:** EN_CURSO · Complejidad: L
- **Resultado:** manual de usuario por rol, manual del cliente v2, manual técnico (instalación, configuración, respaldo, restauración), C4 N2/N3/N4 y modelo ER actualizados, secciones 6.x del documento Capstone (diseño, desarrollo, pruebas, resultados) con evidencias reales.
- **Responsable / revisor:** `DOCUMENTACION`; revisa una persona del equipo.
- **Avance 2026-12-17:** paquete de alcance, manual de seis roles, manual técnico, diagramas y material 6.x entregado en [manuales](../manuales/README.md). Sigue pendiente la revisión del equipo y la incorporación al documento académico, que no se modifica por la instrucción vigente. [Evidencia](../evidencias/T-054/2026-12-17-manuales-tecnicos.md).

### T-055a — Empaquetado reproducible para VPS
- **Jira:** GS-66 (subtarea histórica de GS-50, sin estimación) · Sprint 5 · **Estado:** PENDIENTE (T-053) · Complejidad: M · Riesgo: medio · Recursos: `INFRA`
- **Resultado:** `dotnet publish` reproducible para la API, build estático del frontend servido por Nginx, unidades `systemd` sin privilegios, directorios y permisos de datos definidos, healthchecks y plantilla de variables sin secretos. Docker no es requisito operativo.
- **Requisitos:** REQ-OPS-05; D-38.
- **Criterios de aceptación:** instalación automatizada en staging limpio y PR-OPS-01 aprobada.

### T-055b — Pruebas del sistema desplegable
- **Jira:** GS-67 (subtarea de GS-50, sin estimación) · **Estado:** PENDIENTE (T-055a)
- **Resultado:** E y A ejecutadas contra el stack de staging; persistencia tras reinicio de servicios/VPS, conectividad interna, permisos, tiempos y consumo registrados. Las pruebas locales no sustituyen estas.

### T-055c — Staging en la VPS OVH
- **Jira:** GS-68 (subtarea de GS-50, sin estimación) · **Estado:** BLOQUEADA (D-21, D-22) · Recursos: `INFRA`
- **Resultado:** entorno `assaylab-staging` aislado con PostgreSQL 17, roles, directorios y secretos propios; Nginx con TLS, API como servicio sin privilegios, firewall solo 22/80/443, SSH por llave, migraciones aplicadas, monitoreo y alertas de ARQUITECTURA §12.
- **Acciones humanas:** acceso a la VPS y al DNS.
- **Criterios de aceptación:** PR-OPS-01, PR-OPS-03 y PR-SEC-01 en staging.

### T-055d — Respaldo y restauración
- **Jira:** GS-69 (subtarea de GS-50, sin estimación) · **Estado:** PENDIENTE (T-055c)
- **Resultado:** respaldo lógico diario de PostgreSQL + copia del volumen de archivos a almacenamiento externo, snapshot semanal de la VPS, verificación mensual; restauración probada en un entorno limpio.
- **Requisitos:** REQ-OPS-01.
- **Criterios de aceptación:** PR-OPS-02 aprobada con hashes de archivos coincidentes.

### T-055e — Regresión en staging, reversión y candidata de versión
- **Jira:** GS-70 (subtarea de GS-50, sin estimación) · **Estado:** VALIDADA_TECNICAMENTE_EN_STAGING; cierre de candidata condicionado a etiquetas remotas y CI del extremo final.
- **Resultado:** regresión completa en staging; guion de reversión probado (PR-OPS-04); candidata etiquetada (`vX.Y.Z-rc.N`) en la rama de integración de ambos repos con el par de commits probado y paquete de evidencias.
- **Evidencia 2026-12-17:** [62 peticiones HTTPS, QR automático y reversión real sin cambios de datos](../evidencias/T-055e/2026-12-17-regresion-reversion.md). El cierre se verifica con `v1.0.0-rc.1` en ambos repositorios y sus workflows; no certifica correo externo, revisión física del QR ni respaldo externo recurrente.

### T-055f — Promoción a producción (requiere autorización humana)
- **Jira:** GS-71 (subtarea de GS-50, sin estimación) · **Estado:** BLOQUEADA hasta autorización humana explícita · Riesgo: alto
- **Resultado:** con autorización escrita (quién, cuándo, qué candidata): promoción controlada de la candidata a `main` en ambos repos, despliegue del entorno de producción aislado y verificación posterior (salud, login, flujo mínimo, correo real, respaldo inicial).
- **Regla:** ningún agente ejecuta esta tarea sin la autorización registrada en `DECISIONES_Y_BLOQUEOS.md`.
