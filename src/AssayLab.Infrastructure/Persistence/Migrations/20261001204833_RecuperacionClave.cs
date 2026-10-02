using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecuperacionClave : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "token_recuperacion_clave",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    expira_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    consumido_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_token_recuperacion_clave", x => x.id);
                    table.ForeignKey(
                        name: "FK_token_recuperacion_clave_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "assaylab",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_token_recuperacion_clave_hash",
                schema: "assaylab",
                table: "token_recuperacion_clave",
                column: "hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_token_recuperacion_clave_usuario_id_expira_en",
                schema: "assaylab",
                table: "token_recuperacion_clave",
                columns: new[] { "usuario_id", "expira_en" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "token_recuperacion_clave",
                schema: "assaylab");
        }
    }
}
