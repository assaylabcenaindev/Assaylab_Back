# Captura de réplicas del formato 4474

Fuente: `R2207 4474-00-FQ1.xls`, Hoja1, leído en modo de solo lectura. Las columnas D y E son dos réplicas: se registran por separado aunque tengan el mismo valor. Los nombres conservan la etiqueta del formato y añaden «réplica 1», «réplica 2» o «blanco» para distinguirlas. Las celdas con fórmula se calculan; no se solicitan como entradas.

## Proteína — PROTEINA

Son 19 entradas: 7 por réplica y 5 del blanco. El factor de cada réplica se ingresa, no se presume como una constante universal.

| Campo del Excel | Réplica 1 | Réplica 2 | Blanco |
| --- | --- | --- | --- |
| Peso de muestra | D56: 1,2765 | E56: 1,2765 | No aplica |
| Volumen H2SO4 | D57: 50 | E57: 50 | G57: 25 |
| Normalidad H2SO4 | D58: 0,10508 | E58: 0,10508 | G58: 0,10508 |
| Vinicial de NaOH | D60: 0 | E60: 0 | G60: 0 |
| Vfinal de NaOH | D61: 52,1 | E61: 52,1 | G61: 26,5 |
| Normalidad NaOH | D63: 0,098811 | E63: 0,098811 | G63: 0,098811 |
| Factor | D68: 6,25 | E68: 6,25 | No aplica |

El volumen 25 corresponde al blanco; no es la normalidad del ácido. El blanco se calcula como `25 × 0,10508 − (26,5 − 0) × 0,098811 = 0,0085085` (G65), mostrado por Excel como 0,00851. D70 es el promedio de %N: 0,106865460243, mostrado como **0,11**. D72 es el promedio de %P: 0,667909126518, mostrado como **0,67**. Solo D72 es el resultado principal del informe; G65 y D70 permanecen visibles como resultados intermedios. El valor 0,0051 no corresponde a G65 en este archivo.

## Humedad — HUMEDAD

8 entradas. En ambas réplicas: Nº de caja `PT` (D16/E16), Peso de caja `36,4461` (D17/E17), Peso de muestra `10,6651` (D18/E18), Peso de caja + residuo `46,9113` (D20/E20). D22 y E22 son resultados por réplica; D23 es su promedio: **1,87** en el informe.

## Cenizas — PorCeni

8 entradas. En ambas réplicas: Nº de crisol `C` (D34/E34), Peso de crisol `40,8705` (D35/E35), Peso de muestra `3,7834` (D36/E36), Peso de crisol + residuo `40,9113` (D37/E37). D39/E39 se calculan; el promedio D40 se informa como **1,08**.

## Grasa — GRASA-TOTAL

6 entradas. En ambas réplicas: Peso de muestra seca `2,5605` (D83/E83), Peso de balón `62,0008` (D84/E84), Peso de balón+residuo `62,0035` (D85/E85). La Humedad D23 se obtiene del análisis completado de la misma muestra. D91/E91 son los resultados de las réplicas y D92 es el promedio: **0,10** en el informe.

## Fibra — FiC

3 entradas: Peso de muestra seca y desengrasada `1,5090` (D103); Peso del papel o peso del residuo de cenizas `1,2958` (D104); Peso del papel+residuo o peso del residuo de fibra `1,2958` (D105). Usa Humedad D23 y Grasa de la primera réplica D91. El resultado D111 es **0,00**. El caso comprobado de residuo nulo mantiene la excepción documentada para poder completar cero sin inventar las dependencias pendientes.

## Orden y dependencias

La orden muestra Humedad → Cenizas → Proteína → Grasa → Fibra → Carbohidratos → Energía → Sodio → otros análisis. Cada analista conserva su reserva exclusiva. Grasa necesita Humedad completada; Fibra necesita Humedad y Grasa (excepto el cero comprobado); Carbohidratos necesita Humedad, Cenizas, Proteína, Grasa y Fibra; Energía necesita Carbohidratos, Proteína y Grasa. La API verifica que sean resultados completados de la misma muestra y toma su precisión de cálculo, no el texto redondeado del informe.

Carbohidratos no tiene entradas manuales: D127 = 100 − suma de D121:D125, resultado **96,28**. Energía tampoco: D139 = carbohidratos × 4 + proteína × 4 + grasa × 9, resultado **388,70642694932**; D140 = D139 / 100, resultado principal **3,89** en la unidad declarada por el formato, `cal/g`.

## Borradores anteriores

Los análisis ya completados mantienen su versión y su historial. Para un análisis pendiente que conserva una versión retirada, vuelve al detalle de la orden y pulsa **Actualizar fórmula**. La aplicación solicita confirmación para ingresar de nuevo las mediciones con la estructura corregida, guarda las anteriores en auditoría y abre el formulario nuevo. No se reemplazan resultados ya calculados ni completados mediante esa acción.

## Sodio — SODIO

Fuente adicional: `Càlculo del porcentaje de Sodio MC5.4-F02 REV. 01.xlsx`. La configuración utiliza dos constantes: Peso atómico Sodio (Na), 22,990; Peso atómico Cloro (Cl), 35,453. Su suma calcula el peso molecular del cloruro de sodio: 58,443. El analista ingresa únicamente la cantidad de cloruro de sodio en g/100 g de muestra.

Se calcula `sodio en gramos = 22,990 × cloruro de sodio / 58,443` y el resultado principal es `sodio en mg/100 g = sodio en gramos × 1000`, conforme al resultado final del formato. Con la entrada 1,14 del ejemplo del libro se obtienen 448,45 mg/100 g.

Para reproducir **20,00 mg/100 g** en una demostración del 4474, la entrada inversa es **0,0508421052631579 g de NaCl/100 g**. Este número es un ejemplo calculado para probar la fórmula, no una medición original documentada del laboratorio. En un ensayo real se ingresa la medición obtenida del análisis.

Las coordenadas del Excel se conservan en la documentación de trazabilidad, pero no forman parte de los nombres visibles de variables ni resultados. Las versiones históricas conservan sus datos originales y su presentación omite las referencias internas a celdas.
