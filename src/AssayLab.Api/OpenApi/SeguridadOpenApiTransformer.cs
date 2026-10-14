using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AssayLab.Api.OpenApi;

public sealed class SeguridadOpenApiTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo
        {
            Title = "AssayLab API",
            Version = "v1",
            Description = "Contrato versionado de identidad, catálogo y solicitudes de AssayLab.",
        };
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            ["bearerAuth"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Token de acceso conservado únicamente en memoria por la SPA.",
            },
            ["refreshCookie"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                Name = "assaylab_refresh",
                In = ParameterLocation.Cookie,
                Description = "Cookie HttpOnly, SameSite=Strict y de rotación obligatoria.",
            },
        };
        return Task.CompletedTask;
    }
}

public sealed class SeguridadOperacionOpenApiTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var metadatos = context.Description.ActionDescriptor.EndpointMetadata;
        var ruta = context.Description.RelativePath?.TrimEnd('/');
        var usaCookie = ruta is "api/v1/auth/refresh";
        var protegido = metadatos.OfType<IAuthorizeData>().Any()
            && !metadatos.OfType<IAllowAnonymous>().Any();

        if (usaCookie || protegido)
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(
                    usaCookie ? "refreshCookie" : "bearerAuth",
                    context.Document)] = [],
            });
            operation.Responses ??= new OpenApiResponses();
            operation.Responses.TryAdd("401", new OpenApiResponse { Description = "No autenticado o sesión no válida." });
        }

        if (protegido)
        {
            operation.Responses ??= new OpenApiResponses();
            operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Usuario autenticado pero no autorizado, por cuenta no vigente o permiso insuficiente." });
        }

        return Task.CompletedTask;
    }
}
