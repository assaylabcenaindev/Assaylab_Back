using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DocumentoOrdenTrabajoT044 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "documento_id",
                schema: "assaylab",
                table: "orden_trabajo",
                type: "uuid",
                nullable: true);

            migrationBuilder.InsertData(
                schema: "assaylab",
                table: "plantilla_documento",
                columns: new[]
                {
                    "id", "tipo", "numero_version", "nombre", "configuracion_json", "activa", "created_at", "updated_at"
                },
                values: new object[]
                {
                    new Guid("20000000-0000-7000-8000-000000000002"),
                    "OrdenTrabajo",
                    1,
                    "Orden de trabajo prototipo AssayLab",
                    "{\"organizacion\":\"AssayLab\",\"titulo\":\"Orden de trabajo\",\"aviso\":\"PROTOTIPO - NO VÁLIDO PARA EMISIÓN\",\"colorPrimario\":\"#1F4E78\",\"piePagina\":\"Documento sintético para desarrollo. Pendiente del formato oficial X03.\"}",
                    true,
                    new DateTime(2026, 10, 19, 0, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 10, 19, 0, 0, 0, DateTimeKind.Utc),
                });

            migrationBuilder.CreateIndex(
                name: "IX_orden_trabajo_documento_id",
                schema: "assaylab",
                table: "orden_trabajo",
                column: "documento_id",
                unique: true,
                filter: "documento_id IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_orden_trabajo_archivo_documento_documento_id",
                schema: "assaylab",
                table: "orden_trabajo",
                column: "documento_id",
                principalSchema: "assaylab",
                principalTable: "archivo_documento",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "assaylab",
                table: "plantilla_documento",
                keyColumn: "id",
                keyValue: new Guid("20000000-0000-7000-8000-000000000002"));

            migrationBuilder.DropForeignKey(
                name: "FK_orden_trabajo_archivo_documento_documento_id",
                schema: "assaylab",
                table: "orden_trabajo");

            migrationBuilder.DropIndex(
                name: "IX_orden_trabajo_documento_id",
                schema: "assaylab",
                table: "orden_trabajo");

            migrationBuilder.DropColumn(
                name: "documento_id",
                schema: "assaylab",
                table: "orden_trabajo");
        }
    }
}
