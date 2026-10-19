using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BandejasAnalistaT031 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ot_asignacion",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    orden_trabajo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ot_asignacion", x => x.id);
                    table.ForeignKey(
                        name: "FK_ot_asignacion_orden_trabajo_orden_trabajo_id",
                        column: x => x.orden_trabajo_id,
                        principalSchema: "assaylab",
                        principalTable: "orden_trabajo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ot_asignacion_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ot_asignacion_orden_trabajo_id_usuario_id",
                schema: "assaylab",
                table: "ot_asignacion",
                columns: new[] { "orden_trabajo_id", "usuario_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ot_asignacion_usuario_id",
                schema: "assaylab",
                table: "ot_asignacion",
                column: "usuario_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ot_asignacion",
                schema: "assaylab");
        }
    }
}
