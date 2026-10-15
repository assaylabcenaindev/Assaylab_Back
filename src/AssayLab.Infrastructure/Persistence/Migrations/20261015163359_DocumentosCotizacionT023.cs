using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DocumentosCotizacionT023 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "documento_id",
                schema: "assaylab",
                table: "cotizacion",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "plantilla_documento",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    numero_version = table.Column<int>(type: "integer", nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    configuracion_json = table.Column<string>(type: "jsonb", nullable: false),
                    activa = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plantilla_documento", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "archivo_documento",
                schema: "assaylab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    categoria = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    entidad_tipo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    entidad_id = table.Column<Guid>(type: "uuid", nullable: false),
                    creado_por = table.Column<Guid>(type: "uuid", nullable: false),
                    plantilla_documento_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    tipo_contenido = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ruta_relativa = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    tamano_bytes = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_archivo_documento", x => x.id);
                    table.ForeignKey(
                        name: "FK_archivo_documento_plantilla_documento_plantilla_documento_id",
                        column: x => x.plantilla_documento_id,
                        principalSchema: "assaylab",
                        principalTable: "plantilla_documento",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cotizacion_documento_id",
                schema: "assaylab",
                table: "cotizacion",
                column: "documento_id",
                unique: true,
                filter: "documento_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_archivo_documento_entidad_tipo_entidad_id_categoria",
                schema: "assaylab",
                table: "archivo_documento",
                columns: new[] { "entidad_tipo", "entidad_id", "categoria" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_archivo_documento_plantilla_documento_id",
                schema: "assaylab",
                table: "archivo_documento",
                column: "plantilla_documento_id");

            migrationBuilder.CreateIndex(
                name: "IX_archivo_documento_ruta_relativa",
                schema: "assaylab",
                table: "archivo_documento",
                column: "ruta_relativa",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_archivo_documento_sha256",
                schema: "assaylab",
                table: "archivo_documento",
                column: "sha256");

            migrationBuilder.CreateIndex(
                name: "IX_plantilla_documento_tipo",
                schema: "assaylab",
                table: "plantilla_documento",
                column: "tipo",
                unique: true,
                filter: "activa = true");

            migrationBuilder.CreateIndex(
                name: "IX_plantilla_documento_tipo_numero_version",
                schema: "assaylab",
                table: "plantilla_documento",
                columns: new[] { "tipo", "numero_version" },
                unique: true);

            migrationBuilder.InsertData(
                schema: "assaylab",
                table: "plantilla_documento",
                columns: new[]
                {
                    "id", "tipo", "numero_version", "nombre", "configuracion_json", "activa", "created_at", "updated_at"
                },
                values: new object[]
                {
                    new Guid("20000000-0000-7000-8000-000000000001"),
                    "Cotizacion",
                    1,
                    "Cotización prototipo AssayLab",
                    "{\"organizacion\":\"AssayLab\",\"titulo\":\"Cotización de servicios\",\"aviso\":\"PROTOTIPO - NO VÁLIDO PARA EMISIÓN\",\"colorPrimario\":\"#1F4E78\",\"piePagina\":\"Documento sintético para desarrollo. Pendiente de formato oficial.\"}",
                    true,
                    new DateTime(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc),
                });

            migrationBuilder.AddForeignKey(
                name: "FK_cotizacion_archivo_documento_documento_id",
                schema: "assaylab",
                table: "cotizacion",
                column: "documento_id",
                principalSchema: "assaylab",
                principalTable: "archivo_documento",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_cotizacion_archivo_documento_documento_id",
                schema: "assaylab",
                table: "cotizacion");

            migrationBuilder.DropTable(
                name: "archivo_documento",
                schema: "assaylab");

            migrationBuilder.DropTable(
                name: "plantilla_documento",
                schema: "assaylab");

            migrationBuilder.DropIndex(
                name: "IX_cotizacion_documento_id",
                schema: "assaylab",
                table: "cotizacion");

            migrationBuilder.DropColumn(
                name: "documento_id",
                schema: "assaylab",
                table: "cotizacion");
        }
    }
}
