using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CotizacionesT013 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cotizacion",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    solicitud_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_orden = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    numero_version = table.Column<int>(type: "integer", nullable: false),
                    estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cliente_identificacion = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: false),
                    cliente_razon_social = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    cliente_direccion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    cliente_telefono = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    cliente_celular = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    cliente_email = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    subtotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    descuento = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    porcentaje_impuesto = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    impuesto = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    vigente_hasta = table.Column<DateOnly>(type: "date", nullable: true),
                    observaciones = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    emitida_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    emitida_por = table.Column<Guid>(type: "uuid", nullable: true),
                    clave_idempotencia_emision = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cotizacion", x => x.id);
                    table.ForeignKey(
                        name: "FK_cotizacion_solicitud_solicitud_id",
                        column: x => x.solicitud_id,
                        principalSchema: "assaylab",
                        principalTable: "solicitud",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cotizacion_linea",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cotizacion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    analisis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    metodo_norma = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    unidad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    cantidad = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    precio_unitario = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    subtotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cotizacion_linea", x => x.id);
                    table.ForeignKey(
                        name: "FK_cotizacion_linea_analisis_analisis_id",
                        column: x => x.analisis_id,
                        principalSchema: "assaylab",
                        principalTable: "analisis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cotizacion_linea_cotizacion_cotizacion_id",
                        column: x => x.cotizacion_id,
                        principalSchema: "assaylab",
                        principalTable: "cotizacion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cotizacion_clave_idempotencia_emision",
                schema: "assaylab",
                table: "cotizacion",
                column: "clave_idempotencia_emision",
                unique: true,
                filter: "clave_idempotencia_emision IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_cotizacion_solicitud_id_numero_version",
                schema: "assaylab",
                table: "cotizacion",
                columns: new[] { "solicitud_id", "numero_version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cotizacion_linea_analisis_id",
                schema: "assaylab",
                table: "cotizacion_linea",
                column: "analisis_id");

            migrationBuilder.CreateIndex(
                name: "IX_cotizacion_linea_cotizacion_id_analisis_id",
                schema: "assaylab",
                table: "cotizacion_linea",
                columns: new[] { "cotizacion_id", "analisis_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cotizacion_linea",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "cotizacion",
                schema: "assaylab");
        }
    }
}
