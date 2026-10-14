using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SolicitudFormatoS09T012 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "entregado_por",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "facturacion_celular",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "facturacion_direccion",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "facturacion_email",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "facturacion_identificacion",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(13)",
                maxLength: 13,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "facturacion_razon_social",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "facturacion_telefono",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "fecha_envio",
                schema: "assaylab",
                table: "solicitud",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "fecha_recepcion",
                schema: "assaylab",
                table: "solicitud",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "forma_entrega_informe",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "informe_destinatario",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "informe_direccion",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "informe_email",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "informe_identificacion",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(13)",
                maxLength: 13,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "informe_razon_social",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "informe_telefono",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "numero_oferta_servicios",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "recibido_por",
                schema: "assaylab",
                table: "solicitud",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "aplica_informacion_sanitaria_nutricional",
                schema: "assaylab",
                table: "muestra",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "aplica_superficie",
                schema: "assaylab",
                table: "muestra",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "aplica_validacion_desinfectante",
                schema: "assaylab",
                table: "muestra",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "conservacion",
                schema: "assaylab",
                table: "muestra",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "descripcion_superficie",
                schema: "assaylab",
                table: "muestra",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "diluciones",
                schema: "assaylab",
                table: "muestra",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "dimension_area_muestreada",
                schema: "assaylab",
                table: "muestra",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "fecha_elaboracion",
                schema: "assaylab",
                table: "muestra",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "fecha_vencimiento",
                schema: "assaylab",
                table: "muestra",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lote",
                schema: "assaylab",
                table: "muestra",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "marca",
                schema: "assaylab",
                table: "muestra",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tamano_porcion",
                schema: "assaylab",
                table: "muestra",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tamanos_presentacion",
                schema: "assaylab",
                table: "muestra",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tiempo_vida_util",
                schema: "assaylab",
                table: "muestra",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tiempos_accion",
                schema: "assaylab",
                table: "muestra",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tipo_empaque",
                schema: "assaylab",
                table: "muestra",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tipo_superficie",
                schema: "assaylab",
                table: "muestra",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "celular",
                schema: "assaylab",
                table: "cliente",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE assaylab.solicitud AS s
                SET facturacion_razon_social = c.razon_social,
                    facturacion_direccion = c.direccion,
                    facturacion_identificacion = c.identificacion,
                    facturacion_telefono = c.telefono,
                    facturacion_celular = c.celular,
                    facturacion_email = c.email
                FROM assaylab.cliente AS c
                WHERE s.cliente_id = c.id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "entregado_por",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "facturacion_celular",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "facturacion_direccion",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "facturacion_email",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "facturacion_identificacion",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "facturacion_razon_social",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "facturacion_telefono",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "fecha_envio",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "fecha_recepcion",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "forma_entrega_informe",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "informe_destinatario",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "informe_direccion",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "informe_email",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "informe_identificacion",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "informe_razon_social",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "informe_telefono",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "numero_oferta_servicios",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "recibido_por",
                schema: "assaylab",
                table: "solicitud");

            migrationBuilder.DropColumn(
                name: "aplica_informacion_sanitaria_nutricional",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "aplica_superficie",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "aplica_validacion_desinfectante",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "conservacion",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "descripcion_superficie",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "diluciones",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "dimension_area_muestreada",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "fecha_elaboracion",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "fecha_vencimiento",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "lote",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "marca",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "tamano_porcion",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "tamanos_presentacion",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "tiempo_vida_util",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "tiempos_accion",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "tipo_empaque",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "tipo_superficie",
                schema: "assaylab",
                table: "muestra");

            migrationBuilder.DropColumn(
                name: "celular",
                schema: "assaylab",
                table: "cliente");
        }
    }
}
