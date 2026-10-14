using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;

namespace AssayLab.Api.Middleware;

public sealed class EntradaInvalidaExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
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
}
