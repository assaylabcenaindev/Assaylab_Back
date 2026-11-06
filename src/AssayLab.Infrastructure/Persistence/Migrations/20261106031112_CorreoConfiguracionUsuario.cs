using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssayLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CorreoConfiguracionUsuario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE assaylab.plantilla_correo
                SET asunto = 'Restablece tu contraseña | AssayLab',
                    cuerpo_texto = 'Hola, {{nombreUsuario}}. Recibimos una solicitud para cambiar la contraseña de tu cuenta AssayLab. Crea una contraseña nueva desde este enlace personal y de un solo uso: {{enlace}}. Si no solicitaste el cambio, ignora este correo.',
                    updated_at = '2026-11-06T03:11:00Z'
                WHERE tipo = 'RecuperacionClave' AND activa = true;

                INSERT INTO assaylab.plantilla_correo
                    (id, tipo, numero_version, asunto, cuerpo_texto, activa, created_at, updated_at)
                VALUES
                    ('10000000-0000-7000-8000-000000000007', 'ConfiguracionUsuario', 1,
                     'Verifica tu usuario y crea tu contraseña | AssayLab',
                     'Hola, {{nombreUsuario}}. Se creó un usuario para ti en AssayLab. Verifica tu acceso y crea tu propia contraseña desde este enlace personal y de un solo uso: {{enlace}}.',
                     true, '2026-11-06T03:11:00Z', '2026-11-06T03:11:00Z');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM assaylab.plantilla_correo
                WHERE tipo = 'ConfiguracionUsuario';

                UPDATE assaylab.plantilla_correo
                SET asunto = 'Recuperación de acceso a AssayLab',
                    cuerpo_texto = 'Se solicitó restablecer la clave de acceso. Abra este enlace local de un solo uso: {{enlace}}. Si no realizó la solicitud, ignore este correo.',
                    updated_at = '2026-10-15T00:00:00Z'
                WHERE tipo = 'RecuperacionClave' AND activa = true;
                """);
        }
    }
}
