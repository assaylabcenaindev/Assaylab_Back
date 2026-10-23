using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DocumentosReferenciaPrivadosT000 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "plantilla_documento_id",
                schema: "assaylab",
                table: "archivo_documento",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateTable(
                name: "documento_referencia",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    archivo_id = table.Column<Guid>(type: "uuid", nullable: true),
                    creado_por = table.Column<Guid>(type: "uuid", nullable: false),
                    titulo = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    tipo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    observaciones = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    orden_trabajo_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_documento_referencia", x => x.id);
                    table.ForeignKey(
                        name: "FK_documento_referencia_archivo_documento_archivo_id",
                        column: x => x.archivo_id,
                        principalSchema: "assaylab",
                        principalTable: "archivo_documento",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_documento_referencia_orden_trabajo_orden_trabajo_id",
                        column: x => x.orden_trabajo_id,
                        principalSchema: "assaylab",
                        principalTable: "orden_trabajo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_documento_referencia_usuario_creado_por",
                        column: x => x.creado_por,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_documento_referencia_archivo_id",
                schema: "assaylab",
                table: "documento_referencia",
                column: "archivo_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_documento_referencia_creado_por",
                schema: "assaylab",
                table: "documento_referencia",
                column: "creado_por");

            migrationBuilder.CreateIndex(
                name: "IX_documento_referencia_orden_trabajo_id",
                schema: "assaylab",
                table: "documento_referencia",
                column: "orden_trabajo_id");

            migrationBuilder.CreateIndex(
                name: "IX_documento_referencia_tipo_created_at",
                schema: "assaylab",
                table: "documento_referencia",
                columns: new[] { "tipo", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "documento_referencia",
                schema: "assaylab");

            migrationBuilder.AlterColumn<Guid>(
                name: "plantilla_documento_id",
                schema: "assaylab",
                table: "archivo_documento",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
