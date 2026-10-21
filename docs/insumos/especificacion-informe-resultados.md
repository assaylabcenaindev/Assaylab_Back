# Especificación sanitizada de informe de resultados

Estado: **referencia recibida; pendiente de aprobación institucional**.

## Secciones parametrizables

| Sección | Datos mínimos propuestos | Regla de diseño |
|---|---|---|
| Identificación | tipo y número de informe, versión, fecha de emisión | Número inmutable generado por servidor |
| Cliente y muestra | referencia al cliente, muestra, descripción, lote y fechas | El documento usa un snapshot; cambios posteriores no alteran lo emitido |
| Recepción y ensayo | toma, responsable, recepción, período, condición y temperatura | Campos opcionales se omiten sin dejar etiquetas vacías |
| Resultados | parámetro, unidad, resultado, método/norma y referencia | Los valores sin fórmula se imprimen tal como fueron aprobados |
| Observaciones | notas, equivalencias y comentarios | Texto versionado y auditado |
| Autorización | responsable técnico, firma, sello y fecha | Recursos configurables con control de vigencia |
| Verificación | QR y hash del documento final | El QR apunta a una consulta autorizada, no expone datos por sí solo |
| Anexos | tabla nutricional u otros anexos | Se agregan por plantilla y quedan dentro del hash final |

## Variantes

- **Vista previa:** sin membrete, logos ni firma; marca visible de borrador; no es un informe emitido.
- **Final:** encabezado, logos, firma autorizada, QR, hash y versión de plantilla congelada.

No se versionan aquí imágenes, textos ni datos extraídos de los informes originales. La implementación debe validar esta especificación con el laboratorio antes de la emisión real.
