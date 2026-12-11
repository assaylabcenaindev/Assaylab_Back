using AssayLab.Application.Abstractions.Auditoria;

namespace AssayLab.Api.Informes;

public static partial class EndpointsInformes
{
    private static async Task<IResult> ImagenCredencial(Guid id, bool firma, ServicioInformesResultados servicio, HttpResponse respuesta, CancellationToken ct)
    {
        try
        {
            respuesta.Headers.CacheControl = "no-store";
            var bytes = await servicio.LeerImagenInstitucionalAsync(id, firma, ct);
            return Results.File(bytes, bytes[0] == 137 ? "image/png" : "image/jpeg", enableRangeProcessing: false);
        }
        catch (InvalidDataException) { return IntegridadFallida(); }
        catch (IOException) { return IntegridadFallida(); }
        catch (InvalidOperationException) { return Results.NotFound(); }
    }
    private static async Task<IResult> RetirarCredencial(Guid id, bool firma, ServicioInformesResultados servicio, IAuditoria auditoria, CancellationToken ct)
    {
        try
        {
            if (!await servicio.RetirarCredencialAsync(id, firma, auditoria, ct)) return Results.NotFound();
            return Results.NoContent();
        }
        catch (InvalidOperationException ex) { return Results.Conflict(new { title = ex.Message }); }
        catch (Exception ex) when (ConflictoDeEscritura(ex)) { return ActualizarBandeja(); }
    }
}
