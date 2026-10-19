# T-044 - Documento de orden de trabajo

## Estado y trazabilidad

- Jira: GS-63, subtarea de GS-22.
- Implementación: `BE@7243172848f04844e2b11bd36c1d96c40f5c7bd5`.
- Frontend de referencia, sin cambios funcionales: `FE@01052e14ac2fe68ef9f80cf4e9ece98d8a0a3990`.
- Rama: `developer`; `main` no fue modificada.
- Estado: **completada técnicamente como prototipo**.
- Límite de negocio: X03 no ha sido entregado ni aprobado por el laboratorio. La sustitución y aceptación del formato oficial permanecen en T-000/GS-51.

## Resultado implementado

- Plantilla `OrdenTrabajo` versionada e independiente de la plantilla de cotización.
- Plantilla v1 inicial activa, marcada `PROTOTIPO - NO VÁLIDO PARA EMISIÓN` y sembrada por migración.
- Generación automática del PDF al crear la OT después de confirmar el pago.
- Asociación uno a uno `orden_trabajo.documento_id` y restricción única en PostgreSQL.
- Archivo privado fuera de PostgreSQL; la base conserva metadatos, tamaño, versión de plantilla y SHA-256.
- Descarga interna `GET /api/v1/ot/{id}/documento` protegida por `OT_BANDEJA`.
- El documento incluye número, estado, prioridad, muestras, análisis, método/norma y unidad.
- El documento excluye precios, resultados, firmas y reglas institucionales no confirmadas.
- Auditoría `DOCUMENTO_OT_GENERADO`; el evento no guarda el contenido del archivo.
- Integridad verificada antes de cada descarga; una alteración devuelve `409 Conflict`.
- Plantillas históricas y archivos emitidos permanecen inmutables.
- La creación de plantilla admite el tipo `ordenTrabajo`; clientes existentes que omiten el tipo conservan `cotizacion`.

## Consistencia transaccional

1. El pago, la solicitud, la OT y sus análisis se guardan dentro de la transacción PostgreSQL.
2. Con la OT ya fechada, se genera el PDF usando la plantilla activa.
3. Se guarda el archivo privado y se persisten su metadato, hash y relación con la OT.
4. Solo entonces se confirma la transacción.
5. Si falla la persistencia o el commit después de escribir el archivo, la compensación elimina el binario provisional.
6. El bloqueo asesor e idempotencia de T-030 aseguran una sola OT y, por la relación única, un solo documento por proceso.

## Pruebas ejecutadas

| Control | Resultado |
|---|---|
| `dotnet format AssayLab.sln --verify-no-changes --no-restore` | Aprobado |
| `dotnet build AssayLab.sln --no-restore` | Aprobado; 0 advertencias y 0 errores |
| `dotnet test tests/AssayLab.UnitTests/AssayLab.UnitTests.csproj --no-build` | 41/41 aprobadas |
| `dotnet test tests/AssayLab.IntegrationTests/AssayLab.IntegrationTests.csproj --no-build` | 72/72 aprobadas contra PostgreSQL real |
| Migraciones desde base vacía | Aprobadas durante la suite de integración |
| Plantilla OT v1 → v2 y activación | Aprobado |
| Pago concurrente/idempotente → una OT y un documento | Aprobado |
| Descarga con analista (`OT_BANDEJA`) | `200 application/pdf` |
| Descarga con secretaria sin permiso | `403 Forbidden` |
| SHA-256 descargado frente al persistido | Coincide |
| OpenAPI publicado frente a `contracts/openapi.v1.json` | Coincide |
| QA remota independiente | GitHub Actions `39196917345`, aprobada sobre `BE@7243172` |
| Gobierno y metadatos | GitHub Actions `39196917324`, aprobado |

## Revisión del PDF

- Muestra: `output/pdf/T-044/orden-trabajo-prototipo.pdf` (artefacto local reproducible, no versionado).
- SHA-256 de la muestra: `f0137bdadef937d4c198c396571eb2d9042b832ab5e7d2063c7c29dc7a0dd8da`.
- Formato: PDF 1.4, A4, una página, sin cifrado ni JavaScript.
- Extracción con `pypdf`: aviso de prototipo, orden, muestra y análisis presentes; no aparecen subtotal, total ni símbolo monetario.
- Render con Poppler a 150 DPI: sin texto cortado, solapamientos, tablas rotas ni glifos ilegibles.
- Captura seleccionada y sanitizada: [orden-trabajo-prototipo.png](orden-trabajo-prototipo.png).

## Seguridad y límites

- La API comprueba permiso y vigencia del usuario antes de la descarga.
- Las rutas físicas no se exponen en la respuesta ni en OpenAPI.
- No se registran tokens, credenciales, datos personales reales ni contenido binario en auditoría.
- Los datos de la evidencia son sintéticos.
- Esta entrega no acredita PR-DOC-02 institucional: falta comparar y ajustar contra X03 y obtener aceptación humana del laboratorio.
- No se modificó `Gomezcoello-Suárez.docx`.

## Siguiente incremento

T-031 puede construir las bandejas general y personal de analistas sobre la OT y el permiso ya disponibles. T-000 mantiene la recepción y validación del formato X03 sin bloquear ese trabajo técnico.
