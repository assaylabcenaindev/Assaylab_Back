START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261130181938_OtrosParametrosOrganolepticosMuestra') THEN
    ALTER TABLE assaylab.muestra ADD otros_organolepticos_json jsonb;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261130181938_OtrosParametrosOrganolepticosMuestra') THEN
    INSERT INTO assaylab."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261130181938_OtrosParametrosOrganolepticosMuestra', '10.0.13');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261130183228_DatosDocumentalesCompartidosInforme') THEN
    ALTER TABLE assaylab.muestra ADD datos_documentales_json jsonb;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM assaylab."__EFMigrationsHistory" WHERE "MigrationId" = '20261130183228_DatosDocumentalesCompartidosInforme') THEN
    INSERT INTO assaylab."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261130183228_DatosDocumentalesCompartidosInforme', '10.0.13');
    END IF;
END $EF$;
COMMIT;
