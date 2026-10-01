using System.Security.Cryptography;
using System.Text;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Identidad;

public sealed class ServicioRecuperacionClave(
    UserManager<UsuarioAssayLab> usuarios,
    AssayLabDbContext db,
    TimeProvider reloj,
    IConfiguration configuracion)
{
    public async Task<string?> SolicitarAsync(string email, CancellationToken ct)
    {
        var usuario = await usuarios.FindByEmailAsync(email.Trim());
        if (usuario is null || await usuarios.IsLockedOutAsync(usuario)) return null;

        var token = await usuarios.GeneratePasswordResetTokenAsync(usuario);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var anteriores = await db.TokensRecuperacionClave
            .Where(x => x.UsuarioId == usuario.Id && x.ConsumidoEn == null)
            .ToListAsync(ct);
        foreach (var anterior in anteriores) anterior.Consumir(ahora);
        db.TokensRecuperacionClave.Add(new TokenRecuperacionClave(usuario.Id, Hash(token), ahora.AddMinutes(configuracion.GetValue("Identidad:Recuperacion:MinutosVigencia", 30))));
        await db.SaveChangesAsync(ct);

        return configuracion.GetValue("Identidad:Recuperacion:DevolverTokenEnDesarrollo", false)
            && string.Equals(configuracion["ASPNETCORE_ENVIRONMENT"] ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase)
            ? token
            : null;
    }

    public async Task<bool> RestablecerAsync(string token, string nuevaClave, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token)) return false;
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var solicitud = await db.TokensRecuperacionClave
            .FromSqlInterpolated($"SELECT * FROM assaylab.token_recuperacion_clave WHERE hash = {Hash(token)} FOR UPDATE")
            .SingleOrDefaultAsync(ct);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (solicitud is null || !solicitud.EstaActivo(ahora)) return false;
        var usuario = await usuarios.FindByIdAsync(solicitud.UsuarioId.ToString());
        if (usuario is null || await usuarios.IsLockedOutAsync(usuario)) return false;
        var resultado = await usuarios.ResetPasswordAsync(usuario, token, nuevaClave);
        if (!resultado.Succeeded) return false;
        solicitud.Consumir(ahora);
        usuario.RequiereCambioClave = false;
        await usuarios.UpdateAsync(usuario);
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return true;
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
