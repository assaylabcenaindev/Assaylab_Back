using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MapeoDependenciasYVersionPorVariante : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_formula_version_analisis_id_numero_version",
                schema: "assaylab",
                table: "formula_version");

            migrationBuilder.AddColumn<string>(
                name: "dependencias_seleccionadas_json",
                schema: "assaylab",
                table: "resultado_analisis",
                type: "text",
                nullable: false,
                defaultValue: "{}");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "dependencias_seleccionadas_json",
                schema: "assaylab",
                table: "resultado_analisis");

            migrationBuilder.CreateIndex(
                name: "IX_formula_version_analisis_id_numero_version",
                schema: "assaylab",
                table: "formula_version",
                columns: new[] { "analisis_id", "numero_version" },
                unique: true);
        }
    }
}
