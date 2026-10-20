using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FormulasVersionadasT033 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "formula_version",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    analisis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_version = table.Column<int>(type: "integer", nullable: false),
                    expresion = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    unidad_resultado = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    escala_resultado = table.Column<int>(type: "integer", nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    vigente_desde = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    vigente_hasta = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    es_prototipo = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_formula_version", x => x.id);
                    table.ForeignKey(
                        name: "FK_formula_version_analisis_analisis_id",
                        column: x => x.analisis_id,
                        principalSchema: "assaylab",
                        principalTable: "analisis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "formula_variable",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    formula_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    etiqueta = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    unidad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_formula_variable", x => x.id);
                    table.ForeignKey(
                        name: "FK_formula_variable_formula_version_formula_version_id",
                        column: x => x.formula_version_id,
                        principalSchema: "assaylab",
                        principalTable: "formula_version",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_formula_variable_formula_version_id_nombre",
                schema: "assaylab",
                table: "formula_variable",
                columns: new[] { "formula_version_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_formula_variable_formula_version_id_orden",
                schema: "assaylab",
                table: "formula_variable",
                columns: new[] { "formula_version_id", "orden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_formula_version_analisis_id",
                schema: "assaylab",
                table: "formula_version",
                column: "analisis_id",
                unique: true,
                filter: "estado = 'Activa'");

            migrationBuilder.CreateIndex(
                name: "IX_formula_version_analisis_id_numero_version",
                schema: "assaylab",
                table: "formula_version",
                columns: new[] { "analisis_id", "numero_version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "formula_variable",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "formula_version",
                schema: "assaylab");
        }
    }
}
