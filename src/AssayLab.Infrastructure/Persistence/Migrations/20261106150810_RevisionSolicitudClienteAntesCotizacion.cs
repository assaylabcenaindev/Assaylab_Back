using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RevisionSolicitudClienteAntesCotizacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "revision_solicitud_cliente",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    solicitud_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cuenta_portal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_revision = table.Column<int>(type: "integer", nullable: false),
                    estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    comentario = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    enviada_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    respondida_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    clave_idempotencia = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_revision_solicitud_cliente", x => x.id);
                    table.ForeignKey(
                        name: "FK_revision_solicitud_cliente_cuenta_portal_cuenta_portal_id",
                        column: x => x.cuenta_portal_id,
                        principalSchema: "assaylab",
                        principalTable: "cuenta_portal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_revision_solicitud_cliente_solicitud_solicitud_id",
                        column: x => x.solicitud_id,
                        principalSchema: "assaylab",
                        principalTable: "solicitud",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_revision_solicitud_cliente_clave_idempotencia",
                schema: "assaylab",
                table: "revision_solicitud_cliente",
                column: "clave_idempotencia",
                unique: true,
                filter: "clave_idempotencia IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_revision_solicitud_cliente_cuenta_portal_id",
                schema: "assaylab",
                table: "revision_solicitud_cliente",
                column: "cuenta_portal_id");

            migrationBuilder.CreateIndex(
                name: "IX_revision_solicitud_cliente_solicitud_id_numero_revision",
                schema: "assaylab",
                table: "revision_solicitud_cliente",
                columns: new[] { "solicitud_id", "numero_revision" },
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO assaylab.plantilla_correo
                    (id, tipo, numero_version, asunto, cuerpo_texto, activa, created_at, updated_at)
                VALUES
                    ('10000000-0000-7000-8000-000000000009', 'RevisionSolicitud', 1,
                     'Revisa tu solicitud de análisis {{numeroOrden}}',
                     'Hola {{clienteNombre}}. La revisión R{{version}} de la solicitud {{numeroOrden}} está disponible. Revísala y apruébala, solicita correcciones o recházala desde {{portalUrl}}. Manual: {{manualUrl}}.',
                     true, '2026-11-06T00:00:00Z', '2026-11-06T00:00:00Z')
                ON CONFLICT DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM assaylab.plantilla_correo
                WHERE id = '10000000-0000-7000-8000-000000000009';
                """);

            migrationBuilder.DropTable(
                name: "revision_solicitud_cliente",
                schema: "assaylab");
        }
    }
}
