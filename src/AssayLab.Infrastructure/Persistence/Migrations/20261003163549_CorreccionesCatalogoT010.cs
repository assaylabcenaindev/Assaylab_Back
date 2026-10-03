using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CorreccionesCatalogoT010 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_listas_precio_activa",
                schema: "assaylab",
                table: "listas_precio",
                column: "activa",
                unique: true,
                filter: "activa = true");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_listas_precio_activa",
                schema: "assaylab",
                table: "listas_precio");
        }
    }
}
