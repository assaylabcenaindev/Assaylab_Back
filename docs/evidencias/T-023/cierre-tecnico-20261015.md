# T-023 — Cierre técnico del motor documental de cotizaciones

## Identificación

- Tarea: T-023
- Jira: GS-59
- Fecha de verificación: 2026-10-15
- Código probado: `BE@c45f4f8f374640dce14aff6c29d036f61e865fe8 + FE@8f700b2c364544f33df739f4d9ff2c74aaaaf15a`
- Backend CI: [Calidad del backend 38775701846](https://github.com/JOURT1/Assaylab_Back/actions/runs/38775701846)
- Gobierno backend: [38775701752](https://github.com/JOURT1/Assaylab_Back/actions/runs/38775701752)
- Frontend CI: [Calidad frontend 38775219641](https://github.com/JOURT1/Assaylab_Front/actions/runs/38775219641)
- Decisión: [`ADR-0001`](../../adr/0001-motor-pdf-cotizaciones.md)
- Jira: GS-59 quedó `Finalizada`; una segunda simulación devolvió cero operaciones pendientes.

## Resultado implementado

- Plantillas de cotización versionadas en PostgreSQL, con una sola versión activa y sin eliminación ni modificación histórica.
- Configuración JSON limitada a campos conocidos y validada antes de crear o activar; color inválido responde `422`.
- Generación PDF A4 con QuestPDF al emitir una cotización.
- Archivo exacto guardado fuera del repositorio; PostgreSQL conserva categoría, entidad propietaria, creador, plantilla, nombre, MIME, ruta, tamaño y SHA-256.
- Asociación inmutable `cotizacion.documento_id`; una emisión histórica sin documento se recupera al repetir la misma clave idempotente.
- Descarga autenticada con verificación de tamaño y SHA-256. Archivo ausente, ilegible o alterado produce `409` y auditoría `INTEGRIDAD_DOCUMENTO_FALLIDA`.
- UI Angular 20 para listar, crear y activar plantillas mediante `PLANTILLAS_GESTIONAR`.
- Botón de descarga para versiones emitidas o reemplazadas; errores `404` y `409` se explican sin presentar un archivo inválido.
- OpenAPI actualizado con los endpoints y `documentoId`.

## Verificaciones

| Control | Resultado observado |
|---|---|
| `dotnet format AssayLab.sln --verify-no-changes --no-restore` | Aprobado |
| `dotnet build AssayLab.sln -c Release --no-restore -m:1 -p:BuildInParallel=false` | Aprobado, 0 advertencias y 0 errores |
| Unitarias backend | 33/33 aprobadas |
| Integraciones PostgreSQL en CI | 62/62 aprobadas |
| Modelo EF vs migraciones | Sin cambios pendientes |
| Migración local | `20261015140644_CorreoOutboxT022` y `20261015163359_DocumentosCotizacionT023` aplicadas; readiness `200 Healthy` |
| Build Angular 20 | Aprobado |
| Pruebas Angular 20 | 66/66 aprobadas en Chrome Headless |
| Seguridad frontend | Control preventivo aprobado; `npm audit --omit=dev --audit-level=high`: 0 vulnerabilidades |
| Permiso de plantillas | Rol sin `PLANTILLAS_GESTIONAR`: `403`; ADMIN/DIRECCION_TECNICA: autorizado en integración |
| Inmutabilidad | Cambiar o eliminar metadatos emitidos es rechazado; una nueva plantilla no cambia el hash anterior |
| Integridad | Alteración del archivo bloqueada con `409` y evento de auditoría |
| Smoke local | API en `5087`, SPA en `4600`, `/health/ready` responde `200 Healthy`; login visible. El `401` del refresh sin cookie es esperado |

La CI backend ejecutó Docker y PostgreSQL reales. El intento local aislado de Testcontainers quedó bloqueado por permisos del entorno, por lo que no se sustituyó ni ocultó: el mismo SHA se verificó en la CI independiente.

## Evidencia documental y visual

- [PDF con datos ficticios](cotizacion-prototipo-datos-ficticios.pdf), 42 783 bytes.
- SHA-256 del PDF: `595e1448b2c426644091ea338cfc4f48bdd7de2f969ee4ef172f7cbc66be204c`.
- [Captura renderizada de la página 1](capturas/01-cotizacion-prototipo-renderizada.png).

La página se renderizó a PNG y se inspeccionó visualmente: tamaño A4, encabezado, aviso rojo de prototipo, tabla, totales, pie y paginación visibles, sin recortes ni superposiciones.

## Defectos encontrados y corregidos durante la verificación

1. Una plantilla aceptaba caracteres no hexadecimales en el color; ahora valida cada dígito.
2. La activación de V2 chocaba con el índice único de plantilla activa; ahora desactiva y persiste V1 dentro de la misma transacción antes de activar V2.
3. La configuración temporal de pruebas no llegaba al host; ahora se inyecta antes de construir la aplicación.
4. La auditoría de integridad usaba un resultado fuera del contrato; ahora registra `RECHAZADO`.
5. Cotizaciones emitidas antes de T-023 no podían recuperar su PDF; ahora la misma clave idempotente completa la asociación faltante.
6. Una ruta física repetida podía bloquear la recuperación después de una caída; cada escritura usa un identificador físico único y nunca sobrescribe archivos existentes.

## Límites y trabajo posterior

- El formato oficial X02 y su aprobación por el laboratorio siguen pendientes en T-000/PR-DOC-01. El archivo incluido es solo prototipo.
- El CLIENTE no descarga todavía desde el portal; ese aislamiento y autorización pertenecen a T-021.
- La restauración conjunta de PostgreSQL y volumen se demostrará en T-055d.
- La reconciliación de archivos no referenciados después de una caída abrupta se incorpora a las operaciones del volumen; nunca debe borrar archivos registrados.
- La licencia Community y el impacto en el contenedor deben revalidarse antes de uso comercial/T-055a.
- Las reglas de precios, impuestos y vigencia continúan sintéticas y parametrizadas hasta recibir los datos oficiales.

## Dictamen

T-023 queda **completada técnicamente** y conciliada en Jira. Cumple generación, versionamiento, descarga autorizada, inmutabilidad, verificación de integridad y administración Angular 20. La aprobación del diseño oficial permanece visible como aceptación externa y no invalida el motor técnico.
