using System.Net;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.IntegrationTests.Persistencia;

[Trait("Categoria", "PostgreSQL")]
public sealed class PersistenciaPostgreSqlTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task BaseVacia_MigracionIdempotente_ReadinessYCicloDeEntidadConConcurrencia()
    {
        await using var contexto = fixture.CrearContexto();
        Assert.NotEmpty(await contexto.Database.GetPendingMigrationsAsync());
        Assert.False(await new EstadoPersistencia(contexto).EstaListaAsync());

        using (var apiSinMigrar = new FabricaApi(fixture.Conexion))
        using (var cliente = apiSinMigrar.CreateClient())
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await cliente.GetAsync("/health/ready")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/health/live")).StatusCode);
        }

        using (var apiProduccionSinMigrar = new FabricaApi(fixture.Conexion, "Production"))
        {
            var excepcion = Assert.Throws<InvalidOperationException>(() => apiProduccionSinMigrar.CreateClient());
            Assert.Contains("migraciones pendientes", excepcion.Message);
        }

        await contexto.Database.MigrateAsync();
        await contexto.Database.MigrateAsync();
        Assert.Equal(
            contexto.Database.GetMigrations(),
            await contexto.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync());
        Assert.True(await new EstadoPersistencia(contexto).EstaListaAsync());

        using (var api = new FabricaApi(fixture.Conexion, "Production"))
        using (var cliente = api.CreateClient())
        {
            var respuesta = await cliente.GetAsync("/health/ready");
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            Assert.Equal("{\"status\":\"Healthy\"}", await respuesta.Content.ReadAsStringAsync());
        }

        await using var primero = fixture.CrearContextoPrueba();
        await primero.Database.ExecuteSqlRawAsync("""
            CREATE TABLE assaylab.registro_prueba (
                id uuid PRIMARY KEY, created_at timestamp with time zone NOT NULL,
                updated_at timestamp with time zone NOT NULL, nombre varchar(120) NOT NULL,
                fecha_medicion timestamp with time zone NOT NULL);
            """);
        var registro = new RegistroPrueba { Nombre = "Muestra sintética" };
        primero.Registros.Add(registro);
        await primero.SaveChangesAsync();
        Assert.Equal(7, registro.Id.Version);
        Assert.Equal(DateTimeKind.Utc, registro.CreadoEn.Kind);
        Assert.Equal(registro.CreadoEn, registro.ActualizadoEn);
        Assert.NotEqual(0u, registro.Version);

        await using var segundo = fixture.CrearContextoPrueba();
        var copia = await segundo.Registros.SingleAsync(r => r.Id == registro.Id);
        Assert.Equal("Muestra sintética", copia.Nombre);
        Assert.Equal(DateTimeKind.Utc, copia.FechaMedicion.Kind);
        var versionAnterior = registro.Version;
        var creadoEn = registro.CreadoEn;
        registro.Nombre = "Primera modificación";
        await primero.SaveChangesAsync();
        Assert.NotEqual(versionAnterior, registro.Version);
        Assert.Equal(creadoEn, registro.CreadoEn);
        Assert.True(registro.ActualizadoEn >= creadoEn);

        copia.Nombre = "Edición concurrente obsoleta";
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => segundo.SaveChangesAsync());

        await using var tercero = fixture.CrearContextoPrueba();
        var final = await tercero.Registros.SingleAsync(r => r.Id == registro.Id);
        Assert.Equal("Primera modificación", final.Nombre);

        // El esquema real es PostgreSQL, con xmin de sistema; ninguna columna xmin artificial.
        var versionServidor = await contexto.Database.SqlQueryRaw<string>("SHOW server_version").ToListAsync();
        Assert.StartsWith("17.", Assert.Single(versionServidor));
    }
}
