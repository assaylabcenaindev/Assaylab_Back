using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IndicesConsultaAuditoria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM assaylab.rol_claim AS claim
                USING assaylab.rol AS rol
                WHERE claim.role_id = rol.id
                  AND rol.normalized_name = 'ADMIN'
                  AND claim.claim_type = 'permiso'
                  AND claim.claim_value IN ('INFORME_AUTORIZAR', 'INFORME_FIRMAR');
                """);

            migrationBuilder.CreateIndex(
                name: "IX_auditoria_evento_accion_ocurrido_en",
                schema: "assaylab",
                table: "auditoria_evento",
                columns: new[] { "accion", "ocurrido_en" });

            migrationBuilder.CreateIndex(
                name: "IX_auditoria_evento_actor_id_ocurrido_en",
                schema: "assaylab",
                table: "auditoria_evento",
                columns: new[] { "actor_id", "ocurrido_en" });

            migrationBuilder.CreateIndex(
                name: "IX_auditoria_evento_ocurrido_en",
                schema: "assaylab",
                table: "auditoria_evento",
                column: "ocurrido_en");

            migrationBuilder.CreateIndex(
                name: "IX_auditoria_evento_resultado_ocurrido_en",
                schema: "assaylab",
                table: "auditoria_evento",
                columns: new[] { "resultado", "ocurrido_en" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_auditoria_evento_accion_ocurrido_en",
                schema: "assaylab",
                table: "auditoria_evento");

            migrationBuilder.DropIndex(
                name: "IX_auditoria_evento_actor_id_ocurrido_en",
                schema: "assaylab",
                table: "auditoria_evento");

            migrationBuilder.DropIndex(
                name: "IX_auditoria_evento_ocurrido_en",
                schema: "assaylab",
                table: "auditoria_evento");

            migrationBuilder.DropIndex(
                name: "IX_auditoria_evento_resultado_ocurrido_en",
                schema: "assaylab",
                table: "auditoria_evento");

            migrationBuilder.Sql("""
                INSERT INTO assaylab.rol_claim (role_id, claim_type, claim_value)
                SELECT rol.id, 'permiso', permiso.valor
                FROM assaylab.rol AS rol
                CROSS JOIN (VALUES ('INFORME_AUTORIZAR'), ('INFORME_FIRMAR')) AS permiso(valor)
                WHERE rol.normalized_name = 'ADMIN'
                  AND NOT EXISTS (
                      SELECT 1
                      FROM assaylab.rol_claim AS claim
                      WHERE claim.role_id = rol.id
                        AND claim.claim_type = 'permiso'
                        AND claim.claim_value = permiso.valor
                  );
                """);
        }
    }
}
