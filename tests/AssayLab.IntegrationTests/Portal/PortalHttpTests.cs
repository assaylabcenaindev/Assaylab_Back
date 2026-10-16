using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AssayLab.Api.Correo;
using AssayLab.Api.Identidad;
using AssayLab.Domain.Portal;
using AssayLab.Infrastructure.Correo;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Portal;

[Trait("Categoria", "HTTP")]
public sealed partial class PortalHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private const string ClaveInterna = "ClaveLocalPrueba!2026";
    private const string ClaveCliente = "PortalCliente!2026";

    [Fact]
    public async Task Portal_ActivaCuentaUnaVez_AislaClientesYRegistraDecisionIdempotente()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var interno = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "portal-secretaria", "SECRETARIA");
        await AutenticarAsync(interno, secretaria.Email!, ClaveInterna);

        var procesoA = await CrearYEmitirAsync(interno, fabrica.Services, "cliente-a", "portal-a@prueba.local");
        var procesoB = await CrearYEmitirAsync(interno, fabrica.Services, "cliente-b", "portal-b@prueba.local");

        string tokenA;
        await using (var db = fixture.CrearContexto())
        {
            Assert.Equal(2, await db.CuentasPortal.CountAsync());
            Assert.Equal(2, await db.CuentasPortalClientes.CountAsync());
            Assert.All(await db.TokensActivacionPortal.ToListAsync(), token => Assert.Matches("^[0-9a-f]{64}$", token.Hash));
        }
        tokenA = await LeerTokenActivacionAsync(fabrica.Services, "portal-a@prueba.local");
        Assert.DoesNotContain(tokenA, await LeerAuditoriaSerializadaAsync());

        using var clienteA = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await clienteA.PostAsJsonAsync("/api/v1/auth/login", new { email = "portal-a@prueba.local", clave = ClaveCliente })).StatusCode);
        var activar = await clienteA.PostAsJsonAsync("/api/v1/portal/activar", new { token = tokenA, nuevaClave = ClaveCliente });
        Assert.Equal(HttpStatusCode.NoContent, activar.StatusCode);
        var reutilizar = await clienteA.PostAsJsonAsync("/api/v1/portal/activar", new { token = tokenA, nuevaClave = ClaveCliente });
        Assert.Equal(HttpStatusCode.BadRequest, reutilizar.StatusCode);
        await AutenticarAsync(clienteA, "portal-a@prueba.local", ClaveCliente);

        var procesos = await clienteA.GetFromJsonAsync<IReadOnlyList<JsonProcesoResumen>>("/api/v1/portal/procesos");
        var propio = Assert.Single(procesos!);
        Assert.Equal(procesoA.NumeroOrden, propio.NumeroOrden);
        Assert.NotNull(propio.CotizacionVigente);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.GetAsync($"/api/v1/portal/procesos/{procesoB.NumeroOrden}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.GetAsync($"/api/v1/portal/cotizaciones/{procesoB.CotizacionId}/documento")).StatusCode);

        var sinComentario = CrearRespuesta(procesoA.CotizacionId, "decision-a", "RECOTIZAR", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await clienteA.SendAsync(sinComentario)).StatusCode);

        var aprobar = CrearRespuesta(procesoA.CotizacionId, "decision-a", "APROBAR", "Conforme");
        var aprobadaHttp = await clienteA.SendAsync(aprobar);
        Assert.Equal(HttpStatusCode.OK, aprobadaHttp.StatusCode);
        var aprobada = (await aprobadaHttp.Content.ReadFromJsonAsync<JsonRespuesta>())!;
        Assert.Equal("APROBAR", aprobada.Decision);
        Assert.Equal(HttpStatusCode.OK, (await clienteA.SendAsync(CrearRespuesta(procesoA.CotizacionId, "decision-a", "APROBAR", "Conforme"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await clienteA.SendAsync(CrearRespuesta(procesoA.CotizacionId, "decision-a", "RECHAZAR", null))).StatusCode);

        var detalle = await clienteA.GetFromJsonAsync<JsonProcesoDetalle>($"/api/v1/portal/procesos/{procesoA.NumeroOrden}");
        Assert.Equal("Aprobada", detalle!.Estado);
        Assert.Equal("APROBAR", Assert.Single(detalle.Cotizaciones).Decision);
        Assert.False(Assert.Single(detalle.Cotizaciones).PuedeResponder);
        Assert.Contains(detalle.LineaTiempo, x => x.Titulo == "Cotización aprobada");
    }

    [Fact]
    public async Task Emision_CorreoInterno_RechazaSinCrearCuentaNiEmitirParcialmente()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "colision-portal", "SECRETARIA", "colision@prueba.local");
        await AutenticarAsync(cliente, secretaria.Email!, ClaveInterna);
        var solicitud = await CrearSolicitudAsync(cliente, fabrica.Services, "colision", "colision@prueba.local");
        var crear = await cliente.PostAsJsonAsync($"/api/v1/solicitudes/{solicitud.Id}/cotizaciones", new { });
        var borrador = (await crear.Content.ReadFromJsonAsync<JsonCotizacion>())!;

        var emitir = CrearEmision(borrador.Id, borrador.Version, "emision-colision-interna");
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.SendAsync(emitir)).StatusCode);

        await using var db = fixture.CrearContexto();
        Assert.Empty(await db.CuentasPortal.ToListAsync());
        var persistida = await db.Cotizaciones.SingleAsync(x => x.Id == borrador.Id);
        Assert.Equal(Domain.Cotizaciones.EstadoCotizacion.Borrador, persistida.Estado);
        Assert.Null(persistida.DocumentoId);
    }

    private async Task PrepararBaseAsync()
    {
        await using var db = fixture.CrearContexto();
        await db.Database.MigrateAsync();
    }

    private static async Task<(string NumeroOrden, Guid CotizacionId)> CrearYEmitirAsync(HttpClient cliente, IServiceProvider servicios, string prefijo, string email)
    {
        var solicitud = await CrearSolicitudAsync(cliente, servicios, prefijo, email);
        var crear = await cliente.PostAsJsonAsync($"/api/v1/solicitudes/{solicitud.Id}/cotizaciones", new { });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var borrador = (await crear.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        var emitir = await cliente.SendAsync(CrearEmision(borrador.Id, borrador.Version, $"emitir-{prefijo}"));
        Assert.Equal(HttpStatusCode.OK, emitir.StatusCode);
        var emitida = (await emitir.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        return (solicitud.NumeroOrden, emitida.Id);
    }

    private static async Task<JsonSolicitud> CrearSolicitudAsync(HttpClient cliente, IServiceProvider servicios, string prefijo, string email)
    {
        Guid casoEstudioId;
        Guid analisisId;
        using (var alcance = servicios.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var relacion = await db.CasoEstudioAnalisis.AsNoTracking().FirstAsync();
            casoEstudioId = relacion.CasoEstudioId;
            analisisId = relacion.AnalisisId;
        }
        var crear = await cliente.PostAsJsonAsync("/api/v1/solicitudes", new
        {
            cliente = new
            {
                identificacion = $"09{Random.Shared.Next(10000000, 99999999)}",
                razonSocial = $"Cliente {prefijo}",
                email,
                direccion = "Dirección sintética",
            },
            datosInforme = new { razonSocial = $"Cliente {prefijo}", destinatario = "Calidad", email },
            tipoServicio = "FISICOQUIMICO",
            casoEstudioId,
            muestras = new[] { new { nombre = "Muestra sintética", matriz = "Agua", cantidad = "1 L" } },
            analisisIds = new[] { analisisId },
        });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var solicitud = (await crear.Content.ReadFromJsonAsync<JsonSolicitud>())!;
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsync($"/api/v1/solicitudes/{solicitud.Id}/validar", null)).StatusCode);
        return solicitud;
    }

    private static async Task<UsuarioAssayLab> CrearUsuarioAsync(IServiceProvider servicios, string prefijo, string rol, string? emailFijo = null)
    {
        using var scope = servicios.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var email = emailFijo ?? $"{prefijo}-{Guid.CreateVersion7()}@prueba.local";
        var user = new UsuarioAssayLab { Id = Guid.CreateVersion7(), UserName = email, Email = email, EmailConfirmed = true, Nombre = prefijo, LockoutEnabled = true };
        Assert.True((await users.CreateAsync(user, ClaveInterna)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, rol)).Succeeded);
        return user;
    }

    private static async Task AutenticarAsync(HttpClient cliente, string email, string clave)
    {
        cliente.DefaultRequestHeaders.Authorization = null;
        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email, clave });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);
    }

    private static HttpRequestMessage CrearEmision(Guid id, uint version, string clave)
    {
        var mensaje = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/cotizaciones/{id}/emitir");
        mensaje.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        mensaje.Headers.TryAddWithoutValidation("Idempotency-Key", clave);
        return mensaje;
    }

    private static HttpRequestMessage CrearRespuesta(Guid id, string clave, string decision, string? comentario)
    {
        var mensaje = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/portal/cotizaciones/{id}/respuesta")
        {
            Content = JsonContent.Create(new { decision, comentario }),
        };
        mensaje.Headers.TryAddWithoutValidation("Idempotency-Key", clave);
        return mensaje;
    }

    private static async Task<string> LeerTokenActivacionAsync(IServiceProvider servicios, string destinatario)
    {
        using var scope = servicios.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        var bandeja = scope.ServiceProvider.GetRequiredService<ServicioBandejaCorreo>();
        var correo = await db.CorreosSalida.Include(x => x.Plantilla)
            .SingleAsync(x => x.Destinatario == destinatario && x.Plantilla.Tipo == TipoPlantillaCorreo.Activacion);
        var cuerpo = bandeja.Desproteger(correo).CuerpoTexto;
        var coincidencia = TokenRegex().Match(cuerpo);
        Assert.True(coincidencia.Success);
        return Uri.UnescapeDataString(coincidencia.Groups[1].Value);
    }

    private async Task<string> LeerAuditoriaSerializadaAsync()
    {
        await using var db = fixture.CrearContexto();
        var valores = await db.AuditoriaEventos.AsNoTracking()
            .Select(x => new { x.AntesJson, x.DespuesJson })
            .ToListAsync();
        return string.Join('|', valores.Select(x => (x.AntesJson ?? "") + (x.DespuesJson ?? "")));
    }

    [GeneratedRegex(@"token=([A-Za-z0-9_-]+)", RegexOptions.CultureInvariant)]
    private static partial Regex TokenRegex();

    private sealed record JsonSolicitud(Guid Id, string NumeroOrden);
    private sealed record JsonCotizacion(Guid Id, uint Version);
    private sealed record JsonCotizacionResumen(Guid Id, string? Decision);
    private sealed record JsonProcesoResumen(string NumeroOrden, JsonCotizacionResumen? CotizacionVigente);
    private sealed record JsonCotizacionDetalle(Guid Id, string? Decision, bool PuedeResponder);
    private sealed record JsonHito(string Titulo);
    private sealed record JsonProcesoDetalle(string NumeroOrden, string Estado, IReadOnlyList<JsonCotizacionDetalle> Cotizaciones, IReadOnlyList<JsonHito> LineaTiempo);
    private sealed record JsonRespuesta(Guid Id, string Decision);
}
