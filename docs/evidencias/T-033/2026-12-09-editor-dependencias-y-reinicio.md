# Fórmulas, variantes y captura de resultados — 2026-12-09

Trabajo local sin commit ni push. Bases: BE `b27034f`, FE `8df26a2`, con cambios locales previos conservados. La aplicación local utiliza la base Supabase configurada en User Secrets.

## Interfaz y comportamiento

- Paso 1: nombre y método obligatorios; límite opcional. En resultados directos el método y el límite aparecen debajo del nombre.
- Paso 2: nombre de cada entrada. Los identificadores de evaluación se conservan internamente y el editor muestra las etiquetas elegidas.
- Paso 3: nombre y valor de constantes; espacios numerados para resultados que se seleccionan en la orden.
- Paso 4: campos, constantes, dependencias y cálculos previos disponibles; resultado final destacado. Se permite escribir y borrar números; nombres y operadores se insertan mediante botones.
- Paso 5: los espacios de resultados externos se simulan ingresando sus valores.
- Las tarjetas incluyen número de variante, tipo, nombre, método, límite (N/A si falta), unidad, expresión y versión.
- El historial permite activar una versión retirada y cargar una definición sin editarla. Cada variante tiene su propia secuencia de versiones.
- El mapeo admite resultados numéricos completados de la misma muestra, distintos para cada espacio, y conserva sus identificadores. Los cálculos recuperan la precisión de trabajo del resultado de origen.
- Los controles numéricos compartidos usan coma decimal y punto de agrupación; se mantiene representación canónica para los cálculos. Los PDF presentan los resultados con coma decimal.

## Fuentes y reconstrucción

Se abrieron los diez XLS originales mediante Excel con la contraseña suministrada, macros y actualización de vínculos desactivadas, sin modificar los originales. Se guardaron copias XLSX de lectura en `../tmp/fuentes-excel-20261209`. La biblioteca de lectura inicial rechazó el cifrado; Excel sí abrió todos los archivos.

Antes: 261 versiones y 227 variantes; 10 órdenes con 86 análisis. Después: 75 variantes activas, todas V1; se conservaron las 10 órdenes y se reconstruyeron las entradas, constantes, expresiones, resultados y mapeos de sus 86 análisis. Cuando el XLS no contenía mediciones utilizables para un parámetro se configuró captura directa. Sodio: cloruro de sodio de 4471 = 0,2 y de 4706 = 1,49, según indicación expresa.

La copia técnica anterior a la sustitución está fuera del repositorio de entrega, en `tmp/formula-reset/backup-20261209-153040/`. El plan técnico y la comparación están en `tmp/formula-reset/plan.json` y `differences.json`. No contienen credenciales. Las cotizaciones anteriores conservan sus datos congelados; se retiraron los enlaces a definiciones reiniciadas y se actualizaron los de las cotizaciones de las diez órdenes.

Se detectaron diferencias numéricas entre XLS y PDF; se usaron los cálculos del XLS. Por ejemplo, en 4476: humedad 7,74, cenizas 2,23, proteína 2,30, grasa 0,00, fibra 1,90 y carbohidratos 85,82. El expediente existente identifica esa orden como `4476-00-FQ2`, aunque el archivo XLS se llama `R2208 4476-00-FQ1.xlsx`. Los PDF originales y las versiones anteriores se conservaron; las nuevas vistas previas requieren revisión y no fueron emitidas ni enviadas.

## Comprobaciones

- Compilaciones de API y Angular correctas.
- 24 pruebas unitarias de fórmulas del backend y 26 pruebas de editor/aplicación del frontend correctas.
- 86 formularios autenticados respondieron 200 y todos señalaron V1.
- Se generaron vistas previas de los diez informes. Los PDF locales están en `../tmp/informes-reconstruidos-20261209/`; se comprobó la representación numérica y la página principal de 4474.
- Las migraciones `MapeoDependenciasYVersionPorVariante` y `CamposOrigenDinamico` se aplicaron con la conexión de migraciones guardada en User Secrets.
- Se incorporó `scripts/configurar-conexion-migraciones-local.ps1`, con comprobación previa y entrada oculta de la contraseña PostgreSQL. El setter CLR evita el fallo de adaptación del diccionario de PowerShell.

Los puertos locales de servicio son frontend 460 y API 5587. No se realizó revisión visual automatizada de la interfaz ni despliegue remoto.

## Corrección de enlaces con el catálogo vigente

La búsqueda `pro` reveló que la reconstrucción había conservado las variantes de cinco productos inactivos. Se conciliaron `PROTEINA → Prot` (6 variantes), `HUMEDAD → Hum` (8), `GRASA-TOTAL → Grasa Tot` (7), `AZUCARES-TOTALES → AzT` (3), `DetSA → DetAur` (1) y el código de cenizas indicado por el usuario `PorCeni → Cebase` (4). Se actualizaron referencias de fórmulas, dependencias, solicitudes, cotizaciones y órdenes sin cambiar resultados ni versiones. La comprobación previa no encontró colisiones y se guardó copia en `tmp/formula-reset/catalog-links-20261209-160747`.

La lista de fórmulas configuradas toma como referencia las variantes existentes, sin depender de una bandera desactualizada; también incluye variantes retiradas para permitir revisar y usar sus versiones. Compilación Release correcta. Comprobación autenticada mediante el proxy del frontend: `pro` devuelve `Prot`, seis variantes y precio 18; el formulario de proteína de 4474 responde 200, conserva V1 y resultado 0,67. Quedan cero productos con fórmulas ocultas por inactividad o por la bandera de configuración.
