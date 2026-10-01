using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AuditoriaTransversal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "assaylab");

            migrationBuilder.CreateTable(
                name: "auditoria_evento",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_entidad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    entidad_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    accion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    resultado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    antes_json = table.Column<string>(type: "jsonb", nullable: true),
                    despues_json = table.Column<string>(type: "jsonb", nullable: true),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    rol = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    direccion_ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    id_correlacion = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ocurrido_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_auditoria_evento", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_auditoria_evento_tipo_entidad_entidad_id_ocurrido_en",
                schema: "assaylab",
                table: "auditoria_evento",
                columns: new[] { "tipo_entidad", "entidad_id", "ocurrido_en" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "auditoria_evento",
                schema: "assaylab");
        }
    }
}
