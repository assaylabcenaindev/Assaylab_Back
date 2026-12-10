using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AssayLab.Api.OpenApi;

public sealed class CotizacionesOpenApiTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (string.Equals(operation.OperationId, "ActualizarDatosCompartidosMuestraOrdenTrabajo", StringComparison.Ordinal))
        {
            operation.Parameters ??= new List<IOpenApiParameter>();
            AgregarCabeceraObligatoria(operation, "If-Match", "Versión del agregado Solicitud recibida al consultar la muestra de la OT, no la versión de la orden.");
        }
        if (string.Equals(operation.OperationId, "CompletarDatosCotizacion", StringComparison.Ordinal))
        {
            operation.Parameters ??= new List<IOpenApiParameter>();
            AgregarCabeceraObligatoria(operation, "If-Match", "Versión vigente de la cotización. La versión de la solicitud también se comprueba en el cuerpo.");
        }
        if (!string.Equals(context.Description.HttpMethod, HttpMethods.Post, StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        if (string.Equals(operation.OperationId, "CrearNuevaVersionCotizacion", StringComparison.Ordinal))
        {
            operation.Parameters ??= new List<IOpenApiParameter>();
            AgregarCabeceraObligatoria(
                operation,
                "If-Match",
                "ETag de la cotización emitida que origina la nueva versión.");
            AgregarCabeceraObligatoria(
                operation,
                "Idempotency-Key",
                "Clave única de hasta 128 caracteres para reintentar la creación sin duplicarla.",
                128);
        }

        if (string.Equals(operation.OperationId, "ResponderCotizacionPortal", StringComparison.Ordinal))
        {
            operation.Parameters ??= new List<IOpenApiParameter>();
            AgregarCabeceraObligatoria(
                operation,
                "Idempotency-Key",
                "Clave única de hasta 128 caracteres para reintentar la decisión sin duplicarla.",
                128);
        }

        if (string.Equals(operation.OperationId, "ReenviarCotizacion", StringComparison.Ordinal))
        {
            operation.Parameters ??= new List<IOpenApiParameter>();
            AgregarCabeceraObligatoria(
                operation,
                "Idempotency-Key",
                "Clave única de hasta 120 caracteres para reintentar el reenvío sin duplicarlo.",
                120);
        }

        if (string.Equals(operation.OperationId, "RegistrarPagoAdministrativo", StringComparison.Ordinal))
        {
            operation.Parameters ??= new List<IOpenApiParameter>();
            AgregarCabeceraObligatoria(
                operation,
                "Idempotency-Key",
                "Clave única de hasta 120 caracteres para reintentar la confirmación sin duplicarla.",
                120);
        }

        if (string.Equals(operation.OperationId, "EmitirInformeResultados", StringComparison.Ordinal)
            || string.Equals(operation.OperationId, "ReemitirInformeResultadosConFormatoVigente", StringComparison.Ordinal))
        {
            operation.Parameters ??= new List<IOpenApiParameter>();
            AgregarCabeceraObligatoria(
                operation,
                "Idempotency-Key",
                "Clave única de hasta 128 caracteres para reintentar la emisión sin duplicar el informe final.",
                128);
        }

        return Task.CompletedTask;
    }

    private static void AgregarCabeceraObligatoria(
        OpenApiOperation operation,
        string nombre,
        string descripcion,
        int? longitudMaxima = null)
    {
        var parametros = operation.Parameters!;
        if (parametros.Any(parametro =>
                parametro.In == ParameterLocation.Header
                && string.Equals(parametro.Name, nombre, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        parametros.Add(new OpenApiParameter
        {
            Name = nombre,
            In = ParameterLocation.Header,
            Required = true,
            Description = descripcion,
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                MaxLength = longitudMaxima,
            },
        });
    }
}
