# Evidencia parcial T-000 — Formatos recibidos el 2026-10-21

## Inventario seguro

Se recibió un archivo ZIP con SHA-256 `A1B07BEA750C2BB6642C6B401AFF74673DF7DD71580848827B4D66F12C775530`. El contenido original permanece fuera de Git porque contiene datos reales, firmas y resultados de clientes.

| Grupo | Cantidad | Lectura | Utilidad |
|---|---:|---|---|
| Informes de resultados PDF | 10 | Completa en estructura; texto y render revisados | Referencia de X01 y X04 |
| Registros históricos XLS | 10 | Revisados en modo lectura | Referencia de cálculos, variables, unidades y secuencia de registro |
| Cálculo de porcentaje de sodio XLSX | 1 | Completa | Referencia provisional de fórmula |

## Estructura derivada de los informes

Sin copiar valores, nombres, identificaciones ni firmas, se identificaron estos bloques:

1. Encabezado institucional, número y título del informe.
2. Emisión, cliente, muestra, descripción, lote, fechas y condiciones de recepción/ensayo.
3. Tabla de parámetros con unidad, resultado, método y valor de referencia.
4. Notas, equivalencias, observaciones y declaraciones de reproducción.
5. Responsable, firma/sello y, cuando aplica, anexo nutricional.

Esta estructura alimenta T-042 y T-050. El sistema ya genera una vista previa sin membrete y un documento final con encabezado, responsable, firma y QR; la empresa todavía debe validar institucionalmente la posición final de esos elementos.

## Fórmulas y estructura derivadas

Los registros contienen los cálculos de humedad, cenizas, proteína, grasa, fibra, carbohidratos y energía. El libro XLSX registra el cálculo de sodio a partir de gramos de NaCl por 100 g y pesos atómicos. La relación observada es:

`sodio_g = (peso_atomico_Na * NaCl_g) / (peso_atomico_Na + peso_atomico_Cl)`

`sodio_mg_100g = sodio_g * 1000`

La semilla del catálogo incorpora estas relaciones como versiones trazables y editables. Cada ajuste posterior crea una versión nueva y los resultados ya registrados conservan su versión histórica.

## Flujo operativo integrado

La consulta de una orden muestra por cada análisis el tipo de captura que se aplicó:

- **Cálculo con fórmula Vn:** el analista registra las mediciones; el servidor calcula el resultado y conserva la versión de fórmula usada.
- **Valor directo:** el analista registra el valor final validado; no se aplica una fórmula automática.

Al completar todos los análisis, la orden pasa a la bandeja de completadas y se puede enviar a informe. La vista conserva el último valor registrado, la unidad y la versión de fórmula cuando corresponde; una corrección exige motivo y conserva el historial anterior. No se modifican resultados ni fórmulas ya usados.

## Uso de los archivos recibidos

Los archivos no se publican como una biblioteca genérica ni se versionan en Git. Se revisaron fuera de Git para construir el catálogo, las fórmulas versionadas, los campos de captura, la estructura del informe y los casos de prueba. Con la autorización posterior para conservar los datos originales, se habilitó una importación histórica separada: cada PDF mantiene su contenido y procedencia, y no se presenta como una emisión nueva de AssayLab. La transcripción estructurada puede corregirse con historial sin alterar el PDF original.

## Comprobación operativa del 2026-10-26

- La API conectada a Supabase respondió `200` en `/health/ready` después de aplicar la migración de informes históricos.
- El primer intento de autenticación ADMIN fue rechazado con `401`; el segundo intento fue aceptado y la carga continuó sin divulgar la clave.
- Una comprobación de solo lectura en Supabase confirmó 10 informes importados, 86 filas de resultados transcritas y 10 PDF cuyos bytes y SHA-256 coinciden con los originales. Se conservaron 10 clientes históricos distintos y 2 asociaciones con cuentas del portal.
- Ninguna transcripción quedó marcada como verificada: los datos extraídos requieren revisión humana antes de usarse como resultados validados. El manifiesto y los binarios privados permanecen fuera de Git.
- La consulta final del importador encontró un error `500` porque Entity Framework intentaba ordenar una proyección no traducible. La consulta ahora ordena las entidades antes de proyectar el resumen y cuenta con una prueba de regresión HTTP. La carga anterior no se revirtió ni debe repetirse.
- Los scripts interactivos ahora permiten hasta tres intentos para credenciales rechazadas o claves nuevas inválidas. Se probó el importador contra un servidor local que devolvió tres respuestas `401`: mostró los intentos restantes, terminó sin iniciar la carga y no divulgó ninguna clave. También se probó el límite de tres intentos de validación de la clave inicial de ADMIN.
- Pendiente: revisión humana de las 86 filas transcritas y validación funcional de los informes desde las cuentas internas y del portal asociadas.

## Pendientes concretos

- Formato oficial de cotización y lista de precios vigente (X02).
- Formato oficial de orden de trabajo (X03).
- Validación institucional de la plantilla editable del informe, reglas de firma y posición del QR (X04).
- Catálogo validado de casos de estudio, análisis, métodos, unidades, referencias y fórmulas.
- Aceptación de la empresa sobre la especificación sanitizada antes de declarar T-000 completa.
