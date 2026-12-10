using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AssayLab.Api.Correo;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Identidad;

public sealed class ServicioRecuperacionClave(
    UserManager<UsuarioAssayLab> usuarios,
    AssayLabDbContext db,
    TimeProvider reloj,
    IConfiguration configuracion,
    IAuditoria auditoria,
    ServicioBandejaCorreo bandejaCorreo,
    ServicioSesion sesiones)
{
    public async Task SolicitarAsync(string email, CancellationToken ct)
        => await SolicitarAsync(email, esConfiguracionUsuario: false, ct);

    public async Task SolicitarConfiguracionUsuarioAsync(string email, CancellationToken ct)
        => await SolicitarAsync(email, esConfiguracionUsuario: true, ct);

    private async Task SolicitarAsync(string email, bool esConfiguracionUsuario, CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var usuario = await usuarios.FindByEmailAsync(email.Trim());
        if (usuario is null || await usuarios.IsLockedOutAsync(usuario))
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", "desconocido", "RECUPERACION_SOLICITADA", "RECHAZADO", DespuesJson: JsonSerializer.Serialize(new { motivo = usuario is null ? "usuario_no_encontrado" : "usuario_bloqueado" })));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return;
        }

        var token = await usuarios.GeneratePasswordResetTokenAsync(usuario);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var anteriores = await db.TokensRecuperacionClave
            .Where(x => x.UsuarioId == usuario.Id && x.ConsumidoEn == null)
            .ToListAsync(ct);
        foreach (var anterior in anteriores) anterior.Consumir(ahora);
        var solicitud = new TokenRecuperacionClave(usuario.Id, Hash(token), ahora.AddMinutes(configuracion.GetValue("Identidad:Recuperacion:MinutosVigencia", 30)));
        db.TokensRecuperacionClave.Add(solicitud);
        if (esConfiguracionUsuario)
            await bandejaCorreo.EncolarConfiguracionUsuarioAsync(usuario.Email!, usuario.Nombre, token, solicitud.Id, ct);
        else
            await bandejaCorreo.EncolarRecuperacionAsync(usuario.Email!, usuario.Nombre, token, solicitud.Id, ct);
        auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", usuario.Id.ToString(), "RECUPERACION_SOLICITADA", "OK"));
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
    }

    public async Task<bool> RestablecerAsync(string token, string nuevaClave, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", "desconocido", "CLAVE_RESTABLECIDA", "RECHAZADO", DespuesJson: "{\"motivo\":\"token_ausente\"}"));
            await db.SaveChangesAsync(ct);
            return false;
        }
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var titular = await db.TokensRecuperacionClave.AsNoTracking().Where(x => x.Hash == Hash(token))
            .Select(x => (Guid?)x.UsuarioId).SingleOrDefaultAsync(ct);
        if (titular is { } usuarioId) await sesiones.BloquearUsuarioAsync(usuarioId, ct);
        var solicitud = await db.TokensRecuperacionClave
            .FromSqlInterpolated($"SELECT * FROM assaylab.token_recuperacion_clave WHERE hash = {Hash(token)} FOR UPDATE")
            .SingleOrDefaultAsync(ct);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (solicitud is null || !solicitud.EstaActivo(ahora))
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", "desconocido", "CLAVE_RESTABLECIDA", "RECHAZADO", DespuesJson: "{\"motivo\":\"token_invalido\"}"));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return false;
        }
        var usuario = await usuarios.FindByIdAsync(solicitud.UsuarioId.ToString());
        if (usuario is null || await usuarios.IsLockedOutAsync(usuario))
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", solicitud.UsuarioId.ToString(), "CLAVE_RESTABLECIDA", "RECHAZADO", DespuesJson: "{\"motivo\":\"usuario_invalido\"}"));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return false;
        }
        var resultado = await usuarios.ResetPasswordAsync(usuario, token, nuevaClave);
        if (!resultado.Succeeded)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", usuario.Id.ToString(), "CLAVE_RESTABLECIDA", "RECHAZADO", DespuesJson: JsonSerializer.Serialize(new { motivo = "clave_no_valida" })));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return false;
        }
        solicitud.Consumir(ahora);
        usuario.RequiereCambioClave = false;
        await usuarios.UpdateAsync(usuario);
        await sesiones.InvalidarCredencialesAsync(usuario, ct);
        auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", usuario.Id.ToString(), "CLAVE_RESTABLECIDA", "OK"));
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return true;
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
