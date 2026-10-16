using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PortalClienteT021 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cuenta_portal",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    activada_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cuenta_portal", x => x.id);
                    table.ForeignKey(
                        name: "FK_cuenta_portal_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cuenta_portal_cliente",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cuenta_portal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cuenta_portal_cliente", x => x.id);
                    table.ForeignKey(
                        name: "FK_cuenta_portal_cliente_cliente_cliente_id",
                        column: x => x.cliente_id,
                        principalSchema: "assaylab",
                        principalTable: "cliente",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cuenta_portal_cliente_cuenta_portal_cuenta_portal_id",
                        column: x => x.cuenta_portal_id,
                        principalSchema: "assaylab",
                        principalTable: "cuenta_portal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "respuesta_cotizacion_cliente",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cuenta_portal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cotizacion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    decision = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    comentario = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    clave_idempotencia = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    respondida_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_respuesta_cotizacion_cliente", x => x.id);
                    table.ForeignKey(
                        name: "FK_respuesta_cotizacion_cliente_cotizacion_cotizacion_id",
                        column: x => x.cotizacion_id,
                        principalSchema: "assaylab",
                        principalTable: "cotizacion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_respuesta_cotizacion_cliente_cuenta_portal_cuenta_portal_id",
                        column: x => x.cuenta_portal_id,
                        principalSchema: "assaylab",
                        principalTable: "cuenta_portal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "token_activacion_portal",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cuenta_portal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    expira_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    consumido_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_token_activacion_portal", x => x.id);
                    table.ForeignKey(
                        name: "FK_token_activacion_portal_cuenta_portal_cuenta_portal_id",
                        column: x => x.cuenta_portal_id,
                        principalSchema: "assaylab",
                        principalTable: "cuenta_portal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cuenta_portal_usuario_id",
                schema: "assaylab",
                table: "cuenta_portal",
                column: "usuario_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cuenta_portal_cliente_cliente_id",
                schema: "assaylab",
                table: "cuenta_portal_cliente",
                column: "cliente_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cuenta_portal_cliente_cuenta_portal_id_cliente_id",
                schema: "assaylab",
                table: "cuenta_portal_cliente",
                columns: new[] { "cuenta_portal_id", "cliente_id" },
                unique: true);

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

            migrationBuilder.CreateIndex(
                name: "IX_respuesta_cotizacion_cliente_cuenta_portal_id",
                schema: "assaylab",
                table: "respuesta_cotizacion_cliente",
                column: "cuenta_portal_id");

            migrationBuilder.CreateIndex(
                name: "IX_token_activacion_portal_cuenta_portal_id_expira_en",
                schema: "assaylab",
                table: "token_activacion_portal",
                columns: new[] { "cuenta_portal_id", "expira_en" });

            migrationBuilder.CreateIndex(
                name: "IX_token_activacion_portal_hash",
                schema: "assaylab",
                table: "token_activacion_portal",
                column: "hash",
                unique: true);

            migrationBuilder.Sql("""
                UPDATE assaylab.plantilla_correo
                SET cuerpo_texto = 'PROTOTIPO — NO VÁLIDO PARA EMISIÓN. Active su cuenta mediante este enlace de un solo uso: {{enlace}}. Consulte el manual del cliente: {{manualUrl}}. Después podrá revisar sus procesos en: {{portalUrl}}.'
                WHERE tipo = 'Activacion' AND activa = true;

                UPDATE assaylab.plantilla_correo
                SET cuerpo_texto = 'PROTOTIPO — NO VÁLIDO PARA EMISIÓN. Tiene una cotización disponible en su portal: {{portalUrl}}. Manual del cliente: {{manualUrl}}.'
                WHERE tipo = 'Cotizacion' AND activa = true;

                UPDATE assaylab.plantilla_correo
                SET cuerpo_texto = 'PROTOTIPO — NO VÁLIDO PARA EMISIÓN. Tiene una nueva versión de cotización disponible en su portal: {{portalUrl}}. Manual del cliente: {{manualUrl}}.'
                WHERE tipo = 'Recotizacion' AND activa = true;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE assaylab.plantilla_correo
                SET cuerpo_texto = 'PROTOTIPO — NO VÁLIDO PARA EMISIÓN. Abra el enlace de activación de un solo uso: {{enlace}}'
                WHERE tipo = 'Activacion' AND activa = true;

                UPDATE assaylab.plantilla_correo
                SET cuerpo_texto = 'PROTOTIPO — NO VÁLIDO PARA EMISIÓN. Tiene una cotización disponible.'
                WHERE tipo = 'Cotizacion' AND activa = true;

                UPDATE assaylab.plantilla_correo
                SET cuerpo_texto = 'PROTOTIPO — NO VÁLIDO PARA EMISIÓN. Tiene una nueva versión de cotización disponible.'
                WHERE tipo = 'Recotizacion' AND activa = true;
                """);

            migrationBuilder.DropTable(
                name: "cuenta_portal_cliente",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "respuesta_cotizacion_cliente",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "token_activacion_portal",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "cuenta_portal",
                schema: "assaylab");
        }
    }
}
