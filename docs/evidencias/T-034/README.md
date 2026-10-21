# Evidencia T-034 — Calidad MVP 3

## Resultado

La regresión R3 quedó aprobada sobre el par exacto `BE@9095a46d7d9c733413eff66fa54f58e23cb9a9f8 + FE@5206d7c070e2018951dacb5ef94cc49493e7c689`, publicado en `developer`.

El recorrido verificó el flujo comercial ya entregado hasta pago, la creación idempotente de la orden de trabajo, asignación no exclusiva a dos analistas, captura directa, captura mediante fórmula versionada, concurrencia optimista, auditoría y actualización determinista del avance de 0 % a 50 % y 100 %.

## Cobertura funcional

- Activación de cliente de un solo uso, aislamiento entre clientes, aprobación de cotización y confirmación idempotente de pago.
- Creación de OT con dos análisis, documento persistido y dos analistas asignados de forma simultánea.
- Resultado directo `7.15` con guardado, autor, ETag y completado.
- Resultado calculado con `masa_inicial = 10.00` y `masa_final = 2.00`; el servidor devolvió `80.00 %` usando la versión de fórmula persistida.
- Rechazo `412 Precondition Failed` para una escritura con ETag obsoleto.
- Progreso de OT comprobado en 0 %, 50 % y 100 %; estado final `Completada` y dos análisis completados.
- Persistencia PostgreSQL, auditoría de cambios y descarga autorizada del PDF de OT.

## Defectos encontrados y corregidos

| Defecto | Riesgo | Corrección | Verificación |
|---|---|---|---|
| La escala 2 de una fórmula se serializaba como `80.0`. | Medio | El API formatea el decimal con la escala versionada (`F2`). | Integración y navegador muestran `80.00 %`; `BE@5701785`. |
| La bandeja mostraba el estado técnico `EnProceso`. | Bajo | Angular 20 convierte estados PascalCase/snake_case a texto de producto. | Prueba unitaria y captura final; `FE@54ff887`. |
| La respuesta inmediata de guardado podía mostrar `Usuario no disponible`. | Medio | El API vuelve a resolver el nombre del actor después de cada guardado/completado. | Integración exige ID y nombre del autor; `BE@9095a46`. |

No quedaron defectos críticos, altos ni medios abiertos dentro del alcance de T-034.

## Pruebas y revisión independiente

| Control | Resultado |
|---|---|
| Formato y build .NET 10 Release | Aprobado, 0 errores y 0 advertencias |
| Unitarias backend | 57/57 aprobadas |
| Integración PostgreSQL | 77/77 aprobadas |
| QA backend | GitHub Actions `39661088442` sobre `9095a46` |
| Gobierno backend | GitHub Actions `39661088410` aprobado sobre `9095a46` |
| Build y seguridad Angular 20 | Aprobados; auditoría de producción sin vulnerabilidades |
| Pruebas frontend | 115/115 aprobadas |
| QA frontend | GitHub Actions `39661448359` aprobado sobre `5206d7c` |

La revisión automática se ejecutó en GitHub Actions sobre los SHAs publicados y no modificó la entrega. El dictamen técnico final es **APROBADO**.

Jira GS-28 y GS-29 quedaron en `Finalizada`; la relectura posterior fue idempotente y devolvió cero operaciones. Ver `jira-verificacion-final-20261021.md`.

## Recorrido real en Docker y navegador

Se usó una pila descartable con PostgreSQL 17, API .NET 10 y Angular 20. La base partió vacía, se aplicaron todas las migraciones y se aprovisionaron únicamente identidades y datos ficticios de QA.

- `01-bandeja-inicial-0-porciento.png`: OT ficticia visible para los dos analistas, con 0 de 2 análisis.
- `02-avance-50-porciento-defecto-detectado.png`: primer análisis completado y avance en 50 %; conserva el defecto visual detectado durante QA.
- `03-calculo-servidor-80-00.png`: variables y resultado `80.00 %` calculado por el servidor con autor identificado.
- `04-orden-completada-100-porciento.png`: estado legible `Completada`, 2 de 2 análisis y avance 100 % después de la corrección.

Los artefactos crudos permanecen fuera de Git en `Assaylab_Front/output/playwright/T-034/`. Las capturas seleccionadas contienen solo datos sintéticos y no contienen contraseñas ni tokens.

## Límites y continuidad

- R3 queda cerrada técnicamente; la aceptación de fórmulas, precios y formatos institucionales continúa en T-000.
- Los diez `.xls` recibidos siguen cifrados. No se inventaron ni copiaron reglas de esos archivos.
- T-040 queda habilitada para correcciones con motivo y cierre técnico; T-041 puede continuar en paralelo con la consulta de auditoría.
- El esquema más reciente se validó desde cero en PostgreSQL 17 local. Aplicar las migraciones posteriores a T-007 en Supabase requiere que un operador introduzca de nuevo una credencial vigente de forma segura.
