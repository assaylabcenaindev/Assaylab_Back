-- Reparación de una reconstrucción/depuración autorizada; no ejecutar al listar ni al retirar una versión.
-- Requiere transacción explícita (psql --single-transaction o DbTransaction) y rol de mantenimiento.
-- Respaldar antes formula_version y vínculos. No modifica identificadores, versiones ni datos de cálculo.
LOCK TABLE assaylab.formula_version IN SHARE ROW EXCLUSIVE MODE;
DO $revisar$
BEGIN
    IF EXISTS (SELECT 1 FROM assaylab.formula_version WHERE numero_variante <= 0)
       OR EXISTS (SELECT 1 FROM assaylab.formula_version GROUP BY analisis_id, variante_id
                  HAVING COUNT(DISTINCT numero_variante) > 1) THEN
        RAISE EXCEPTION 'La numeración contiene identidades inconsistentes; revisar antes de compactar';
    END IF;
END $revisar$;
CREATE TEMPORARY TABLE numeracion_variantes_reparacion ON COMMIT DROP AS
WITH variantes AS (
    SELECT analisis_id, variante_id, MIN(numero_variante) AS anterior
    FROM assaylab.formula_version GROUP BY analisis_id, variante_id
), ordenadas AS (
    SELECT analisis_id, variante_id, anterior,
           ROW_NUMBER() OVER (PARTITION BY analisis_id ORDER BY anterior, variante_id)::integer AS nuevo
    FROM variantes
)
SELECT * FROM ordenadas WHERE anterior <> nuevo;
-- Números temporales fuera del rango positivo para no colisionar con el índice único.
UPDATE assaylab.formula_version f SET numero_variante = -m.anterior
FROM numeracion_variantes_reparacion m
WHERE f.analisis_id=m.analisis_id AND f.variante_id=m.variante_id;
UPDATE assaylab.formula_version f SET numero_variante = m.nuevo
FROM numeracion_variantes_reparacion m
WHERE f.analisis_id=m.analisis_id AND f.variante_id=m.variante_id;
