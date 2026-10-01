using System.Text.Json;
using AssayLab.Api.Auditoria;
using AssayLab.Api.Contracts.Health;
using AssayLab.Api.Middleware;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
    options.UseUtcTimestamp = true;
    options.JsonWriterOptions = new JsonWriterOptions
    {
        Indented = false,
    };
});

builder.Services.AddOpenApi();
builder.Services.AgregarPersistencia();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IContextoAuditoria, ContextoAuditoriaHttp>();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.TraceIdentifier;
    };
});

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health/live", () => TypedResults.Ok(new HealthResponse("Healthy")))
    .WithName("GetLiveness")
    .WithSummary("Comprueba que el proceso de la API está activo.")
    .WithDescription("No consulta dependencias externas; esas comprobaciones pertenecen a /health/ready.");

app.MapGet("/health/ready", async (EstadoPersistencia persistencia, CancellationToken cancellationToken) =>
    {
        var lista = await persistencia.EstaListaAsync(cancellationToken);
        return Results.Json(new HealthResponse(lista ? "Healthy" : "Unhealthy"), statusCode: lista ? 200 : 503);
    })
    .WithName("GetReadiness")
    .WithSummary("Comprueba PostgreSQL y las migraciones aplicadas.")
    .Produces<HealthResponse>(200)
    .Produces<HealthResponse>(503);

app.Run();

public partial class Program;
