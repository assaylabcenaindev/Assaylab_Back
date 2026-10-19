# Evidencia T-007 — compatibilidad con Session Pooler

Fecha: 2026-10-19. Estado: completada y validada contra Supabase.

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

## Validación compartida final

- El asistente verificó la conexión TLS mediante Session Pooler, preparó roles, normalizó propietarios y aplicó todas las migraciones sin borrar información.
- `assaylab_app` recibió los permisos finales y pudo aprovisionar una sola vez `admin@assaylab.com`; la contraseña no se registró en consola ni evidencia.
- La API se reinició después del aprovisionamiento y `GET /health/ready` respondió HTTP 200 con estado `Healthy`, lo que comprueba acceso real a PostgreSQL.
- El ADMIN persistido inició sesión y abrió el formulario de solicitudes en Angular 20; la validación visual fue aportada por el responsable del entorno.
- `BE@2179fbcd26afefdf9757ba887b874d74ce496c01` aprobó QA independiente `39291529101` y gobierno `39291528739`.
- La restauración en PostgreSQL 17 limpio y el uso compartido de Data Protection ya estaban aprobados en la entrega base; Supabase se usa solo como PostgreSQL temporal y no se adoptaron servicios propietarios.

T-007 queda completada. La adquisición de VPS, dominio y AWS continúa en las tareas de despliegue y no afecta este cierre.
