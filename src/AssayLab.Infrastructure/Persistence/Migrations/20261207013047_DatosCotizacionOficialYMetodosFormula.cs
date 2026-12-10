using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DatosCotizacionOficialYMetodosFormula : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "limite_cuantificacion",
                schema: "assaylab",
                table: "formula_version",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "metodo_norma",
                schema: "assaylab",
                table: "formula_version",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "solo_cotizacion",
                schema: "assaylab",
                table: "formula_version",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "metodo_norma",
                schema: "assaylab",
                table: "cotizacion_linea",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "formula_version_id",
                schema: "assaylab",
                table: "cotizacion_linea",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "grupo",
                schema: "assaylab",
                table: "cotizacion_linea",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "limite_cuantificacion",
                schema: "assaylab",
                table: "cotizacion_linea",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "orden",
                schema: "assaylab",
                table: "cotizacion_linea",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "solo_cotizacion",
                schema: "assaylab",
                table: "cotizacion_linea",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "datos_documento_json",
                schema: "assaylab",
                table: "cotizacion",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "datos_modificados_en",
                schema: "assaylab",
                table: "cotizacion",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "numero_documento",
                schema: "assaylab",
                table: "cotizacion",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_cotizacion_linea_formula_version_id",
                schema: "assaylab",
                table: "cotizacion_linea",
                column: "formula_version_id");

            migrationBuilder.AddForeignKey(
                name: "FK_cotizacion_linea_formula_version_formula_version_id",
                schema: "assaylab",
                table: "cotizacion_linea",
                column: "formula_version_id",
                principalSchema: "assaylab",
                principalTable: "formula_version",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_cotizacion_linea_formula_version_formula_version_id",
                schema: "assaylab",
                table: "cotizacion_linea");

            migrationBuilder.DropIndex(
                name: "IX_cotizacion_linea_formula_version_id",
                schema: "assaylab",
                table: "cotizacion_linea");

            migrationBuilder.DropColumn(
                name: "limite_cuantificacion",
                schema: "assaylab",
                table: "formula_version");

            migrationBuilder.DropColumn(
                name: "metodo_norma",
                schema: "assaylab",
                table: "formula_version");

            migrationBuilder.DropColumn(
                name: "solo_cotizacion",
                schema: "assaylab",
                table: "formula_version");

            migrationBuilder.DropColumn(
                name: "formula_version_id",
                schema: "assaylab",
                table: "cotizacion_linea");

            migrationBuilder.DropColumn(
                name: "grupo",
                schema: "assaylab",
                table: "cotizacion_linea");

            migrationBuilder.DropColumn(
                name: "limite_cuantificacion",
                schema: "assaylab",
                table: "cotizacion_linea");

            migrationBuilder.DropColumn(
                name: "orden",
                schema: "assaylab",
                table: "cotizacion_linea");

            migrationBuilder.DropColumn(
                name: "solo_cotizacion",
                schema: "assaylab",
                table: "cotizacion_linea");

            migrationBuilder.DropColumn(
                name: "datos_documento_json",
                schema: "assaylab",
                table: "cotizacion");

            migrationBuilder.DropColumn(
                name: "datos_modificados_en",
                schema: "assaylab",
                table: "cotizacion");

            migrationBuilder.DropColumn(
                name: "numero_documento",
                schema: "assaylab",
                table: "cotizacion");

            migrationBuilder.AlterColumn<string>(
                name: "metodo_norma",
                schema: "assaylab",
                table: "cotizacion_linea",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);
        }
    }
}
