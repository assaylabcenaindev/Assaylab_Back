using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace AssayLab.Api.Identidad;

public sealed class ServicioSesion(UserManager<UsuarioAssayLab> usuarios, AssayLabDbContext db, IConfiguration configuracion, TimeProvider reloj, IAuditoria auditoria)
{
    public async Task<SesionRespuesta> CrearAsync(
        UsuarioAssayLab usuario,
        HttpResponse respuesta,
        CancellationToken ct,
        string? familia = null)
    {
        var roles = await usuarios.GetRolesAsync(usuario);
        respuesta.HttpContext.Items["AuditoriaUsuarioAutenticado"] = usuario.Id;
        respuesta.HttpContext.Items["AuditoriaRolesVigentes"] = roles.Order(StringComparer.Ordinal).ToArray();
        var permisos = await ObtenerPermisosAsync(roles);
        var minutos = configuracion.GetValue("Identidad:Jwt:MinutosAcceso", 15);
        var expira = reloj.GetUtcNow().AddMinutes(minutos);
        var clave = configuracion["Identidad:Jwt:Clave"] ?? throw new InvalidOperationException("La clave JWT no está configurada.");
        if (clave.Length < 32) throw new InvalidOperationException("La clave JWT debe tener al menos 32 caracteres.");
        var claims = new List<Claim> { new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()), new(ClaimTypes.NameIdentifier, usuario.Id.ToString()), new(JwtRegisteredClaimNames.Email, usuario.Email!), new(ClaimTypes.Name, usuario.Nombre) };
        claims.Add(new Claim("sv", HuellaSesion(usuario.SecurityStamp ?? throw new InvalidOperationException("La cuenta no tiene vigencia de sesión."))));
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
        if (string.IsNullOrWhiteSpace(token))
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", "desconocido", "REFRESH_FALLIDO", "RECHAZADO", DespuesJson: "{\"motivo\":\"cookie_ausente\"}"));
            await db.SaveChangesAsync(ct);
            return null;
        }
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var hash = Hash(token);
        var titular = await db.TokensActualizacion.AsNoTracking().Where(x => x.Hash == hash)
            .Select(x => (Guid?)x.UsuarioId).SingleOrDefaultAsync(ct);
        // Mismo orden de bloqueo que la edición de credenciales: usuario antes de tokens.
        if (titular is { } usuarioId) await BloquearUsuarioAsync(usuarioId, ct);
        // El bloqueo de fila mantiene juntas la invalidación del token recibido y
        // la emisión de su descendiente. Así, dos solicitudes concurrentes no
        // pueden observar el mismo refresh como activo.
        var actual = await db.TokensActualizacion
            .FromSqlInterpolated($"SELECT * FROM assaylab.token_actualizacion WHERE hash = {hash} FOR UPDATE")
            .SingleOrDefaultAsync(ct);
        if (actual is null)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", "desconocido", "REFRESH_FALLIDO", "RECHAZADO", DespuesJson: "{\"motivo\":\"token_no_encontrado\"}"));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return null;
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (!actual.EstaActivo(ahora))
        {
            foreach (var tokenFamilia in db.TokensActualizacion.Where(x => x.Familia == actual.Familia && x.RevocadoEn == null))
                tokenFamilia.Revocar(ahora);
            auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", actual.UsuarioId.ToString(), "REFRESH_REUTILIZADO", "RECHAZADO", DespuesJson: JsonSerializer.Serialize(new { motivo = "token_inactivo" })));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return null;
        }

        actual.Revocar(ahora);
        await db.SaveChangesAsync(ct);
        var usuario = await usuarios.FindByIdAsync(actual.UsuarioId.ToString());
        var sesion = usuario is null || await usuarios.IsLockedOutAsync(usuario)
            ? null
            : await CrearAsync(usuario, respuesta, ct, actual.Familia);
        auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", actual.UsuarioId.ToString(), "REFRESH_EXITOSO", sesion is null ? "RECHAZADO" : "OK", DespuesJson: JsonSerializer.Serialize(new { emitida = sesion is not null })));
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return sesion;
    }

    public async Task RevocarAsync(string? token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", "desconocido", "LOGOUT", "OK", DespuesJson: "{\"motivo\":\"cookie_ausente\"}"));
            await db.SaveChangesAsync(ct);
            return;
        }
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var actual = await db.TokensActualizacion.SingleOrDefaultAsync(x => x.Hash == Hash(token), ct);
        if (actual is null)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", "desconocido", "LOGOUT", "OK", DespuesJson: "{\"motivo\":\"token_no_encontrado\"}"));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return;
        }
        actual.Revocar(reloj.GetUtcNow().UtcDateTime);
        auditoria.Registrar(new EventoAuditoriaNegocio("Identidad", actual.UsuarioId.ToString(), "LOGOUT", "OK"));
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
    }

    public async Task RevocarUsuarioAsync(Guid usuarioId, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var activos = await db.TokensActualizacion
            .Where(x => x.UsuarioId == usuarioId && x.RevocadoEn == null && x.ExpiraEn > ahora)
            .ToListAsync(ct);
        foreach (var token in activos)
        {
            token.Revocar(ahora);
        }
    }

    public async Task<IReadOnlyCollection<string>> ObtenerPermisosAsync(IEnumerable<string> roles)
        => await PermisosRoles.ObtenerAsync(db, roles);

    public async Task InvalidarCredencialesAsync(UsuarioAssayLab usuario, CancellationToken ct)
    {
        var resultado = await usuarios.UpdateSecurityStampAsync(usuario);
        if (!resultado.Succeeded) throw new InvalidOperationException("No fue posible invalidar las sesiones anteriores.");
        await RevocarUsuarioAsync(usuario.Id, ct);
    }

    public async Task<UsuarioAssayLab?> BloquearUsuarioAsync(Guid id, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("El bloqueo de la cuenta requiere una transacción.");
        var usuario = await db.Users.FromSqlInterpolated($"SELECT * FROM assaylab.usuario WHERE id = {id} FOR UPDATE")
            .SingleOrDefaultAsync(ct);
        if (usuario is not null) await db.Entry(usuario).ReloadAsync(ct);
        return usuario;
    }

    public static string HuellaSesion(string sello) => Hash("assaylab-sesion:" + sello);
    public static bool HuellaVigente(string? recibida, string? sello) =>
        !string.IsNullOrEmpty(recibida) && !string.IsNullOrEmpty(sello)
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(recibida), Encoding.UTF8.GetBytes(HuellaSesion(sello)));

    private bool EsDesarrollo() => string.Equals(configuracion["ASPNETCORE_ENVIRONMENT"] ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase);
    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
