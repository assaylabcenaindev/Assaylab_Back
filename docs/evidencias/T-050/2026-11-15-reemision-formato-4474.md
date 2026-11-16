# T-050 - Reemisión auditada con formato 4474

Fecha: 2026-11-15.

## Causa verificada

`Abrir PDF final` servía el archivo inmutable que se almacenó al emitir el informe. Los cambios posteriores del generador no podían modificar ese binario histórico y la API local, además, estaba ejecutando un `publish` anterior. Sobrescribir el documento habría eliminado trazabilidad y roto la verificación por huella y QR.

## Implementación

- `POST /api/v1/informes/{informeId}/reemitir-formato` exige `INFORME_AUTORIZAR` e `Idempotency-Key`.
- La operación solo acepta la versión final vigente, crea la versión siguiente con la plantilla activa, conserva el mismo modo de firma y sello y genera PDF, QR, código y SHA-256 nuevos.
- La versión anterior pasa a `Anulado` con el motivo de sustitución, pero conserva su `ArchivoDocumento`, QR, huella y revisiones. No se reenvía correo automáticamente.
- La primera entrega incluyó un control manual de actualización; fue sustituido el 2026-11-16 por la comprobación automática al abrir el PDF.
- El PDF usa un bloque centrado para los 19 datos, rótulos en negrita, título y tablas centrados, una hoja explícita de notas/comentarios/responsables y pie institucional simétrico con QR.

## Comprobaciones

1. `dotnet build AssayLab.sln --no-restore`: correcto; la compilación final queda sin advertencias tras el ajuste de nulabilidad del QR.
2. `dotnet test tests/AssayLab.UnitTests/AssayLab.UnitTests.csproj --no-build`: 96/96 correctas.
3. Prueba OpenAPI de informes: 1/1 correcta; valida ruta, seguridad y cabecera idempotente.
4. Pruebas del generador PDF: 2/2 correctas.
5. PDF sintético renderizado a 150 dpi: tres páginas revisadas. El primer folio conserva los 19 campos y la tabla de resultados; la segunda hoja repite encabezado y contiene notas, comentarios y responsables; el anexo conserva su cabecera.
6. Extracción del PDF: 19/19 rótulos, una sola aparición de `Los resultados se refieren únicamente a las muestras analizadas.`, y `Página n de 3` más el pie institucional en las tres páginas.
7. `npm run build`: correcto.
8. `npm run test:ci`: 224/224 correctas.

## Integración y límite local

La regresión HTTP de PostgreSQL para reemisión, preservación del archivo anterior e idempotencia quedó implementada. Su ejecución local se bloqueó antes de iniciar por Docker/Testcontainers apagado (`npipe://./pipe/docker_engine`), pero el [CI del backend 43789184682](https://github.com/JOURT1/Assaylab_Back/actions/runs/43789184682) la ejecutó dentro de 133/133 pruebas de integración correctas, además de 96/96 unitarias.

El informe operativo existente no se sobrescribe. Desde la [corrección del 2026-11-16](2026-11-16-organolepticos-formato-4474.md), `Abrir PDF final` crea la versión vigente solo cuando el formato está desactualizado y el control manual dejó de mostrarse.
