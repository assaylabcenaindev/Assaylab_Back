# T-012 / T-050 — Selector de fechas sin escritura

Fecha local: 2026-12-07. Trabajo local sobre
`BE@b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
`FE@8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, ambos con cambios sin confirmar.
No es una entrega publicada ni una validación integrada de un SHA inmutable.

## Cambio

- `app-fecha-input` abre un diálogo modal nativo desde un botón. No contiene
  entradas de texto: el calendario se maneja con botones y listas de mes/año.
  Delete, retroceso y pegado no pueden cambiar el valor mostrado.
- Mes/año solo pide esos dos datos. Fecha con hora pide primero el día y luego
  hora, minutos y am/pm; no asume una hora al elegir el día. El modelo solo se
  actualiza al confirmar. Cancelar conserva el valor anterior.
- Las únicas precisiones de `app-fecha-documental` son **Fecha completa**,
  **Mes y año** y **Fecha completa + hora**. Se retiró «Dato documental».
- Para modificar se vuelve a abrir el selector. La eliminación opcional se hace
  con «Quitar fecha» dentro del diálogo, no con las teclas de borrado.
- Período de ensayos usa inicio/fin con los mismos selectores y ya no ofrece
  captura libre de texto. Los valores históricos no estructurados se conservan
  como lectura hasta reemplazarlos explícitamente; no hay migración destructiva.
- Alcance compartido: Solicitud, datos de muestra en Cotización, Informes,
  filtros de Auditoría y Bandejas, vigencia de cotización y fecha de pago.
- La vista usa `DD-MM-YYYY`, `MM-YYYY` o `DD-MM-YYYY / hh:mm am/pm`. Por ejemplo:
  `23-09-2026`, `09-2026` y `23-09-2026 / 01:05 pm`. Se conservan ISO,
  `YYYY-MM` y hora de 24 horas en el contrato; no se inventa un día en los meses.
- `FormatoFechaDocumento` aplica la presentación a fechas, horas y rangos en
  los PDF nuevos de informe. Cotización nueva muestra fecha numérica.
  No se reescriben archivos emitidos, snapshots ni datos históricos.
- Se evita truncar la fecha/hora documental al cargar datos de Cotización.
  La comparación elaboración/vencimiento contempla mes/año y fecha con hora.

## Verificación

- Frontend: **345/345** pruebas aprobadas; build de producción correcto,
  `check:security` aprobado y audit de producción con **0 vulnerabilidades**.
- Backend: **150/150** unitarias y **11/11** pruebas seleccionadas de generación
  de informes/cotización aprobadas (estas once no requieren PostgreSQL).
- Compilación Release de la solución: **0 advertencias y 0 errores**.
- Formato comprobado en archivos backend del cambio y `git diff --check`
  sin errores en ambos repositorios.
- API reiniciada con Release, correo y semillas desactivados por variables de
  proceso; `/health/ready` devolvió **HTTP 200**.
- Pruebas específicas: calendario bisiesto, fechas imposibles, cancelación,
  confirmación, bloqueo de escritura, disabled/solo lectura, mes sin día,
  medianoche/mediodía, conversión am/pm, zonas horarias de timestamps,
  conservación de históricos y formatos de documentos.
- Sin navegador automatizado ni recorrido visual. La suite HTTP PostgreSQL
  completa continúa pendiente por falta de Docker/Testcontainers en el equipo.

## Límites de entrega

Sin commit/push, correo, emisión, migraciones ni cambios en Jira.
Aceptación visual humana y despliegue remoto pendientes:
`PENDIENTE_DESPLIEGUE`. La copia FE sigue al día con el último commit publicado
del backend, no con estos cambios locales.
