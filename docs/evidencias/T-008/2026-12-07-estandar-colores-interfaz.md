# T-008 — Estándar global de colores de la interfaz

Fecha local: 2026-12-07. Cambio de presentación local sobre
`BE@b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
`FE@8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, con cambios anteriores
sin confirmar conservados. No es QA de un par de commits inmutable.

## Estándar

- Títulos, subtítulos, encabezados de tablas, leyendas, etiquetas y pestañas
  inactivas: verde institucional oscuro **#246f24**, ya presente en la app.
- Datos escritos o seleccionados: negro **#000000**. Se aplica a inputs,
  textarea, select/opciones, contenido editable, campos PrimeNG y al botón que
  presenta una fecha seleccionada; incluye foco, readonly y disabled.
- Los placeholders son ayuda, no datos: gris **#666666**, distinguible del negro.
- Autofill conserva el texto negro, sin depender del color impuesto por el
  navegador.
- Las acciones sobre fondo verde conservan texto blanco. Errores, advertencias,
  indicadores y bordes de validación mantienen su significado y sus colores.
- El título del dashboard sobre fondo oscuro usa el verde institucional claro
  **#b9dfb3**, para no perder contraste. No se cambia la imagen ni la composición.

Las reglas se centralizan en `Assaylab_Front/src/styles/colores.css`, importado
por `src/styles.css` y aplicado al shell, módulos internos, portal y diálogos.
Solo las propiedades de color de títulos y campos tienen prioridad explícita,
para no quedar sobrescritas por estilos encapsulados de cada módulo.
El selector de fechas identifica semánticamente el título con `app-title`;
no se modifica la lógica de selección ni el valor de los datos.

## Verificación

- **355/355** pruebas frontend aprobadas, incluidas ocho regresiones de CSS/DOM.
- Pruebas específicas: títulos compuestos, estilos locales contradictorios,
  etiquetas/columnas, texto ingresado, foco, readonly/disabled, placeholders,
  fechas y organolépticos, pestañas activas/inactivas, errores/advertencias,
  acciones e inversión de contraste del dashboard.
- Build de producción aprobado.
- `npm run check:security` aprobado.
- `npm audit --omit=dev --audit-level=high`: **0 vulnerabilidades**.
- `git diff --check` sin errores.

Sin cambios de API, datos, permisos, fórmulas, plantillas almacenadas ni PDF.
Sin emisión/correo, commit/push o navegación automatizada. No se ejecutaron
nuevamente las suites backend por este cambio exclusivamente de interfaz.
Aceptación visual humana y despliegue remoto pendientes:
**PENDIENTE_DESPLIEGUE**.
