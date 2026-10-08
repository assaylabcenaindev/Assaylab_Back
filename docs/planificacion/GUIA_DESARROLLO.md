# Guía de desarrollo y revisión

Vigente desde el 2026-09-30 por aprobación del plan integral. Complementa el protocolo, no crea otra fuente de estados. Planificación en backend; copia verificada en frontend.

## Arquitectura y contratos

Monolito modular .NET 10 con Dominio sin dependencias, Aplicación con casos de uso e interfaces e Infraestructura con EF Core, correo y archivos. API compone dependencias y exige permisos. SPA Angular 20 estática; Angular 20 se mantiene como decisión vigente del proyecto y cualquier cambio de versión mayor exige una nueva decisión humana documentada. No microservicios, repositorios genéricos ni capas extra sin necesidad demostrada y ADR.

Módulos intercambian contratos de aplicación, nunca escrituras directas en tablas ajenas. OpenAPI publicado antes del consumidor: /api/v1, UUID, camelCase, ProblemDetails y errores de campo. El servidor decide numeración, permisos, importes y estados. Decimales en importes, UTC en almacenamiento, transacciones e idempotencia en acciones críticas. Un escritor por migración y por contrato. No cambiar contrato sin actualizar pruebas/consumidores y registrar compatibilidad.

Validar toda entrada, permisos por recurso y aislamiento de clientes. Acceso en memoria, refresh rotativo en cookie protegida y activación con vencimiento/de un solo uso. No claves ni tokens en logs. Correo local restringido antes de SES. Documentos emitidos inmutables con snapshot, versión de plantilla, archivo exacto y hash.

## Flujo de trabajo y Scrum

Objetivo del producto: trazabilidad del ciclo solicitud a informe del laboratorio. Mantener objetivos de sprint e incrementos en Jira, sin alterar fechas ni estimaciones originales. El backlog técnico amplía la descomposición, no duplica esfuerzo ni autoriza funciones fuera del Capstone.

Preparado para trabajar: requisito y criterio verificables, dependencias resueltas o mock identificado, contrato cuando aplique, reserva libre y datos sintéticos definidos. La Definition of Ready es acuerdo del equipo, no elemento obligatorio adicional de Scrum.

Terminado: criterios satisfechos, pruebas ejecutadas, revisión independiente, ausencia de defectos bloqueantes, integración verificada, evidencia publicada, Jira/documentación/reserva reconciliados. Separar terminado técnico de aprobación del laboratorio; un prototipo no completa el criterio de formato oficial.

Registrar objetivo y selección en planificación del sprint; revisar avance y obstáculos diariamente; demostrar incremento en revisión y registrar mejoras de proceso en retrospectiva. Solo documentar eventos ocurridos y participantes reales. Roles Scrum humanos se mantienen según los acuerdos del proyecto: ningún agente se autodesigna Product Owner ni aprueba negocio por la doctora. Fuente: https://scrumguides.org/docs/scrumguide/v2020/2020-Scrum-Guide-Spanish-Latin-South-American.pdf

## Revisiones y pruebas

El agente QA automático revisa cada SHA publicado desde un checkout limpio y emite un dictamen reproducible. Justin y Jhoel implementan por turnos y no se autoaprueban. Autenticación, permisos, migraciones, correo y documentos requieren además revisión de seguridad/datos. Si la cobertura necesaria no está automatizada o falta un insumo humano, publicar `EN_QA`/`BLOQUEADA` y seguir la siguiente tarea compatible; nunca inventar aprobación. Una revisión de código no sustituye QA.

Checklist: alcance y requisitos; contrato/API; permisos y datos; errores/concurrencia; pruebas positivas y negativas; migración/reversión; accesibilidad y estados de interfaz; secretos/dependencias; documentación y evidencia. Hallazgo bloqueante se corrige y se vuelve a probar.

CI es el agente QA automático: valida build, pruebas, formato, mensajes y metadatos Git, dependencias y patrones de secretos; publica dictamen y artefactos. PostgreSQL se prueba de verdad, no con InMemory. E2E registra par exacto BE@sha + FE@sha. Cada workflow usa permisos mínimos y no entrega secretos a contribuciones no confiables. No confundir un workflow escrito o una regresión general verde con la cobertura específica de una tarea.

## Commits y entregas

Conventional Commits: tipos feat/fix/docs/test/refactor/perf/ci/build/chore/style/revert; alcance T-xxx o módulo para coordinación; resumen y cuerpo en español, `Jira: GS-nn`. Los cambios incompatibles se identifican con `!` y explicación. Hook rechaza mensajes inválidos, no los reescribe. No atribuciones de IA en mensajes, autores ni PR; preservar identidad humana real. Fuente: https://www.conventionalcommits.org/es/v1.0.0/

Commit al completar un cambio coherente y probado; no incluir archivos ajenos con un git add indiscriminado. Push de rama, revisión, integración y verificación remota. No force push, no main, no reescritura histórica. Al interrumpir: rama/SHA publicados, pruebas, límites, reserva y siguiente paso exacto.

## Entornos y prototipos

Datos ficticios deterministas y opción demo explícita, separada de entrega. Nunca fallback silencioso ante caída de API ni administrador embebido. PDF provisional marcado PROTOTIPO — NO VÁLIDO PARA EMISIÓN, sin firma real. Cambios oficiales se incorporan como versiones nuevas y regresión; históricos emitidos se conservan.

Servicios locales se registran con dueño, comando, PID o contenedor, puerto, salud y parada. No detener procesos ajenos. No dejar watchers sin propósito. Un servicio iniciado no prueba que sigue saludable: verificar antes de informar. No gastos, DNS, correo real ni producción sin los insumos y autorizaciones correspondientes.
