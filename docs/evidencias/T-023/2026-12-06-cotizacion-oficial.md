# Cotización oficial y plantillas — implementación y preparación local verificadas

Solicitud de 2026-12-06. Fuente: PDF proporcionado por el usuario
«Plantilla cotizacion INF RES 4474-00-FQ1.pdf», dos páginas.
Se consultan texto y páginas originales; el OCR contiene errores y no es
fuente para inventar métodos, datos de pago ni condiciones.

Base BE `b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
FE `8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, más cambios locales previos.
Validación final: 2026-12-07. Sin commit/push. No se modifican Jira, tesis
ni documentos históricos. No es QA independiente de un SHA publicado:
los SHA identifican las bases, no los árboles de trabajo modificados.

## Alcance solicitado

- Flujo: datos de cotización, completar datos, vista previa interna, emitir.
- Destinatario/correo/teléfono desde la solicitud; sincronización explícita,
  auditada y con control de concurrencia, sin modificar snapshots emitidos.
- Fecha de envío en Ecuador; revisión comercial incremental y última edición
  separadas de la revisión de plantilla. Vista previa no emite ni envía.
- Producto y fórmula seleccionables; método obligatorio por versión de fórmula
  y límite de cuantificación opcional, representado N/A cuando está vacío.
- Agrupaciones nutricional y metales pesados; Tabla Nutricional de USD 5 sin
  IVA como servicio exclusivamente comercial, nunca ensayo ni resultado.
- Textos variables opcionales ocultos cuando están vacíos.
- Plantillas de cotización/informes administrables por permiso vigente,
  versiones inmutables y credenciales fuera de la bandeja operativa.
- Identificación visible del 4474 coherente con el informe, manteniendo el
  identificador interno de trazabilidad.

## Resultado implementado

- Editor por cotización para título, Atención a, e-mail, teléfono, introducción,
  nota, pago, validez, información de muestras y tiempo de entrega. Conserva
  «Sres.» y omite rótulos/líneas opcionales vacíos.
- Contacto inicial desde Solicitud. Sincronización del origen solo por opción
  explícita, permiso vigente, motivo y control de versión de ambas entidades;
  no cambia identidad del portal, facturación ni snapshots emitidos.
- Selección de fórmula por producto, método obligatorio y límite opcional
  congelados en la línea. Límite vacío se imprime N/A. En Resultados el método
  procede de la fórmula y no es editable por el analista; el legado se conserva.
- Revisión comercial visible desde 01, independiente de la revisión de la
  plantilla; Fecha Rev. toma la última edición y fecha de oferta toma el envío.
  La vista previa usa la fecha actual de Ecuador y no registra emisión.
- PDF con agrupaciones, precios, condiciones, quejas e imágenes institucionales.
  Todo producto va bajo ANÁLISIS PARA TABLA NUTRICIONAL salvo arsénico/plomo,
  que corresponden a METALES PESADOS.
- TAB-NUT: Tabla Nutricional, USD 5 sin IVA, resultado directo, unidad vacía y
  método «Cálculo según Norma INEN 1334-2». `SoloCotizacion` queda congelado:
  no se agrega a la OT ni al informe de resultados.
- Plantillas institucionales tiene pestañas Cotización e Informe de resultados,
  textos e imágenes versionados y activación explícita. Firma/sello del informe
  se gestionan allí, fuera de la bandeja de informes. Requiere
  `PLANTILLAS_GESTIONAR`; no amplía la delegación de roles.
- «Preparar reenvío» abre una nueva revisión para comprobar/emitir. La API
  impide reenviar directamente la misma revisión oficial; conserva la
  compatibilidad de comunicaciones legadas.
- Una corrección documental de un expediente avanzado puede emitirse solo
  mediante confirmación explícita. No reinicia solicitud, pago, OT ni informes.

## Migraciones y preparación persistida

Aplicadas y comprobadas, mediante la terminal segura autorizada y entrada
oculta, sin guardar la contraseña ni alterar privilegios:

1. `20261207013047_DatosCotizacionOficialYMetodosFormula`.
2. `20261207014717_AmpliarMetodoVersionado`.

El SQL aditivo y la consulta de huellas se conservan junto a esta evidencia.
No es necesario volver a aplicar las migraciones ya registradas.

Se probaron primero transacciones con rollback sobre PostgreSQL real. Después
se guardaron diez nuevos borradores V2, una plantilla de cotización activa con
los recursos institucionales y datos de pago de la fuente, 81 revisiones
documentales de fórmulas y la fórmula del servicio comercial TAB-NUT. Las
definiciones e identificadores usados por los resultados anteriores no se
reemplazaron. Un cálculo de Humedad sin caso heredado recibió un caso nuevo
derivado de su captura conservada, verificado antes de guardar.

Segunda ejecución persistente idempotente: los mismos diez borradores,
**0 fórmulas nuevas**. Todos permanecen con `EmitidaEn=null` y
`DocumentoId=null`; los PDF privados de QA no son documentos emitidos.

| Expediente | Páginas de vista previa | Resultado |
|---|---:|---|
| 4463-02-FQ2M2 | 2 | Borrador V2 |
| 4471-00-FQ1 | 2 | Borrador V2 |
| 4474-00-FQ1 | 2 | Borrador V2, 13 productos |
| 4476-00-FQ2 | 2 | Borrador V2 |
| 4479-00-FQ1M1 | 2 | Borrador V2 |
| 4485-00-FQ1 | 2 | Borrador V2 |
| 4486-00-FQ1M1 | 3 | Borrador V2, continuación por extensión |
| 4491-00-FQ1M1-S01 | 2 | Borrador V2 |
| 4706-00-FQ1M1 | 2 | Borrador V2 |
| 4722-00-FQ1M1 | 2 | Borrador V2, DetSA por confirmar |

4474 muestra `NumeroDocumento=4474-00-FQ1`, conservando el número interno
`2026-00001`. Precios tomados de su oferta aportada, sin cambiar la tarifa
general: subtotal **USD 186,00**, IVA **USD 27,90**, total **USD 213,90**.
Tabla Nutricional solo se agregó a su cotización.

Las condiciones de 4474 se copiaron a los demás expedientes salvo Información
sobre muestras. Sus precios proceden del catálogo vigente. **DetSA no tiene
precio vigente en 4722-00-FQ1M1**: se muestra «Por confirmar», se ocultan los
totales no verificados y se bloquea la emisión tanto en interfaz/API como en
el generador del PDF oficial. No se inventó ni fijó una tarifa.

## Conservación e integridad

Control privado contra baseline sanitizada, repetido después de las
comprobaciones HTTP finales:

- **859 filas previas del control histórico intactas**.
- **40 archivos físicos con SHA-256 correcto**, sin sobrescritura.
- Resultados, OT, revisiones y versiones de informes conservados.
- Ningún correo nuevo, autorización ni emisión durante la preparación.
- **97 filas adicionales en las tablas de negocio controladas**, únicamente
  cotizaciones/líneas; las altas de fórmulas, plantilla y auditoría se registran
  aparte y no forman parte de ese contador.

El comparador excluye solo las columnas aditivas de cotización/líneas al
comparar la baseline anterior al cambio. No usar directamente el control
antiguo de roles: el cambio de columnas altera la representación JSON de filas
intactas. No se publican snapshots, datos bancarios, contactos ni imágenes
privadas en documentación o logs.

## Validaciones realizadas

| Control | Resultado |
|---|---|
| Backend unitarias | 121 aprobadas |
| Backend seleccionadas: contrato, PDF, revisión, perfil, roles y auditoría | 80 aprobadas |
| OpenAPI | Regenerado y cotejado de nuevo sin modo de actualización |
| Backend Debug/Release y formato de archivos C# modificados | Aprobados |
| Frontend Angular 20 | 309 pruebas aprobadas y build correcto |
| Control preventivo frontend | Aprobado |
| Audit dependencias de producción frontend | 0 vulnerabilidades informadas |
| Diez PDF de expedientes | Texto y geometría comprobados; sin texto fuera de página |
| Integridad PostgreSQL/archivos | Aprobada antes/después y tras segunda preparación |
| `git diff --check` BE/FE | Aprobado |

Los PDF comprobaron cabecera repetida, marca interna, condiciones, pago, quejas,
campos omitidos, N/A, Tabla Nutricional exclusiva y totales de 4474. El cotejo
de texto/geometría no equivale a aceptación visual humana ni garantiza por sí
solo toda posible composición de textos futuros.

API Release en `http://127.0.0.1:5587`, portal en
`http://127.0.0.1:460` y panel en `http://127.0.0.1:461`:

- Readiness directa y vía proxy: HTTP 200 JSON.
- Login, Seguimiento y Plantillas: HTTP 200 del shell SPA.
- Plantillas, datos/vista previa de cotización y plan de preparación sin
  autenticación: HTTP 401 directo y vía proxy.
- Correo `ArchivoLocal`, worker de correo y ambas semillas deshabilitados.

El shell HTTP 200 no prueba la navegación autenticada ni la aceptación de la
interfaz. No se ejecutó automatización de navegador.

Jira consultado solo en lectura: GS-8, GS-59 y GS-64 Finalizada; GS-39 En curso.
Fechas, estimaciones, sprints y estados no fueron modificados. Ambos
`origin/developer` siguen iguales a las bases tras `fetch`; reserva local no
publicada por la instrucción expresa de no hacer commit/push. La copia frontend
de planificación se verificó AL_DIA respecto del último commit publicado y no
contiene esta ampliación local.

## Acceso y pendientes

1. Entrar al portal local con la cuenta habitual.
2. **Cotización → Seguimiento → buscar expediente → Abrir**.
3. Revisar productos/fórmulas y **Completar datos**, guardar y abrir
   **Vista previa**. Nada se envía por consultar o previsualizar.
4. **Plantillas institucionales** permite revisar Cotización e Informe de
   resultados con el permiso correspondiente.
5. Para 4722, configurar el precio vigente de DetSA en **Catálogo y precios**;
   después guardar su borrador usando la opción de tomar precios vigentes.
   Revisar todos los importes antes de confirmar una emisión real.

Pendientes explícitos:

- Precio DetSA y aceptación visual/institucional de plantillas y borradores.
- Suite HTTP completa aislada con Docker/Testcontainers. Las 80 pruebas
  seleccionadas no la sustituyen. Fixtures HTTP antiguos requieren adecuación
  a fórmula documentada/datos completos y nueva revisión para reenvío; por
  ejemplo, `CotizacionesHttpTests.CrearYEmitirCotizacionAsync` aún emite
  directamente tras crear el borrador y el caso de reenvío espera el flujo
  anterior. No se declara aprobada esa regresión.
- QA independiente sobre un futuro par de commits publicado, CI y despliegue
  remoto cuando se autoricen. No se afirma cumplimiento/acreditación SAE
  integral.

Sin envío real ni emisión automática de cotizaciones o informes.
**PENDIENTE_DESPLIEGUE**.
