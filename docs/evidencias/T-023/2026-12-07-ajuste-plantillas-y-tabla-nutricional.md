# Plantillas institucionales y localización de Tabla Nutricional

Corrección solicitada y comprobada localmente el 2026-12-07. Complementa
[la preparación de las diez cotizaciones](2026-12-06-cotizacion-oficial.md).

Base BE `b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
FE `8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, más todos los cambios locales
previos conservados. Sin commit/push, migraciones nuevas ni cambios de Jira.
No es QA independiente de un par de commits publicado.

## Correcciones

### Tabla Nutricional pertenece al catálogo, no a Plantillas

Se comprobó TAB-NUT activo, precio vigente USD 5 sin IVA, fórmula activa de
resultado directo, unidad vacía, método «Cálculo según Norma INEN 1334-2»,
límite vacío y `SoloCotizacion=true`. No fue necesario crear otro producto.

En 4474 ya estaba agregado; el filtro de productos disponibles lo ocultaba al
evitar duplicados. La búsqueda ahora muestra también los productos ya incluidos,
marcados **«Ya agregado»** y deshabilitados para evitar duplicación. La cantidad
se cambia en su fila existente. Busca por código/nombre sin distinguir tildes.
Regresión frontend comprueba búsqueda por TAB-NUT y Tabla Nutricional,
visibilidad tras agregar, precio 5 y ausencia de duplicados.

Se retiraron de Plantillas el bloque «Servicio documental Tabla Nutricional»,
su botón de preparación y las llamadas frontend asociadas. Se conserva el
producto comercial y su exclusión de OT/informe final; no se eliminan datos.

### Plantillas simples con identidad fija

- Nombres fijos: **Oferta de servicios** e **Informe de resultados**.
- No hay nombre de versión ni título editables en la interfaz.
- La creación/vista previa por API normaliza también el nombre y título,
  preservando los demás campos, imágenes y configuración legada.
- Guardar cambios conserva internamente una versión anterior y activa una
  nueva. No modifica PDFs, snapshots ni configuraciones históricas.
- Cabecera, tarjetas de documento, estados, botones, formularios, carga de
  archivos y responsive alineados con la jerarquía visual de los otros módulos.
  Historial secundario plegable y confirmación antes de descartar cambios.
- Ambos documentos tienen **Textos**, **Logo del documento** y **Firma y sello
  institucionales** como subsecciones independientes.

Los únicos textos editables de cotización son:

1. Lema institucional («Somos soporte externo… desde 1996»).
2. Pie de página.
3. Términos y condiciones.
4. Datos de pago.
5. Proceso de tratamiento de quejas por actividades relativas al proceso de
   ensayos analíticos.

Los únicos textos editables del informe son:

1. Descripción del servicio («Análisis Físico - Químico… Servicio Profesional»).
2. Pie de página.

El pie del informe actualiza `contactoPie` y su respaldo `piePagina`, evitando
que un campo oculto prevalezca sobre lo que acaba de editar el usuario.
Los datos particulares de cada cliente siguen en Completar datos de su
cotización/informe, no en la configuración institucional.

### Imágenes y conservación

Se cargaron recursos recortados de sus fuentes PDF oficiales, correspondientes
a las imágenes indicadas por el usuario, sin redibujarlos ni guardarlos en
código/documentación pública:

- Cotización: logo de cabecera en blanco y negro; el sello usa la misma imagen;
  firma al final tomada de la oferta original.
- Informe: logo a color de la cabecera del informe original. Firma y sello
  existentes se conservaron, con sus identificadores, contenido y SHA-256.

Se guardaron dos nuevas versiones de plantilla: Oferta de servicios V5 e
Informe de resultados V2. Una segunda ejecución idempotente creó **0 versiones**.
La operación se ensayó primero
con rollback en PostgreSQL real, comprobando las configuraciones anteriores,
informes, resultados, credenciales y correos. Las diez cotizaciones existentes
siguen en borrador, con sus datos, versiones e importes intactos.

Las cotizaciones usan la plantilla activa al previsualizar. Los informes ya
versionados conservan su referencia congelada a su plantilla: cargar otra
plantilla no reescribe sus snapshots ni PDF. El nuevo logo/configuración se
aplica al generar informes con la nueva plantilla. Las veinte composiciones de
QA con los datos existentes y las nuevas plantillas son archivos privados,
no versiones registradas ni documentos emitidos.

El generador repite ahora la cabecera también en continuaciones de anexos
extensos, usando el logo configurado; la firma/sello siguen solo al final de
cada anexo. No se regeneró ningún archivo histórico por este cambio.

## Validaciones

| Control | Resultado |
|---|---|
| Unitarias backend | 121 aprobadas |
| Backend seleccionadas, incluidos identidad fija, OpenAPI y PDF | 86 aprobadas |
| Frontend | 316 aprobadas |
| Backend Debug/Release y formato | Aprobados |
| Frontend build | Aprobado |
| Seguridad preventiva frontend / audit producción | Aprobada / 0 vulnerabilidades informadas |
| PDF privados con datos de diez cotizaciones y diez informes | 20 cotejados por texto, imágenes y geometría |
| Logo personalizado en cada página / firma y sello de cotización | Comprobados |
| Anexo sintético de 80 filas | Cabecera repetida en continuaciones |
| 4474 | Dos páginas, subtotal 186,00 y total 213,90; Tabla Nutricional una sola vez |
| Integridad histórica | 859 filas previas y 40 archivos intactos, sin correos nuevos |
| Filas nuevas de cotización/líneas desde la preparación anterior | Siguen siendo 97; ninguna nueva por este ajuste |

El primer intento de Release encontró bloqueadas las DLL por la API local
anterior. Se detuvo únicamente ese proceso verificado, se recompiló sin
advertencias/errores y se restauró la API con las mismas restricciones de correo.
Un fallo inicial del test de subsecciones se corrigió simulando el clic real
del usuario en lugar de mutar directamente el estado fuera de un evento zoneless.
La suite frontend se repitió completa después.

API Release 5587, frontend 460 y panel 461 disponibles por HTTP. Readiness
directa/proxy 200, shell de Plantillas/Seguimiento 200 y recursos protegidos
anónimos 401. `ArchivoLocal`, worker de correo y ambas semillas deshabilitados.
No se ejecutó navegación automatizada ni se afirma aceptación visual humana.

## Revisión humana y pendientes

### Corrección adicional del pie del informe

El usuario detectó que el editor conservaba un pie abreviado. Se sustituyó
por la dirección y contactos completos confirmados en su mensaje, sin cambiar
los demás campos, logos ni credenciales. Se actualizaron `contactoPie` y
`piePagina` en una nueva versión activa de Informe de resultados (V3),
conservando V2 y los documentos anteriores.

Primero rollback PostgreSQL; diez composiciones privadas comprobaron el texto
completo en sus **24 páginas**, incluidos anexos. Después se guardó la versión.
El control posterior conserva 859 filas históricas, 40 archivos, informes,
resultados y cotizaciones; sin correos nuevos. No hubo cambios de código del
producto ni nuevas migraciones; no se atribuye una nueva ejecución de las
suites anteriores a esta corrección de configuración.

Para ver el pie corregido en el editor, recargar la pantalla de Plantillas.

1. Abrir `http://127.0.0.1:460` y recargar la aplicación.
2. En Plantillas institucionales, revisar ambos documentos y sus tres
   subsecciones. Los nombres no se editan; el botón es Guardar cambios.
3. En Cotización → Seguimiento → Abrir → ítems, buscar TAB-NUT o Tabla
   Nutricional. Si ya está incluido, aparece «Ya agregado».
4. Comprobar el PDF interno del 4474 antes de cualquier emisión.

Se mantienen los pendientes anteriores: precio de DetSA en 4722, aceptación
visual/institucional, adecuación y ejecución de la suite HTTP completa aislada
con Docker/Testcontainers, QA de futuros commits publicados y despliegue remoto.
Las 86 pruebas seleccionadas no equivalen a la suite HTTP completa.

Sin emisión, autorización ni envío de documentos durante este trabajo.
**PENDIENTE_DESPLIEGUE**.
