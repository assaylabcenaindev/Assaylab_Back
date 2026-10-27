# Especificación sanitizada de informe de resultados

Estado: **referencia recibida; pendiente de aprobación institucional**.

## Secciones parametrizables

| Sección | Datos mínimos propuestos | Regla de diseño |
|---|---|---|
| Identificación | tipo y número de informe, versión, fecha de emisión | Número inmutable generado por servidor |
| Cliente y muestra | referencia al cliente, muestra, descripción, lote y fechas | El documento usa un snapshot; cambios posteriores no alteran lo emitido |
| Recepción y ensayo | toma, responsable, recepción, período, condición y temperatura | Los complementos se capturan antes de autorizar; campos vacíos se omiten |
| Características organolépticas | parámetro y resultado, con cantidad variable de filas | Solo aparecen cuando se registran valores comprobados |
| Resultados | parámetro, unidad, resultado, método/norma y referencia | Los valores sin fórmula se imprimen tal como fueron aprobados |
| Observaciones | notas, equivalencias y comentarios | Texto versionado y auditado |
| Autorización | responsable técnico, firma, sello y fecha | Recursos configurables con control de vigencia |
| Verificación | QR y hash del documento final | El QR apunta a una consulta autorizada, no expone datos por sí solo |
| Anexos | tabla nutricional u otros anexos | Se agregan por plantilla y quedan dentro del hash final |

## Variantes

- **Vista previa:** mismo membrete, disposición y secciones del final; lleva marca discreta de borrador y espacio de firma vacío; no es un informe emitido.
- **Final:** encabezado, logos, firma autorizada, QR, hash y versión de plantilla congelada.

## Captura y procedencia

La solicitud aporta cliente, identificación de muestra, lote, empaque y fechas conocidas. La orden de trabajo aporta los resultados aprobados, unidades, método y referencia del catálogo. Antes de autorizar, Dirección Técnica o ADMIN puede completar toma, recepción, período, características organolépticas, equivalencias, notas y comentarios en la bandeja de informes. Cada guardado reemplaza la vista previa vigente, conserva el PDF anterior y registra el snapshot previo en revisiones. Se usa una huella de concurrencia para evitar sobrescribir una edición hecha en otra sesión. El contenido encontrado nunca se deduce de la cantidad declarada.

Los 10 PDF históricos del ZIP siguen siendo documentos emitidos originalmente fuera de AssayLab. Su transcripción requiere verificación humana y no crea retroactivamente pagos, aprobaciones ni órdenes de trabajo.

La maqueta se contrastó con el informe 01 del paquete: disposición A4, logotipo, descripción, número, título, dos columnas de datos, tabla organoléptica, tabla de resultados, notas, responsable y pie. El distintivo de acreditación, número de registro, sello y datos de contacto vigentes quedan como campos de plantilla opcionales hasta validación institucional. No se debe inferir acreditación vigente por verla en un PDF anterior.

No se versionan aquí datos personales extraídos de los informes originales. La implementación debe validar la correspondencia visual y los datos institucionales con el laboratorio antes de la emisión real.
