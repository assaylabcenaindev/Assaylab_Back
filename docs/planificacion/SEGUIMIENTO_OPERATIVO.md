# Seguimiento operativo

Actualizado: 2026-10-02 por EQUIPO-01. Este archivo resume el estado ejecutable y los siguientes pasos sin reemplazar `TASKS.md`, Jira ni `RESERVAS.json`.

## Estado verificable

| Frente | Estado | Evidencia o siguiente control |
| --- | --- | --- |
| Backend base, PostgreSQL, CI, auditoria y calculo | Integrado en `developer`. | Commits ya publicados en backend; CI remoto previamente verde para backend. |
| Docker local | Activo para desarrollo. | Contenedor `assaylab-postgres-dev`, `127.0.0.1:54329`; la base de validación integrada es `assaylab_integrated`. La base histórica `assaylab` conserva una discrepancia de migraciones y no se modificó. La clave esta fuera del repositorio. |
| API local persistente | Validada en esta ronda. | `http://localhost:5087`: `/health/live` y `/health/ready` devuelven 200 contra `assaylab_integrated`. |
| Frontend base | Integrado en `developer` y permanece en Angular 20. | Mantener Angular 20 salvo nueva decision humana documentada. |
| T-002 identidad API | **Integrada técnicamente en backend `developer`; cierre funcional pendiente**. | `aead8d6` sobre `5839dea`; formato y compilación Release sin advertencias, suite de identidad PostgreSQL 17/17. El API integrado responde salud 200 en la base limpia `assaylab_integrated`; cinco cuentas locales devuelven login 200. Falta recorrido de negocio y aceptación. |
| T-003 autenticacion frontend | **Integrada técnicamente en FE `developer`; login de pareja validado**. | `Assaylab_Front@0fbd97b`; Angular 20, `test:ci` 12/12, build integrado y `check:security` correctos. SPA 200, proxy `/health/live` 200, login ADMIN y `/api/v1/auth/me` 200. Falta recorrido funcional completo desde la UI. |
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

El recorrido minimo de prueba sera: login interno, lectura de `/api/v1/auth/me`, navegacion protegida, alta o consulta de usuarios segun rol y cierre de sesion.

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

Pendiente tecnico inmediato: conservar las cuentas locales en `dotnet user-secrets` y ejecutar el recorrido funcional; en un clon nuevo usar `scripts/configurar-usuarios-locales.ps1` con claves nuevas.

## Trabajo que se puede avanzar ya

| Tarea | Subtareas inmediatas | Condicion de cierre |
| --- | --- | --- |
| T-002 identidad API | Ejecutar cuentas locales y recorrido autenticado independiente sobre `5839dea`; conservar la base histórica sin migrarla destructivamente. | Login, renovación, permisos, cierre y recuperación verificados con evidencia; después actualizar Jira. |
| T-003 autenticacion FE | Ejecutar recorrido Angular 20 con sesión real contra el API integrado. | Login, navegación protegida y cierre de sesión verificados con el par `BE@5839dea + FE@0fbd97b`. |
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
| Cierre de T-002 parcial | La integración técnica y las pruebas automatizadas están verdes; falta una sesión real con usuarios locales y aceptación funcional. | Mantener GS-2 en revisión/QA hasta adjuntar evidencia del recorrido autenticado; no cerrar por la sola integración. |
