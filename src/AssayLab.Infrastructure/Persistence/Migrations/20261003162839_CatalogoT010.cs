using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CatalogoT010 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "analisis",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    tipo = table.Column<int>(type: "integer", nullable: false),
                    metodo_norma = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    unidad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    referencia = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    tiene_formula = table.Column<bool>(type: "boolean", nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_analisis", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "casos_estudio",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_casos_estudio", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "listas_precio",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    vigente_desde = table.Column<DateOnly>(type: "date", nullable: false),
                    vigente_hasta = table.Column<DateOnly>(type: "date", nullable: true),
                    activa = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_listas_precio", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "caso_estudio_analisis",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    caso_estudio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    analisis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_caso_estudio_analisis", x => x.id);
                    table.ForeignKey(
                        name: "FK_caso_estudio_analisis_analisis_analisis_id",
                        column: x => x.analisis_id,
                        principalSchema: "assaylab",
                        principalTable: "analisis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_caso_estudio_analisis_casos_estudio_caso_estudio_id",
                        column: x => x.caso_estudio_id,
                        principalSchema: "assaylab",
                        principalTable: "casos_estudio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "precios_analisis",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    lista_precio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    analisis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    precio = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_precios_analisis", x => x.id);
                    table.ForeignKey(
                        name: "FK_precios_analisis_analisis_analisis_id",
                        column: x => x.analisis_id,
                        principalSchema: "assaylab",
                        principalTable: "analisis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_precios_analisis_listas_precio_lista_precio_id",
                        column: x => x.lista_precio_id,
                        principalSchema: "assaylab",
                        principalTable: "listas_precio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_analisis_codigo",
                schema: "assaylab",
                table: "analisis",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_caso_estudio_analisis_analisis_id",
                schema: "assaylab",
                table: "caso_estudio_analisis",
                column: "analisis_id");

            migrationBuilder.CreateIndex(
                name: "IX_caso_estudio_analisis_caso_estudio_id_analisis_id",
                schema: "assaylab",
                table: "caso_estudio_analisis",
                columns: new[] { "caso_estudio_id", "analisis_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_casos_estudio_codigo",
                schema: "assaylab",
                table: "casos_estudio",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_listas_precio_activa_vigente_desde",
                schema: "assaylab",
                table: "listas_precio",
                columns: new[] { "activa", "vigente_desde" });

            migrationBuilder.CreateIndex(
                name: "IX_precios_analisis_analisis_id",
                schema: "assaylab",
                table: "precios_analisis",
                column: "analisis_id");

            migrationBuilder.CreateIndex(
                name: "IX_precios_analisis_lista_precio_id_analisis_id",
                schema: "assaylab",
                table: "precios_analisis",
                columns: new[] { "lista_precio_id", "analisis_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "caso_estudio_analisis",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "precios_analisis",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "casos_estudio",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "analisis",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "listas_precio",
                schema: "assaylab");
        }
    }
}
