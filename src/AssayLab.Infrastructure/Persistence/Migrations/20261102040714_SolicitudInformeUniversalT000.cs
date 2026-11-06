using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SolicitudInformeUniversalT000 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "apariencia",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "aspecto",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "color",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "condiciones_recepcion",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "contenido_declarado",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "contenido_encontrado",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "descripcion",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "estado_organoleptico",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "fecha_hora_toma",
                schema: "assaylab",
                table: "muestra",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "fecha_recepcion",
                schema: "assaylab",
                table: "muestra",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lugar_toma",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "muestra_tomada_por",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "olor",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "periodo_ensayo_fin",
                schema: "assaylab",
                table: "muestra",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "periodo_ensayo_inicio",
                schema: "assaylab",
                table: "muestra",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "sabor",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "temperatura_recepcion",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "textura",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tipo_envase",
                schema: "assaylab",
                table: "muestra",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "apariencia",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "aspecto",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "color",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "condiciones_recepcion",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "contenido_declarado",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "contenido_encontrado",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "descripcion",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "estado_organoleptico",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "fecha_hora_toma",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "fecha_recepcion",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "lugar_toma",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "muestra_tomada_por",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "olor",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "periodo_ensayo_fin",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "periodo_ensayo_inicio",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "sabor",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "temperatura_recepcion",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "textura",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "tipo_envase",
                schema: "assaylab",
                table: "muestra");
        }
    }
}
