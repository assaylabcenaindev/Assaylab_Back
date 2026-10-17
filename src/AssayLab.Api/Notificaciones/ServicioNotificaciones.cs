using AssayLab.Domain.Notificaciones;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace AssayLab.Api.Notificaciones;

public sealed class ServicioNotificaciones(AssayLabDbContext db, UserManager<UsuarioAssayLab> usuarios)
{
    public async Task PublicarParaRolesAsync(
        IEnumerable<string> roles,
        string evento,
        string titulo,
        string mensaje,
        string? entidadTipo,
        string? entidadId,
        CancellationToken ct)
    {
        var destinatarios = new Dictionary<Guid, UsuarioAssayLab>();
        foreach (var rol in roles.Distinct(StringComparer.Ordinal))
        {
            ct.ThrowIfCancellationRequested();
            foreach (var usuario in await usuarios.GetUsersInRoleAsync(rol))
                destinatarios.TryAdd(usuario.Id, usuario);
        }

        if (destinatarios.Count == 0) return;
        var notificacion = new NotificacionInterna(evento, titulo, mensaje, entidadTipo, entidadId);
        foreach (var usuarioId in destinatarios.Keys) notificacion.AgregarDestinatario(usuarioId);
        db.NotificacionesInternas.Add(notificacion);
    }
}
