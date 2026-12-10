using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SimulacionComparadaYDocumentosBajoDemanda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "diferencia_aceptada",
                schema: "assaylab",
                table: "formula_caso_prueba",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "resultado_calculado",
                schema: "assaylab",
                table: "formula_caso_prueba",
                type: "numeric(28,12)",
                precision: 28,
                scale: 12,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "huella_origen",
                schema: "assaylab",
                table: "archivo_documento",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "origen_generacion_json",
                schema: "assaylab",
                table: "archivo_documento",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "diferencia_aceptada",
                schema: "assaylab",
                table: "formula_caso_prueba");

            migrationBuilder.DropColumn(
                name: "resultado_calculado",
                schema: "assaylab",
                table: "formula_caso_prueba");

            migrationBuilder.DropColumn(
                name: "huella_origen",
                schema: "assaylab",
                table: "archivo_documento");

            migrationBuilder.DropColumn(
                name: "origen_generacion_json",
                schema: "assaylab",
                table: "archivo_documento");
        }
    }
}
