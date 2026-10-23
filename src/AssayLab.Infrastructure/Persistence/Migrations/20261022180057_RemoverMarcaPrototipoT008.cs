using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoverMarcaPrototipoT008 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "es_prototipo",
                schema: "assaylab",
                table: "formula_version");

            migrationBuilder.Sql("""
                UPDATE assaylab.plantilla_correo
                SET asunto = CASE tipo
                        WHEN 'Activacion' THEN 'Activa tu acceso a AssayLab'
                        WHEN 'Cotizacion' THEN 'Cotización disponible en AssayLab'
                        WHEN 'Recotizacion' THEN 'Nueva versión de cotización disponible'
                        WHEN 'VistaPrevia' THEN 'Vista previa disponible en AssayLab'
                        WHEN 'InformeFinal' THEN 'Informe final disponible en AssayLab'
                        ELSE asunto
                    END,
                    cuerpo_texto = CASE tipo
                        WHEN 'Activacion' THEN 'Activa tu cuenta mediante este enlace de un solo uso: {{enlace}}. Consulta el manual del cliente: {{manualUrl}}. Después podrás revisar tus procesos en: {{portalUrl}}.'
                        WHEN 'Cotizacion' THEN 'Tienes una cotización disponible en tu portal: {{portalUrl}}. Manual del cliente: {{manualUrl}}.'
                        WHEN 'Recotizacion' THEN 'Tienes una nueva versión de cotización disponible en tu portal: {{portalUrl}}. Manual del cliente: {{manualUrl}}.'
                        WHEN 'VistaPrevia' THEN 'Tienes una vista previa disponible en AssayLab.'
                        WHEN 'InformeFinal' THEN 'Tu informe final está disponible en AssayLab.'
                        ELSE cuerpo_texto
                    END,
                    updated_at = CURRENT_TIMESTAMP
                WHERE activa = true
                  AND (asunto ILIKE '%prototipo%' OR cuerpo_texto ILIKE '%prototipo%');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "es_prototipo",
                schema: "assaylab",
                table: "formula_version",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
