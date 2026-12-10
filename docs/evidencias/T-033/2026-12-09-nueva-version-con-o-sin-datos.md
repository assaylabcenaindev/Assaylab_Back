# Nueva versión de la variante: copiar datos o empezar vacío — 2026-12-09

Cambio local solicitado sin commit ni push. Bases BE `b27034f` y FE `8df26a2`, con cambios locales previos. **PENDIENTE_DESPLIEGUE**.

## Comportamiento

La apertura de una variante continúa en lectura. Crear nueva versión abre una elección sin habilitar ni modificar aún los datos. El diálogo identifica la variante, la versión consultada entre paréntesis y el número de la versión que se creará. Cancelar o cerrar el diálogo conserva la lectura y los valores originales.

Sí, cargar datos copia los cinco pasos: nombre/método/límite, entradas, constantes y dependencias, cálculos/expresión/unidad y los casos con sus valores y resultado esperado. Se habilita la revisión directa de los cinco pasos. La simulación anterior no cuenta como aprobación de la versión nueva: debe ejecutarse de nuevo antes de guardar.

No, empezar sin datos conserva únicamente el producto, la identidad de variante y el tipo de configuración. El asistente inicia en el paso 1, sin nombre/método/límite, unidad, expresión, valores fijos, dependencias, cálculos ni valores de prueba anteriores. Se muestra una fila vacía para la primera entrada y un resultado esperado vacío. El avance sigue validándose paso por paso.

El encabezado de edición expresa el destino: Variante 1 · Nueva versión 2. El mensaje aclara que se creará la versión 2 de la variante 1 y que se consultaba su versión 1. La barra del editor y la confirmación final usan la misma información; no dicen que esta acción creará otra variante.

Si se consulta una versión histórica, el destino usa el mayor número existente de esa variante, no la versión histórica más uno. Por ejemplo: consultada V1 con V3 existente, la nueva será V4. El conteo mostrado incorpora la versión cargada y el historial disponible.

## Guardado

La solicitud explícita de nueva versión conserva VarianteId incluso si se actualizan nombre o método. Crear otra variante sigue siendo una acción separada. La distinción documental usada para reconstruir las variantes de los informes no se modificó y las llamadas antiguas sin intención explícita conservan su comportamiento.

La interfaz envía `mantenerVariante` y `numeroVersionEsperado`. El servidor calcula el siguiente número dentro de la transacción y rechaza con 409 una expectativa desactualizada. La identidad de variante y los vínculos de versiones anteriores no se cambian. No se crearon versiones reales durante la verificación.

## Evidencia

- 59 pruebas frontend de Fórmulas correctas: elección/cancelación, copia y vacío, secuencia de pasos, versión histórica y siguiente número. Las 30 definiciones calculadas cargadas también se copiaron y compararon con todos sus valores originales.
- 29 pruebas unitarias de fórmulas backend aprobadas, incluida conservación explícita de identidad con documentación modificada.
- 18 pruebas OpenAPI aprobadas y contrato actualizado.
- Frontend producción y API Release compilan; control preventivo frontend y diff sin errores.
- Comprobación HTTP real: API actualizada expone el contrato; mantiene la variante y el siguiente número al cambiar documentación; rechaza expectativa desactualizada. Solicitudes de prueba rechazadas antes de guardar, con el mismo conteo de versiones antes/después.
- El módulo JavaScript servido por el puerto 460 incluye la elección de datos, siguiente versión y conservación de variante; ya no incluye el aviso anterior de otra variante V1.
- Frontend 460 y API 5587 responden HTTP 200 y permanecen iniciados.

No se ejecutó automatización visual de navegador ni se modificaron fórmulas o resultados cargados. No se hizo commit, push ni despliegue remoto.
