# T-050 - Formato de informe basado en 4474

Fecha: 2026-11-15.

## Alcance

Se ajustó el generador de PDF de informes para que las vistas previas y los informes finales nuevos mantengan la estructura del formato de referencia 4474, sin incorporar el archivo fuente ni datos personales al repositorio.

- Los 19 datos de identificación y trazabilidad se imprimen siempre; un dato ausente se muestra como `No consta`.
- La condición ambiental conserva la jerarquía visible de la referencia y la tabla `INFORME` mantiene las columnas de parámetros, unidad, resultado, método y valores de referencia.
- `EQUIVALENCIAS`, `NOTAS`, `NOTA DE DESCARGO` y `COMENTARIOS` usan negrita solamente en su rótulo.
- El aviso sobre las muestras analizadas se imprime una sola vez, incluso si ya está presente en un texto adicional.
- Cada página contiene el pie institucional solicitado y la numeración `Página n de total`; el QR se conserva en las emisiones y las previsualizaciones internas que lo incluyen.

## Comprobaciones

1. `dotnet test tests/AssayLab.IntegrationTests/AssayLab.IntegrationTests.csproj --filter FullyQualifiedName~GeneradorPdfInformeResultadosTests --no-restore`: 2/2 correctas.
2. Se generó un informe sintético de tres páginas, se extrajo su texto y se verificó: un solo aviso de muestras, tres pies institucionales y tres numeraciones de página.
3. Se renderizaron las tres páginas a PNG y se revisaron cabecera, tabla, cortes de tabla, textos adicionales y pie. La revisión visual de la emisión de un caso operativo queda a cargo del laboratorio.

## Límites

Los PDF finales ya emitidos se mantienen inmutables por diseño. El formato corregido se aplica al crear una nueva vista previa o una nueva emisión; no modifica documentos históricos.
