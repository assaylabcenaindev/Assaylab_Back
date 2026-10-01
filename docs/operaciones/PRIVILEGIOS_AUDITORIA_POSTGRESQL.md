# Privilegios append-only de auditoría

La migración crea `assaylab.auditoria_evento`, pero no puede revocar permisos al usuario operativo: una migración se ejecuta con una cuenta de despliegue y PostgreSQL no permite que una cuenta se quite permisos que necesita para ejecutar la propia migración. Aplicar el siguiente procedimiento **después de cada alta de entorno** con el propietario de la tabla o una cuenta de administración. No usarlo con la cuenta de la aplicación.

1. Sustituir `assaylab_app` por el rol operativo real, que no debe ser propietario de la base, esquema ni tabla.
2. Aplicar las migraciones de EF con un rol de despliegue separado.
3. Ejecutar el script y guardar la evidencia privada del entorno (sin contraseñas).
4. Comprobar con una conexión de `assaylab_app` que `INSERT` funciona y que `UPDATE`, `DELETE` y `TRUNCATE` devuelven permiso denegado.

```sql
REVOKE ALL ON TABLE assaylab.auditoria_evento FROM PUBLIC;
GRANT USAGE ON SCHEMA assaylab TO assaylab_app;
GRANT SELECT, INSERT ON TABLE assaylab.auditoria_evento TO assaylab_app;
REVOKE UPDATE, DELETE, TRUNCATE, REFERENCES, TRIGGER
    ON TABLE assaylab.auditoria_evento FROM assaylab_app;
```

El rol operativo tampoco debe tener membresía, `SET ROLE` ni privilegios de propietario que le permitan recuperar esos permisos. Las escrituras del interceptor y de `IAuditoria` se incluyen en la misma transacción de EF que la operación de negocio: un rechazo de inserción de auditoría revierte esa operación. Este control de permisos complementa, no reemplaza, las revisiones de aplicación.
