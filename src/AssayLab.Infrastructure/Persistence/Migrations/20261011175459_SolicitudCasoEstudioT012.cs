using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SolicitudCasoEstudioT012 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "caso_estudio_id",
                schema: "assaylab",
                table: "solicitud",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_solicitud_caso_estudio_id",
                schema: "assaylab",
                table: "solicitud",
                column: "caso_estudio_id");

            migrationBuilder.AddForeignKey(
                name: "FK_solicitud_casos_estudio_caso_estudio_id",
                schema: "assaylab",
                table: "solicitud",
                column: "caso_estudio_id",
                principalSchema: "assaylab",
                principalTable: "casos_estudio",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_solicitud_casos_estudio_caso_estudio_id",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropIndex(
                name: "IX_solicitud_caso_estudio_id",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "caso_estudio_id",
                schema: "assaylab",
                table: "solicitud");
        }
    }
}
