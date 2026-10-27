# Revisión de la lista de análisis recibida el 2026-10-27

Fuente privada: `Lista de Analisis Lab.xlsx` entregada por el laboratorio. El binario y sus 275 precios individuales no se versionan en Git. La columna D contiene importes **sin IVA**; el porcentaje de impuesto pertenece a la cotización, no a la ficha del análisis.

La importación se guardó en Supabase como versión de precios inactiva el 2026-10-27 (sufijo de hash `e813f2a2`). Los análisis nuevos quedan pendientes de clasificación, método, unidad, referencia y asociación al caso de estudio. No se modificó la lista comercial activa ni una cotización histórica. La aprobación técnica sigue pendiente.

## Preguntas para el laboratorio

| Filas de Excel | Código visible | Situación que requiere confirmación |
| --- | --- | --- |
| 84 | `PoSusDes` | Falta el precio de Porcentaje de Sustancia Deshidratante. |
| 87 | `PoResIns` | Falta el precio de Porcentaje de residuo Insoluble. |
| 26, 28, 48, 152, 153, 234 | `UtilSoc`, `Tricho`, `SerMues`, `Gastos de L`, `Gastos Adi`, `Col(Bib)` | Precio 0. Confirmar si son servicios no cotizables, cargos incluidos o precios aún pendientes. |
| 118 y 119 | `NiCuan` en ambas | Nitrato Cuantitativo y Níquel Cuantitativo tienen el mismo código visible. La exportación auxiliar propone `NitraCuan` y `NiCuan`; confirmar códigos definitivos. |
| 205 y 221 | `DeNeuAlca` en ambas | Detección de Neutralizantes Alcalinos y Densidad tienen el mismo código visible. La exportación auxiliar propone `DetNeuAlca` y `Den`; confirmar códigos definitivos. |
| 104 y 105 | `POFos` y `POCl` | Ambas descripciones visibles dicen Pesticidas Organofosforados. En la exportación auxiliar, la fila 105 dice Pesticidas Organoclorados. Confirmar el nombre correcto de la fila 105. |

El lector procesó localmente 275 filas: 267 importes positivos, 6 ceros y 2 vacíos. Las filas indicadas no se presentan como cotizables hasta tener una decisión comercial y técnica. La hoja no trae método/norma, unidad, referencia, tipo de análisis, caso de estudio ni fórmula para cada fila; esos datos no se infieren del nombre o del precio.
