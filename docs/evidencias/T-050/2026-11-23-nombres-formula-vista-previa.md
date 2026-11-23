# Nombre de la fórmula y vista previa del formato 4474 — 2026-11-23

Tareas: T-000, T-033 y T-050. Incidencias: GS-39, GS-40, GS-41 y GS-64. Rama: `developer`.

## Alcance comprobado

- Catálogo y precios rotulan el campo comercial como **Nombre**; la creación de análisis usa **Nombre (nombre del análisis o producto)**.
- La creación y el versionado de cada variante, tanto de fórmula calculada como de resultado directo, exigen **Nombre de la fórmula** con un máximo de 200 caracteres.
- El nombre se conserva por versión en `formula_version.nombre`. La orden de trabajo lo copia al crearse y al cambiar de variante; el informe lo usa en **PARÁMETROS** y conserva `DescripcionAnalisis` como respaldo para versiones históricas sin nombre.
- La migración `20261123011421_AgregarNombreFormulaVersion` quedó aplicada en Supabase con el migrador seguro. El backfill de las doce variantes del caso 4474 y de sus filas de orden de trabajo se verificó en base de datos; no se expusieron credenciales.

## Diagnóstico y corrección del `500`

La ruta autenticada `GET /api/v1/ot/{ordenId}/informes/previsualizar-final?conFirmaYSello=true` devolvía `500` para la orden de trabajo `01a1d0ec-995c-707f-8b15-819558b8ac47`. El registro de la API mostró que QuestPDF 2026.9 rechazaba glifos ausentes en texto como `├Ücidos grasos saturados`: el snapshot del informe `01a1e696-edf0-7430-800a-a278f3bf8c70` contenía acentos convertidos en caracteres de dibujo.

Se corrigió el snapshot por posición de parámetro con SQL UTF-8 para `% Humedad`, `% Grasa Total`, `% Cenizas`, `% Proteína (factor: 6,25)`, `% Fibra`, `% Carbohidratos Totales`, `Sodio (d)`, `% Azúcares Totales`, `Colesterol`, `Ácidos grasos saturados`, `Arsénico (d)` y `Plomo (d)`. La comprobación hexadecimal confirmó secuencias UTF-8 válidas para `Á`, `ú`, `é` e `í`. No se alteraron resultados, cálculos, ni documentos emitidos.

## Validaciones ejecutadas

| Control | Resultado |
|---|---|
| `dotnet build AssayLab.sln -c Release` | Correcto, 0 advertencias y 0 errores |
| `dotnet test tests/AssayLab.UnitTests -c Release --no-build` | 98/98 aprobadas |
| `dotnet test tests/AssayLab.IntegrationTests -c Release --no-build --filter FullyQualifiedName~GeneradorPdfInformeResultadosTests` | 2/2 aprobadas |
| `npm run build` | Correcto |
| `npm run test:ci` | 225/225 aprobadas |
| `npm run check:security` y `npm audit --omit=dev --audit-level=high` | Controles correctos, 0 vulnerabilidades |
| API `/health/ready` y frontend `/health/ready` | `Healthy` |
| Vista previa final autenticada en API directa | `ESTADO=200`, 321872 bytes |
| Proxy sin token / con token | `401` / `200` |
| PDF generado | 3 páginas; sin caracteres de dibujo; doce parámetros, anexo nutricional en la página 3 y QR de vista previa por página |
| SHA-256 de un PDF verificado | `75105D47F2458DF2DE6462A5999398FA2B8482CFD74917ECE9B9D9A69F5F1F81`; el QR incorpora datos de generación, por lo que el hash cambia entre emisiones aunque el contenido verificado sea equivalente |

La firma y el sello aparecen una sola vez y el anexo queda después de la firma, al final del documento. El primer workflow de calidad del backend (`45111495206`) falló en `Comprobar formato` por un salto de línea y una marca de orden de bytes en dos archivos; ambos se normalizaron y se volvió a publicar. El segundo workflow (`45112433751`) pasó formato y compilación, pero detectó seis pruebas de integración que creaban fórmulas sin el nuevo campo `nombre` y un contrato OpenAPI desactualizado; las pruebas se ajustaron y el contrato se regeneró desde el documento publicado. El workflow final de calidad del backend (`45113428462`) aprobó formato, compilación Release, 98 pruebas unitarias y 133 integraciones PostgreSQL; el gobierno correspondiente (`45113428505`) y la calidad frontend (`45113470044`) también quedaron en `success`. La revisión visual interactiva frente al formato institucional corresponde al laboratorio; esta evidencia cubre compilación, pruebas automatizadas, base de datos real y comprobaciones HTTP.

## Límites

- El despliegue remoto permanece `PENDIENTE_DESPLIEGUE`: no hay VPS ni staging autorizado. `localhost`, el push o un workflow verde no constituyen despliegue.
- No se modificaron fechas, estimaciones ni sprints de Jira.
- Los datos y formatos continúan identificados como prototipo sujetos a aceptación del laboratorio.
- Siguen pendientes de carga masiva nueve informes y nueve archivos Excel.
