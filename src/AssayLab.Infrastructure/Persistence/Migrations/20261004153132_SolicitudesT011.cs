using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SolicitudesT011 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cliente",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    identificacion = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: false),
                    razon_social = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    email = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    telefono = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    direccion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cliente", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "secuencia_orden",
                schema: "assaylab",
                columns: table => new
                {
                    anio = table.Column<int>(type: "integer", nullable: false),
                    ultima_secuencia = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_secuencia_orden", x => x.anio);
                });

            migrationBuilder.CreateTable(
                name: "solicitud",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_orden = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    anio_orden = table.Column<int>(type: "integer", nullable: false),
                    secuencia_orden = table.Column<int>(type: "integer", nullable: false),
                    estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    tipo_servicio = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_solicitud", x => x.id);
                    table.ForeignKey(
                        name: "FK_solicitud_cliente_cliente_id",
                        column: x => x.cliente_id,
                        principalSchema: "assaylab",
                        principalTable: "cliente",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "muestra",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    solicitud_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    matriz = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    cantidad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    observaciones = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_muestra", x => x.id);
                    table.ForeignKey(
                        name: "FK_muestra_solicitud_solicitud_id",
                        column: x => x.solicitud_id,
                        principalSchema: "assaylab",
                        principalTable: "solicitud",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "solicitud_analisis",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    solicitud_id = table.Column<Guid>(type: "uuid", nullable: false),
                    analisis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_solicitud_analisis", x => x.id);
                    table.ForeignKey(
                        name: "FK_solicitud_analisis_analisis_analisis_id",
                        column: x => x.analisis_id,
                        principalSchema: "assaylab",
                        principalTable: "analisis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_solicitud_analisis_solicitud_solicitud_id",
                        column: x => x.solicitud_id,
                        principalSchema: "assaylab",
                        principalTable: "solicitud",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cliente_identificacion",
                schema: "assaylab",
                table: "cliente",
                column: "identificacion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_muestra_solicitud_id",
                schema: "assaylab",
                table: "muestra",
                column: "solicitud_id");

            migrationBuilder.CreateIndex(
                name: "IX_solicitud_cliente_id",
                schema: "assaylab",
                table: "solicitud",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "IX_solicitud_numero_orden",
                schema: "assaylab",
                table: "solicitud",
                column: "numero_orden",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_solicitud_analisis_analisis_id",
                schema: "assaylab",
                table: "solicitud_analisis",
                column: "analisis_id");

            migrationBuilder.CreateIndex(
                name: "IX_solicitud_analisis_solicitud_id_analisis_id",
                schema: "assaylab",
                table: "solicitud_analisis",
                columns: new[] { "solicitud_id", "analisis_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "muestra",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "secuencia_orden",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "solicitud_analisis",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "solicitud",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "cliente",
                schema: "assaylab");
        }
    }
}
