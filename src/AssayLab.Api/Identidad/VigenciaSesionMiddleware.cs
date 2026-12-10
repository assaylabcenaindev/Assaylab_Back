using System.Security.Claims;
using AssayLab.Api.Persistencia;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Identidad;

/// <summary>La huella de sesión cambia con las credenciales; un JWT anterior no sigue funcionando hasta su expiración.</summary>
public sealed class VigenciaSesionMiddleware(RequestDelegate siguiente)
{
    public async Task InvokeAsync(HttpContext http)
    {
        if (http.User.Identity?.IsAuthenticated == true)
        {
            var texto = http.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? http.User.FindFirstValue("sub");
            var huella = http.User.FindFirstValue("sv");
            if (!Guid.TryParse(texto, out var id) || string.IsNullOrEmpty(huella))
            {
                http.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }
            var scopes = http.RequestServices.GetRequiredService<IServiceScopeFactory>();
            var actual = await ReintentoPostgreSql.EjecutarAsync(async () =>
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AssayLabDbContext>();
                return await db.Users.AsNoTracking().Where(x => x.Id == id)
                    .Select(x => x.SecurityStamp).SingleOrDefaultAsync(http.RequestAborted);
            }, http.RequestAborted);
            if (!ServicioSesion.HuellaVigente(huella, actual))
            {
                http.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }
        }
        await siguiente(http);
    }
}
