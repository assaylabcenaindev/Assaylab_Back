using AssayLab.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AssayLab.IntegrationTests.Persistencia;

public sealed class ConexionInterrumpidaTests
{
    [Fact]
    public async Task CortePostgreSql_DevuelveServicioTemporalmenteNoDisponibleEnEspanol()
    {
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddProblemDetails();
        using var proveedor = servicios.BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = proveedor };
        http.Response.Body = new MemoryStream();
        var error = new InvalidOperationException("Fallo transitorio",
            new NpgsqlException("Conexión interrumpida", new IOException("Corte de transporte")));
        Assert.True(await new EntradaInvalidaExceptionHandler().TryHandleAsync(http, error, CancellationToken.None));
        Assert.Equal(503, http.Response.StatusCode);
        Assert.Equal("2", http.Response.Headers.RetryAfter);
        http.Response.Body.Position = 0;
        var texto = await new StreamReader(http.Response.Body).ReadToEndAsync();
        Assert.Contains("base de datos", texto);
        Assert.DoesNotContain("Corte de transporte", texto);
    }
}
