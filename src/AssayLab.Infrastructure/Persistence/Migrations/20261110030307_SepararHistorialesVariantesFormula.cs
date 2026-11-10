using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SepararHistorialesVariantesFormula : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                WITH clasificadas AS (
                    SELECT
                        f.id,
                        f.analisis_id,
                        f.variante_id,
                        f.numero_version,
                        NOT EXISTS (
                            SELECT 1
                            FROM assaylab.formula_variable v
                            WHERE v.formula_version_id = f.id
                        ) AS es_valor_constante
                    FROM assaylab.formula_version f
                ), mixtas AS (
                    SELECT analisis_id, variante_id
                    FROM clasificadas
                    GROUP BY analisis_id, variante_id
                    HAVING COUNT(DISTINCT es_valor_constante) > 1
                ), bases AS (
                    SELECT DISTINCT ON (
                        c.analisis_id,
                        c.variante_id,
                        c.es_valor_constante
                    )
                        c.analisis_id,
                        c.variante_id,
                        c.es_valor_constante,
                        c.id AS nueva_variante_id
                    FROM clasificadas c
                    JOIN mixtas m
                        ON m.analisis_id = c.analisis_id
                        AND m.variante_id = c.variante_id
                    ORDER BY
                        c.analisis_id,
                        c.variante_id,
                        c.es_valor_constante,
                        c.numero_version,
                        c.id
                )
                UPDATE assaylab.formula_version f
                SET variante_id = b.nueva_variante_id
                FROM clasificadas c
                JOIN bases b
                    ON b.analisis_id = c.analisis_id
                    AND b.variante_id = c.variante_id
                    AND b.es_valor_constante = c.es_valor_constante
                WHERE f.id = c.id
                    AND f.variante_id IS DISTINCT FROM b.nueva_variante_id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // La separación repara una asociación histórica ambigua y no se revierte:
            // volver a mezclar tipos destruiría la identidad independiente de cada variante.
        }
    }
}
