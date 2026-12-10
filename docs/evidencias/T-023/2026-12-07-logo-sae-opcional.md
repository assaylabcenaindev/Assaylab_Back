# T-023 / T-050 — Logo SAE opcional en informes

Fecha local: 2026-12-07. Bases
`BE@b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
`FE@8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, más cambios locales conservados.
Sin commit/push ni despliegue remoto de la aplicación.

## Alcance

- Nueva propiedad opcional `logoSaeBase64` en la configuración del informe.
  Acepta PNG/JPEG con la misma validación de contenido y límite de 2 MB del
  resto de recursos institucionales. No requiere migración de esquema.
- Con imagen, la cabecera muestra logo del laboratorio a la izquierda,
  descripción en el centro y SAE a la derecha, conservando su proporción.
  Se repite en todas las páginas, anexos y continuaciones de anexos.
- Sin imagen, con campo vacío o al quitarla, no se reserva una columna para
  SAE: se conserva el diseño anterior y el comportamiento legado del texto de
  acreditación, si estuviera configurado. No se incluye un SAE predeterminado.
- `MostrarLogo=false` oculta también la imagen SAE.
- En Plantillas → Informe de resultados → Logo del documento se puede cargar
  o quitar el recurso y revisar la distribución antes de guardar. No se ofrece
  este campo en Cotización y no sustituye logo principal, firma ni sello.

## Carga autorizada

El usuario pidió expresamente cargar el logo. Se extrajo el mismo recurso
de un formato original disponible en el proyecto, sin redibujarlo: imagen
de 230 × 97 píxeles, 31 196 bytes, con la leyenda SAE LEN 10-016.
El recurso queda en la configuración, no como Base64 en código o documentación.
Su inclusión reproduce la imagen solicitada; no constituye una verificación
independiente de vigencia ni alcance de acreditación.

Primero se ensayó con rollback en PostgreSQL real. Después se creó y activó
**Informe de resultados V4**, conservando V3 y todos sus campos salvo el nuevo
logo SAE. Reejecución de control: **0 versiones adicionales**.

El comparador de integridad confirmó conservación de configuraciones
anteriores, snapshots de informes, resultados, cotizaciones, metadatos de
archivos y credenciales. Sin documentos emitidos ni correos nuevos.
Los informes ya versionados conservan su plantilla congelada; no se
reescribieron snapshots ni archivos históricos.

## Validación

- Frontend: **347/347** pruebas aprobadas; build correcto, control preventivo
  aprobado y audit de producción con **0 vulnerabilidades**.
- Backend: **150/150** unitarias y **21/21** seleccionadas de identidad de
  plantillas, generador de informes y SAE opcional aprobadas.
- Release de la solución: **0 advertencias y 0 errores**; formato de archivos
  backend del cambio y `git diff --check` aprobados.
- Tres composiciones privadas con datos sintéticos: con SAE, sin SAE y sin
  logos, de cuatro páginas cada una (anexo de 80 filas).
- Extracción de imágenes del PDF: con SAE, imagen de 230 × 97 en las cuatro
  cabeceras; sin SAE, solo el logo del laboratorio; sin logos, ninguna imagen.
  Geometría SAE: x 444–550,7 e y 24–69 puntos, dentro de A4.
- Cabeceras rasterizadas cotejadas con la referencia, sin navegación
  automatizada. Esto no sustituye aceptación visual institucional.
- API Release reiniciada con worker de correo y semillas apagados,
  `/health/ready` **200**; frontend local **200**.

Pendientes: aceptación humana, suite HTTP completa aislada con
Docker/Testcontainers y despliegue remoto. **PENDIENTE_DESPLIEGUE**.
