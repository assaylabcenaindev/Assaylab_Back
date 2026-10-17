using System.Security.Claims;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Auditoria;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Notificaciones;

public static class EndpointsNotificaciones
{
    public static IEndpointRouteBuilder MapearNotificaciones(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/notificaciones").WithTags("Notificaciones")
            .RequireAuthorization("NOTIFICACIONES_VER");
        grupo.MapGet("/", Listar).WithName("ListarNotificaciones").Produces<BandejaNotificaciones>();
        grupo.MapPost("/{id:guid}/leer", MarcarLeida).WithName("MarcarNotificacionLeida").Produces(204).Produces(404);
        return app;
    }

    private static async Task<IResult> Listar(
        bool? noLeidas,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        CancellationToken ct)
    {
        if (!UsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var consulta = db.NotificacionesDestinatarios.AsNoTracking()
            .Where(x => x.UsuarioId == usuarioId && (noLeidas != true || x.LeidaEn == null));
        var items = await consulta.OrderByDescending(x => x.Notificacion.CreadoEn).Take(50)
            .Select(x => new NotificacionResumen(
                x.Notificacion.Id, x.Notificacion.Evento, x.Notificacion.Titulo, x.Notificacion.Mensaje,
                x.Notificacion.EntidadTipo, x.Notificacion.EntidadId, x.Notificacion.CreadoEn, x.LeidaEn))
            .ToListAsync(ct);
        var totalNoLeidas = await db.NotificacionesDestinatarios.AsNoTracking()
            .CountAsync(x => x.UsuarioId == usuarioId && x.LeidaEn == null, ct);
        return Results.Ok(new BandejaNotificaciones(items, totalNoLeidas));
    }

    private static async Task<IResult> MarcarLeida(
        Guid id,
        ClaimsPrincipal principal,
        AssayLabDbContext db,
        TimeProvider reloj,
        IAuditoria auditoria,
        CancellationToken ct)
    {
        if (!UsuarioId(principal, out var usuarioId)) return Results.Unauthorized();
        var destinatario = await db.NotificacionesDestinatarios
            .SingleOrDefaultAsync(x => x.NotificacionId == id && x.UsuarioId == usuarioId, ct);
        if (destinatario is null) return Results.NotFound();
        destinatario.MarcarLeida(reloj.GetUtcNow().UtcDateTime);
        auditoria.Registrar(new EventoAuditoriaNegocio("Notificacion", id.ToString(), "NOTIFICACION_LEIDA", "OK"));
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static bool UsuarioId(ClaimsPrincipal principal, out Guid id) => Guid.TryParse(
        principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out id);
}

public sealed record NotificacionResumen(
    Guid Id, string Evento, string Titulo, string Mensaje, string? EntidadTipo, string? EntidadId,
    DateTime CreadaEn, DateTime? LeidaEn);
public sealed record BandejaNotificaciones(IReadOnlyList<NotificacionResumen> Items, int TotalNoLeidas);
