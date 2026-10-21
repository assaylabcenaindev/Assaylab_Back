using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AssayLab.Api.OpenApi;

public sealed class ResultadosOpenApiTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (operation.OperationId is not ("GuardarResultado" or "CompletarResultado" or "CorregirResultado"))
            return Task.CompletedTask;

        operation.Parameters ??= new List<IOpenApiParameter>();
        if (!operation.Parameters.Any(x => x.In == ParameterLocation.Header
            && string.Equals(x.Name, "If-Match", StringComparison.OrdinalIgnoreCase)))
        {
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "If-Match",
                In = ParameterLocation.Header,
                Required = true,
                Description = "ETag vigente del resultado. Evita sobrescribir cambios de otro analista.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            });
        }
        return Task.CompletedTask;
    }
}
