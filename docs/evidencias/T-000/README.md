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

Esta estructura alimenta T-042 y T-050, pero no autoriza todavía una plantilla oficial: falta confirmar con el laboratorio qué campos son obligatorios, qué logos/encabezados están vigentes y cómo se emite la vista previa sin membrete.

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

## Pendientes concretos

- Biblioteca interna de documentos: el contrato de carga, edición de metadatos, descarga autenticada y verificación SHA-256 quedó implementado para informes, hojas de cálculo y formatos. La migración `DocumentosReferenciaPrivadosT000` debe aplicarse contra Supabase antes de importar los originales. Los binarios originales no se incluyen en Git ni se exponen a cuentas CLIENTE.

- Formato oficial de cotización y lista de precios vigente (X02).
- Formato oficial de orden de trabajo (X03).
- Plantilla oficial editable del informe con/sin encabezado, reglas de firma y posición del QR (X04).
- Catálogo validado de casos de estudio, análisis, métodos, unidades, referencias y fórmulas.
- Aceptación de la empresa sobre la especificación sanitizada antes de declarar T-000 completa.
