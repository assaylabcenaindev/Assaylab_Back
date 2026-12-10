# Solicitud sin paso de entrega

Ajuste solicitado el 2026-12-07: el asistente de solicitud de análisis termina
en **Análisis** y genera/envía directamente, sin pedir la forma prevista de
entrega.

## Cambio

- Se retiró el paso 6 «Forma prevista de entrega» del asistente y del
  indicador de pasos (ahora son cinco).
- En el paso 5, la acción final es **Generar solicitud de análisis**, que
  valida los pasos 1–5, guarda, valida en el servidor y envía al cliente para
  revisión, conservando la confirmación previa.
- La entrega digital se mantiene como valor por defecto del contrato; no se
  pide en pantalla ni se pierde al guardar o recuperar el borrador.
- El panel de **Correo de revisión** (estado y reenvío) se movió a un bloque
  visible al editar una solicitud con revisión, en cualquier paso, para no
  perder esa función al eliminar el paso 6.
- Se conservan el paso 5 con `Código — Nombre`, la búsqueda, la paginación,
  las secciones y los metadatos internos.

## Validación

- **327 pruebas frontend** aprobadas, incluidas:
  - el asistente tiene cinco pasos y ninguno se llama «Entrega»;
  - no se avanza más allá del paso 5;
  - generar sin análisis se bloquea en el paso 5, muestra el faltante y no
    abre confirmación ni crea la solicitud;
  - el paso 5 muestra el botón «Generar solicitud de análisis» y no contiene
    «Forma prevista de entrega».
- `npm run build` correcto; el bundle compilado no contiene «Forma prevista
  de entrega» ni «Continuar: entrega».
- Control preventivo de seguridad aprobado y `npm audit --omit=dev` con
  0 vulnerabilidades informadas.
- `git diff --check` sin errores y API/frontend locales respondiendo HTTP 200.

Sin cambios de contrato, datos operativos, migraciones, emisión/correo,
navegador automatizado ni commit/push. Se conservan TN, plantillas/pie y todo
el trabajo anterior. **PENDIENTE_DESPLIEGUE**.
