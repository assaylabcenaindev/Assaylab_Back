# Evidencia T-007 — compatibilidad con Session Pooler

Fecha: 2026-10-19. Estado: corrección validada localmente; repetición contra Supabase pendiente de ejecución por el responsable de las credenciales.

## Incidencia reproducida

La conexión administrativa, la preparación de roles y las migraciones llegaron a ejecutarse en el PostgreSQL compartido. El aprovisionamiento posterior no pudo leer `assaylab.__EFMigrationsHistory` porque el *Session Pooler* creó esa tabla con `assaylab_migrator` como propietario, aunque la conexión de migración solicitaba el rol `assaylab_owner` mediante una opción de inicio.

No se borraron tablas, migraciones ni datos. Las credenciales se introdujeron en prompts enmascarados y no se incorporaron a archivos, comandos versionados ni evidencias.

## Corrección

- `roles-preparar` deja de intentar cambiar objetos de propietarios ajenos a la sesión;
- `propiedad-normalizar` se conecta expresamente como `assaylab_migrator` sin cambio de rol;
- el comando transfiere únicamente tablas y secuencias propias dentro del esquema `assaylab` hacia `assaylab_owner`;
- la secuencia automatizada normaliza antes y después de migrar, y solo entonces reaplica los permisos de `assaylab_app`;
- el asistente tolera la caché temporal de credenciales de Supavisor mediante reconexiones nuevas y limitadas;
- la reaplicación final de permisos no vuelve a cambiar las contraseñas de los roles;
- la clave ADMIN se valida antes de modificar PostgreSQL y existe una recuperación aislada cuando solo falla su aprovisionamiento;
- la operación es idempotente y no actúa sobre `auth`, `storage`, `public` ni otros esquemas del proveedor.

## Regresión automatizada

La prueba `RolesSeparados_MigranYRestringenAuditoria` reproduce deliberadamente una migración sin `Options=role`, comprueba que el historial queda inicialmente a nombre de `assaylab_migrator`, normaliza la propiedad y verifica luego:

- lectura del historial y tablas de negocio por `assaylab_app`;
- rechazo de mutaciones sobre la auditoría;
- cambio de rol explícito disponible para el migrador;
- permiso de creación del propietario lógico.

Resultados locales en configuración `Release`:

| Control | Resultado |
| --- | --- |
| compilación de la solución | correcta, 0 advertencias y 0 errores |
| formato y análisis de diferencias | correctos |
| prueba específica de roles y propiedad | 1/1 aprobada |
| pruebas unitarias | 42/42 aprobadas |
| integraciones PostgreSQL | 73/73 aprobadas |
| sintaxis del asistente PowerShell | válida |

La tarea permanece en QA hasta completar otra ejecución del asistente contra Supabase y comprobar aprovisionamiento, inicio de sesión y persistencia desde una segunda instancia.
