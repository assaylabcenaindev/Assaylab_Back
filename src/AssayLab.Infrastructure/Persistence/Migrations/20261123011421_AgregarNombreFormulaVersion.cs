using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AgregarNombreFormulaVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "nombre",
                schema: "assaylab",
                table: "formula_version",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "nombre",
                schema: "assaylab",
                table: "formula_version");
        }
    }
}
