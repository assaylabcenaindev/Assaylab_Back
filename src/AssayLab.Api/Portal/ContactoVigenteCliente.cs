using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Portal;

public sealed record ContactoPortalActual
{
    public Guid ClienteId { get; init; }
    public string Nombre { get; init; } = "";
    public string Email { get; init; } = "";
}

/// <summary>Proyección del directorio actual. Nunca reescribe la ficha de origen ni los snapshots de procesos anteriores.</summary>
public static class ContactoVigenteCliente
{
    public static IQueryable<ContactoPortalActual> Consultar(AssayLabDbContext db) =>
        from enlace in db.CuentasPortalClientes.AsNoTracking()
        join cuenta in db.CuentasPortal.AsNoTracking() on enlace.CuentaPortalId equals cuenta.Id
        join usuario in db.Users.AsNoTracking() on cuenta.UsuarioId equals usuario.Id
        where usuario.Email != null
        select new ContactoPortalActual { ClienteId = enlace.ClienteId, Nombre = usuario.Nombre, Email = usuario.Email! };

    public static Task<ContactoPortalActual?> ObtenerAsync(AssayLabDbContext db, Guid clienteId, CancellationToken ct) =>
        Consultar(db).SingleOrDefaultAsync(x => x.ClienteId == clienteId, ct);
}
