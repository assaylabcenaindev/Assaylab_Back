using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NumeroEstableVariante : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "numero_variante",
                schema: "assaylab",
                table: "formula_version",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                WITH variantes AS (
                    SELECT analisis_id, variante_id, ROW_NUMBER() OVER(PARTITION BY analisis_id ORDER BY MIN(created_at), variante_id)::integer AS numero
                    FROM assaylab.formula_version GROUP BY analisis_id, variante_id
                )
                UPDATE assaylab.formula_version f SET numero_variante=v.numero
                FROM variantes v WHERE f.analisis_id=v.analisis_id AND f.variante_id=v.variante_id;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_formula_version_analisis_id_numero_variante_numero_version",
                schema: "assaylab",
                table: "formula_version",
                columns: new[] { "analisis_id", "numero_variante", "numero_version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_formula_version_analisis_id_numero_variante_numero_version",
                schema: "assaylab",
                table: "formula_version");

            migrationBuilder.DropColumn(
                name: "numero_variante",
                schema: "assaylab",
                table: "formula_version");
        }
    }
}
