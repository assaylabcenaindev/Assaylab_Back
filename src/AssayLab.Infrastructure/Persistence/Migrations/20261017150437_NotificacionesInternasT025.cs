using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NotificacionesInternasT025 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "notificacion",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    evento = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    titulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    mensaje = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    entidad_tipo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    entidad_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notificacion", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "notificacion_destinatario",
                schema: "assaylab",
                columns: table => new
                {
                    notificacion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    leida_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notificacion_destinatario", x => new { x.notificacion_id, x.usuario_id });
                    table.ForeignKey(
                        name: "FK_notificacion_destinatario_notificacion_notificacion_id",
                        column: x => x.notificacion_id,
                        principalSchema: "assaylab",
                        principalTable: "notificacion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_notificacion_destinatario_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_notificacion_evento_entidad_tipo_entidad_id",
                schema: "assaylab",
                table: "notificacion",
                columns: new[] { "evento", "entidad_tipo", "entidad_id" });

            migrationBuilder.CreateIndex(
                name: "IX_notificacion_destinatario_usuario_id_leida_en",
                schema: "assaylab",
                table: "notificacion_destinatario",
                columns: new[] { "usuario_id", "leida_en" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "notificacion_destinatario",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "notificacion",
                schema: "assaylab");
        }
    }
}
