using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SolicitudDocumentalYCorreccionRespuestaHistorica : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_archivo_documento_entidad_tipo_entidad_id_categoria",
                schema: "assaylab",
                table: "archivo_documento");

            migrationBuilder.AddColumn<DateTime>(
                name: "anulada_en",
                schema: "assaylab",
                table: "respuesta_cotizacion_cliente",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "motivo_anulacion",
                schema: "assaylab",
                table: "respuesta_cotizacion_cliente",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "revision_documento",
                schema: "assaylab",
                table: "archivo_documento",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_archivo_documento_entidad_tipo_entidad_id_categoria_revisio~",
                schema: "assaylab",
                table: "archivo_documento",
                columns: new[] { "entidad_tipo", "entidad_id", "categoria", "revision_documento" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_archivo_documento_entidad_tipo_entidad_id_categoria_revisio~",
                schema: "assaylab",
                table: "archivo_documento");

            migrationBuilder.DropColumn(
                name: "anulada_en",
                schema: "assaylab",
                table: "respuesta_cotizacion_cliente");

            migrationBuilder.DropColumn(
                name: "motivo_anulacion",
                schema: "assaylab",
                table: "respuesta_cotizacion_cliente");

            migrationBuilder.DropColumn(
                name: "revision_documento",
                schema: "assaylab",
                table: "archivo_documento");

            migrationBuilder.CreateIndex(
                name: "IX_archivo_documento_entidad_tipo_entidad_id_categoria",
                schema: "assaylab",
                table: "archivo_documento",
                columns: new[] { "entidad_tipo", "entidad_id", "categoria" },
                unique: true);
        }
    }
}
