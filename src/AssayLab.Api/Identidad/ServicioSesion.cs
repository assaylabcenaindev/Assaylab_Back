using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace AssayLab.Api.Identidad;

public sealed class ServicioSesion(UserManager<UsuarioAssayLab> usuarios, AssayLabDbContext db, IConfiguration configuracion, TimeProvider reloj)
{
    public async Task<SesionRespuesta> CrearAsync(
        UsuarioAssayLab usuario,
        HttpResponse respuesta,
        CancellationToken ct,
        string? familia = null)
    {
        var roles = await usuarios.GetRolesAsync(usuario);
        var permisos = await ObtenerPermisosAsync(roles);
        var minutos = configuracion.GetValue("Identidad:Jwt:MinutosAcceso", 15);
        var expira = reloj.GetUtcNow().AddMinutes(minutos);
        var clave = configuracion["Identidad:Jwt:Clave"] ?? throw new InvalidOperationException("La clave JWT no está configurada.");
        if (clave.Length < 32) throw new InvalidOperationException("La clave JWT debe tener al menos 32 caracteres.");
        var claims = new List<Claim> { new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()), new(ClaimTypes.NameIdentifier, usuario.Id.ToString()), new(JwtRegisteredClaimNames.Email, usuario.Email!), new(ClaimTypes.Name, usuario.Nombre) };
        claims.AddRange(roles.Select(rol => new Claim(ClaimTypes.Role, rol)));
        claims.AddRange(permisos.Select(permiso => new Claim("permiso", permiso)));
        var token = new JwtSecurityToken(claims: claims, expires: expira.UtcDateTime, signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave)), SecurityAlgorithms.HmacSha256));
        var refresh = Convert.ToHexString(RandomNumberGenerator.GetBytes(48));
        var familiaToken = familia ?? Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        db.TokensActualizacion.Add(new TokenActualizacion(usuario.Id, Hash(refresh), familiaToken, reloj.GetUtcNow().AddDays(7).UtcDateTime));
        await db.SaveChangesAsync(ct);
        respuesta.Cookies.Append("assaylab_refresh", refresh, new CookieOptions { HttpOnly = true, Secure = !EsDesarrollo(), SameSite = SameSiteMode.Strict, Path = "/api/v1/auth", MaxAge = TimeSpan.FromDays(7) });
        return new SesionRespuesta(new JwtSecurityTokenHandler().WriteToken(token), minutos * 60, new UsuarioRespuesta(usuario.Id, usuario.Nombre, usuario.Email!, roles.ToArray(), permisos, usuario.RequiereCambioClave, usuario.LockoutEnd is null));
    }

    public async Task<SesionRespuesta?> RotarAsync(string? token, HttpResponse respuesta, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var hash = Hash(token);
        // El bloqueo de fila mantiene juntas la invalidación del token recibido y
        // la emisión de su descendiente. Así, dos solicitudes concurrentes no
        // pueden observar el mismo refresh como activo.
        var actual = await db.TokensActualizacion
            .FromSqlInterpolated($"SELECT * FROM assaylab.token_actualizacion WHERE hash = {hash} FOR UPDATE")
            .SingleOrDefaultAsync(ct);
        if (actual is null)
        {
            await transaccion.CommitAsync(ct);
            return null;
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (!actual.EstaActivo(ahora))
        {
            foreach (var tokenFamilia in db.TokensActualizacion.Where(x => x.Familia == actual.Familia && x.RevocadoEn == null))
                tokenFamilia.Revocar(ahora);
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return null;
        }

        actual.Revocar(ahora);
        await db.SaveChangesAsync(ct);
        var usuario = await usuarios.FindByIdAsync(actual.UsuarioId.ToString());
        var sesion = usuario is null || !usuario.LockoutEnabled || await usuarios.IsLockedOutAsync(usuario)
            ? null
            : await CrearAsync(usuario, respuesta, ct, actual.Familia);
        await transaccion.CommitAsync(ct);
        return sesion;
    }

    public async Task RevocarAsync(string? token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token)) return;
        var actual = await db.TokensActualizacion.SingleOrDefaultAsync(x => x.Hash == Hash(token), ct);
        if (actual is null) return;
        actual.Revocar(reloj.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyCollection<string>> ObtenerPermisosAsync(IEnumerable<string> roles)
        => roles.SelectMany(rol => Permisos.Roles.TryGetValue(rol, out var permisos) ? permisos : []).Distinct(StringComparer.Ordinal).Order().ToArray();

    private bool EsDesarrollo() => string.Equals(configuracion["ASPNETCORE_ENVIRONMENT"] ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase);
    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
