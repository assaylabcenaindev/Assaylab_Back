using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CorreccionesCierreTecnicoT040 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "enviada_a_informe_en",
                schema: "assaylab",
                table: "orden_trabajo",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "enviada_a_informe_por_id",
                schema: "assaylab",
                table: "orden_trabajo",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "correccion",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    resultado_analisis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    antes_json = table.Column<string>(type: "jsonb", nullable: false),
                    despues_json = table.Column<string>(type: "jsonb", nullable: false),
                    motivo = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    corregido_por_id = table.Column<Guid>(type: "uuid", nullable: false),
                    corregido_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_correccion", x => x.id);
                    table.ForeignKey(
                        name: "FK_correccion_resultado_analisis_resultado_analisis_id",
                        column: x => x.resultado_analisis_id,
                        principalSchema: "assaylab",
                        principalTable: "resultado_analisis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_correccion_usuario_corregido_por_id",
                        column: x => x.corregido_por_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_orden_trabajo_enviada_a_informe_por_id",
                schema: "assaylab",
                table: "orden_trabajo",
                column: "enviada_a_informe_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_correccion_corregido_por_id",
                schema: "assaylab",
                table: "correccion",
                column: "corregido_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_correccion_resultado_analisis_id_corregido_en",
                schema: "assaylab",
                table: "correccion",
                columns: new[] { "resultado_analisis_id", "corregido_en" });

            migrationBuilder.AddForeignKey(
                name: "FK_orden_trabajo_usuario_enviada_a_informe_por_id",
                schema: "assaylab",
                table: "orden_trabajo",
                column: "enviada_a_informe_por_id",
                principalSchema: "assaylab",
                principalTable: "usuario",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_orden_trabajo_usuario_enviada_a_informe_por_id",
                schema: "assaylab",
                table: "orden_trabajo");

            migrationBuilder.DropTable(
                name: "correccion",
                schema: "assaylab");

            migrationBuilder.DropIndex(
                name: "IX_orden_trabajo_enviada_a_informe_por_id",
                schema: "assaylab",
                table: "orden_trabajo");

            migrationBuilder.DropColumn(
                name: "enviada_a_informe_en",
                schema: "assaylab",
                table: "orden_trabajo");

            migrationBuilder.DropColumn(
                name: "enviada_a_informe_por_id",
                schema: "assaylab",
                table: "orden_trabajo");
        }
    }
}
