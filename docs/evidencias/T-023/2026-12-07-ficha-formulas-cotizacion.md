# Ficha y comparación de fórmulas en cotización

Ampliación solicitada el 2026-12-07 para identificar correctamente la variante
que se selecciona al agregar un producto.

Base BE `b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
FE `8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, más cambios locales anteriores
conservados. Sin commit/push, migraciones ni modificaciones operativas de datos.

## Interfaz y contrato

- El desplegable identifica nombre, versión, tipo de configuración y método.
- Una ficha bajo el producto muestra la variante seleccionada con nombre,
  versión, tipo, expresión final, método, límite de cuantificación y unidad.
- «Ver y comparar las N variantes» permite revisar todas las definiciones
  antes de elegir, con botón de selección en cada ficha.
- Las expresiones se muestran como texto escapado, nunca se evalúan en el
  navegador. Un resultado directo se explica como captura sin cálculo;
  un servicio comercial indica que no existe captura ni resultado de laboratorio.
  Las constantes históricas se distinguen como legado.
- Un límite vacío se muestra N/A; la unidad vacía se identifica sin inventarla.
- Las variantes sin método o inactivas se pueden consultar, pero no elegir
  como una nueva variante para emisión.
- El detalle ocupa una fila completa bajo los importes y se adapta a pantallas
  pequeñas; las comparaciones quedan plegadas inicialmente.
- Carga, errores y reintento por producto no descartan las líneas existentes.

El endpoint comercial agrega tipo, expresión y estado activo, calculados desde
la definición de la fórmula y no desde su nombre. No carga ni expone valores
de casos de prueba o resultados de clientes. La selección histórica opcional
se consulta por ID dentro del mismo producto: permite leer su definición
inmutable sin confundirla con una variante activa de otro análisis.

Elegir una variante sigue copiando método/límite y marca comercial al formulario,
sin cambiar el precio ni guardar/emitir automáticamente. Consultar/comparar no
modifica datos. Volver a la opción vacía limpia la elección para evitar que un
ID anterior quede guardado detrás de un desplegable aparentemente vacío.

## Validación

- **130 unitarias backend**, **93 pruebas backend seleccionadas** y
  **324 pruebas frontend** aprobadas.
- OpenAPI regenerado y cotejado después sin modo de actualización.
- Build frontend y controles preventivos aprobados; audit de producción con
  0 vulnerabilidades informadas.
- Las pruebas distinguen fórmula/directo/constante, datos de TN, método faltante,
  consulta sin guardar ni alterar precios, elección histórica bloqueada y
  limpieza de una selección vacía.

- PostgreSQL real: se ejecutó la misma consulta del endpoint en transacción
  **READ ONLY**, sobre tres productos y **21 variantes activas**, incluyendo
  directas y calculadas. También se comprobó una versión retirada por su ID y
  que no se mezclen versiones de otro producto.
- **859 filas originales y 40 archivos SHA-256 intactos**; informes/resultados
  y versiones sin cambios, sin correos nuevos; permanecen las mismas 97 altas
  previas de cotización/líneas.
- Backend Debug/Release y formato correctos. API Release 5587 restaurada con
  ArchivoLocal, worker y ambas semillas deshabilitados. Contrato de la API
  activa comprobado con los nuevos campos; recursos comerciales protegidos.

No sustituye aceptación visual humana ni la suite HTTP completa con
Docker/Testcontainers. La consulta PostgreSQL valida la lógica real de lectura,
pero no se presenta como un recorrido HTTP autenticado o E2E completo.

No se utilizaron navegador automatizado, emisión ni correo. Se conservan TN
exclusivo de cotización, el retiro de TAB-NUT, plantillas y pie del informe,
resultados/documentos históricos y todos los demás cambios locales.
**PENDIENTE_DESPLIEGUE**.
