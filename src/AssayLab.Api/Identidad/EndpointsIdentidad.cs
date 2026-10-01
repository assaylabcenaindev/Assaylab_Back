using System.Security.Claims;
using AssayLab.Infrastructure.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace AssayLab.Api.Identidad;

public static class EndpointsIdentidad
{
    public static IEndpointRouteBuilder MapearIdentidad(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/v1/auth").WithTags("Identidad");
        auth.MapPost("/login", async (CredencialesLogin entrada, UserManager<UsuarioAssayLab> usuarios, ServicioSesion sesiones, HttpResponse respuesta, CancellationToken ct) =>
        {
            var usuario = await usuarios.FindByEmailAsync(entrada.Email.Trim());
            if (usuario is null || await usuarios.IsLockedOutAsync(usuario) || !await usuarios.CheckPasswordAsync(usuario, entrada.Clave))
            {
                if (usuario is not null) await usuarios.AccessFailedAsync(usuario);
                return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Credenciales no válidas.");
            }
            await usuarios.ResetAccessFailedCountAsync(usuario);
            return Results.Ok(await sesiones.CrearAsync(usuario, respuesta, ct));
        }).AllowAnonymous();
        auth.MapPost("/refresh", async (HttpRequest solicitud, HttpResponse respuesta, ServicioSesion sesiones, CancellationToken ct) =>
        {
            var sesion = await sesiones.RotarAsync(solicitud.Cookies["assaylab_refresh"], respuesta, ct);
            return sesion is null ? Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Sesión no válida.") : Results.Ok(sesion);
        }).AllowAnonymous();
        auth.MapPost("/logout", async (HttpRequest solicitud, HttpResponse respuesta, ServicioSesion sesiones, CancellationToken ct) =>
        {
            await sesiones.RevocarAsync(solicitud.Cookies["assaylab_refresh"], ct);
            respuesta.Cookies.Delete("assaylab_refresh", new CookieOptions { Path = "/api/v1/auth" });
            return Results.NoContent();
        }).AllowAnonymous();
        auth.MapGet("/me", async (ClaimsPrincipal principal, UserManager<UsuarioAssayLab> usuarios, ServicioSesion sesiones) =>
        {
            var id = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
            var usuario = id is null ? null : await usuarios.FindByIdAsync(id);
            if (usuario is null) return Results.Unauthorized();
            var roles = await usuarios.GetRolesAsync(usuario);
            return Results.Ok(new UsuarioRespuesta(usuario.Id, usuario.Nombre, usuario.Email!, roles.ToArray(), await sesiones.ObtenerPermisosAsync(roles), usuario.RequiereCambioClave, usuario.LockoutEnd is null));
        }).RequireAuthorization();
        auth.MapPost("/cambiar-clave", async (CambioClave entrada, ClaimsPrincipal principal, UserManager<UsuarioAssayLab> usuarios) =>
        {
            var id = principal.FindFirstValue("sub"); var usuario = id is null ? null : await usuarios.FindByIdAsync(id);
            if (usuario is null) return Results.Unauthorized();
            var resultado = await usuarios.ChangePasswordAsync(usuario, entrada.ClaveActual, entrada.NuevaClave);
            if (!resultado.Succeeded) return Results.ValidationProblem(new Dictionary<string, string[]> { ["clave"] = resultado.Errors.Select(x => x.Description).ToArray() });
            usuario.RequiereCambioClave = false; await usuarios.UpdateAsync(usuario); return Results.NoContent();
        }).RequireAuthorization();
        auth.MapPost("/recuperar", async (RecuperarClave entrada, ServicioRecuperacionClave recuperacion, CancellationToken ct) =>
        {
            var token = await recuperacion.SolicitarAsync(entrada.Email, ct);
            return Results.Accepted(value: token is null ? null : new { token });
        }).AllowAnonymous();
        auth.MapPost("/restablecer", async (RestablecerClave entrada, ServicioRecuperacionClave recuperacion, CancellationToken ct) =>
            await recuperacion.RestablecerAsync(entrada.Token, entrada.NuevaClave, ct)
                ? Results.NoContent()
                : Results.ValidationProblem(new Dictionary<string, string[]> { ["token"] = ["El token no es válido, expiró o ya fue utilizado."] })).AllowAnonymous();

        var gestion = app.MapGroup("/api/v1/usuarios").WithTags("Usuarios").RequireAuthorization(Permisos.GestionarUsuarios);
        gestion.MapGet("/", async (UserManager<UsuarioAssayLab> usuarios, ServicioSesion sesiones) =>
        {
            var lista = usuarios.Users.OrderBy(x => x.Email).ToArray();
            var resultado = new List<UsuarioRespuesta>();
            foreach (var usuario in lista) { var roles = await usuarios.GetRolesAsync(usuario); resultado.Add(new(usuario.Id, usuario.Nombre, usuario.Email!, roles.ToArray(), await sesiones.ObtenerPermisosAsync(roles), usuario.RequiereCambioClave, usuario.LockoutEnd is null)); }
            return Results.Ok(resultado);
        });
        gestion.MapPost("/", async (CrearUsuario entrada, UserManager<UsuarioAssayLab> usuarios) =>
        {
            if (entrada.Roles.Count == 0 || entrada.Roles.Any(rol => !Permisos.Roles.ContainsKey(rol))) return Results.ValidationProblem(new Dictionary<string, string[]> { ["roles"] = ["Se debe indicar al menos un rol válido."] });
            var usuario = new UsuarioAssayLab { Id = Guid.CreateVersion7(), Nombre = entrada.Nombre.Trim(), Email = entrada.Email.Trim(), UserName = entrada.Email.Trim(), EmailConfirmed = true, RequiereCambioClave = true, LockoutEnabled = true };
            var resultado = await usuarios.CreateAsync(usuario, entrada.ClaveInicial);
            if (!resultado.Succeeded) return Results.ValidationProblem(new Dictionary<string, string[]> { ["usuario"] = resultado.Errors.Select(x => x.Description).ToArray() });
            await usuarios.AddToRolesAsync(usuario, entrada.Roles); return Results.Created($"/api/v1/usuarios/{usuario.Id}", new { usuario.Id });
        });
        gestion.MapPut("/{id:guid}", async (Guid id, EditarUsuario entrada, UserManager<UsuarioAssayLab> usuarios) =>
        {
            var usuario = await usuarios.FindByIdAsync(id.ToString()); if (usuario is null) return Results.NotFound();
            if (entrada.Roles.Count == 0 || entrada.Roles.Any(rol => !Permisos.Roles.ContainsKey(rol))) return Results.ValidationProblem(new Dictionary<string, string[]> { ["roles"] = ["Se debe indicar al menos un rol válido."] });
            usuario.Nombre = entrada.Nombre.Trim(); usuario.LockoutEnd = entrada.Activo ? null : DateTimeOffset.MaxValue;
            await usuarios.UpdateAsync(usuario); var actuales = await usuarios.GetRolesAsync(usuario); await usuarios.RemoveFromRolesAsync(usuario, actuales); await usuarios.AddToRolesAsync(usuario, entrada.Roles); return Results.NoContent();
        });
        gestion.MapPost("/{id:guid}/deshabilitar", async (Guid id, UserManager<UsuarioAssayLab> usuarios) =>
        {
            var usuario = await usuarios.FindByIdAsync(id.ToString()); if (usuario is null) return Results.NotFound(); usuario.LockoutEnd = DateTimeOffset.MaxValue; await usuarios.UpdateAsync(usuario); return Results.NoContent();
        });
        return app;
    }
}
