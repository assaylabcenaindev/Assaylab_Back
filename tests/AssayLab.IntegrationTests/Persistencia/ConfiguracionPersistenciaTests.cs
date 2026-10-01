using System.Net;
using AssayLab.Domain.Common;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace AssayLab.IntegrationTests.Persistencia;

[Trait("Categoria", "SinBase")]
public sealed class ConfiguracionPersistenciaTests
{
    [Fact]
    public async Task SinConexion_Readiness503_Liveness200_YRespuestaSinDetalles()
    {
        using var fabrica = new FabricaApi(null);
        using var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, respuesta.StatusCode);
        Assert.Equal("{\"status\":\"Unhealthy\"}", await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/health/live")).StatusCode);
    }

    [Fact]
    public async Task BaseInaccesible_Readiness503()
    {
        using var fabrica = new FabricaApi("Host=127.0.0.1;Port=1;Database=assaylab_prueba;Username=prueba;Timeout=1");
        using var cliente = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await cliente.GetAsync("/health/ready")).StatusCode);
    }

    [Theory]
    [InlineData("Staging")]
    [InlineData("Production")]
    public void FueraDeDesarrollo_SinBase_NoInicia(string entorno)
    {
        using var fabrica = new FabricaApi(null, entorno);
        var excepcion = Assert.Throws<InvalidOperationException>(() => fabrica.CreateClient());
        Assert.Contains("Aplique las migraciones", excepcion.Message);
    }

    [Fact]
    public void Modelo_UsaSnakeCaseUuidUtcYTokenXmin()
    {
        using var contexto = CrearContexto();
        var entidad = contexto.Model.FindEntityType(typeof(RegistroPrueba))!;
        Assert.Equal("registro_prueba", entidad.GetTableName());
        Assert.Equal("assaylab", entidad.GetSchema());
        Assert.Equal("created_at", entidad.FindProperty(nameof(Entidad.CreadoEn))!.GetColumnName());
        Assert.Equal("updated_at", entidad.FindProperty(nameof(Entidad.ActualizadoEn))!.GetColumnName());
        Assert.Equal("fecha_medicion", entidad.FindProperty(nameof(RegistroPrueba.FechaMedicion))!.GetColumnName());
        var version = entidad.FindProperty(nameof(Entidad.Version))!;
        Assert.Equal("xmin", version.GetColumnName());
        Assert.True(version.IsConcurrencyToken);
        Assert.Equal(ValueGenerated.OnAddOrUpdate, version.ValueGenerated);
    }

    [Theory]
    [InlineData(DateTimeKind.Unspecified)]
    [InlineData(DateTimeKind.Local)]
    public async Task FechaNoUtc_SeRechazaAntesDeAccederALaBase(DateTimeKind tipo)
    {
        await using var contexto = CrearContexto();
        contexto.Registros.Add(new RegistroPrueba { FechaMedicion = DateTime.SpecifyKind(DateTime.Now, tipo) });
        var excepcion = await Assert.ThrowsAsync<InvalidOperationException>(() => contexto.SaveChangesAsync());
        Assert.Contains("debe usar UTC", excepcion.Message);
    }

    [Fact]
    public void GuardadoSincrono_TambienRechazaFechaNoUtc()
    {
        using var contexto = CrearContexto();
        contexto.Registros.Add(new RegistroPrueba { FechaMedicion = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified) });
        Assert.Contains("debe usar UTC", Assert.Throws<InvalidOperationException>(() => contexto.SaveChanges()).Message);
    }

    private static ContextoPrueba CrearContexto() => new(new DbContextOptionsBuilder<ContextoPrueba>()
        .UseNpgsql()
        .AddInterceptors(new FechasUtcInterceptor(TimeProvider.System)).Options);
}
