using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AssayLabDbContext))]
[Migration("20261109233000_VariantesFormulaPorAnalisis")]
public partial class VariantesFormulaPorAnalisis : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_formula_version_analisis_id",
            schema: "assaylab",
            table: "formula_version");

        migrationBuilder.CreateIndex(
            name: "IX_formula_version_analisis_id_estado",
            schema: "assaylab",
            table: "formula_version",
            columns: new[] { "analisis_id", "estado" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_formula_version_analisis_id_estado",
            schema: "assaylab",
            table: "formula_version");

        migrationBuilder.CreateIndex(
            name: "IX_formula_version_analisis_id",
            schema: "assaylab",
            table: "formula_version",
            column: "analisis_id",
            unique: true,
            filter: "estado = 'Activa'");
    }
}
