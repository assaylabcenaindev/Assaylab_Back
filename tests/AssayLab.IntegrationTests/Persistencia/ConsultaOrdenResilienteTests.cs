using System.Reflection;
using AssayLab.Api.OrdenesTrabajo;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AssayLab.IntegrationTests.Persistencia;

public sealed class ConsultaOrdenResilienteTests
{
    [Fact]
    public async Task CorteDuranteLectura_ReintentaConContextoNuevoSinDuplicarConsultasExitosas()
    {
        using var servicios = CrearServicios();
        var contextos = new List<AssayLabDbContext>();
        var respuesta = await Consultar(servicios, (db, _) =>
        {
            contextos.Add(db);
            if (contextos.Count == 1)
                throw new NpgsqlException("Corte simulado", new IOException("Transporte interrumpido"));
            return Task.FromResult<IResult>(Results.Ok("detalle"));
        });
        Assert.Equal(2, contextos.Count);
        Assert.NotSame(contextos[0], contextos[1]);
        Assert.Equal(200, Assert.IsAssignableFrom<IStatusCodeHttpResult>(respuesta).StatusCode);
    }

    [Fact]
    public async Task ErrorDeDatos_NoSeReintenta()
    {
        using var servicios = CrearServicios();
        var intentos = 0;
        await Assert.ThrowsAsync<InvalidOperationException>(() => Consultar(servicios, (_, _) =>
        {
            intentos++;
            throw new InvalidOperationException("No es un corte de transporte");
        }));
        Assert.Equal(1, intentos);
    }

    [Fact]
    public async Task CerrarPeticion_CancelaSinReintentar()
    {
        using var servicios = CrearServicios();
        using var cancelacion = new CancellationTokenSource();
        var intentos = 0;
        var consulta = Consultar(servicios, async (_, ct) =>
        {
            intentos++;
            cancelacion.Cancel();
            await Task.Delay(Timeout.Infinite, ct);
            return Results.Ok();
        }, cancelacion.Token);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => consulta);
        Assert.Equal(1, intentos);
    }

    private static ServiceProvider CrearServicios() => new ServiceCollection()
        .AddDbContext<AssayLabDbContext>(opciones => opciones.UseNpgsql("Host=localhost;Database=sin_conexion"))
        .BuildServiceProvider();

    private static Task<IResult> Consultar(
        ServiceProvider servicios,
        Func<AssayLabDbContext, CancellationToken, Task<IResult>> consulta,
        CancellationToken ct = default) =>
        (Task<IResult>)typeof(EndpointsOrdenesTrabajo)
            .GetMethod("ConsultarAsync", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, [servicios.GetRequiredService<IServiceScopeFactory>(), consulta, ct])!;
}
