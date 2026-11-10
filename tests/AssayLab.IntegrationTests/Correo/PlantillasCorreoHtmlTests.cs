using AssayLab.Api.Correo;
using AssayLab.Infrastructure.Correo;

namespace AssayLab.IntegrationTests.Correo;

public sealed class PlantillasCorreoHtmlTests
{
    private static readonly IReadOnlyDictionary<string, string> Variables =
        new Dictionary<string, string>
        {
            ["nombreUsuario"] = "Ana & Equipo",
            ["enlace"] = "http://127.0.0.1:460/restablecer-clave?token=token-prueba",
        };

    [Fact]
    public void Recuperacion_PersonalizaNombreYProtegeHtml()
    {
        var texto = PlantillasCorreoHtml.CrearTexto(TipoPlantillaCorreo.RecuperacionClave, Variables, "respaldo");
        var html = PlantillasCorreoHtml.Crear(TipoPlantillaCorreo.RecuperacionClave, Variables);

        Assert.Contains("Hola, Ana & Equipo.", texto, StringComparison.Ordinal);
        Assert.Contains("Restablece tu contraseña", html, StringComparison.Ordinal);
        Assert.Contains("Hola, Ana &amp; Equipo", html, StringComparison.Ordinal);
        Assert.Contains("#44ad33", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Hola, Ana & Equipo", html, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfiguracionUsuario_UsaMensajeDiferenteAlDeRecuperacion()
    {
        var texto = PlantillasCorreoHtml.CrearTexto(TipoPlantillaCorreo.ConfiguracionUsuario, Variables, "respaldo");
        var html = PlantillasCorreoHtml.Crear(TipoPlantillaCorreo.ConfiguracionUsuario, Variables);

        Assert.Contains("Se creó un usuario para ti", texto, StringComparison.Ordinal);
        Assert.Contains("Verifica tu usuario y crea tu contraseña", html, StringComparison.Ordinal);
        Assert.Contains("Verificar usuario y crear contraseña", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Recibimos una solicitud para cambiar", texto, StringComparison.Ordinal);
    }
}
