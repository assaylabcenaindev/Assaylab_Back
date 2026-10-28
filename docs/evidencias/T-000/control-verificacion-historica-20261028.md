# Control de verificación de transcripciones históricas — 2026-10-28

Par publicado: `BE@4637796` + `FE@5c4cb86`, rama `developer`.

Los informes históricos conservan el PDF original; sus resultados estructurados pueden corregirse con motivo e historial. Se corrigió un riesgo de estado: al modificar cualquier valor, parámetro, unidad, método, referencia u observación en la interfaz, la marca de cotejo vuelve a pendiente. Quien revise debe volver a confirmar explícitamente los datos frente al PDF. La API rechaza una confirmación si alguna fila carece de parámetro o valor, aunque existan otras filas completas.

Comprobaciones: compilación .NET Release sin advertencias; 64/64 pruebas unitarias backend; `dotnet format --verify-no-changes` para los archivos modificados; compilación Angular; 134/134 pruebas frontend, incluida una edición de un informe previamente verificado; control preventivo de seguridad aprobado; `npm audit --omit=dev` sin vulnerabilidades. API `/health/ready` y SPA `/informes` respondieron HTTP 200 antes de publicar la corrección. La prueba HTTP de PostgreSQL para la nueva validación se compiló, pero no se ejecutó localmente porque el motor Docker de pruebas no estaba disponible. Los procesos locales ya iniciados no prueban que estén ejecutando estos nuevos SHA.

No se modificaron datos en Supabase, PDF, resultados históricos ni estados de Jira. Los diez originales y las 86 filas transcritas siguen pendientes de cotejo institucional. Este control no convierte documentos antiguos en órdenes emitidas por AssayLab ni autoriza la emisión de informes nuevos.
