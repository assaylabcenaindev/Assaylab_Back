# Seguimiento operativo

Actualizado: 2026-10-01 por EQUIPO-01. Este archivo resume el estado ejecutable y los siguientes pasos sin reemplazar `TASKS.md`, Jira ni `RESERVAS.json`.

## Estado verificable

| Frente | Estado | Evidencia o siguiente control |
| --- | --- | --- |
| Backend base, PostgreSQL, CI, auditoria y calculo | Integrado en `developer`. | Commits ya publicados en backend; CI remoto previamente verde para backend. |
| Docker local | Activo para desarrollo. | Contenedor `assaylab-postgres-dev`, `127.0.0.1:54329`, base `assaylab`. La clave esta fuera del repositorio. |
| API local persistente | No queda levantada por el entorno del agente. | Ejecutar manualmente con `dotnet run --project src/AssayLab.Api --launch-profile http` cuando T-002 este integrado. |
| Frontend base | Integrado en `developer` y permanece en Angular 20. | Mantener Angular 20 salvo nueva decision humana documentada. |
| T-002 identidad API | **NO APTO para integración/cierre** hasta cerrar auditoría/CORS y revisión final. | `origin/feat/T-002-identidad@3b56fca`; build Release sin warnings, formato y suite de identidad PostgreSQL **16/16**, incluyendo recuperación de clave y HTTP. La rama de CORS/auditoría `cf529bd` fue revisada como NO APTA por atomicidad y eventos faltantes; requiere corrección antes de integrar. |
| T-003 autenticacion frontend | **Integrada técnicamente en FE `developer`, pendiente recorrido real con BE y cierre**. | `Assaylab_Front@0fbd97b`; revisión independiente APTO condicionada, `test:ci` 12/12, build integrado y `check:security` correctos. Falta integrar T-002 y ejecutar E2E con el par exacto BE@sha + FE@sha. |
| Jira | Parcialmente sincronizado. | No cerrar historias hasta que backend, frontend, pruebas y criterios completos pasen. |
| Word academico | No modificar todavia. | Alimentar evidencias reales para capitulos, pruebas, resultados y anexos. |

## Ejecucion local

PostgreSQL de desarrollo ya puede quedar corriendo en Docker:

```powershell
docker start assaylab-postgres-dev
docker ps --filter "name=assaylab-postgres-dev"
```

La cadena `ConnectionStrings:AssayLab` debe estar en secretos de usuario de .NET o en la variable `ConnectionStrings__AssayLab`. No escribir ni capturar la contrasena. Para aplicar migraciones:

```powershell
dotnet tool restore
dotnet ef database update --project src/AssayLab.Infrastructure
```

Para iniciar la API en una terminal del usuario:

```powershell
dotnet run --project src/AssayLab.Api --launch-profile http
```

Cuando el frontend este integrado con T-003:

```powershell
npm ci
npm start
```

El recorrido minimo de prueba sera: login interno, lectura de `/api/v1/usuarios/me`, navegacion protegida, alta o consulta de usuarios segun rol y cierre de sesion.

## Usuarios locales por rol

No se permite un `admin/admin` ni contrasenas fijas dentro del codigo, Git o Jira. Para desarrollo se prepararan cuentas sembradas solo en entorno local, con claves ingresadas por secretos o generadas fuera del repositorio.

| Usuario propuesto | Rol | Uso |
| --- | --- | --- |
| `admin@assaylab.local` | `ADMIN` | Configuracion, usuarios, catalogos y verificacion general. |
| `secretaria@assaylab.local` | `SECRETARIA` | Solicitudes, cotizaciones, pagos y notificaciones administrativas. |
| `analista@assaylab.local` | `ANALISTA` | Ordenes de trabajo, resultados y tareas tecnicas. |
| `direccion.tecnica@assaylab.local` | `DIRECCION_TECNICA` | Aprobaciones tecnicas, informes y autorizaciones restringidas. |
| `auditor@assaylab.local` | `AUDITOR` | Consulta de auditoria sin modificar datos operativos. |
| Cliente de prueba | `CLIENTE` | Se crea mediante enlace de activacion de un solo uso; no se envia contrasena. |

Pendiente tecnico inmediato: agregar script o semilla de desarrollo configurable en T-002 una vez que la revision independiente apruebe el nucleo de identidad.

## Trabajo que se puede avanzar ya

| Tarea | Subtareas inmediatas | Condicion de cierre |
| --- | --- | --- |
| T-002 identidad API | Completar revision independiente sobre `ce39e6f`; luego corregir auditoria de login/fallos/cambios de rol, CORS, recuperar/restablecer, validaciones y OpenAPI de seguridad. | Pruebas PostgreSQL y HTTP verdes; revision independiente aprobada; contrato publicado. |
| T-003 autenticacion FE | Completar revision independiente sobre `167407c`; rebasar/mezclar `developer`; integrar solo cuando T-002 este aprobado o marcar como listo contra contrato. | Build/test Angular 20 verdes e integracion contra API. |
| T-010 catalogo y precios sinteticos | Definir datos ficticios versionados, endpoints CRUD basicos, permisos y pruebas. | Catalogo persistido y separado de produccion. |
| T-011 solicitudes | Usar formato de ingreso existente, muestras multiples, numeracion del servidor y estados. | Solicitud persistida con pruebas de validacion/concurrencia. |
| T-012 UI solicitudes | Formularios contra contrato o mock temporal, estados de carga/error/vacio. | Pantalla conectada a API cuando T-011 este lista. |
| T-013/T-014 cotizaciones | Calculo determinista, impuestos/descuentos marcados como pendientes de definicion real, plantilla prototipo. | Cotizacion calculada por API con PDF o vista prototipo marcada. |
| T-016 QA recorrido 1 | E2E login -> solicitud -> cotizacion. | Evidencia con par exacto BE@sha + FE@sha. |
| T-022 correo local | Adaptador local a archivos `.eml`, sin envio real. | Mensajes generados sin secretos ni tokens en logs. |
| T-028 manual cliente v1 | **APTO CON CORRECCIONES; no cerrado**. | `origin/docs/T-028-manual-cliente@85e64b3`; revisión independiente confirmó alcance y ausencia de datos reales. Se corrigieron espacios finales y metadatos; faltan integración, capturas del portal y validación del laboratorio. |

## Bloqueos externos que no detienen desarrollo

| Bloqueo | Responsable | Avance permitido |
| --- | --- | --- |
| Formatos oficiales de cotizacion, OT e informe | Laboratorio / Dra. Vivien | Plantillas prototipo con leyenda `PROTOTIPO - NO VALIDO PARA EMISION`. |
| Catalogo, precios, metodos y formulas reales | Laboratorio / Dra. Vivien | Datos sinteticos deterministas y versionados. |
| Reglas tributarias, descuentos y vigencia comercial | Usuario / laboratorio | Parametros configurables, sin afirmar validez comercial. |
| Firma y autorizacion final de informes | Dra. Vivien / direccion tecnica | Permisos y flujo tecnico sin firma real. |
| Dominio, VPS, AWS SES y produccion | Usuario | Docker local, CI, staging futuro y checklist de produccion. |

## Reglas de avance

- Integrar solo en `developer`, con commits Conventional Commits en espanol y trailer `Jira: GS-nn`.
- No mencionar proveedores de IA en commits, PR, Jira ni metadatos.
- Quien implementa no aprueba su propia entrega; cada cambio relevante requiere revision independiente.
- No cerrar Jira por prototipos parciales: backend, frontend, pruebas, evidencia y criterios deben estar completos.
- Angular permanece en version 20 hasta nueva decision humana documentada.
- Los datos ficticios y plantillas provisionales deben estar separados de produccion y versionados para reemplazo posterior.

## Preguntas abiertas

| Pregunta | Impacto | Decision propuesta |
| --- | --- | --- |
| Claves locales de usuarios por rol | Permite probar login sin contrasenas fijas en Git. | Implementado en T-002 mediante `scripts/configurar-usuarios-locales.ps1`, que guarda claves en `dotnet user-secrets`. |
| Bloqueo repetido de QA automatizada con agentes | Retrasa integracion de T-002/T-003. | Usar checkout limpio manual y comandos con timeout; si Testcontainers se cuelga, reportar como limitacion sin cerrar la tarea. |
| Cierre de T-002 parcial | Refresh, usuario deshabilitado y cambio de roles ya tienen pruebas PostgreSQL publicadas; aun hay seguridad pendiente. | No cerrar GS-2; integrar solo con QA independiente y dejar defectos restantes vinculados/documentados. |
