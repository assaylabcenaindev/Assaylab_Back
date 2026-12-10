# Solicitud en PDF, expediente compartido y respuesta histórica — 2026-12-09

Trabajo local sin commit ni push. Bases BE `b27034f` y FE `8df26a2`, con cambios locales previos conservados. **PENDIENTE_DESPLIEGUE**.

## Número compartido

Se conciliaron solicitud, versiones de cotización y orden de trabajo del expediente `2026-00001` con el identificador fuente `4474-00-FQ1`. Se preservaron IDs, relaciones, numeración de versiones, precios, resultados y fórmulas. También se actualizó exclusivamente el número de una versión antigua de informe que aún conservaba `2026-00001`, junto con los orígenes documentales afectados y sus huellas.

Hay respaldo de los registros y documentos anteriores en `tmp/solicitud-documento/respaldo-*` e `informes-antes-*`, fuera del seguimiento Git. No se modificó la secuencia automática de solicitudes nuevas: cotización, OT e informe heredan el número de su expediente. El guardado de complementos del informe rechaza un número manual distinto al de la solicitud/orden y las nuevas vistas previas conservan ese número compartido.

Verificación sobre datos reales: 10 solicitudes, 29 versiones de cotización, 10 OT y 61 versiones de informe, sin diferencias de número entre sus etapas.

## Respuesta del cliente

Solo existía una respuesta vigente en las cotizaciones de los diez expedientes cargados. Se marcó como anulada por corrección de carga histórica, conservando cuenta, decisión, fecha y registro original. Las consultas normales omiten respuestas anuladas, por lo que las cotizaciones muestran Sin respuesta. Los pagos y etapas operativas permanecen intactos.

Las restricciones de unicidad se aplican a respuestas vigentes: una respuesta anulada no bloquea una eventual respuesta legítima. Se verificó contra PostgreSQL insertando una respuesta de prueba dentro de una transacción revertida. No quedó ninguna respuesta vigente de prueba. Los tres perfiles del portal y el total de usuarios se conservaron; no se crearon perfiles para clientes sin correo.

Migraciones aplicadas: `SolicitudDocumentalYCorreccionRespuestaHistorica` y `UnicidadSoloRespuestaVigente`.

## Plantilla y documento de Solicitud

Plantillas institucionales presenta, en este orden: 01 Solicitud de análisis, 02 Cotización, 03 Informe de resultados. Solicitud abre por defecto. Sus únicos textos editables son Lema institucional y Pie de página; tiene secciones de logo, firma y sello. La configuración inicial copia estos textos e imágenes de la cotización vigente. Se incluyó también su plantilla inicial en la semilla para instalaciones nuevas, sin reemplazar una Solicitud ya configurada.

El PDF usa cabecera similar a cotización: logo, SOLICITUD N° con el número compartido, Revisión y Fecha Rev. La ficha presenta facturación, datos para el informe, cada muestra y los productos/análisis solicitados. No incorpora precios ni resultados de laboratorio.

La lista de solicitudes incorpora Ver PDF. Su visor muestra el PDF generado y libera su URL temporal al cerrar o salir del módulo. Las consultas exigen permiso de consulta de solicitudes; no se publica el PDF anónimamente.

Los documentos se reconstruyen desde datos y plantilla versionada. El registro `ArchivoDocumento` admite revisiones documentales por entidad/categoría, preserva orígenes y huellas y no guarda bytes PDF en el almacenamiento operativo. La fecha de revisión se conserva al releer y cambia al crear otra revisión. Consultar sin cambiar datos o plantilla reutiliza la revisión existente. Un bloqueo transaccional por solicitud coordina la asignación de revisión.

## Comprobaciones

- Backend Release: compila sin errores ni avisos.
- 170 pruebas unitarias backend aprobadas.
- 29 pruebas seleccionadas de generadores PDF, identidad institucional, reconstrucción y OpenAPI aprobadas; contrato actualizado.
- 39 pruebas frontend de Solicitud y Plantillas aprobadas, incluido visor de PDF y los tres tipos de plantilla.
- Frontend producción: compila sin avisos; control preventivo de seguridad correcto.
- Descarga autenticada de los 10 PDF de Solicitud mediante frontend/API. Segunda lectura de cada PDF idéntica: 20 descargas, 10 revisiones R1, sin duplicación de revisiones.
- PDF analizados: cabecera correcta, revisión, datos y tabla de análisis presentes en los diez; entre una y dos páginas según contenido. Muestra sintética renderizada e inspeccionada visualmente, sin automatizar navegador.
- Inventario documental: 90 registros generados con origen y cero PDF físicos de esos registros en almacenamiento operativo. Las copias PDF temporales de QA están en `tmp/solicitudes-generadas`, fuera del seguimiento Git.
- Numeración coherente en todos los expedientes cargados; cero respuestas de cliente vigentes; usuarios/perfiles conservados.
- API en puerto 5587 y frontend en 460, ambos iniciados y con HTTP 200.

No se enviaron correos ni se emitieron nuevos informes finales. No se ejecutó la batería completa con Testcontainers porque Docker no estaba activo; sí se hicieron las verificaciones PostgreSQL descritas con la conexión configurada. La revisión interactiva de las pantallas corresponde al usuario.
