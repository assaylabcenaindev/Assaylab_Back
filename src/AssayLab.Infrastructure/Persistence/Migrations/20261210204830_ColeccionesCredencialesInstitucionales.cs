using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ColeccionesCredencialesInstitucionales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_sello_usuario_usuario_id",
                schema: "assaylab",
                table: "sello_usuario");

            migrationBuilder.DropIndex(
                name: "IX_firma_usuario_usuario_id",
                schema: "assaylab",
                table: "firma_usuario");

            migrationBuilder.CreateIndex(
                name: "IX_sello_usuario_usuario_id",
                schema: "assaylab",
                table: "sello_usuario",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_firma_usuario_usuario_id",
                schema: "assaylab",
                table: "firma_usuario",
                column: "usuario_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_sello_usuario_usuario_id",
                schema: "assaylab",
                table: "sello_usuario");

            migrationBuilder.DropIndex(
                name: "IX_firma_usuario_usuario_id",
                schema: "assaylab",
                table: "firma_usuario");

            migrationBuilder.CreateIndex(
                name: "IX_sello_usuario_usuario_id",
                schema: "assaylab",
                table: "sello_usuario",
                column: "usuario_id",
                unique: true,
                filter: "activa = true");

            migrationBuilder.CreateIndex(
                name: "IX_firma_usuario_usuario_id",
                schema: "assaylab",
                table: "firma_usuario",
                column: "usuario_id",
                unique: true,
                filter: "activa = true");
        }
    }
}
