# Lista de análisis y cotizaciones corregidas — 2026-12-08, local

## Fuentes y reglas aplicadas

- `Lista de Analisis Lab.xlsx`: SHA-256 `9ae641fc4149c21d36671c834a27ef671b06d7e8b3116022b9c51d7126856a7b`.
- `Muestras foramtos (2).zip`: SHA-256 `56b7934656b92c1efee37027e194fcf47005fcb62e6d197daca258b1604880b1`.
- El Excel tiene 275 filas con datos. Separar códigos por coma genera 289 entradas; `SoCuant` y `CrCuan` repetidos dentro de su celda se conservan una vez cada uno. Se aplicó la aclaración del usuario: `NitCuan` para nitrato, `NiqCuan` para níquel, `DeNeuAlca` para neutralizantes y `Den` para densidad. Resultado: **287 códigos únicos**, incluidos `S` y `Cro`.
- Dos precios vacíos se importaron como cero. La lista vigente contiene 276 precios positivos y 11 precios cero, todos cotizables.
- Para los 13 códigos del expediente 4474 se usó la cotización de referencia: `Cebase=9`, `Prot=18`, `Hum=10`, `TN=5`, `Col(Bib)=0`, `AzT=28`, `Grasa Tot=0`, `AGBib=0`, `Sodio=25`, `FiC=16`, `CaNoFi=0`, `ArCuant=40`, `PlCuan=35` (USD sin IVA). Los demás precios provienen del Excel.

## Cambios aplicados

- Catálogo: 287 productos activos con 287 precios vigentes; 322 registros totales incluidos históricos inactivos. La importación es idempotente para el archivo fuente.
- Variantes: 33 versiones activas documentadas se agregaron a los productos con códigos nuevos; total 261 versiones. `Cebase` dispone de `% Cenizas`, método gravimétrico PEE/LC/04 e INEN 520, con límite vacío que se muestra `N/A`. Las variantes existentes de los demás productos se conservaron.
- Cotizaciones: se crearon nueve borradores V3 con códigos, variantes y precios vigentes; el borrador V2 de 4722 se actualizó. Las diez cotizaciones más recientes se cotejaron con la lista activa y no tienen diferencias de precio. En 4474, el nuevo borrador mantiene subtotal USD 186,00 y total USD 213,90.
- Los nueve PDF de las V2 emitidas y los informes/resultados históricos no se reescribieron. No hubo emisión ni correo. El 4722 conserva `DetSA` como único precio pendiente porque ese código no consta en el Excel; no se inventó un importe.
- La cotización permite ingresar descuento general como monto en USD o porcentaje del subtotal; el servidor persiste el monto calculado.

## Comprobaciones y límites

- Lectura real del Excel y previsualización: 287 entradas, sin códigos repetidos ni conflictos con nombres existentes.
- La base conserva diez órdenes con informe (30 versiones de informe) y nueve archivos históricos importados; los diez números coinciden con los expedientes adjuntos, considerando el 4476 como `4476-00-FQ2` según el encabezado del PDF.
- 164 pruebas unitarias backend y tres pruebas del lector aprobadas. Compilación Debug y Release backend, build Angular y comprobación de tipos de pruebas frontend aprobados. Frontend y API locales responden HTTP 200.
- Los nuevos borradores no sustituyen los documentos emitidos hasta una emisión posterior. La comparación detallada de cada resultado del PDF/XLS frente a las 30 versiones almacenadas no se repitió en esta intervención; se conservó la carga verificada previamente en `T-033/preparacion-nueve-informes-20261127.md`.
- Sin commit, push, despliegue remoto ni validación visual automatizada. `PENDIENTE_DESPLIEGUE`.
