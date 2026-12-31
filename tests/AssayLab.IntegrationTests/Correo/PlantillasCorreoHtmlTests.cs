using AssayLab.Api.Correo;
using AssayLab.Infrastructure.Correo;

namespace AssayLab.IntegrationTests.Correo;

public sealed class PlantillasCorreoHtmlTests
{
    [Theory]
    [InlineData(TipoPlantillaCorreo.Cotizacion)]
    [InlineData(TipoPlantillaCorreo.Recotizacion)]
    [InlineData(TipoPlantillaCorreo.RevisionSolicitud)]
    public void PrimerAcceso_ExplicaActivacionYReenvioSinContraseña(TipoPlantillaCorreo tipo)
    {
        var variables = new Dictionary<string, string>(Variables)
        {
            ["portalUrl"] = "https://portal.prueba.local/portal/procesos/ORDEN-DEMO",
            ["manualUrl"] = "https://portal.prueba.local/api/v1/public/manual-cliente",
        };
        var html = PlantillasCorreoHtml.Crear(tipo, variables)!;
        var texto = PlantillasCorreoHtml.CrearTexto(tipo, variables, "respaldo");
        Assert.Contains("Activa tu acceso a AssayLab", html, StringComparison.Ordinal);
        Assert.Contains("Activa tu acceso a AssayLab", texto, StringComparison.Ordinal);
        Assert.Contains("reenvío de tu acceso", html, StringComparison.Ordinal);
        Assert.Contains("reenvío de tu acceso", texto, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(TipoPlantillaCorreo.Activacion)]
    [InlineData(TipoPlantillaCorreo.RevisionSolicitud)]
    [InlineData(TipoPlantillaCorreo.VistaPrevia)]
    [InlineData(TipoPlantillaCorreo.InformeFinal)]
    public void CorreosDelRecorrido_EnlazanGuiaYExplicanLaAccionDisponible(TipoPlantillaCorreo tipo)
    {
        const string guia = "https://portal.prueba.local/api/v1/public/manual-cliente";
        var variables = new Dictionary<string, string>(Variables)
        {
            ["manualUrl"] = guia,
            ["portalUrl"] = "https://portal.prueba.local/portal/procesos/ORDEN-DEMO",
            ["clienteNombre"] = "Cliente de ejemplo",
        };
        var html = PlantillasCorreoHtml.Crear(tipo, variables)!;
        var texto = PlantillasCorreoHtml.CrearTexto(tipo, variables, "respaldo");
        Assert.Contains(guia, html, StringComparison.Ordinal);
        Assert.Contains(guia, texto, StringComparison.Ordinal);
        if (tipo == TipoPlantillaCorreo.Activacion)
        {
            Assert.Contains("porcentaje de análisis completados", html, StringComparison.Ordinal);
            Assert.Contains("solicitud, cotización, pago, análisis e informe", texto, StringComparison.Ordinal);
        }
        if (tipo == TipoPlantillaCorreo.VistaPrevia)
        {
            Assert.Contains("Enviar observaciones al laboratorio", html, StringComparison.Ordinal);
            Assert.Contains("Enviar observaciones al laboratorio", texto, StringComparison.Ordinal);
        }
        if (tipo == TipoPlantillaCorreo.InformeFinal)
        {
            Assert.Contains("comparar tu PDF", html, StringComparison.Ordinal);
            Assert.Contains("sin subirlo al servidor", texto, StringComparison.Ordinal);
        }
    }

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
