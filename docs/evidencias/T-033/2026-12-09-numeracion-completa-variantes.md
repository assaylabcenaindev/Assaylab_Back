# Numeración completa de variantes — 2026-12-09

Reparación local solicitada, sin commit ni push. Bases BE `b27034f` y FE `8df26a2`, con cambios locales previos. **PENDIENTE_DESPLIEGUE**.

## Causa y alcance

La depuración anterior eliminó cinco definiciones duplicadas/incorrectas después de haber asignado números estables. Los identificadores y metadatos técnicos se conciliaron, pero no se corrigieron los huecos de numeración. No había una variante 1 de Hum oculta por la interfaz: ya no existía en la base.

Inventario antes de reparar: 32 productos, 70 variantes/versiones. Cinco productos tenían huecos:

| Producto | Antes | Después |
|---|---|---|
| Hum | 2, 3, 4, 5, 6, 7, 8 | 1, 2, 3, 4, 5, 6, 7 |
| Prot | 2, 3, 4, 5, 6 | 1, 2, 3, 4, 5 |
| Cebase | 1, 3, 4 | 1, 2, 3 |
| AzT | 2, 3 | 1, 2 |
| CaNoFi | 2, 3 | 1, 2 |

Se actualizaron 18 números de presentación persistidos dentro de una transacción, con bloqueo de escritura de la tabla. Se guardaron la definición anterior y los vínculos en `tmp/variantes-numeracion/respaldo-20261209-204231`, fuera de Git. La reparación mantiene el orden relativo y actualiza juntas todas las versiones de cada identidad; utiliza números temporales negativos dentro de la transacción para respetar el índice único sin colisiones visibles a lectores.

Los 70 identificadores de versión y los identificadores de variante se conservaron. Se comprobaron antes/después los vínculos de resultados y líneas de cotización. No se modificaron fórmulas matemáticas, nombres, métodos, entradas, casos de prueba, resultados ni números de versión.

## Prevención y referencias

El script revisable `scripts/corregir-numeracion-variantes.sql` se ejecuta dentro de una transacción de mantenimiento después de una reconstrucción/depuración autorizada. Se incorporó a la herramienta local de conciliación de metadatos. No se ejecuta al listar variantes ni al retirar una versión: los números siguen siendo estables durante el uso ordinario y las versiones retiradas permanecen en su historial.

Se actualizó la matriz de los 86 análisis y los números de los fixtures frontend para reflejar la base corregida. La fórmula de proteína de 4474 pasa de la variante 4 a la 3, con el mismo identificador, nombre, método y V1. Sodio de 4474 continúa como variante 3.

La fórmula Hum anteriormente identificada como variante 2 ahora es variante 1: conserva sus seis mediciones, esperado 28,494829760824 y cálculo 28,5. Las evidencias anteriores describen la numeración de aquel momento.

## Verificación

- Inventario PostgreSQL posterior: 32 productos y 70 variantes/versiones; ningún producto con huecos.
- Consulta autenticada por el proxy frontend de los 32 listados: todos empiezan en 1 y son consecutivos, sin ocultar variantes. Hum devuelve 1 a 7.
- Los nombres y métodos de los 86 análisis siguen coincidiendo con la matriz de los informes finales. Sodio 4474 conserva variante 3.
- Vínculos de resultados y cotizaciones idénticos antes/después; todos los identificadores conservados.
- API 5587 y frontend 460 continúan iniciados y responden HTTP 200.
- No se crearon variantes ficticias ni se borraron datos para completar la numeración.

No se hizo revisión visual automatizada de navegador. Cerrar y volver a abrir el selector, o actualizar la página, consulta la numeración nueva.
