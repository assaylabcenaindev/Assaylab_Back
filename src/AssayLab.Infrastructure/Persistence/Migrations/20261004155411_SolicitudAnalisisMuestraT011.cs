using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SolicitudAnalisisMuestraT011 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_solicitud_analisis_solicitud_id_analisis_id",
                schema: "assaylab",
                table: "solicitud_analisis");

            migrationBuilder.AddColumn<Guid>(
                name: "muestra_id",
                schema: "assaylab",
                table: "solicitud_analisis",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_solicitud_analisis_muestra_id",
                schema: "assaylab",
                table: "solicitud_analisis",
                column: "muestra_id");

            migrationBuilder.CreateIndex(
                name: "IX_solicitud_analisis_solicitud_id_muestra_id_analisis_id",
                schema: "assaylab",
                table: "solicitud_analisis",
                columns: new[] { "solicitud_id", "muestra_id", "analisis_id" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_solicitud_analisis_muestra_muestra_id",
                schema: "assaylab",
                table: "solicitud_analisis",
                column: "muestra_id",
                principalSchema: "assaylab",
                principalTable: "muestra",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_solicitud_analisis_muestra_muestra_id",
                schema: "assaylab",
                table: "solicitud_analisis");

            migrationBuilder.DropIndex(
                name: "IX_solicitud_analisis_muestra_id",
                schema: "assaylab",
                table: "solicitud_analisis");

            migrationBuilder.DropIndex(
                name: "IX_solicitud_analisis_solicitud_id_muestra_id_analisis_id",
                schema: "assaylab",
                table: "solicitud_analisis");

            migrationBuilder.DropColumn(
                name: "muestra_id",
                schema: "assaylab",
                table: "solicitud_analisis");

            migrationBuilder.CreateIndex(
                name: "IX_solicitud_analisis_solicitud_id_analisis_id",
                schema: "assaylab",
                table: "solicitud_analisis",
                columns: new[] { "solicitud_id", "analisis_id" },
                unique: true);
        }
    }
}
