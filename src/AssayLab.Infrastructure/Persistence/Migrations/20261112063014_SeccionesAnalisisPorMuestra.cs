using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeccionesAnalisisPorMuestra : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "orden_seccion",
                schema: "assaylab",
                table: "solicitud_analisis",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "seccion",
                schema: "assaylab",
                table: "solicitud_analisis",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "orden_seccion",
                schema: "assaylab",
                table: "solicitud_analisis");

            migrationBuilder.DropColumn(
                name: "seccion",
                schema: "assaylab",
                table: "solicitud_analisis");
        }
    }
}
