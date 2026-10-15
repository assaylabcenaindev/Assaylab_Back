# T-022 — Cierre técnico de correo local

Fecha: 2026-10-15

Jira: GS-58

Código publicado: `BE@0f7880547b1871327e295b516de0a9582f4bb499`

Estado: **COMPLETADA TÉCNICAMENTE**

## Resultado implementado

- Bandeja de salida PostgreSQL con clave de idempotencia única.
- Plantillas versionadas para activación, cotización, recotización, vista previa, informe final y recuperación.
- Contenido sensible protegido mediante Data Protection; el token de recuperación no se persiste en texto plano.
- Recuperación de clave y encolado en la misma transacción.
- Worker con lotes, `FOR UPDATE SKIP LOCKED`, lease recuperable, reintento exponencial y estado final fallido.
- Proveedor local que escribe `.eml` fuera del repositorio, solo en entornos locales y únicamente para destinatarios permitidos.
- Escritura atómica e idempotente del archivo local.
- Reintento manual auditado mediante `POST /api/v1/correos/{id}/reintentar`, protegido por `CORREOS_REINTENTAR`.
- Contrato OpenAPI actualizado y probado.
- Seis plantillas sintéticas; las plantillas comerciales están marcadas como prototipo no válido para emisión.

Amazon SES, adjuntos reales, rebotes y quejas permanecen fuera de alcance hasta T-051.

## Verificación del implementador

| Control | Resultado |
|---|---|
| `dotnet format --verify-no-changes` | Aprobado |
| `dotnet build -c Release` | Aprobado, 0 errores y 0 advertencias |
| `dotnet ef migrations has-pending-model-changes` | Aprobado; no hay cambios pendientes |
| Pruebas unitarias | 33/33 aprobadas |
| Pruebas focalizadas de correo con Docker | Ejecutadas sobre PostgreSQL efímero; proveedor, outbox, permisos HTTP y OpenAPI recorrieron el flujo esperado |
| Persistencia de archivos | Un solo `.eml` por identificador; allowlist cerrada y limpieza del directorio temporal en prueba |

Durante la revisión se corrigió un ruido operativo: las pruebas de contrato sin cadena de conexión ya no arrancan el worker. El worker continúa activo en desarrollo cuando existe una conexión configurada.

## Revisión independiente del SHA exacto

Se creó un checkout separado, detached y sin rama en `0f7880547b1871327e295b516de0a9582f4bb499`. Además, el workflow remoto de QA ejecutó el mismo SHA en un entorno limpio con Docker disponible.

- Árbol limpio y `HEAD` sin rama.
- Restauración NuGet completada.
- 33/33 pruebas unitarias aprobadas.
- 2/2 pruebas independientes de proveedor local y contrato OpenAPI aprobadas.
- La repetición detached local de dos pruebas Testcontainers fue bloqueada por el aislamiento de Windows antes de ejecutar lógica del producto; el workflow remoto resolvió esa limitación.
- CI de calidad `38765809034`: formato, build Release, 33/33 unitarias y 61/61 integraciones PostgreSQL aprobadas.
- CI de gobierno `38765809267`: reglas, herramientas y metadatos aprobados.

El dictamen técnico es aprobado, sin defectos bloqueantes. La limitación local queda registrada como diferencia de entorno y no como fallo del producto.

## Seguridad y operación local

- No hay contraseñas ni tokens en el repositorio, en esta evidencia o en el contrato.
- El destinatario debe existir en `Correo:Desarrollo:DestinatariosPermitidos`.
- La carpeta predeterminada es `%LOCALAPPDATA%\AssayLab\correo-salida`.
- El proveedor local rechaza entornos distintos de `Development` y `Testing`.
- Los errores persistidos se reducen al nombre seguro del tipo de excepción; no se persiste el mensaje del proveedor.
- Las claves de Data Protection se guardan fuera del repositorio.

## Criterios de salida de QA

1. CI de calidad y gobierno verde para el SHA exacto: **cumplido**.
2. Suite PostgreSQL completa sin fallos: **cumplido, 61/61**.
3. Dictamen independiente sin defectos bloqueantes: **cumplido**.
4. Reserva cerrada y Jira conciliado de forma idempotente, sin cambiar fechas, estimaciones ni sprint: **cumplido en el cierre documental posterior**.
