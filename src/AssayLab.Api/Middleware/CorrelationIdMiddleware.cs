using Microsoft.Extensions.Primitives;

namespace AssayLab.Api.Middleware;

public sealed class CorrelationIdMiddleware(
    RequestDelegate next,
    ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-ID";
    private const int MaxCorrelationIdLength = 128;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = GetOrCreateCorrelationId(context.Request.Headers[HeaderName]);
        context.TraceIdentifier = correlationId;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = context.TraceIdentifier;
            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId,
        }))
        {
            await next(context);
        }
    }

    private static string GetOrCreateCorrelationId(StringValues headerValue)
    {
        var candidate = headerValue.ToString().Trim();
        var isValid = candidate.Length is > 0 and <= MaxCorrelationIdLength
            && !candidate.Any(char.IsControl);

        return isValid ? candidate : Guid.NewGuid().ToString("N");
    }
}
