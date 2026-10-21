using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ResultadosDinamicosT032 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "resultado_analisis",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    orden_trabajo_analisis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    formula_version_id = table.Column<Guid>(type: "uuid", nullable: true),
                    estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    valor_calculado = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    unidad_resultado = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    editado_por_id = table.Column<Guid>(type: "uuid", nullable: true),
                    editado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_resultado_analisis", x => x.id);
                    table.ForeignKey(
                        name: "FK_resultado_analisis_formula_version_formula_version_id",
                        column: x => x.formula_version_id,
                        principalSchema: "assaylab",
                        principalTable: "formula_version",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_resultado_analisis_ot_analisis_orden_trabajo_analisis_id",
                        column: x => x.orden_trabajo_analisis_id,
                        principalSchema: "assaylab",
                        principalTable: "ot_analisis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_resultado_analisis_usuario_editado_por_id",
                        column: x => x.editado_por_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Conserva las órdenes creadas antes de T-032. El identificador del análisis es
            // estable y permite un backfill idempotente sin inventar resultados de negocio.
            migrationBuilder.Sql(
                """
                INSERT INTO assaylab.resultado_analisis
                    (id, orden_trabajo_analisis_id, estado, created_at, updated_at)
                SELECT ota.id, ota.id, 'Pendiente', ota.created_at, ota.updated_at
                FROM assaylab.ot_analisis AS ota
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM assaylab.resultado_analisis AS resultado
                    WHERE resultado.orden_trabajo_analisis_id = ota.id
                );
                """);

            migrationBuilder.CreateTable(
                name: "resultado_campo",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    resultado_analisis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    clave = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    etiqueta = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    unidad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    valor = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_resultado_campo", x => x.id);
                    table.ForeignKey(
                        name: "FK_resultado_campo_resultado_analisis_resultado_analisis_id",
                        column: x => x.resultado_analisis_id,
                        principalSchema: "assaylab",
                        principalTable: "resultado_analisis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_resultado_analisis_editado_por_id",
                schema: "assaylab",
                table: "resultado_analisis",
                column: "editado_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_resultado_analisis_formula_version_id",
                schema: "assaylab",
                table: "resultado_analisis",
                column: "formula_version_id");

            migrationBuilder.CreateIndex(
                name: "IX_resultado_analisis_orden_trabajo_analisis_id",
                schema: "assaylab",
                table: "resultado_analisis",
                column: "orden_trabajo_analisis_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_resultado_campo_resultado_analisis_id_clave",
                schema: "assaylab",
                table: "resultado_campo",
                columns: new[] { "resultado_analisis_id", "clave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_resultado_campo_resultado_analisis_id_orden",
                schema: "assaylab",
                table: "resultado_campo",
                columns: new[] { "resultado_analisis_id", "orden" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "resultado_campo",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "resultado_analisis",
                schema: "assaylab");
        }
    }
}
