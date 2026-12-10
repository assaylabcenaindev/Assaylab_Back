using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Identidad;

public sealed record ActualizarPerfilEntrada(string Nombre, string Email, string ClaveActual, string? NuevaClave = null);
public sealed record PerfilActualizadoRespuesta(UsuarioRespuesta Usuario, bool RequiereReingreso);

public sealed class PerfilInvalidoException(string campo, string[] errores) : ArgumentException(string.Join(" ", errores))
{
    public string Campo { get; } = campo;
    public string[] Errores { get; } = errores;
}

/// <summary>Actualiza la misma identidad; no modifica clientes, solicitudes, snapshots ni vínculos del portal.</summary>
public sealed class ServicioPerfil(
    UserManager<UsuarioAssayLab> usuarios, AssayLabDbContext db, ServicioSesion sesiones,
    IAuditoria auditoria, TimeProvider reloj)
{
    public static (string Nombre, string Email) Validar(string? nombre, string? email)
    {
        nombre = nombre?.Trim();
        email = email?.Trim();
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 200 || nombre.Any(char.IsControl))
            throw new PerfilInvalidoException("nombre", ["Escribe un nombre de 1 a 200 caracteres, sin saltos de línea."]);
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256 || email.Any(char.IsWhiteSpace)
            || !new EmailAddressAttribute().IsValid(email))
            throw new PerfilInvalidoException("email", ["Escribe un correo electrónico válido de hasta 256 caracteres."]);
        return (nombre, email.ToLowerInvariant());
    }

    public async Task<bool> ActualizarAsync(UsuarioAssayLab usuario, string nombre, string email,
        string? nuevaClave, bool propio, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("El perfil debe actualizarse dentro de una transacción.");
        (nombre, email) = Validar(nombre, email);
        var cambioEmail = !string.Equals(usuario.Email, email, StringComparison.OrdinalIgnoreCase);
        var cambioNombre = !string.Equals(usuario.Nombre, nombre, StringComparison.Ordinal);
        var cambioClave = nuevaClave is not null;
        var existente = await usuarios.FindByEmailAsync(email);
        if (existente is not null && existente.Id != usuario.Id)
            throw new PerfilInvalidoException("email", ["Ese correo ya está registrado. No se fusionaron las cuentas."]);
        if (!cambioNombre && !cambioEmail && !cambioClave) return false;
        var antes = JsonSerializer.Serialize(new { nombre = usuario.Nombre, email = usuario.Email });
        if (cambioClave)
        {
            // El endpoint de perfil verifica primero la contraseña actual. No se admite este camino desde administración.
            if (!propio) throw new InvalidOperationException("La contraseña solo puede modificarse desde el perfil propio.");
            foreach (var validador in usuarios.PasswordValidators)
                Exigir(await validador.ValidateAsync(usuarios, usuario, nuevaClave!), "nuevaClave");
            usuario.PasswordHash = usuarios.PasswordHasher.HashPassword(usuario, nuevaClave!);
            usuario.RequiereCambioClave = false;
        }
        usuario.Nombre = nombre;
        if (cambioEmail)
        {
            // Se actualizan ambos campos juntos: Identity no debe permitir el correo antiguo como alias.
            usuario.Email = email;
            usuario.UserName = email;
            usuario.EmailConfirmed = false; // Cambiar el destino no demuestra posesión del nuevo buzón.
        }
        Exigir(await usuarios.UpdateAsync(usuario), "perfil");
        var reingreso = cambioEmail || cambioClave;
        if (reingreso)
        {
            await sesiones.InvalidarCredencialesAsync(usuario, ct);
            var ahora = reloj.GetUtcNow().UtcDateTime;
            foreach (var token in await db.TokensRecuperacionClave
                .Where(x => x.UsuarioId == usuario.Id && x.ConsumidoEn == null).ToListAsync(ct))
                token.Consumir(ahora);
            var cuentas = db.CuentasPortal.Where(x => x.UsuarioId == usuario.Id).Select(x => x.Id);
            foreach (var token in await db.TokensActivacionPortal
                .Where(x => cuentas.Contains(x.CuentaPortalId) && x.ConsumidoEn == null).ToListAsync(ct))
                token.Consumir(ahora);
        }
        auditoria.Registrar(new EventoAuditoriaNegocio("Usuario", usuario.Id.ToString(),
            propio ? "PERFIL_ACTUALIZADO" : "DATOS_USUARIO_ACTUALIZADOS", "OK", antes,
            JsonSerializer.Serialize(new { nombre, email, credencialesRenovadas = reingreso })));
        return reingreso;
    }

    private static void Exigir(IdentityResult resultado, string campo)
    {
        if (!resultado.Succeeded)
            throw new PerfilInvalidoException(campo, resultado.Errors.Select(x => x.Description).ToArray());
    }
}
