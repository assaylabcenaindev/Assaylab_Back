# Paso 5: datos de prueba cargados y frontend vigente — 2026-12-09

Trabajo local sin commit/push; bases BE `b27034f` y FE `8df26a2` con cambios locales. **PENDIENTE_DESPLIEGUE**.

## Causas comprobadas

El proceso Angular del puerto 460 estaba sirviendo un módulo antiguo (`chunk-QW6L6LTJ.js`) que aún contenía las etiquetas Nombre del caso y Tolerancia, aunque el código de trabajo ya las había eliminado. Se comprobó recorriendo las importaciones JavaScript desde `main.js` mediante HTTP; no se atribuyó el problema al navegador del usuario.

La tabla especial de Humedad se seleccionaba por el código/nombre del producto y buscaba claves `pesoCaja1`, `pesoMuestra1`, etc. Las variantes reconstruidas desde XLS guardan sus entradas como `celdaD17`, `celdaD18`, `celdaD20`, `celdaE17`, `celdaE18`, `celdaE20`. Sus valores existían en la prueba guardada, pero esa tabla no los mostraba.

## Corrección

La tabla especial se utiliza únicamente si su conjunto completo de claves coincide con las entradas de la versión. Las demás variantes usan el formulario derivado de su definición, que muestra todas sus variables y dependencias con sus etiquetas y valores guardados. No se inventaron entradas ni se cambiaron los casos históricos.

El texto del paso 5 en lectura explica que son los datos de prueba guardados y que Iniciar simulación reproduce el resultado sin editar. Se ocultan los botones de añadir/quitar casos durante la lectura; resultado esperado y entradas permanecen deshabilitados. Nombre del caso y Tolerancia no se muestran.

Se reinició el proceso Angular identificado del puerto 460, sin reiniciar otros procesos, y se configuró `serve.options.poll = 1000` en `angular.json`. Se comprobó una modificación posterior de la plantilla: el servidor detectó el cambio, recompiló y entregó un módulo nuevo con la corrección. La comprobación HTTP confirmó las dos etiquetas antiguas ausentes y el texto de lectura guardada presente.

## Auditoría de las definiciones cargadas

Se consultaron por API las 70 versiones existentes: 30 de fórmula calculada y 40 de resultado directo. Las 30 calculadas tienen casos de prueba y valores completos para todas sus variables y dependencias. Las 30 simularon correctamente por HTTP. Las capturas directas no tienen asistente de cálculo ni requieren prueba matemática.

Hum, variante 2, V1 conserva:

| Entrada | Réplica 1 | Réplica 2 |
|---|---:|---:|
| Peso de caja | 28,358 | 30,7166 |
| Peso de muestra | 2,3116 | 2,492 |
| Peso de caja + residuo | 30,0112 | 32,4982 |

Resultado esperado guardado: 28,494829760824. Resultado simulado: 28,5, con escala de presentación 1. La comparación conserva y muestra la diferencia de redondeo; no se reemplazó el esperado original ni se alteraron las fórmulas o sus versiones.

## Verificación

- 55 pruebas frontend de Fórmulas aprobadas. Incluyen cargar cada una de las 30 definiciones calculadas de la auditoría, comprobar todos los valores visibles, bloquear sus controles y ejecutar el botón de simulación con los valores guardados.
- Fixture de regresión de las definiciones, sin cuentas ni datos de clientes, bajo `formulas/fixtures` (solo pruebas).
- 30 simulaciones HTTP de las definiciones calculadas correctas, sin campos faltantes.
- Frontend producción y control preventivo de seguridad correctos; `git diff --check` sin errores.
- Frontend puerto 460 y API 5587 con HTTP 200; servicios permanecen iniciados.
- Evidencia local detallada de la auditoría y pruebas en `tmp/auditoria-paso5`, fuera del seguimiento Git.

No se ejecutó revisión visual interactiva de navegador. No se modificaron registros de pruebas guardadas, resultados históricos ni versiones. No se hizo commit, push ni despliegue remoto.
