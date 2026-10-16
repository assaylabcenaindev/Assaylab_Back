# Evidencia T-007 — portabilidad PostgreSQL e identidad

Fecha: 2026-10-16. Código publicado: `BE@3e66aed6dba2ba8b47da198a90d6aa3b796b8b02`. Estado: QA local e independiente aprobadas; validación de Supabase real pendiente.

## Alcance comprobado

- historial EF normalizado en `assaylab.__EFMigrationsHistory`;
- migración segura desde historia heredada en `public` y rechazo de historiales divergentes;
- roles separados `assaylab_owner`, `assaylab_migrator` y `assaylab_app`;
- auditoría sin `UPDATE`, `DELETE` ni `TRUNCATE` para la API;
- claves de Data Protection persistidas en PostgreSQL y compartidas por instancias;
- migrador y aprovisionador de ADMIN independientes de la API;
- administrador no sobrescribible y cambio de clave obligatorio;
- respaldo y restauración lógica en PostgreSQL 17;
- imágenes Docker sin ejecución como root y volumen documental persistente.

## Validaciones ejecutadas

| Validación | Resultado |
| --- | --- |
| compilación solución | 0 advertencias, 0 errores |
| modelo EF | sin cambios pendientes después de la migración |
| dependencias NuGet | 0 vulnerabilidades conocidas directas o transitivas |
| migración heredada y Data Protection | aprobadas |
| privilegios PostgreSQL | aprobados; propietario con `CREATE`, API sin mutación de auditoría |
| respaldo/restauración | 15 migraciones recuperadas en PostgreSQL 17 limpio |
| Docker desde volumen vacío | roles y migrador exit 0; API/PostgreSQL saludables |
| aprovisionamiento | ADMIN creado una vez; login HTTP 200; token y cookie emitidos |
| suite backend | 33/33 unitarias y 65/65 integraciones PostgreSQL aprobadas |
| checkout separado | SHA exacto en worktree detached, sin reutilizar cambios no versionados |
| QA independiente | GitHub run `38910649081`, formato, Release y suite completa aprobados |
| gobierno | GitHub run `38910649145`, reglas Git, herramientas y metadatos aprobados |

El recorrido Docker usó el proyecto temporal aislado `assaylab-validation`, puertos `15080/18088` y secretos efímeros generados en memoria. El volumen temporal se elimina al terminar la QA.

## Limitación externa

No se usó la contraseña de Supabase expuesta en la conversación. Debe rotarse en el panel; después se repite roles → migración → aprovisionamiento → salud sobre el proyecto compartido. Hasta entonces GS-75 no debe declararse completamente finalizada.

GS-75 permanece En curso exclusivamente porque la comprobación contra la base compartida aún no puede ejecutarse de forma segura.

## Reversión

Los cambios de esquema avanzan mediante migraciones. La transición a VPS usa respaldo lógico y cambio reversible de cadena; no se ejecuta `reset`, `force-push`, downgrade destructivo ni copia directa del directorio de datos.
