using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AsignacionExclusivaAnalisisOt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "analista_asignado_en",
                schema: "assaylab",
                table: "ot_analisis",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "analista_asignado_id",
                schema: "assaylab",
                table: "ot_analisis",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ot_analisis_analista_asignado_id",
                schema: "assaylab",
                table: "ot_analisis",
                column: "analista_asignado_id");

            migrationBuilder.AddForeignKey(
                name: "FK_ot_analisis_usuario_analista_asignado_id",
                schema: "assaylab",
                table: "ot_analisis",
                column: "analista_asignado_id",
                principalSchema: "assaylab",
                principalTable: "usuario",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ot_analisis_usuario_analista_asignado_id",
                schema: "assaylab",
                table: "ot_analisis");

            migrationBuilder.DropIndex(
                name: "IX_ot_analisis_analista_asignado_id",
                schema: "assaylab",
                table: "ot_analisis");

            migrationBuilder.DropColumn(
                name: "analista_asignado_en",
                schema: "assaylab",
                table: "ot_analisis");

            migrationBuilder.DropColumn(
                name: "analista_asignado_id",
                schema: "assaylab",
                table: "ot_analisis");
        }
    }
}
