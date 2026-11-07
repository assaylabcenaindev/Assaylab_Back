# Plan maestro de implementación — AssayLab (Sistema Integral de Gestión de Laboratorio)

Versión del esquema de documentación: `1.2.0` · Actualización: 2026-10-11 UTC · Autoridad: `Assaylab_Back` rama `developer`, `docs/planificacion/`.

Plan integral autorizado el 2026-09-30 y actualizado por D-35 el 2026-10-11: ejecución directa en `developer` desde EQUIPO-01 con agentes independientes, sin rotación semanal ni dependencia respecto de EQUIPO-02. T-001a/b/c, T-004, T-005 y T-015 están completas; T-002, T-003, T-006, T-010, T-011 y T-012 tienen cierre técnico local y atraviesan publicación/CI/evidencia/Jira. Jira conserva fechas, sprints y estimaciones. Acceso cliente por enlace de activación; Angular 20 se mantiene y T-005b queda cancelada. Datos/plantillas sintéticos permiten avanzar sin aceptación de negocio. Word intacto hasta consolidar evidencias.

## 1. Qué se construye

Plataforma web para Assaylab Cía. Ltda. (CENAIN), laboratorio de ensayos fisicoquímicos y microbiológicos en Quito, que digitaliza el ciclo **solicitud de análisis → cotización (con versiones) → portal del cliente (aprobar/rechazar/recotizar) → pago administrativo → orden de trabajo → bandejas de analistas y resultados con fórmulas → vista previa → informe final con firma y QR → entrega por correo y portal**, con auditoría completa y roles (S02, S03, S07). Proyecto Capstone de Ingeniería de Software (UDLA) de Cristian Gomezcoello y Jhoel Suárez, con alcance MVP (S03 §4) y exclusiones explícitas (`REQUISITOS_Y_TRAZABILIDAD.md` §3.12).

## 2. Línea base histórica del 2026-09-28 (no es el estado actual)

- Backend: repositorio vacío.
- Frontend: Angular 20 con maquetas estáticas del flujo (útiles como referencia visual), login de demostración inseguro y restos de otro proyecto.
- Jira `GS`: 50 incidencias (6 épicas, 20 historias, 24 tareas), 616 h, 5 sprints del 21 sep 2026 al 8 ene 2027, todas por hacer.
- Insumos de negocio críticos aún no entregados por la empresa (10 informes, precios, formatos).

Detalle: `INVENTARIO_FUENTES.md`.

## 3. Mapa de la documentación

| Archivo | Para qué |
|---|---|
| `README.md` | Índice |
| `PLAN_MAESTRO_IMPLEMENTACION.md` | Este documento: visión, hitos, fases, entrada de agentes |
| `INVENTARIO_FUENTES.md` | Qué se leyó, cómo y qué falta |
| `REQUISITOS_Y_TRAZABILIDAD.md` | 69 requisitos con fuente y matriz fuente → tarea → prueba → evidencia |
| `ARQUITECTURA.md` | Estilo, stack, módulos, modelo de datos, estados, permisos, documentos, entornos |
| `TASKS.md` | 46 tareas ejecutables con dependencias, criterios y pruebas |
| `PLAN_PRUEBAS.md` | Niveles, regresión, catálogo de pruebas y línea base |
| `PROTOCOLO_MULTIAGENTE.md` | Arranque, reservas por Git, roles, estados, entregas, sincronización, Git |
| `ESTADO_PROYECTO.md` | Instantánea de estado y primeras tareas |
| `DECISIONES_Y_BLOQUEOS.md` | Decisiones, contradicciones, bloqueos, defectos y riesgos |
| `REGISTRO_CAMBIOS_JIRA.md` | Cambios de Jira pendientes/aplicados, procedimiento idempotente |
| `ENTREGAS.md` | Bitácora de entregas y traspasos |
| `PUESTA_EN_MARCHA.md` | Preparar una computadora (herramientas, repos, credenciales Jira propias) |
| `RESERVAS.json` | Registro autoritativo de reservas |
| `herramientas/sincronizar_copia.py` | Copia verificable al frontend + manifiesto |

## 4. Decisiones que gobiernan el plan

- Arquitectura vigente: SPA Angular 20 + API monolítica modular .NET 10 + PostgreSQL (D-02, D-30).
- Correo: SMTP genérico con Brevo para transaccional y Zoho Mail para el buzón corporativo (D-03, D-20, D-39).
- Infraestructura final: VPS Linux, Nginx, servicios sin privilegios, PostgreSQL 17 nativo, staging y producción aislados; Docker no es requisito operativo (D-22, D-38).
- Fechas y estimaciones de Jira intocables (D-18).
- Número de orden único por proceso (D-04).
- Documentos emitidos inmutables; PDF exacto conservado con SHA-256 (ARQUITECTURA §8).

## 5. Hitos

| Hito | Sprint | Resultado | Tareas |
|---|---|---|---|
| H0 Fundación | S1 | BE compila/prueba en CI con PostgreSQL; auditoría base; FE saneado | T-000, T-001a/b/c, T-004, T-005 |
| H1 = R1 | S1 (hasta 9 oct) | Acceso por roles, solicitud según formato real, cotización base | T-002, T-003, T-010…T-016 |
| H2 = R2 | S2 (12–30 oct) | Recotización con versiones, portal del cliente, correo (bandeja de salida), procesos, campana, pago | T-020…T-028 |
| H3 = R3 | S3 (2–20 nov) | OT automática, bandejas colaborativas, fórmulas versionadas, resultados | T-030…T-034, T-044 |
| H4 = R4 | S4 (23 nov–11 dic) | Correcciones y cierre técnico, consulta de auditoría, vista previa; dominio/correo en preparación | T-040…T-045, T-056 |
| H5 = R5 | S5 (14 dic–8 ene) | Informe final con firma y QR, Brevo, informes en portal, pruebas finales, documentación | T-050…T-054 |
| H6 Entrega | S5 | Empaquetado, staging VPS, respaldo/restauración, candidata; producción solo con autorización | T-055a…T-055f |

Cantidades: 7 hitos (H0–H6), 6 épicas existentes, 46 tareas del plan (25 mapeadas a incidencias existentes, 21 como nuevas incidencias sin estimación).

## 6. Fases de entrega

1. **Desarrollo e integración (S1–S5):** todo trabajo se confirma y publica directamente en `developer` de ambos repos, sin ramas de tarea; `main` queda intocable hasta la promoción final (D-35). Cada cambio actualiza documentación, espera CI y aplica la Definition of Done de D-38.
2. **Validación funcional (cierre de cada release):** QA por una sesión distinta; regresión según `PLAN_PRUEBAS.md` §4.
3. **Fase final (tras T-053):** empaquetar para VPS (T-055a) → probar el sistema desplegable (T-055b) → staging con PostgreSQL 17 y migraciones (T-055c) → respaldo y restauración (T-055d) → regresión completa, reversión y candidata con evidencias (T-055e) → **autorización humana** → promoción y verificación posterior (T-055f). Las pruebas locales no sustituyen las del entorno remoto.

## 7. Infraestructura final prevista (sin especificaciones inventadas)

- Una VPS Linux (proveedor/plan por definir, D-22) con staging y producción aislados.
- Por entorno: Nginx, API como servicio `systemd` sin privilegios, PostgreSQL 17 con base/roles propios, directorio de archivos privado y secretos propios.
- Exposición: solo Nginx en 80/443 con TLS; subdominios por entorno (D-21); PostgreSQL no expuesto; SSH por llave.
- Logs: salida estructurada administrada por `journald`/rotación; auditoría funcional en la base.
- Monitoreo y alertas mínimas: salud de servicios, disco, respaldo fallido y correos fallidos.
- Respaldos externos: lógico diario de la base + volumen de archivos, snapshot semanal, verificación mensual de restauración (REQ-OPS-01).
- "Dividir la VPS" se interpreta como aislamiento lógico de entornos, no como particiones de disco.

## 8. Correo y dominio

| Tema | Plan | Automatizable | Requiere persona |
|---|---|---|---|
| Uso | Envío transaccional: credenciales, cotizaciones, vista previa, informe final, recuperación de clave, alertas internas | — | — |
| Recepción/buzones | Zoho Mail; no se instala servidor de correo en la VPS | Verificación DNS | Contratar y administrar Zoho |
| Dominio y remitentes | `assaylabcenain.com.ec`; direcciones definitivas por confirmar con el laboratorio | Verificar dominio público | Confirmar acceso DNS y buzones |
| Autenticación | Registros de Zoho para recepción y código Brevo + DKIM + DMARC para envío | Consultar/validar registros | Publicar en DNS |
| MX | Valores proporcionados por Zoho Mail | Verificar propagación | Publicar en DNS |
| Credenciales | Clave SMTP Brevo por entorno; no API key ni clave web | — | Crear en Brevo y cargar en secretos |
| Plantillas | Versionadas (T-022) | Sí | Aprobar textos |
| Envío asíncrono, reintentos, no duplicados | Bandeja de salida + worker + clave de idempotencia (T-022) | Sí | — |
| Registro de envíos y errores | `correo_salida` + notificación de fallos | Sí | — |
| Rebotes y bloqueos | Revisión Brevo y procedimiento operativo; automatización posterior si aporta valor | Parcial | Configurar cuenta definitiva |
| Migración de proveedor | Probar cuenta Brevo definitiva y rotar secretos con reversión | Sí, salvo secretos | Autorizar corte |
| Pruebas vs reales | Staging solo envía a lista permitida o direcciones de prueba | Sí | — |
| Datos sensibles | Contraseña temporal solo en el primer correo (D-17); informes como adjunto o enlace autenticado; nada en asuntos | Sí | Aprobar D-17 |

## 9. PostgreSQL y documentos

Datos estructurados de negocio en PostgreSQL; documentos generados desde ellos; versiones emitidas congeladas (snapshot + PDF exacto con hash); binarios en volumen de archivos con metadatos en la base; plantillas versionadas; firmas con acceso restringido; retención sin eliminación física hasta que el laboratorio defina plazos (D-19). Detalle por categoría: `ARQUITECTURA.md` §8.

## 10. Organización de agentes

Desde el 2026-09-30 hay cuatro puestos: coordinación/integración, backend, frontend y revisión independiente; el cuarto puede preparar herramientas/contratos mientras no haya revisión pendiente. No implica cuatro agentes siempre ejecutándose. Consultar las reservas remotas y ESTADO_PROYECTO; una interrupción debe quedar registrada. La secuencia prioriza fundación, recorrido login-solicitud-cotización, flujo comercial, técnico y cierre, respetando dependencias. Guía de calidad/Scrum: GUIA_DESARROLLO; evidencia académica: EVIDENCIA_ACADEMICA.

Roles, límites, entradas, entregables, evidencias y escalamiento: `PROTOCOLO_MULTIAGENTE.md` §10. Principios: cualquier agente (Claude o Codex) puede tomar cualquier tarea; una sesión = un rol declarado; quien implementa no se valida a sí mismo; revisión proporcional al riesgo; sin agentes "activos" ficticios: si no se lanzan agentes concurrentes, los roles se ejecutan secuencialmente en sesiones.

## 11. Procedimiento de inicio para cada agente

1. Leer `CLAUDE.md` o `AGENTS.md` de la raíz del repo (instrucciones breves).
2. Ejecutar el arranque de `PROTOCOLO_MULTIAGENTE.md` §3 (identidad, git, fetch, lectura, Jira, reservas).
3. Elegir una tarea `LISTA` en `ESTADO_PROYECTO.md` §3 confirmada contra Jira y reservas.
4. Reservar (§5 del protocolo) y verificar en el remoto.
5. Trabajar en un worktree de tarea; seguir las reglas comunes de `TASKS.md` §2.
6. Publicar avances y la entrega (§11 del protocolo); liberar o completar la reserva.

## 12. Auditoría de esta planificación

| Verificación | Resultado |
|---|---|
| Cobertura de lectura real | 13 fuentes locales leídas completas (1 duplicado); 2 repos; Jira completo por API. Faltantes listados (X01–X08). |
| Requisitos cubiertos | 69/69 con tarea y prueba; exclusiones justificadas (S03 §4.1.3). |
| Jira sin duplicar | Se reutilizan las 50 incidencias; 21 creaciones (GS-51…GS-71) solo como descomposición, con etiqueta idempotente. **Aplicado y verificado el 2026-09-29**. |
| Tareas ejecutables sin ciclos | Grafo en `TASKS.md` §3, acíclico (orden topológico: T-000/T-001a/T-005 → … → T-055f). |
| Arquitectura sustentada | D-02 con evidencia de S03 (C4 N2), R-FE y S01. |
| QA y regresión | `PLAN_PRUEBAS.md` §2–§4. |
| Implementador ≠ revisor | Protocolo §10 y criterios de cada tarea. |
| Reserva resistente a carreras | Push no forzado sobre un único archivo en `origin/developer`; rechazo → releer y reconstruir (protocolo §5). |
| Sincronización y recuperación entre repos | Herramienta con manifiesto y hashes; detección de copia desactualizada o editada (protocolo §9). |
| Compatibilidad FE/BE | Par de commits registrado en cada tarea transversal (protocolo §8). |
| Historial documental | Documentos emitidos inmutables, plantillas versionadas (ARQUITECTURA §8). |
| Staging vs producción | Aislamiento por servicios, base, usuario, directorios y secretos (§7). |
| Empaquetado final | Publicación .NET, SPA estática, Nginx y `systemd`; Docker no es requisito operativo. |
| Credenciales | User Secrets en local y gestor de secretos/variables protegidas en servidores; cualquier token expuesto debe revocarse. |
| `main` protegido | Prohibido sin autorización (protocolo §14; T-055f). |
