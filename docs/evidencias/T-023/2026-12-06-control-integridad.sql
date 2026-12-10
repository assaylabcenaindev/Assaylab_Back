-- Compara semánticamente las filas anteriores y posteriores a las migraciones:
-- excluye únicamente las nuevas columnas, sin seleccionar datos personales.
BEGIN READ ONLY;
WITH huellas AS (
 SELECT 'cliente' tabla, id::text, md5(to_jsonb(t)::text) huella FROM assaylab.cliente t
 UNION ALL SELECT 'solicitud', id::text, md5(to_jsonb(t)::text) FROM assaylab.solicitud t
 UNION ALL SELECT 'muestra', id::text, md5(to_jsonb(t)::text) FROM assaylab.muestra t
 UNION ALL SELECT 'solicitud_analisis', id::text, md5(to_jsonb(t)::text) FROM assaylab.solicitud_analisis t
 UNION ALL SELECT 'cotizacion', id::text, md5((to_jsonb(t)-'datos_documento_json'-'datos_modificados_en'-'numero_documento')::text) FROM assaylab.cotizacion t
 UNION ALL SELECT 'cotizacion_linea', id::text, md5((to_jsonb(t)-'formula_version_id'-'grupo'-'limite_cuantificacion'-'orden'-'solo_cotizacion')::text) FROM assaylab.cotizacion_linea t
 UNION ALL SELECT 'orden_trabajo', id::text, md5(to_jsonb(t)::text) FROM assaylab.orden_trabajo t
 UNION ALL SELECT 'ot_analisis', id::text, md5(to_jsonb(t)::text) FROM assaylab.ot_analisis t
 UNION ALL SELECT 'ot_asignacion', id::text, md5(to_jsonb(t)::text) FROM assaylab.ot_asignacion t
 UNION ALL SELECT 'informe_resultados', id::text, md5(to_jsonb(t)::text) FROM assaylab.informe_resultados t
 UNION ALL SELECT 'revision_informe', id::text, md5(to_jsonb(t)::text) FROM assaylab.revision_informe t
 UNION ALL SELECT 'archivo_documento', id::text, md5(to_jsonb(t)::text) FROM assaylab.archivo_documento t
 UNION ALL SELECT 'documento_referencia', id::text, md5(to_jsonb(t)::text) FROM assaylab.documento_referencia t
 UNION ALL SELECT 'informe_historico', id::text, md5(to_jsonb(t)::text) FROM assaylab.informe_historico t
 UNION ALL SELECT 'resultado_analisis', id::text, md5(to_jsonb(t)::text) FROM assaylab.resultado_analisis t
 UNION ALL SELECT 'resultado_campo', id::text, md5(to_jsonb(t)::text) FROM assaylab.resultado_campo t
 UNION ALL SELECT 'correo_salida', id::text, md5(to_jsonb(t)::text) FROM assaylab.correo_salida t
 UNION ALL SELECT 'formula_version', id::text, md5((to_jsonb(t)-'metodo_norma'-'limite_cuantificacion'-'solo_cotizacion')::text) FROM assaylab.formula_version t
)
SELECT tabla, id, huella FROM huellas ORDER BY tabla,id;
COMMIT;
