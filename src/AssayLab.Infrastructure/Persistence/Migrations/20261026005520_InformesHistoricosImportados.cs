using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InformesHistoricosImportados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "identificacion_simulada",
                schema: "assaylab",
                table: "cliente",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "informe_historico",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_original = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    fecha_emision_original = table.Column<DateOnly>(type: "date", nullable: false),
                    muestra = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    pdf_original = table.Column<byte[]>(type: "bytea", nullable: false),
                    pdf_sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    importado_por_id = table.Column<Guid>(type: "uuid", nullable: false),
                    datos_transcritos_json = table.Column<string>(type: "jsonb", nullable: false),
                    datos_verificados = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_informe_historico", x => x.id);
                    table.ForeignKey(
                        name: "FK_informe_historico_cliente_cliente_id",
                        column: x => x.cliente_id,
                        principalSchema: "assaylab",
                        principalTable: "cliente",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_informe_historico_usuario_importado_por_id",
                        column: x => x.importado_por_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "revision_informe_historico",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    informe_historico_id = table.Column<Guid>(type: "uuid", nullable: false),
                    modificado_por_id = table.Column<Guid>(type: "uuid", nullable: false),
                    datos_antes_json = table.Column<string>(type: "jsonb", nullable: false),
                    datos_despues_json = table.Column<string>(type: "jsonb", nullable: false),
                    motivo = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_revision_informe_historico", x => x.id);
                    table.ForeignKey(
                        name: "FK_revision_informe_historico_informe_historico_informe_histor~",
                        column: x => x.informe_historico_id,
                        principalSchema: "assaylab",
                        principalTable: "informe_historico",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_revision_informe_historico_usuario_modificado_por_id",
                        column: x => x.modificado_por_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_informe_historico_cliente_id_fecha_emision_original",
                schema: "assaylab",
                table: "informe_historico",
                columns: new[] { "cliente_id", "fecha_emision_original" });

            migrationBuilder.CreateIndex(
                name: "IX_informe_historico_importado_por_id",
                schema: "assaylab",
                table: "informe_historico",
                column: "importado_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_informe_historico_pdf_sha256",
                schema: "assaylab",
                table: "informe_historico",
                column: "pdf_sha256",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_revision_informe_historico_informe_historico_id_created_at",
                schema: "assaylab",
                table: "revision_informe_historico",
                columns: new[] { "informe_historico_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_revision_informe_historico_modificado_por_id",
                schema: "assaylab",
                table: "revision_informe_historico",
                column: "modificado_por_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "revision_informe_historico",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "informe_historico",
                schema: "assaylab");

            migrationBuilder.DropColumn(
                name: "identificacion_simulada",
                schema: "assaylab",
                table: "cliente");
        }
    }
}
