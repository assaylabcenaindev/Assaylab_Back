# Plantillas institucionales base en todos los entornos — 2026-12-16

## Problema

En staging (y en producción) el módulo **Plantillas institucionales** mostraba
"No hay una plantilla activa disponible". Las plantillas se crean como filas de
`plantilla_documento`, pero la única semilla (`SemillaCatalogo`) se ejecuta solo en
`Development` porque también carga catálogo y precios sintéticos. Los entornos remotos
nacieron sin ninguna plantilla y sin ella no se puede generar Solicitud, Cotización,
Orden de trabajo ni Informe.

Decisión del usuario: no migrar datos de Supabase (son de prueba); solo disponer de las
plantillas en staging y producción.

## Cambio

- `SemillaPlantillasInstitucionales` (Infraestructura/Documentos) se ejecuta al iniciar la
  API en cualquier entorno (`Plantillas:SemillaInstitucional:Habilitada`, verdadero por
  defecto) cuando no hay migraciones pendientes.
- Solo crea la plantilla de un tipo **sin ninguna versión activa**. Nunca reemplaza ni
  desactiva una versión configurada por la administración; si otra instancia la creó
  primero, el índice único de plantilla activa por tipo evita duplicados.
- Contenido: textos institucionales vigentes (oferta oficial de servicios, solicitud,
  orden de trabajo e informe). Logo, firma y sello **no** viven en código: se cargan desde
  Plantillas institucionales, que ya impide dejarlos vacíos una vez configurados.
- `SemillaCatalogo` (solo desarrollo) reutiliza las mismas configuraciones.
- La fábrica de pruebas HTTP desactiva la semilla para conservar las precondiciones de las
  pruebas existentes; la semilla tiene pruebas propias contra PostgreSQL real.

## Documentos construidos desde la base (verificación)

Se revisó que ningún documento generado se conserve como archivo:

| Documento | Registro | Archivo físico |
|---|---|---|
| Solicitud de análisis | `OrigenGeneracionJson` + SHA-256 | No |
| Cotización / oferta | `OrigenGeneracionJson` + SHA-256 | No |
| Orden de trabajo | `OrigenGeneracionJson` + SHA-256 | No |
| Informe (vista previa y final) | `OrigenGeneracionJson` + SHA-256 | No |

Cada descarga y cada adjunto de correo reconstruye el PDF con los datos guardados y la
versión de plantilla registrada (inmutable) y verifica tamaño y huella antes de entregarlo.
Solo se almacenan entradas aportadas por personas: documentos de referencia cargados,
firmas y sellos.

## Validación

Local, SDK .NET 10.0.401:

- `dotnet format --verify-no-changes` sobre los archivos modificados: sin cambios.
- 171 pruebas unitarias aprobadas.
- 254 pruebas de integración aprobadas contra PostgreSQL 17 (Testcontainers), incluidas
  3 nuevas de `SemillaPlantillasInstitucionalesTests`: crea una plantilla activa por tipo,
  es idempotente y no reemplaza una plantilla activa configurada.

Estado: **PENDIENTE_DESPLIEGUE** hasta que el CI de `developer` despliegue staging y se
compruebe en el módulo de plantillas. Producción requiere la promoción autorizada a `main`.
