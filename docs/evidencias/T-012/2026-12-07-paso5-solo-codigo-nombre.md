# Paso 5: catálogo de análisis solo con código y nombre

Ajuste solicitado el 2026-12-07 para la solicitud de análisis.

## Cambio

En el paso 5, tanto el catálogo como la lista de análisis seleccionados
muestran únicamente `Código — Nombre`. Se retiraron el método y la unidad
que aparecían como «Por confirmar con el laboratorio · %» u otro valor.

- La búsqueda por código o nombre se conserva y sigue enviando el término a
  la consulta paginada.
- Se mantienen la paginación, la selección por muestra, las secciones y los
  metadatos internos de cada análisis (método, unidad, referencia).
- No se modificó el contrato ni los datos del catálogo; solo la presentación
  de esas dos listas en el paso 5.

## Validación

- **325 pruebas frontend** aprobadas, incluida una que comprueba que el
  catálogo y la selección muestran exactamente `Código — Nombre`, sin
  `<small>` de método/unidad, y que el término de búsqueda se sigue enviando.
- `npm run build` correcto.
- Control preventivo de seguridad aprobado y `npm audit --omit=dev` con
  0 vulnerabilidades informadas.
- `git diff --check` sin errores.

Sin cambios operativos, migraciones, emisión, correo, navegador automatizado
ni commit/push. Se conservan TN comercial, plantillas/pie y todo el trabajo
anterior. **PENDIENTE_DESPLIEGUE**.
