# Trazabilidad de cálculos frente a los formatos del laboratorio

Fuente revisada: los diez libros `R2206` a `R2387` de `Muestras foramtos` y `Càlculo del porcentaje de Sodio MC5.4-F02 REV. 01.xlsx`. Los diez libros `.xls` comparten la estructura de cálculo del formato `R2207 4474-00-FQ1.xls`. En `R2206` y `R2378` hay algunas celdas de resultado sobrescritas con números; esto no cambia las fórmulas de las demás hojas ni autoriza a reemplazar el cálculo por una constante global. La clave de edición de los archivos nunca se almacena en el proyecto.

| Análisis | Celdas de entrada | Resultados calculados | Valor final | Dependencias de la misma muestra |
| --- | --- | --- | --- | --- |
| Humedad | Pesadas de caja, muestra y caja con residuo; dos réplicas | D22/E22 | D23 | Ninguna |
| Cenizas | Pesadas de crisol, muestra y crisol con residuo; dos réplicas | D39/E39 | D40 | Ninguna |
| Proteína | Pesadas y titulaciones de dos réplicas y blanco | G65 (blanco), D70 (% N) | D72 (% proteína) | Ninguna; factor 6,25 o variante 6,38 |
| Grasa total | Pesadas de muestra seca, balón y balón con residuo; dos réplicas | D91/E91 | D92 | Humedad D23 |
| Fibra cruda | D103: peso de muestra seca y desengrasada; D104: peso del papel o peso del residuo de cenizas; D105: peso del papel+residuo o peso del residuo de fibra | D106–D110; la celda C110 se llama literalmente `x` | D111 | Humedad D23 y grasa de la primera réplica D91 |
| Carbohidratos totales | Ninguna pesada nueva | D126 (suma de componentes) | D127 | Humedad D23, cenizas D40, proteína D72, grasa D92 y fibra D111 |
| Energía | Ninguna pesada nueva | D139 (cal/100 g) | D140 (cal/g) | Carbohidratos D127, proteína D72 y grasa D92 |
| Sodio desde NaCl | NaCl en 100 g de muestra (E13) | F15 y H15 | F18 = H15 | Pesos atómicos C12/C13 del formato de sodio |

El analista completa cada análisis precursor en la orden de trabajo antes de calcular una fórmula dependiente. AssayLab conserva la versión de cada fórmula y las mediciones originales del registro. Cuando una dependencia pide un resultado intermedio, por ejemplo `grasa1` para Fibra, se reevalúa con los datos registrados y la versión de origen; no se usa el número redondeado que aparece en el informe. Los resultados marcados como intermedios se muestran al analista, mientras que solo el resultado final designado se informa como valor principal.

Una versión nueva sustituye a la activa para nuevas órdenes sin cambiar las versiones ya vinculadas a órdenes anteriores. Antes de publicar se comprueba el caso de prueba del formato. Los análisis sin procedimiento entregado por el laboratorio permanecen como **resultado directo**: el analista registra el valor en cada orden; no hay un número fijo compartido por todas las muestras.

En una orden anterior, si el análisis todavía está pendiente y su fórmula fue retirada, el analista responsable ve **Actualizar fórmula** en el detalle de la orden. Puede seleccionar la versión vigente antes de registrar el resultado. Se conservan los campos compatibles; si hay mediciones guardadas que desaparecerían, la actualización se rechaza. Los análisis completados no cambian de versión.

Si en Fibra D104 y D105 son iguales y D103 es positivo, el residuo D106 es cero. Se permite guardar y completar Fibra con `0,00` aunque Humedad o Grasa estén pendientes: la API vuelve a comprobar las pesadas y el resultado calculado antes del cierre. Las dependencias no medidas permanecen nulas; no se sustituyen por cero. La orden de trabajo y su informe siguen pendientes hasta completar los demás análisis solicitados.
