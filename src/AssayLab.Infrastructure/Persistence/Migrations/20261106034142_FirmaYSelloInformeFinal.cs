using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FirmaYSelloInformeFinal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "sello_usuario_id",
                schema: "assaylab",
                table: "informe_resultados",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "sello_usuario",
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
                    table.PrimaryKey("PK_sello_usuario", x => x.id);
                    table.ForeignKey(
                        name: "FK_sello_usuario_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_informe_resultados_sello_usuario_id",
                schema: "assaylab",
                table: "informe_resultados",
                column: "sello_usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_sello_usuario_ruta_relativa",
                schema: "assaylab",
                table: "sello_usuario",
                column: "ruta_relativa",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sello_usuario_sha256",
                schema: "assaylab",
                table: "sello_usuario",
                column: "sha256");

            migrationBuilder.CreateIndex(
                name: "IX_sello_usuario_usuario_id",
                schema: "assaylab",
                table: "sello_usuario",
                column: "usuario_id",
                unique: true,
                filter: "activa = true");

            migrationBuilder.AddForeignKey(
                name: "FK_informe_resultados_sello_usuario_sello_usuario_id",
                schema: "assaylab",
                table: "informe_resultados",
                column: "sello_usuario_id",
                principalSchema: "assaylab",
                principalTable: "sello_usuario",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_informe_resultados_sello_usuario_sello_usuario_id",
                schema: "assaylab",
                table: "informe_resultados");

            migrationBuilder.DropTable(
                name: "sello_usuario",
                schema: "assaylab");

            migrationBuilder.DropIndex(
                name: "IX_informe_resultados_sello_usuario_id",
                schema: "assaylab",
                table: "informe_resultados");

            migrationBuilder.DropColumn(
                name: "sello_usuario_id",
                schema: "assaylab",
                table: "informe_resultados");
        }
    }
}
