using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class _20261029233000_FormulasVersionadasCompletasT000 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "aprobada_en",
                schema: "assaylab",
                table: "formula_version",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "aprobada_por_id",
                schema: "assaylab",
                table: "formula_version",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "validada_en",
                schema: "assaylab",
                table: "formula_version",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "formula_caso_prueba",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    formula_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    valores_json = table.Column<string>(type: "jsonb", nullable: false),
                    resultado_esperado = table.Column<decimal>(type: "numeric(28,12)", precision: 28, scale: 12, nullable: false),
                    tolerancia = table.Column<decimal>(type: "numeric(28,12)", precision: 28, scale: 12, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_formula_caso_prueba", x => x.id);
                    table.ForeignKey(
                        name: "FK_formula_caso_prueba_formula_version_formula_version_id",
                        column: x => x.formula_version_id,
                        principalSchema: "assaylab",
                        principalTable: "formula_version",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "formula_constante",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    formula_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    etiqueta = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    unidad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    valor = table.Column<decimal>(type: "numeric(28,12)", precision: 28, scale: 12, nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_formula_constante", x => x.id);
                    table.ForeignKey(
                        name: "FK_formula_constante_formula_version_formula_version_id",
                        column: x => x.formula_version_id,
                        principalSchema: "assaylab",
                        principalTable: "formula_version",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "formula_dependencia",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    formula_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    analisis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    etiqueta = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    unidad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_formula_dependencia", x => x.id);
                    table.ForeignKey(
                        name: "FK_formula_dependencia_analisis_analisis_id",
                        column: x => x.analisis_id,
                        principalSchema: "assaylab",
                        principalTable: "analisis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_formula_dependencia_formula_version_formula_version_id",
                        column: x => x.formula_version_id,
                        principalSchema: "assaylab",
                        principalTable: "formula_version",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_formula_caso_prueba_formula_version_id_nombre",
                schema: "assaylab",
                table: "formula_caso_prueba",
                columns: new[] { "formula_version_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_formula_constante_formula_version_id_nombre",
                schema: "assaylab",
                table: "formula_constante",
                columns: new[] { "formula_version_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_formula_constante_formula_version_id_orden",
                schema: "assaylab",
                table: "formula_constante",
                columns: new[] { "formula_version_id", "orden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_formula_dependencia_analisis_id",
                schema: "assaylab",
                table: "formula_dependencia",
                column: "analisis_id");

            migrationBuilder.CreateIndex(
                name: "IX_formula_dependencia_formula_version_id_analisis_id",
                schema: "assaylab",
                table: "formula_dependencia",
                columns: new[] { "formula_version_id", "analisis_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_formula_dependencia_formula_version_id_nombre",
                schema: "assaylab",
                table: "formula_dependencia",
                columns: new[] { "formula_version_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_formula_dependencia_formula_version_id_orden",
                schema: "assaylab",
                table: "formula_dependencia",
                columns: new[] { "formula_version_id", "orden" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "formula_caso_prueba",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "formula_constante",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "formula_dependencia",
                schema: "assaylab");

            migrationBuilder.DropColumn(
                name: "aprobada_en",
                schema: "assaylab",
                table: "formula_version");

            migrationBuilder.DropColumn(
                name: "aprobada_por_id",
                schema: "assaylab",
                table: "formula_version");

            migrationBuilder.DropColumn(
                name: "validada_en",
                schema: "assaylab",
                table: "formula_version");
        }
    }
}
