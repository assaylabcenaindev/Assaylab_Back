using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UnicidadSoloRespuestaVigente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_respuesta_cotizacion_cliente_clave_idempotencia",
                schema: "assaylab",
                table: "respuesta_cotizacion_cliente");

            migrationBuilder.DropIndex(
                name: "IX_respuesta_cotizacion_cliente_cotizacion_id",
                schema: "assaylab",
                table: "respuesta_cotizacion_cliente");

            migrationBuilder.CreateIndex(
                name: "IX_respuesta_cotizacion_cliente_clave_idempotencia",
                schema: "assaylab",
                table: "respuesta_cotizacion_cliente",
                column: "clave_idempotencia",
                unique: true,
                filter: "anulada_en IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_respuesta_cotizacion_cliente_cotizacion_id",
                schema: "assaylab",
                table: "respuesta_cotizacion_cliente",
                column: "cotizacion_id",
                unique: true,
                filter: "anulada_en IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_respuesta_cotizacion_cliente_clave_idempotencia",
                schema: "assaylab",
                table: "respuesta_cotizacion_cliente");

            migrationBuilder.DropIndex(
                name: "IX_respuesta_cotizacion_cliente_cotizacion_id",
                schema: "assaylab",
                table: "respuesta_cotizacion_cliente");

            migrationBuilder.CreateIndex(
                name: "IX_respuesta_cotizacion_cliente_clave_idempotencia",
                schema: "assaylab",
                table: "respuesta_cotizacion_cliente",
                column: "clave_idempotencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_respuesta_cotizacion_cliente_cotizacion_id",
                schema: "assaylab",
                table: "respuesta_cotizacion_cliente",
                column: "cotizacion_id",
                unique: true);
        }
    }
}
