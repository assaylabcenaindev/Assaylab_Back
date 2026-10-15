using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CorreoOutboxT022 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "plantilla_correo",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    numero_version = table.Column<int>(type: "integer", nullable: false),
                    asunto = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    cuerpo_texto = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: false),
                    activa = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plantilla_correo", x => x.id);
                });

            migrationBuilder.Sql("""
                INSERT INTO assaylab.plantilla_correo
                    (id, tipo, numero_version, asunto, cuerpo_texto, activa, created_at, updated_at)
                VALUES
                    ('10000000-0000-7000-8000-000000000001', 'Activacion', 1,
                     'Activación de acceso a AssayLab — PROTOTIPO',
                     'PROTOTIPO — NO VÁLIDO PARA EMISIÓN. Abra el enlace de activación de un solo uso: {{enlace}}',
                     true, '2026-10-15T00:00:00Z', '2026-10-15T00:00:00Z'),
                    ('10000000-0000-7000-8000-000000000002', 'Cotizacion', 1,
                     'Cotización AssayLab — PROTOTIPO',
                     'PROTOTIPO — NO VÁLIDO PARA EMISIÓN. Tiene una cotización disponible.',
                     true, '2026-10-15T00:00:00Z', '2026-10-15T00:00:00Z'),
                    ('10000000-0000-7000-8000-000000000003', 'Recotizacion', 1,
                     'Nueva versión de cotización AssayLab — PROTOTIPO',
                     'PROTOTIPO — NO VÁLIDO PARA EMISIÓN. Tiene una nueva versión de cotización disponible.',
                     true, '2026-10-15T00:00:00Z', '2026-10-15T00:00:00Z'),
                    ('10000000-0000-7000-8000-000000000004', 'VistaPrevia', 1,
                     'Vista previa AssayLab — PROTOTIPO',
                     'PROTOTIPO — NO VÁLIDO PARA EMISIÓN. Tiene una vista previa disponible.',
                     true, '2026-10-15T00:00:00Z', '2026-10-15T00:00:00Z'),
                    ('10000000-0000-7000-8000-000000000005', 'InformeFinal', 1,
                     'Informe final AssayLab — PROTOTIPO',
                     'PROTOTIPO — NO VÁLIDO PARA EMISIÓN. Tiene un informe final disponible.',
                     true, '2026-10-15T00:00:00Z', '2026-10-15T00:00:00Z'),
                    ('10000000-0000-7000-8000-000000000006', 'RecuperacionClave', 1,
                     'Recuperación de acceso a AssayLab',
                     'Se solicitó restablecer la clave de acceso. Abra este enlace local de un solo uso: {{enlace}}. Si no realizó la solicitud, ignore este correo.',
                     true, '2026-10-15T00:00:00Z', '2026-10-15T00:00:00Z');
                """);

            migrationBuilder.CreateTable(
                name: "correo_salida",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    plantilla_correo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    destinatario = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    contenido_protegido = table.Column<string>(type: "text", nullable: false),
                    clave_idempotencia = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    intentos = table.Column<int>(type: "integer", nullable: false),
                    maximo_intentos = table.Column<int>(type: "integer", nullable: false),
                    proximo_intento_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    bloqueado_hasta = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    id_bloqueo = table.Column<Guid>(type: "uuid", nullable: true),
                    id_proveedor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ultimo_error = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    enviado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_correo_salida", x => x.id);
                    table.ForeignKey(
                        name: "FK_correo_salida_plantilla_correo_plantilla_correo_id",
                        column: x => x.plantilla_correo_id,
                        principalSchema: "assaylab",
                        principalTable: "plantilla_correo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "notificacion_correo_fallido",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    correo_salida_id = table.Column<Guid>(type: "uuid", nullable: false),
                    titulo = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    leida = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notificacion_correo_fallido", x => x.id);
                    table.ForeignKey(
                        name: "FK_notificacion_correo_fallido_correo_salida_correo_salida_id",
                        column: x => x.correo_salida_id,
                        principalSchema: "assaylab",
                        principalTable: "correo_salida",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_correo_salida_clave_idempotencia",
                schema: "assaylab",
                table: "correo_salida",
                column: "clave_idempotencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_correo_salida_estado_proximo_intento_en_bloqueado_hasta",
                schema: "assaylab",
                table: "correo_salida",
                columns: new[] { "estado", "proximo_intento_en", "bloqueado_hasta" });

            migrationBuilder.CreateIndex(
                name: "IX_correo_salida_plantilla_correo_id",
                schema: "assaylab",
                table: "correo_salida",
                column: "plantilla_correo_id");

            migrationBuilder.CreateIndex(
                name: "IX_notificacion_correo_fallido_correo_salida_id",
                schema: "assaylab",
                table: "notificacion_correo_fallido",
                column: "correo_salida_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_plantilla_correo_tipo",
                schema: "assaylab",
                table: "plantilla_correo",
                column: "tipo",
                unique: true,
                filter: "activa = true");

            migrationBuilder.CreateIndex(
                name: "IX_plantilla_correo_tipo_numero_version",
                schema: "assaylab",
                table: "plantilla_correo",
                columns: new[] { "tipo", "numero_version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "notificacion_correo_fallido",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "correo_salida",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "plantilla_correo",
                schema: "assaylab");
        }
    }
}
