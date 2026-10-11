# Seguimiento operativo

Actualizado: 2026-10-11 por EQUIPO-01. Este archivo resume el estado ejecutable y los siguientes pasos sin reemplazar `TASKS.md`, Jira ni `RESERVAS.json`.

## Estado verificable

| Frente | Estado | Evidencia o siguiente control |
| --- | --- | --- |
| Backend base, PostgreSQL, CI, auditoria y calculo | Integrado en `developer`. | Commits ya publicados en backend; CI remoto previamente verde para backend. |
| Docker local | Activo para desarrollo. | Contenedor `assaylab-postgres-dev`, `127.0.0.1:54329`; la base de validación integrada es `assaylab_integrated`. La base histórica `assaylab` conserva una discrepancia de migraciones y no se modificó. La clave esta fuera del repositorio. |
| API local persistente | Validada en esta ronda. | `http://localhost:5087`: `/health/live` y `/health/ready` devuelven 200 contra `assaylab_integrated`. |
| Frontend base | Integrado en `developer` y permanece en Angular 20. | Mantener Angular 20 salvo nueva decision humana documentada. |
| T-002 identidad API | **Brechas técnicas corregidas; cierre publicado pendiente**. | `ab57844`; bloqueo, revocación, recuperación de un solo uso, CORS y OpenAPI cubiertos. Regresión combinada backend: 24/24 unitarias y 42/42 integraciones PostgreSQL. |
| T-003 autenticacion frontend | **Brechas técnicas corregidas; evidencia de navegador pendiente**. | `Assaylab_Front@4980ff1`; Angular 20, `test:ci` 34/34, build, `check:security` y auditoría de ejecución correctos. |
| T-010 catálogo | **Código y permisos corregidos; evidencia de navegador pendiente**. | `BE@10ebf87 + FE@c7a141f`; `PRECIOS_GESTIONAR`, activación transaccional y auditoría verificadas. |
| T-011/T-012 solicitudes | **Contrato persistente y recargable completado**. | `BE@5ba84cd + FE@4980ff1`; cliente, servicio, caso, muestras y análisis sobreviven recarga; numeración concurrente probada. |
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

El recorrido mínimo de prueba es: login interno, lectura de `/api/v1/auth/me`, navegación protegida, catálogo según permiso, alta/recarga de solicitud y cierre de sesión. La cotización se incorpora al recorrido cuando terminen T-013/T-014.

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

Las cuentas locales permanecen en `dotnet user-secrets`; en un clon nuevo se crean con `scripts/configurar-usuarios-locales.ps1` y claves nuevas. No existen contraseñas predeterminadas en el repositorio.

## Trabajo que se puede avanzar ya

| Tarea | Subtareas inmediatas | Condicion de cierre |
| --- | --- | --- |
| T-002 identidad API | Publicar, comprobar CI y ejecutar el recorrido autenticado del par actual. | Login, renovación, permisos, cierre y recuperación con evidencia; después conciliar Jira. |
| T-003 autenticacion FE | Capturar recorrido Angular 20 por rol y permiso. | Login, navegación protegida, cambio obligatorio y cierre verificados. |
| T-010 catalogo y precios sinteticos | Capturar lectura y rechazo/autorización de mutaciones según permiso. | Catálogo persistido, auditado y claramente sintético. |
| T-011 solicitudes | Publicar y comprobar CI del contrato completo. | Solicitud persistida, recargada y con numeración concurrente verificada. |
| T-012 UI solicitudes | Capturar alta, listado, recarga y edición. | Pantalla conectada a la API sin depender del estado de sesión. |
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

- Implementar y publicar directamente en `developer`; no crear ramas de tarea y no tocar `main` hasta la promoción final.
- No mencionar proveedores de IA en commits, PR, Jira ni metadatos.
- Quien implementa no aprueba su propia entrega; QA revisa el SHA exacto en un checkout temporal o detached.
- No cerrar Jira por prototipos parciales: backend, frontend, pruebas, evidencia y criterios deben estar completos.
- Angular permanece en version 20 hasta nueva decision humana documentada.
- Los datos ficticios y plantillas provisionales deben estar separados de produccion y versionados para reemplazo posterior.

## Preguntas abiertas

| Pregunta | Impacto | Decision propuesta |
| --- | --- | --- |
| Claves locales de usuarios por rol | Permite probar login sin contrasenas fijas en Git. | Implementado en T-002 mediante `scripts/configurar-usuarios-locales.ps1`, que guarda claves en `dotnet user-secrets`. |
| Bloqueo repetido de QA automatizada con agentes | Retrasa integracion de T-002/T-003. | Usar checkout limpio manual y comandos con timeout; si Testcontainers se cuelga, reportar como limitacion sin cerrar la tarea. |
| Cierre de T-002 parcial | La integración técnica y las pruebas automatizadas están verdes; falta una sesión real con usuarios locales y aceptación funcional. | Mantener GS-2 en revisión/QA hasta adjuntar evidencia del recorrido autenticado; no cerrar por la sola integración. |
