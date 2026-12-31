using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AssayLab.Api.Correo;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Infrastructure.Correo;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Portal;

public sealed partial class PortalHttpTests
{
    private async Task ComprobarVistaPreviaSinLogosAsync(Guid informeId)
    {
        await using var db = fixture.CrearContexto();
        var documentoId = await db.InformesResultados.Where(x => x.Id == informeId).Select(x => x.VistaPreviaDocumentoId).SingleAsync();
        var origen = await db.ArchivosDocumento.Where(x => x.Id == documentoId).Select(x => x.OrigenGeneracionJson).SingleAsync();
        using var json = JsonDocument.Parse(origen!);
        using var opciones = JsonDocument.Parse(json.RootElement.GetProperty("opcionesJson").GetString()!);
        Assert.True(opciones.RootElement.GetProperty("vistaPrevia").GetBoolean());
        Assert.False(opciones.RootElement.GetProperty("mostrarLogo").GetBoolean());
    }

    [Fact]
    public async Task AccesoPendiente_ReenviaActivacionUnaVez_ConservaCotizacionYAudita()
    {
        await PrepararBaseAsync();
        using var fabrica = new Persistencia.FabricaApi(fixture.Conexion, "Development");
        using var interno = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "acceso-reenvio", "SECRETARIA");
        await AutenticarAsync(interno, secretaria.Email!, ClaveInterna);
        var email = $"acceso-{Guid.CreateVersion7()}@prueba.local";
        var proceso = await CrearYEmitirAsync(interno, fabrica.Services, "acceso-nuevo", email);
        string estadoOriginal;
        await using (var db = fixture.CrearContexto())
        {
            estadoOriginal = JsonSerializer.Serialize(await db.Cotizaciones.Where(x => x.Id == proceso.CotizacionId)
                .Select(x => new { x.Id, x.NumeroVersion, x.DocumentoId, x.Estado, x.Total }).SingleAsync());
            var cuenta = await db.CuentasPortal.Join(db.Users.Where(x => x.Email == email), x => x.UsuarioId, x => x.Id, (c, _) => c).SingleAsync();
            await db.TokensActivacionPortal.Where(x => x.CuentaPortalId == cuenta.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.ExpiraEn, DateTime.UtcNow.AddHours(-1)));
        }
        HttpRequestMessage Reenvio(string clave)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/procesos/{proceso.NumeroOrden}/reenviar-acceso");
            request.Headers.Add("Idempotency-Key", clave);
            return request;
        }
        var respuestas = await Task.WhenAll(interno.SendAsync(Reenvio("acceso-idempotente")), interno.SendAsync(Reenvio("acceso-idempotente")));
        Assert.All(respuestas, r => Assert.Equal(HttpStatusCode.Accepted, r.StatusCode));
        string token;
        using (var scope = fabrica.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var correo = await db.CorreosSalida.SingleAsync(x => x.ClaveIdempotencia.EndsWith(":acceso-idempotente"));
            Assert.Equal(email, correo.Destinatario);
            var cuerpo = scope.ServiceProvider.GetRequiredService<ServicioBandejaCorreo>().Desproteger(correo).CuerpoTexto;
            Assert.Contains("returnUrl=%2Fportal%2Fprocesos%2F", cuerpo, StringComparison.Ordinal);
            token = Uri.UnescapeDataString(TokenRegex().Match(cuerpo).Groups[1].Value);
            Assert.NotEmpty(token);
            Assert.Equal(estadoOriginal, JsonSerializer.Serialize(await db.Cotizaciones.Where(x => x.Id == proceso.CotizacionId)
                .Select(x => new { x.Id, x.NumeroVersion, x.DocumentoId, x.Estado, x.Total }).SingleAsync()));
            Assert.Equal(1, await db.AuditoriaEventos.CountAsync(x => x.Accion == "CUENTA_PORTAL_ACTIVACION_REENVIADA"));
            Assert.Equal(1, await db.CorreosSalida.CountAsync(x => x.Destinatario == email && x.Plantilla.Tipo == TipoPlantillaCorreo.Cotizacion));
        }
        Assert.DoesNotContain(token, await LeerAuditoriaSerializadaAsync());
        using var cliente = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.NoContent, (await cliente.PostAsJsonAsync("/api/v1/portal/activar", new { token, nuevaClave = ClaveCliente })).StatusCode);
        await AutenticarAsync(cliente, email, ClaveCliente);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync($"/api/v1/portal/procesos/{proceso.NumeroOrden}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync($"/api/v1/portal/cotizaciones/{proceso.CotizacionId}/documento")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.SendAsync(Reenvio("cliente-no-autorizado"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await interno.SendAsync(Reenvio("ya-activada"))).StatusCode);
        await using var final = fixture.CrearContexto();
        Assert.Equal(2, await final.CorreosSalida.CountAsync(x => x.Destinatario == email && x.Plantilla.Tipo == TipoPlantillaCorreo.Activacion));
        Assert.Single(await final.Users.Where(x => x.Email == email).ToListAsync());
    }

    [Fact]
    public async Task CuentaPendiente_InvitacionVencida_SeRenuevaAlEmitirOtroProcesoSinDuplicarUsuario()
    {
        await PrepararBaseAsync();
        using var fabrica = new Persistencia.FabricaApi(fixture.Conexion, "Development");
        using var interno = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "acceso-expirado", "SECRETARIA");
        await AutenticarAsync(interno, secretaria.Email!, ClaveInterna);
        var email = $"acceso-expirado-{Guid.CreateVersion7()}@prueba.local";
        await CrearYEmitirAsync(interno, fabrica.Services, "primero", email);
        await using (var db = fixture.CrearContexto())
            await db.TokensActivacionPortal.ExecuteUpdateAsync(set => set.SetProperty(x => x.ExpiraEn, DateTime.UtcNow.AddHours(-1)));
        await CrearYEmitirAsync(interno, fabrica.Services, "segundo", email);
        await using var verificacion = fixture.CrearContexto();
        Assert.Single(await verificacion.Users.Where(x => x.Email == email).ToListAsync());
        Assert.Equal(2, await verificacion.CorreosSalida.CountAsync(x => x.Destinatario == email && x.Plantilla.Tipo == TipoPlantillaCorreo.Activacion));
        Assert.Equal(2, await verificacion.Cotizaciones.CountAsync(x => x.Estado == EstadoCotizacion.Emitida && x.ClienteEmail == email));
    }
}
