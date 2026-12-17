using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Documentos;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.IntegrationTests.Documentos;

[Trait("Categoria", "PostgreSQL")]
public sealed class SemillaPlantillasInstitucionalesTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task BaseSinPlantillas_CreaUnaActivaPorTipoYEsIdempotente()
    {
        await using (var migrador = fixture.CrearContexto())
            await migrador.Database.MigrateAsync();

        await using var db = fixture.CrearContexto();
        var tiposSinActiva = Enum.GetValues<TipoPlantillaDocumento>()
            .Except(await db.PlantillasDocumento.Where(x => x.Activa).Select(x => x.Tipo).ToListAsync())
            .ToList();

        var creadas = await SemillaPlantillasInstitucionales.AsegurarAsync(db);

        Assert.Equal(tiposSinActiva.Count, creadas);
        foreach (var tipo in Enum.GetValues<TipoPlantillaDocumento>())
            Assert.Single(await db.PlantillasDocumento.Where(x => x.Tipo == tipo && x.Activa).ToListAsync());
        Assert.Equal(0, await SemillaPlantillasInstitucionales.AsegurarAsync(db));
    }

    [Fact]
    public async Task PlantillaActivaConfigurada_NoSeReemplaza()
    {
        await using (var migrador = fixture.CrearContexto())
            await migrador.Database.MigrateAsync();

        await using var db = fixture.CrearContexto();
        if (!await db.PlantillasDocumento.AnyAsync(x => x.Tipo == TipoPlantillaDocumento.OrdenTrabajo && x.Activa))
        {
            var siguiente = (await db.PlantillasDocumento.Where(x => x.Tipo == TipoPlantillaDocumento.OrdenTrabajo)
                .Select(x => (int?)x.NumeroVersion).MaxAsync() ?? 0) + 1;
            db.PlantillasDocumento.Add(new PlantillaDocumento(
                TipoPlantillaDocumento.OrdenTrabajo, siguiente, "Orden configurada", """{"titulo":"PROPIA"}""", activa: true));
            await db.SaveChangesAsync();
        }
        var antes = await db.PlantillasDocumento.AsNoTracking()
            .SingleAsync(x => x.Tipo == TipoPlantillaDocumento.OrdenTrabajo && x.Activa);

        await SemillaPlantillasInstitucionales.AsegurarAsync(db);

        var despues = await db.PlantillasDocumento.AsNoTracking()
            .SingleAsync(x => x.Tipo == TipoPlantillaDocumento.OrdenTrabajo && x.Activa);
        Assert.Equal(antes.Id, despues.Id);
        Assert.Equal(antes.ConfiguracionJson, despues.ConfiguracionJson);
    }

    [Fact]
    public void Definiciones_CubrenTodosLosTiposSinImagenesEnCodigo()
    {
        var definiciones = SemillaPlantillasInstitucionales.Definiciones();
        Assert.Equal(Enum.GetValues<TipoPlantillaDocumento>().Order(), definiciones.Select(x => x.Tipo).Order());
        Assert.All(definiciones, x => Assert.DoesNotContain("data:image", x.ConfiguracionJson));
    }
}
