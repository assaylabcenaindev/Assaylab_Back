-- Corrección de presentación solicitada el 2026-11-26, según fotos del 4474.
-- Ejecutar en una única transacción. No convierte ni recalcula valores.
-- Solo afecta el informe EnRevision indicado, su OT y las variantes activas
-- de las fórmulas vinculadas. Versiones retiradas y PDF emitidos quedan intactos.
BEGIN;

CREATE TEMP TABLE unidades_4474 (parametro text PRIMARY KEY, unidad text NOT NULL) ON COMMIT DROP;
INSERT INTO unidades_4474 VALUES
('% Humedad', 'g/100g'),
('% Grasa Total', 'g/100g'),
('% Cenizas', 'g/100g'),
('% Proteína (factor: 6,25)', 'g/100g'),
('% Fibra', 'g/100g'),
('% Carbohidratos Totales', 'g/100g'),
('Sodio (d)', 'mg/100g'),
('% Azúcares Totales', 'g/100g'),
('Colesterol', 'mg/100g'),
('Ácidos grasos saturados', 'g/100g'),
('Arsénico (d)', 'mg/kg'),
('Plomo (d)', 'mg/kg');

DO $$
BEGIN
    PERFORM 1 FROM assaylab.informe_resultados
    WHERE id = '01a1e696-edf0-7430-800a-a278f3bf8c70'
      AND orden_trabajo_id = '01a1d0ec-995c-707f-8b15-819558b8ac47'
      AND estado = 'EnRevision'
    FOR UPDATE;
    IF NOT FOUND THEN RAISE EXCEPTION 'El informe no existe o ya no está EnRevision.'; END IF;
    IF (SELECT count(*) FROM assaylab.informe_resultados i,
        LATERAL jsonb_array_elements(i.datos_snapshot_json->'resultados') r
        JOIN unidades_4474 u ON u.parametro = r->>'parametro'
        WHERE i.id = '01a1e696-edf0-7430-800a-a278f3bf8c70') <> 12
    THEN RAISE EXCEPTION 'No coinciden los doce parámetros esperados.'; END IF;
END $$;

CREATE TEMP TABLE filas_4474 ON COMMIT DROP AS
SELECT o.id, o.analisis_id, o.descripcion_analisis AS parametro,
       r.id AS resultado_id, r.formula_version_id, f.variante_id, u.unidad
FROM assaylab.ot_analisis o
JOIN assaylab.resultado_analisis r ON r.orden_trabajo_analisis_id = o.id
JOIN assaylab.formula_version f ON f.id = r.formula_version_id
JOIN unidades_4474 u ON u.parametro = o.descripcion_analisis
WHERE o.orden_trabajo_id = '01a1d0ec-995c-707f-8b15-819558b8ac47';

DO $$
BEGIN
    IF (SELECT count(*) FROM filas_4474) <> 12
    THEN RAISE EXCEPTION 'No coinciden las doce filas de la OT.'; END IF;
    IF (SELECT count(*) FROM assaylab.formula_version f JOIN filas_4474 x
        ON f.variante_id = x.variante_id AND f.estado = 'Activa') <> 12
    THEN RAISE EXCEPTION 'No existe exactamente una versión activa por variante.'; END IF;
END $$;

-- Registrar únicamente unidades y sus identificadores; sin datos del cliente.
CREATE TEMP TABLE antes_unidades_4474 ON COMMIT DROP AS
SELECT 'FormulaVersion'::text AS tipo, f.id::text AS id, f.unidad_resultado AS unidad
FROM assaylab.formula_version f JOIN filas_4474 x ON f.variante_id = x.variante_id
WHERE f.estado = 'Activa'
UNION ALL
SELECT 'OrdenTrabajoAnalisis', o.id::text, o.unidad
FROM assaylab.ot_analisis o JOIN filas_4474 x ON o.id = x.id
UNION ALL
SELECT 'ResultadoAnalisis', r.id::text, r.unidad_resultado
FROM assaylab.resultado_analisis r JOIN filas_4474 x ON r.id = x.resultado_id
UNION ALL
SELECT 'InformeParametro', r->>'parametro', r->>'unidad'
FROM assaylab.informe_resultados i,
LATERAL jsonb_array_elements(i.datos_snapshot_json->'resultados') r
WHERE i.id = '01a1e696-edf0-7430-800a-a278f3bf8c70';

UPDATE assaylab.formula_version f SET unidad_resultado = x.unidad, updated_at = now()
FROM filas_4474 x
WHERE f.variante_id = x.variante_id AND f.estado = 'Activa'
  AND f.unidad_resultado IS DISTINCT FROM x.unidad;

-- Solo el campo de captura directa; no cambiar unidades de pesadas/entradas.
UPDATE assaylab.formula_variable v SET unidad = x.unidad, updated_at = now()
FROM assaylab.formula_version f, filas_4474 x
WHERE v.formula_version_id = f.id AND f.variante_id = x.variante_id
  AND f.estado = 'Activa' AND v.nombre = 'resultado'
  AND v.unidad IS DISTINCT FROM x.unidad;

UPDATE assaylab.ot_analisis o SET unidad = x.unidad, updated_at = now()
FROM filas_4474 x WHERE o.id = x.id AND o.unidad IS DISTINCT FROM x.unidad;

UPDATE assaylab.resultado_analisis r SET unidad_resultado = x.unidad, updated_at = now()
FROM filas_4474 x WHERE r.id = x.resultado_id AND r.unidad_resultado IS DISTINCT FROM x.unidad;

UPDATE assaylab.informe_resultados i
SET datos_snapshot_json = jsonb_set(i.datos_snapshot_json, '{resultados}', (
    SELECT jsonb_agg(jsonb_set(r.valor, '{unidad}', to_jsonb(u.unidad)) ORDER BY r.posicion)
    FROM jsonb_array_elements(i.datos_snapshot_json->'resultados') WITH ORDINALITY r(valor, posicion)
    JOIN unidades_4474 u ON u.parametro = r.valor->>'parametro'
)), updated_at = now()
WHERE i.id = '01a1e696-edf0-7430-800a-a278f3bf8c70' AND i.estado = 'EnRevision';

INSERT INTO assaylab.auditoria_evento
(id, tipo_entidad, entidad_id, accion, resultado, antes_json, despues_json,
 actor_id, rol, direccion_ip, id_correlacion, ocurrido_en)
SELECT gen_random_uuid(), a.tipo, a.id, 'CORRECCION_UNIDAD_4474', 'EXITO',
       jsonb_build_object('unidad', a.unidad),
       jsonb_build_object('unidad', u.unidad, 'motivo', 'Cotejo de unidades con fotos del formato 4474; sin recalcular resultados'),
       NULL, 'MANTENIMIENTO', NULL, 'EQUIPO-01-20261126-unidades-4474', now()
FROM antes_unidades_4474 a
JOIN (
    SELECT 'FormulaVersion'::text tipo, f.id::text id, f.unidad_resultado unidad
    FROM assaylab.formula_version f JOIN filas_4474 x ON f.variante_id=x.variante_id WHERE f.estado='Activa'
    UNION ALL
    SELECT 'OrdenTrabajoAnalisis', o.id::text, o.unidad FROM assaylab.ot_analisis o JOIN filas_4474 x ON o.id=x.id
    UNION ALL
    SELECT 'ResultadoAnalisis', r.id::text, r.unidad_resultado FROM assaylab.resultado_analisis r JOIN filas_4474 x ON r.id=x.resultado_id
    UNION ALL
    SELECT 'InformeParametro', r->>'parametro', r->>'unidad' FROM assaylab.informe_resultados i,
    LATERAL jsonb_array_elements(i.datos_snapshot_json->'resultados') r WHERE i.id='01a1e696-edf0-7430-800a-a278f3bf8c70'
) u ON u.tipo=a.tipo AND u.id=a.id
WHERE a.unidad IS DISTINCT FROM u.unidad;

COMMIT;
