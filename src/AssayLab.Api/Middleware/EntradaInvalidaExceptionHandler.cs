using System.Text.Json;
using AssayLab.Api.Persistencia;
using Microsoft.AspNetCore.Diagnostics;
using Npgsql;

namespace AssayLab.Api.Middleware;

public sealed class EntradaInvalidaExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (EsCortePostgreSql(exception))
        {
            httpContext.Response.Headers.RetryAfter = "2";
            await Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "La conexión con la base de datos se interrumpió. Vuelve a intentar la acción.",
                extensions: new Dictionary<string, object?> { ["correlationId"] = httpContext.TraceIdentifier })
                .ExecuteAsync(httpContext);
            return true;
        }
        if (exception is not BadHttpRequestException && exception is not JsonException)
        {
            return false;
        }

        await Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "La solicitud contiene JSON o valores no válidos.",
            extensions: new Dictionary<string, object?>
            {
                ["correlationId"] = httpContext.TraceIdentifier,
            }).ExecuteAsync(httpContext);
        return true;
    }

    private static bool EsCortePostgreSql(Exception exception)
    {
        if (exception is BadHttpRequestException or JsonException) return false;
        for (Exception? actual = exception; actual is not null; actual = actual.InnerException)
            if (actual is NpgsqlException) return ReintentoPostgreSql.EsTransitoria(exception);
        return false;
    }
}
