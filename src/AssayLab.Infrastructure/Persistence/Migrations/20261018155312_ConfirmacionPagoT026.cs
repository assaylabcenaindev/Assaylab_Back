using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConfirmacionPagoT026 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "registro_pago",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    solicitud_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pagado = table.Column<bool>(type: "boolean", nullable: false),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    referencia = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    observacion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    registrado_por = table.Column<Guid>(type: "uuid", nullable: false),
                    clave_idempotencia = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_registro_pago", x => x.id);
                    table.ForeignKey(
                        name: "FK_registro_pago_solicitud_solicitud_id",
                        column: x => x.solicitud_id,
                        principalSchema: "assaylab",
                        principalTable: "solicitud",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_registro_pago_clave_idempotencia",
                schema: "assaylab",
                table: "registro_pago",
                column: "clave_idempotencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_registro_pago_solicitud_id",
                schema: "assaylab",
                table: "registro_pago",
                column: "solicitud_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "registro_pago",
                schema: "assaylab");
        }
    }
}
