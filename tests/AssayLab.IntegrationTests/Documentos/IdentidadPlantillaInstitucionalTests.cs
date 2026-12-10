using System.Text.Json;
using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Documentos;

namespace AssayLab.IntegrationTests.Documentos;

public sealed class IdentidadPlantillaInstitucionalTests
{
    [Theory]
    [InlineData(TipoPlantillaDocumento.Solicitud, "Solicitud de análisis", "SOLICITUD")]
    [InlineData(TipoPlantillaDocumento.Cotizacion, "Oferta de servicios", "OFERTA DE SERVICIOS")]
    [InlineData(TipoPlantillaDocumento.InformeResultados, "Informe de resultados", "INFORME DE RESULTADOS")]
    public void NuevaConfiguracion_UsaIdentidadFijaSinPerderCamposNiCambiarFuente(
        TipoPlantillaDocumento tipo, string nombre, string titulo)
    {
        const string original = """{"titulo":"Nombre anterior","piePagina":"Pie","campoLegado":"Conservar","logoBase64":"imagen"}""";
        var resultado = IdentidadPlantillaInstitucional.Normalizar(tipo, "Nombre arbitrario", original);
        Assert.Equal(nombre, resultado.Nombre);
        using var datos = JsonDocument.Parse(resultado.ConfiguracionJson);
        Assert.Equal(titulo, datos.RootElement.GetProperty("titulo").GetString());
        Assert.Equal("Conservar", datos.RootElement.GetProperty("campoLegado").GetString());
        Assert.Equal("imagen", datos.RootElement.GetProperty("logoBase64").GetString());
        Assert.Contains("Nombre anterior", original);
        Assert.Equal(resultado, IdentidadPlantillaInstitucional.Normalizar(tipo, nombre, resultado.ConfiguracionJson));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{")]
    public void ConfiguracionInvalida_SeRechaza(string json) =>
        Assert.Throws<InvalidOperationException>(() =>
            IdentidadPlantillaInstitucional.Normalizar(TipoPlantillaDocumento.Cotizacion, "Oferta", json));

    [Fact]
    public void OtroTipo_ConservaIdentidadExistente()
    {
        var resultado = IdentidadPlantillaInstitucional.Normalizar(TipoPlantillaDocumento.OrdenTrabajo, "Orden", "{}");
        Assert.Equal(("Orden", "{}"), resultado);
    }
}
