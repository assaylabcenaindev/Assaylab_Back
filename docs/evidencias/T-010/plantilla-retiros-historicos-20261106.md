# Plantilla controlada y retiros con conservación histórica

Fecha: 2026-11-06  
Alcance: T-002, T-003, T-010 y T-033  
Par de código: `BE@b09cf26 + FE@20d10a4` en `developer`
Saneamiento de regresión: `BE@2e3907b`

## Resultado

- La pestaña **Importar Excel** ofrece la plantilla oficial `plantilla-lista-assaylab.xlsx`, explica el recorrido descarga → llenado → revisión y muestra ayuda contextual para cada columna.
- La plantilla contiene una sola hoja llamada `Lista AssayLab` y exactamente tres columnas: `Código`, `Descripción` y `Valor unitario sin IVA`.
- El servidor rechaza archivos que cambien el nombre de la hoja, los encabezados, agreguen datos fuera de las tres columnas, superen 500 filas o repitan códigos.
- La lista vigente permite **Retirar** un análisis. La operación desactiva el análisis y crea una nueva versión activa de precios sin modificar listas, cotizaciones, órdenes, resultados ni informes anteriores.
- Usuarios usa **Eliminar acceso**: revoca el acceso mediante la deshabilitación existente, conserva la cuenta y todos sus registros históricos.
- Fórmulas usa **Eliminar de uso**: retira solamente la versión activa para cálculos nuevos; las versiones y resultados anteriores permanecen inmutables.
- Las tres acciones usan un componente común de doble confirmación: primero se explica el impacto y después se exige escribir `RETIRAR` o `ELIMINAR`.
- Los retiros de catálogo y fórmulas generan eventos de auditoría. No fue necesaria una migración de base de datos porque se reutilizaron estados, versionamiento y auditoría existentes.

## Criterio para documentos operativos

No se agregó un borrado genérico a solicitudes, cotizaciones, órdenes de trabajo ni informes. Son documentos trazables del proceso y deben conservar su identidad e historial:

- solicitud: rechazar o dar de baja con motivo;
- cotización: rechazar, vencer o dar de baja con motivo;
- orden de trabajo: cancelar o cerrar según su estado, sin borrar resultados;
- informe: anular y, cuando corresponda, emitir una versión nueva; nunca eliminar un PDF emitido.

Cuando estas transiciones se amplíen, deben exigir motivo, confirmación explícita y auditoría. Esta política evita romper relaciones, numeración, evidencia técnica y documentos ya entregados.

## Verificación

- Backend Release: compilación aprobada con `0` advertencias y `0` errores.
- Backend: `71/71` pruebas unitarias aprobadas.
- Backend: `91/91` pruebas de integración aprobadas en el QA remoto.
- Lector XLSX: `2/2` pruebas específicas aprobadas; la plantilla real generada fue aceptada por el lector estricto.
- Frontend: build de producción aprobado, `150/150` pruebas aprobadas, control preventivo aprobado y `npm audit --omit=dev` con `0` vulnerabilidades.
- Artefactos locales: SPA `http://127.0.0.1:460`, API `http://127.0.0.1:5087/health/ready` y plantilla estática respondieron HTTP 200.
- Navegador: se comprobó la importación guiada y las dos etapas de retiro con datos sintéticos y rutas API simuladas. No se eliminó ni modificó información real.
- CI backend: [Calidad 42309278127](https://github.com/JOURT1/Assaylab_Back/actions/runs/42309278127) y [Gobierno 42309278122](https://github.com/JOURT1/Assaylab_Back/actions/runs/42309278122), ambos aprobados sobre `BE@2e3907b`.

## Límites

- No se modificó `main`, Jira ni credenciales.
- No se ejecutaron migraciones ni operaciones destructivas sobre Supabase.
- Los documentos operativos mantienen sus transiciones de negocio actuales; esta entrega documenta por qué no deben recibir un botón de borrado físico.
