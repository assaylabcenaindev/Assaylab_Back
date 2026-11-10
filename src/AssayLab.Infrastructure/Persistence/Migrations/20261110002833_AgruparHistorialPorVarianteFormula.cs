using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AgruparHistorialPorVarianteFormula : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "variante_id",
                schema: "assaylab",
                table: "formula_version",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                WITH resumen AS (
                    SELECT
                        analisis_id,
                        MIN(numero_version) FILTER (WHERE estado = 'Activa') AS primera_activa,
                        MAX(numero_version) AS ultima_version
                    FROM assaylab.formula_version
                    GROUP BY analisis_id
                ), base AS (
                    SELECT
                        r.analisis_id,
                        r.primera_activa,
                        COALESCE(activa.id, ultima.id) AS variante_base_id
                    FROM resumen r
                    LEFT JOIN assaylab.formula_version activa
                        ON activa.analisis_id = r.analisis_id
                        AND activa.numero_version = r.primera_activa
                    JOIN assaylab.formula_version ultima
                        ON ultima.analisis_id = r.analisis_id
                        AND ultima.numero_version = r.ultima_version
                )
                UPDATE assaylab.formula_version f
                SET variante_id = CASE
                    WHEN b.primera_activa IS NULL OR f.numero_version <= b.primera_activa
                        THEN b.variante_base_id
                    ELSE f.id
                END
                FROM base b
                WHERE b.analisis_id = f.analisis_id;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "variante_id",
                schema: "assaylab",
                table: "formula_version",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_formula_version_analisis_id_variante_id_numero_version",
                schema: "assaylab",
                table: "formula_version",
                columns: new[] { "analisis_id", "variante_id", "numero_version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_formula_version_analisis_id_variante_id_numero_version",
                schema: "assaylab",
                table: "formula_version");

            migrationBuilder.DropColumn(
                name: "variante_id",
                schema: "assaylab",
                table: "formula_version");
        }
    }
}
