using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Correo;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Correo;

public static class EndpointsCorreo
{
    public static IEndpointRouteBuilder MapearCorreo(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/correos").WithTags("Correo")
            .RequireAuthorization(Permisos.CorreosReintentar);
        grupo.MapPost("/{id:guid}/reintentar", async (
            Guid id,
            AssayLabDbContext db,
            TimeProvider reloj,
            IAuditoria auditoria,
            CancellationToken ct) =>
        {
            var correo = await db.CorreosSalida.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (correo is null) return Results.NotFound();
            if (correo.Estado != EstadoCorreoSalida.Fallido)
                return Results.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "El correo no admite reintento.",
                    detail: "Solo un correo fallido admite reintento manual.");
            correo.SolicitarReintentoManual(reloj.GetUtcNow().UtcDateTime);
            auditoria.Registrar(new EventoAuditoriaNegocio("CorreoSalida", id.ToString(), "CORREO_REINTENTO_MANUAL", "OK"));
            await db.SaveChangesAsync(ct);
            return Results.Accepted($"/api/v1/correos/{id}", new ReintentoCorreoAceptado(id, correo.Estado));
        }).WithName("ReintentarCorreo")
            .WithSummary("Reencola manualmente un correo que agotó sus intentos.")
            .Produces<ReintentoCorreoAceptado>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return app;
    }
}

public sealed record ReintentoCorreoAceptado(Guid Id, EstadoCorreoSalida Estado);
