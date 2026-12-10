START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    ALTER TABLE assaylab.formula_version ADD limite_cuantificacion character varying(200);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    ALTER TABLE assaylab.formula_version ADD metodo_norma character varying(500);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    ALTER TABLE assaylab.formula_version ADD solo_cotizacion boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    ALTER TABLE assaylab.cotizacion_linea ALTER COLUMN metodo_norma TYPE character varying(500);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    ALTER TABLE assaylab.cotizacion_linea ADD formula_version_id uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    ALTER TABLE assaylab.cotizacion_linea ADD grupo character varying(120);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    ALTER TABLE assaylab.cotizacion_linea ADD limite_cuantificacion character varying(200);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    ALTER TABLE assaylab.cotizacion_linea ADD orden integer NOT NULL DEFAULT 0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    ALTER TABLE assaylab.cotizacion_linea ADD solo_cotizacion boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    ALTER TABLE assaylab.cotizacion ADD datos_documento_json jsonb;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    ALTER TABLE assaylab.cotizacion ADD datos_modificados_en timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    ALTER TABLE assaylab.cotizacion ADD numero_documento character varying(60);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    CREATE INDEX "IX_cotizacion_linea_formula_version_id" ON assaylab.cotizacion_linea (formula_version_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    ALTER TABLE assaylab.cotizacion_linea ADD CONSTRAINT "FK_cotizacion_linea_formula_version_formula_version_id" FOREIGN KEY (formula_version_id) REFERENCES assaylab.formula_version (id) ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207013047_DatosCotizacionOficialYMetodosFormula') THEN
    INSERT INTO assaylab."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261207013047_DatosCotizacionOficialYMetodosFormula', '10.0.13');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207014717_AmpliarMetodoVersionado') THEN
    ALTER TABLE assaylab.resultado_analisis ALTER COLUMN metodo TYPE character varying(500);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207014717_AmpliarMetodoVersionado') THEN
    ALTER TABLE assaylab.ot_analisis ALTER COLUMN metodo_norma TYPE character varying(500);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261207014717_AmpliarMetodoVersionado') THEN
    INSERT INTO assaylab."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261207014717_AmpliarMetodoVersionado', '10.0.13');
    END IF;
END $EF$;
COMMIT;
