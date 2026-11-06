using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ResultadosUniversalesT000 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "incertidumbre",
                schema: "assaylab",
                table: "resultado_analisis",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "metodo",
                schema: "assaylab",
                table: "resultado_analisis",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "observacion",
                schema: "assaylab",
                table: "resultado_analisis",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "operador",
                schema: "assaylab",
                table: "resultado_analisis",
                type: "character varying(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "origen",
                schema: "assaylab",
                table: "resultado_analisis",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Manual");

            migrationBuilder.AddColumn<string>(
                name: "referencia",
                schema: "assaylab",
                table: "resultado_analisis",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "simbolo",
                schema: "assaylab",
                table: "resultado_analisis",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tipo_resultado",
                schema: "assaylab",
                table: "analisis",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Manual");

            migrationBuilder.Sql("""
                UPDATE assaylab.analisis
                SET tipo_resultado = CASE
                    WHEN tiene_formula THEN 'Formula'
                    WHEN tipo = 1 THEN 'Microbiologia'
                    ELSE 'Manual'
                END;

                UPDATE assaylab.resultado_analisis AS resultado
                SET origen = analisis.tipo_resultado,
                    metodo = COALESCE(NULLIF(orden_analisis.metodo_norma, ''), NULLIF(analisis.metodo_norma, '')),
                    referencia = NULLIF(analisis.referencia, '')
                FROM assaylab.ot_analisis AS orden_analisis
                INNER JOIN assaylab.analisis AS analisis ON analisis.id = orden_analisis.analisis_id
                WHERE resultado.orden_trabajo_analisis_id = orden_analisis.id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "incertidumbre",
                schema: "assaylab",
                table: "resultado_analisis");

            migrationBuilder.DropColumn(
                name: "metodo",
                schema: "assaylab",
                table: "resultado_analisis");

            migrationBuilder.DropColumn(
                name: "observacion",
                schema: "assaylab",
                table: "resultado_analisis");

            migrationBuilder.DropColumn(
                name: "operador",
                schema: "assaylab",
                table: "resultado_analisis");

            migrationBuilder.DropColumn(
                name: "origen",
                schema: "assaylab",
                table: "resultado_analisis");

            migrationBuilder.DropColumn(
                name: "referencia",
                schema: "assaylab",
                table: "resultado_analisis");

            migrationBuilder.DropColumn(
                name: "simbolo",
                schema: "assaylab",
                table: "resultado_analisis");

            migrationBuilder.DropColumn(
                name: "tipo_resultado",
                schema: "assaylab",
                table: "analisis");
        }
    }
}
