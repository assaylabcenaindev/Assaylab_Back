# Guía de desarrollo y revisión

Vigente desde el 2026-10-10. Complementa el protocolo y no crea una fuente paralela de estados.

## Arquitectura

AssayLab es un monolito modular .NET 10 con PostgreSQL y una SPA Angular 20. Dominio no depende de infraestructura; Aplicación define casos de uso e interfaces; Infraestructura implementa persistencia/adaptadores; API compone dependencias y autorización. No introducir microservicios, repositorios genéricos ni capas nuevas sin necesidad comprobada y ADR.

Los módulos se comunican mediante contratos de aplicación. La API mantiene `/api/v1`, UUID, camelCase y ProblemDetails. El servidor controla numeración, permisos, importes, estados, concurrencia e idempotencia. UTC se usa en persistencia; `decimal` en importes. Cada cambio de contrato actualiza OpenAPI, pruebas y consumidores.

## Seguridad y datos

- Validar entradas, permisos por endpoint/recurso y separación entre clientes.
- Token de acceso en memoria y refresh rotativo en cookie protegida.
- Activación y recuperación con vencimiento y un solo uso.
- Secretos solo en variables de entorno o almacenes locales.
- Auditoría append-only desde el inicio.
- Documentos emitidos inmutables con snapshot, versión y hash.
- Correo local restringido antes del adaptador externo.
- Datos ficticios deterministas y prototipos claramente rotulados.

## Flujo en developer

Un escritor por repositorio implementa directamente en `developer`. No hay rotación semanal ni ramas de tarea. Antes de editar y antes de publicar se actualiza el remoto por fast-forward. Las reservas serializan repositorio, migraciones, contratos y archivos transversales.

Los commits son coherentes, probados, Conventional Commits en español y llevan `Jira: GS-nn`. No contienen secretos ni atribuciones de herramientas. Después del push, CI verifica el SHA; cualquier corrección se publica como un nuevo commit.

## Scrum y terminado

El objetivo del producto es dar trazabilidad al ciclo solicitud → informe. Jira conserva fechas, pertenencia a sprints y estimaciones originales. Las incidencias nunca se eliminan ni se sacan del sprint: se mantienen con su estado real `Tareas por hacer`, `En curso` o `Finalizada`. Adelantar una tarea técnicamente lista está permitido.

La visibilidad no gobierna el estado. No reabrir tareas, no moverlas de sprint y no alterar la columna finalizada para hacerlas aparecer. En un tablero Scrum de Jira, las finalizadas de un sprint futuro pueden quedar ocultas y un sprint cerrado se consulta en **Informes**, no en Backlog. Para revisar Sprint 1, 2 y 3 juntos usar **Lista** con `project = GS AND Sprint in (130, 131, 132) ORDER BY Sprint ASC, key ASC`.

Una tarea está preparada cuando tiene criterios verificables, dependencias técnicas resueltas o prototipo explícito, contrato cuando aplique, datos de prueba y reserva libre.

Terminado exige: criterios satisfechos, pruebas aplicables verdes, QA independiente, ausencia de defectos bloqueantes, integración verificada, evidencia publicada y Jira/documentación/reserva conciliados. Aprobación técnica no equivale a aceptación del laboratorio.

Registrar solo eventos Scrum, participantes y resultados reales. Ningún agente asume el rol humano de Product Owner ni aprueba negocio.

## Pruebas y revisión

La intensidad de prueba sigue el riesgo:

- compilación, formato, unitarias y controles de dependencias/secretos;
- PostgreSQL real, migraciones, persistencia y concurrencia;
- autenticación, revocación, expiración, reutilización, permisos y separación;
- importes, versiones inmutables, numeración e idempotencia;
- estados de UI, errores, accesibilidad básica y conflictos;
- documentos: paginación, autorización, hash e inmutabilidad;
- E2E por incremento con `BE@sha + FE@sha`;
- restauración y reversión antes de entrega final.

QA revisa un SHA publicado desde checkout limpio/detached y no corrige su propia entrega. Un workflow verde solo demuestra sus comandos. Hallazgos se corrigen y se vuelve a probar.

## Evidencia y servicios

Cada tarea registra decisiones, comandos, resultados, capturas sanitizadas, defectos y límites. Los servicios locales se documentan con comando, puerto, salud y parada; no se dejan watchers sin propósito ni se detienen procesos ajenos.

Las capturas reproducibles se obtienen con navegador automatizado. Los crudos van a `output/playwright/T-xxx/`; la evidencia seleccionada a `docs/evidencias/T-xxx/`.

Referencias: Scrum Guide 2020 y Conventional Commits 1.0.0 enlazadas en la planificación.
