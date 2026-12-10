using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CamposOrigenDinamico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_formula_dependencia_formula_version_id_analisis_id",
                schema: "assaylab",
                table: "formula_dependencia");

            migrationBuilder.CreateIndex(
                name: "IX_formula_dependencia_formula_version_id_analisis_id",
                schema: "assaylab",
                table: "formula_dependencia",
                columns: new[] { "formula_version_id", "analisis_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_formula_dependencia_formula_version_id_analisis_id",
                schema: "assaylab",
                table: "formula_dependencia");

            migrationBuilder.CreateIndex(
                name: "IX_formula_dependencia_formula_version_id_analisis_id",
                schema: "assaylab",
                table: "formula_dependencia",
                columns: new[] { "formula_version_id", "analisis_id" },
                unique: true);
        }
    }
}
