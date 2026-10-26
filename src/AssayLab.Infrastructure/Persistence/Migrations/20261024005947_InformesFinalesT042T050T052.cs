using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InformesFinalesT042T050T052 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "firma_usuario",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre_archivo = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    tipo_contenido = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ruta_relativa = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    tamano_bytes = table.Column<long>(type: "bigint", nullable: false),
                    activa = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_firma_usuario", x => x.id);
                    table.ForeignKey(
                        name: "FK_firma_usuario_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "informe_resultados",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    orden_trabajo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plantilla_documento_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_version = table.Column<int>(type: "integer", nullable: false),
                    estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    datos_snapshot_json = table.Column<string>(type: "jsonb", nullable: false),
                    creado_por_id = table.Column<Guid>(type: "uuid", nullable: false),
                    vista_previa_documento_id = table.Column<Guid>(type: "uuid", nullable: true),
                    firma_usuario_id = table.Column<Guid>(type: "uuid", nullable: true),
                    autorizado_por_id = table.Column<Guid>(type: "uuid", nullable: true),
                    autorizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    documento_final_id = table.Column<Guid>(type: "uuid", nullable: true),
                    clave_idempotencia_emision = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    qr_token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    emitido_por_id = table.Column<Guid>(type: "uuid", nullable: true),
                    emitido_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    anulado_por_id = table.Column<Guid>(type: "uuid", nullable: true),
                    anulado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    motivo_anulacion = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_informe_resultados", x => x.id);
                    table.ForeignKey(
                        name: "FK_informe_resultados_archivo_documento_documento_final_id",
                        column: x => x.documento_final_id,
                        principalSchema: "assaylab",
                        principalTable: "archivo_documento",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_informe_resultados_archivo_documento_vista_previa_documento~",
                        column: x => x.vista_previa_documento_id,
                        principalSchema: "assaylab",
                        principalTable: "archivo_documento",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_informe_resultados_firma_usuario_firma_usuario_id",
                        column: x => x.firma_usuario_id,
                        principalSchema: "assaylab",
                        principalTable: "firma_usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_informe_resultados_orden_trabajo_orden_trabajo_id",
                        column: x => x.orden_trabajo_id,
                        principalSchema: "assaylab",
                        principalTable: "orden_trabajo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_informe_resultados_plantilla_documento_plantilla_documento_~",
                        column: x => x.plantilla_documento_id,
                        principalSchema: "assaylab",
                        principalTable: "plantilla_documento",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_informe_resultados_usuario_anulado_por_id",
                        column: x => x.anulado_por_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_informe_resultados_usuario_autorizado_por_id",
                        column: x => x.autorizado_por_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_informe_resultados_usuario_creado_por_id",
                        column: x => x.creado_por_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_informe_resultados_usuario_emitido_por_id",
                        column: x => x.emitido_por_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "revision_informe",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    informe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    estado_anterior = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    estado_nuevo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    datos_snapshot_json = table.Column<string>(type: "jsonb", nullable: false),
                    creado_por_id = table.Column<Guid>(type: "uuid", nullable: false),
                    motivo = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_revision_informe", x => x.id);
                    table.ForeignKey(
                        name: "FK_revision_informe_informe_resultados_informe_id",
                        column: x => x.informe_id,
                        principalSchema: "assaylab",
                        principalTable: "informe_resultados",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_revision_informe_usuario_creado_por_id",
                        column: x => x.creado_por_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_firma_usuario_ruta_relativa",
                schema: "assaylab",
                table: "firma_usuario",
                column: "ruta_relativa",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_firma_usuario_sha256",
                schema: "assaylab",
                table: "firma_usuario",
                column: "sha256");

            migrationBuilder.CreateIndex(
                name: "IX_firma_usuario_usuario_id",
                schema: "assaylab",
                table: "firma_usuario",
                column: "usuario_id",
                unique: true,
                filter: "activa = true");

            migrationBuilder.CreateIndex(
                name: "IX_informe_resultados_anulado_por_id",
                schema: "assaylab",
                table: "informe_resultados",
                column: "anulado_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_informe_resultados_autorizado_por_id",
                schema: "assaylab",
                table: "informe_resultados",
                column: "autorizado_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_informe_resultados_clave_idempotencia_emision",
                schema: "assaylab",
                table: "informe_resultados",
                column: "clave_idempotencia_emision",
                unique: true,
                filter: "clave_idempotencia_emision IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_informe_resultados_creado_por_id",
                schema: "assaylab",
                table: "informe_resultados",
                column: "creado_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_informe_resultados_documento_final_id",
                schema: "assaylab",
                table: "informe_resultados",
                column: "documento_final_id",
                unique: true,
                filter: "documento_final_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_informe_resultados_emitido_por_id",
                schema: "assaylab",
                table: "informe_resultados",
                column: "emitido_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_informe_resultados_firma_usuario_id",
                schema: "assaylab",
                table: "informe_resultados",
                column: "firma_usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_informe_resultados_orden_trabajo_id_numero_version",
                schema: "assaylab",
                table: "informe_resultados",
                columns: new[] { "orden_trabajo_id", "numero_version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_informe_resultados_plantilla_documento_id",
                schema: "assaylab",
                table: "informe_resultados",
                column: "plantilla_documento_id");

            migrationBuilder.CreateIndex(
                name: "IX_informe_resultados_qr_token_hash",
                schema: "assaylab",
                table: "informe_resultados",
                column: "qr_token_hash",
                unique: true,
                filter: "qr_token_hash IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_informe_resultados_vista_previa_documento_id",
                schema: "assaylab",
                table: "informe_resultados",
                column: "vista_previa_documento_id",
                unique: true,
                filter: "vista_previa_documento_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_revision_informe_creado_por_id",
                schema: "assaylab",
                table: "revision_informe",
                column: "creado_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_revision_informe_informe_id_created_at",
                schema: "assaylab",
                table: "revision_informe",
                columns: new[] { "informe_id", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "revision_informe",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "informe_resultados",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "firma_usuario",
                schema: "assaylab");
        }
    }
}
