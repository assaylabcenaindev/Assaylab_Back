# Apertura en lectura y cotejo de variantes

Trabajo local del 2026-12-09, sin commit ni push. Base BE `b27034f` y FE `8df26a2`, con cambios locales anteriores conservados.

## Visibilidad y carga

La comprobación autenticada recorrió todas las páginas de Editar fórmulas mediante el proxy Angular, abrió los listados de variantes y descargó cada definición: **32 productos y 70 de 70 variantes**, sin definiciones ocultas. Los 86 análisis de las diez órdenes coinciden con la matriz contrastada de nombres y métodos. La matriz completa está en [2026-12-09-variantes-informes.json](2026-12-09-variantes-informes.json).

## Apertura en lectura

Abrir una variante muestra su número estable y versión, cantidad de variantes del producto y versiones de la variante. Los campos quedan deshabilitados y pueden recorrerse los cinco pasos. La edición exige pulsar **Crear nueva versión**. Se retiraron el botón y el diálogo de vínculos con órdenes e informes. Los controles de guardado no aparecen en lectura.

La migración `NumeroEstableVariante` asigna y conserva el número de cada variante por producto, independientemente de su posición en la lista. Las nuevas versiones heredan ese número; las variantes nuevas reciben el siguiente número disponible. Cambiar el texto del nombre o del método, incluidas las mayúsculas, corresponde a otra variante en V1; no se normaliza su capitalización. Se evita crear duplicados con la misma identidad documental, unidad y tipo.

## Nombres y métodos del informe final

Se revisaron visualmente las tablas de parámetros de los diez PDF finales, incluidas las continuaciones de 4471, 4474, 4486 y 4706. La oferta de servicios sigue siendo referencia de precios; los nombres y métodos técnicos proceden del informe final.

Se corrigieron 11 definiciones y se eliminaron 5 duplicadas o incorrectas, conservando los resultados y casos de prueba. Antes de escribir se guardó copia técnica en `tmp/formula-reset/pdf-metadata-20261209-171138`. Se conciliaron los enlaces de las diez órdenes y sus cotizaciones; también los textos de borradores de cotización que apuntan a las definiciones corregidas.

| Caso 4474 | Variante | Versión | Nombre | Método |
|---|---:|---:|---|---|
| Prot | 3 | V1 | % Proteína (factor: 6,25) | Kjeldahl (Interno PEE/LC/06; Norma INEN 519) |
| Sodio | 3 | V1 | Sodio (d) | EPA 7000 B ABSORCIÓN ATÓMICA |

El número inicial de Sodio de 4474 fue conciliado con la variante 3 indicada por el usuario. El registro de 4476 usa otra unidad (mg/kg en el PDF, frente a mg/100g en 4474), por lo que se conserva una variante distinta aunque coincidan nombre y método. Las diferencias reales de unidad no se fusionan.

## Comprobaciones de implementación

- Compilaciones Release de API y desarrollo de Angular correctas.
- 25 pruebas unitarias de fórmulas del backend y 48 pruebas de Fórmulas/Cotización del frontend correctas.
- Comprobación de lectura bloqueada, navegación de pasos y habilitación explícita al crear una versión.
- Verificación autenticada de nombres, métodos y números en el selector de cotización: proteína y Sodio de 4474 coinciden con la tabla anterior.
- Diez vistas previas actualizadas; no se emitieron ni enviaron informes.

Frontend local: puerto 460. API local: puerto 5587. La aceptación visual interactiva de la interfaz corresponde al usuario; no se utilizó automatización de navegador sobre la aplicación.

Actualización posterior del mismo día: se repararon los huecos de numeración dejados por la depuración. Prot 4474 pasa de 4 a 3, sin cambiar identidad; Sodio 4474 mantiene 3. [Reparación y verificación](2026-12-09-numeracion-completa-variantes.md).

Actualización posterior del mismo día: Crear nueva versión ahora mantiene explícitamente la variante seleccionada y permite copiar sus datos o empezar vacío. Cambiar documentación dentro de esta acción conserva esa identidad; Crear otra variante sigue siendo independiente. [Comportamiento y pruebas](2026-12-09-nueva-version-con-o-sin-datos.md).
