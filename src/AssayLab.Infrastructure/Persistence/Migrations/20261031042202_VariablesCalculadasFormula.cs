using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class VariablesCalculadasFormula : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "formula_calculo_derivado",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    formula_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    etiqueta = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    unidad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    expresion = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_formula_calculo_derivado", x => x.id);
                    table.ForeignKey(
                        name: "FK_formula_calculo_derivado_formula_version_formula_version_id",
                        column: x => x.formula_version_id,
                        principalSchema: "assaylab",
                        principalTable: "formula_version",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_formula_calculo_derivado_formula_version_id_nombre",
                schema: "assaylab",
                table: "formula_calculo_derivado",
                columns: new[] { "formula_version_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_formula_calculo_derivado_formula_version_id_orden",
                schema: "assaylab",
                table: "formula_calculo_derivado",
                columns: new[] { "formula_version_id", "orden" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "formula_calculo_derivado",
                schema: "assaylab");
        }
    }
}
