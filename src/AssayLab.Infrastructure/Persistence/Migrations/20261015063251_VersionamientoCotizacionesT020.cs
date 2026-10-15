using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class VersionamientoCotizacionesT020 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "clave_idempotencia_nueva_version",
                schema: "assaylab",
                table: "cotizacion",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "cotizacion_origen_id",
                schema: "assaylab",
                table: "cotizacion",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "motivo_version",
                schema: "assaylab",
                table: "cotizacion",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_cotizacion_cotizacion_origen_id_clave_idempotencia_nueva_ve~",
                schema: "assaylab",
                table: "cotizacion",
                columns: new[] { "cotizacion_origen_id", "clave_idempotencia_nueva_version" },
                unique: true,
                filter: "cotizacion_origen_id IS NOT NULL AND clave_idempotencia_nueva_version IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_cotizacion_solicitud_borrador_vigente",
                schema: "assaylab",
                table: "cotizacion",
                column: "solicitud_id",
                unique: true,
                filter: "estado = 'Borrador'");

            migrationBuilder.CreateIndex(
                name: "IX_cotizacion_solicitud_emitida_vigente",
                schema: "assaylab",
                table: "cotizacion",
                column: "solicitud_id",
                unique: true,
                filter: "estado = 'Emitida'");

            migrationBuilder.AddForeignKey(
                name: "FK_cotizacion_cotizacion_cotizacion_origen_id",
                schema: "assaylab",
                table: "cotizacion",
                column: "cotizacion_origen_id",
                principalSchema: "assaylab",
                principalTable: "cotizacion",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_cotizacion_cotizacion_cotizacion_origen_id",
                schema: "assaylab",
                table: "cotizacion");

            migrationBuilder.DropIndex(
                name: "IX_cotizacion_cotizacion_origen_id_clave_idempotencia_nueva_ve~",
                schema: "assaylab",
                table: "cotizacion");

            migrationBuilder.DropIndex(
                name: "IX_cotizacion_solicitud_borrador_vigente",
                schema: "assaylab",
                table: "cotizacion");

            migrationBuilder.DropIndex(
                name: "IX_cotizacion_solicitud_emitida_vigente",
                schema: "assaylab",
                table: "cotizacion");

            migrationBuilder.DropColumn(
                name: "clave_idempotencia_nueva_version",
                schema: "assaylab",
                table: "cotizacion");

            migrationBuilder.DropColumn(
                name: "cotizacion_origen_id",
                schema: "assaylab",
                table: "cotizacion");

            migrationBuilder.DropColumn(
                name: "motivo_version",
                schema: "assaylab",
                table: "cotizacion");
        }
    }
}
