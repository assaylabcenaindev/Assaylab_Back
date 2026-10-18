using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OrdenTrabajoT030 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "orden_trabajo",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    solicitud_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cotizacion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_orden = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    prioridad = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_orden_trabajo", x => x.id);
                    table.ForeignKey(
                        name: "FK_orden_trabajo_cotizacion_cotizacion_id",
                        column: x => x.cotizacion_id,
                        principalSchema: "assaylab",
                        principalTable: "cotizacion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_orden_trabajo_solicitud_solicitud_id",
                        column: x => x.solicitud_id,
                        principalSchema: "assaylab",
                        principalTable: "solicitud",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ot_analisis",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    orden_trabajo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    muestra_id = table.Column<Guid>(type: "uuid", nullable: false),
                    muestra_nombre = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    analisis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo_analisis = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    descripcion_analisis = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    metodo_norma = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    unidad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ot_analisis", x => x.id);
                    table.ForeignKey(
                        name: "FK_ot_analisis_analisis_analisis_id",
                        column: x => x.analisis_id,
                        principalSchema: "assaylab",
                        principalTable: "analisis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ot_analisis_muestra_muestra_id",
                        column: x => x.muestra_id,
                        principalSchema: "assaylab",
                        principalTable: "muestra",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ot_analisis_orden_trabajo_orden_trabajo_id",
                        column: x => x.orden_trabajo_id,
                        principalSchema: "assaylab",
                        principalTable: "orden_trabajo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_orden_trabajo_cotizacion_id",
                schema: "assaylab",
                table: "orden_trabajo",
                column: "cotizacion_id");

            migrationBuilder.CreateIndex(
                name: "IX_orden_trabajo_numero_orden",
                schema: "assaylab",
                table: "orden_trabajo",
                column: "numero_orden",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_orden_trabajo_solicitud_id",
                schema: "assaylab",
                table: "orden_trabajo",
                column: "solicitud_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ot_analisis_analisis_id",
                schema: "assaylab",
                table: "ot_analisis",
                column: "analisis_id");

            migrationBuilder.CreateIndex(
                name: "IX_ot_analisis_muestra_id",
                schema: "assaylab",
                table: "ot_analisis",
                column: "muestra_id");

            migrationBuilder.CreateIndex(
                name: "IX_ot_analisis_orden_trabajo_id_muestra_id_analisis_id",
                schema: "assaylab",
                table: "ot_analisis",
                columns: new[] { "orden_trabajo_id", "muestra_id", "analisis_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ot_analisis",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "orden_trabajo",
                schema: "assaylab");
        }
    }
}
