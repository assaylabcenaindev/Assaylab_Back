using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Identidad;

[Trait("Categoria", "PostgreSQL")]
public sealed class ProteccionDatosCompartidaTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task DosInstancias_CompartenAnilloDeClavesPersistidoEnPostgreSql()
    {
        await using (var db = fixture.CrearContexto())
            await db.Database.MigrateAsync();

        using var primera = new FabricaApi(fixture.Conexion);
        using var segunda = new FabricaApi(fixture.Conexion);
        var protectorUno = primera.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("T-007");
        var protegido = protectorUno.Protect("contenido-compartido");

        var protectorDos = segunda.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("T-007");
        Assert.Equal("contenido-compartido", protectorDos.Unprotect(protegido));

        await using var verificacion = fixture.CrearContexto();
        Assert.True(await verificacion.DataProtectionKeys.AnyAsync());
    }
}
