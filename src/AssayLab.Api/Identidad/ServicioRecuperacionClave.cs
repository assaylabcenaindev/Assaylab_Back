using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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
    IAuditoria auditoria)
{
    public async Task<string?> SolicitarAsync(string email, CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var usuario = await usuarios.FindByEmailAsync(email.Trim());
        if (usuario is null || await usuarios.IsLockedOutAsync(usuario))
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", "desconocido", "RECUPERACION_SOLICITADA", "RECHAZADO", DespuesJson: JsonSerializer.Serialize(new { motivo = usuario is null ? "usuario_no_encontrado" : "usuario_bloqueado" })));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return null;
        }

        var token = await usuarios.GeneratePasswordResetTokenAsync(usuario);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var anteriores = await db.TokensRecuperacionClave
            .Where(x => x.UsuarioId == usuario.Id && x.ConsumidoEn == null)
            .ToListAsync(ct);
        foreach (var anterior in anteriores) anterior.Consumir(ahora);
        db.TokensRecuperacionClave.Add(new TokenRecuperacionClave(usuario.Id, Hash(token), ahora.AddMinutes(configuracion.GetValue("Identidad:Recuperacion:MinutosVigencia", 30))));
        auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", usuario.Id.ToString(), "RECUPERACION_SOLICITADA", "OK"));
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        return configuracion.GetValue("Identidad:Recuperacion:DevolverTokenEnDesarrollo", false)
            && string.Equals(configuracion["ASPNETCORE_ENVIRONMENT"] ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase)
            ? token
            : null;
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
        auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", usuario.Id.ToString(), "CLAVE_RESTABLECIDA", "OK"));
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return true;
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
