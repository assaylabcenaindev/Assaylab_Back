using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AssayLab.Api.Identidad;
using AssayLab.Api.Informes;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.Informes;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Documentos;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Informes;

public sealed class CredencialesInstitucionalesHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task AgregarNoReemplaza_SeleccionExplicita_RetiroImpideReutilizarYConservaPdfHistorico()
    {
        await using (var db = fixture.CrearContexto()) await db.Database.MigrateAsync();
        using var app = new FabricaApi(fixture.Conexion, "Development");
        using var http = app.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/v1/firmas")).StatusCode);
        Guid usuarioId;
        using (var scope = app.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
            var email = $"credencial-{Guid.NewGuid():N}@example.test";
            var user = new UsuarioAssayLab { Id = Guid.NewGuid(), Nombre = "Responsable sintético", UserName = email, Email = email, EmailConfirmed = true };
            Assert.True((await users.CreateAsync(user, "Sintetica!2026")).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, "ADMIN")).Succeeded);
            usuarioId = user.Id;
            var login = await http.PostAsJsonAsync("/api/v1/auth/login", new CredencialesLogin(email, "Sintetica!2026"));
            var sesion = (await login.Content.ReadFromJsonAsync<SesionRespuesta>())!;
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.AccessToken);
        }
        var firma1 = await Agregar(http, "firmas", "firma-a.png");
        var firma2 = await Agregar(http, "firmas", "firma-b.png");
        var sello1 = await Agregar(http, "sellos", "sello-a.png");
        var sello2 = await Agregar(http, "sellos", "sello-b.png");
        Assert.Equal(2, (await http.GetFromJsonAsync<FirmaUsuarioRespuesta[]>("/api/v1/firmas"))!.Length);
        Assert.Equal(2, (await http.GetFromJsonAsync<FirmaUsuarioRespuesta[]>("/api/v1/sellos"))!.Length);

        Guid informeId;
        Guid ordenId;
        string snapshot;
        Guid plantillaId;
        await using (var db = fixture.CrearContexto())
        {
            // Informe agrupado: las etapas de análisis se prueban en PortalHttpTests; aquí se preparan completas.
            var cliente = new Cliente("0999999999", "Cliente sintético");
            var solicitud = new Solicitud(cliente);
            var numero = $"CR-{Guid.NewGuid():N}"[..32];
            solicitud.AsignarNumero(2099, Random.Shared.Next(1000, 999999), numero);
            var analisis = Analisis.CrearBasico($"CRED-{Guid.NewGuid():N}"[..20], "Ensayo sintético");
            solicitud.Actualizar("ENSAYO", null, [new("Muestra A"), new("Muestra B")], [analisis.Id]);
            db.Entry(solicitud).Property(s => s.Estado).CurrentValue = EstadoSolicitud.EnInforme;
            var cotizacion = new Cotizacion(solicitud.Id, numero, 1,
                new(cliente.Identificacion, cliente.RazonSocial, null, null, null, null),
                [new(analisis.Id, analisis.Codigo, analisis.Nombre, "Método sintético", "u", 1, 0)]);
            var orden = new OrdenTrabajo(solicitud.Id, cotizacion.Id, numero, solicitud.Muestras.Select(m =>
                new AnalisisOrdenTrabajoEntrada(m.Id, m.Nombre, analisis.Id, analisis.Codigo, analisis.Nombre, "Método sintético", "u")));
            db.Entry(orden).Property(o => o.Estado).CurrentValue = EstadoOrdenTrabajo.EnviadaAInforme;
            var plantilla = await db.PlantillasDocumento.SingleAsync(p => p.Tipo == TipoPlantillaDocumento.InformeResultados && p.Activa);
            var datos = new InformeResultadosDatos(numero, new(2026, 12, 10), cliente.RazonSocial, "Dirección sintética",
                "Grupo de muestras", "Descripción sintética", null, null, null, "2026-12-10", "Conforme", null, "2 unidades", "Envase",
                [new("Muestra A", "Ensayo", "u", "1", "Método sintético", "N/A"), new("Muestra B", "Ensayo", "u", "2", "Método sintético", "N/A")],
                null, null, "Responsable sintético", "Responsable", MuestraTomadaPor: "Cliente",
                PeriodoEnsayo: "2026-12-10", TemperaturaRecepcion: "Ambiente");
            snapshot = JsonSerializer.Serialize(datos, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            var informe = new InformeResultados(orden.Id, plantilla.Id, 1, snapshot, usuarioId);
            db.Clientes.Add(cliente); db.Solicitudes.Add(solicitud); db.Analisis.Add(analisis); db.Cotizaciones.Add(cotizacion);
            db.OrdenesTrabajo.Add(orden); db.InformesResultados.Add(informe);
            await db.SaveChangesAsync(); informeId = informe.Id; ordenId = orden.Id; plantillaId = plantilla.Id;
        }
        using var ambiguo = await Emitir(http, informeId, null, null, "sin-eleccion");
        Assert.Equal(HttpStatusCode.Conflict, ambiguo.StatusCode);
        using var emitido = await Emitir(http, informeId, firma2.Id, sello2.Id, "eleccion-b");
        Assert.True(emitido.StatusCode == HttpStatusCode.OK, await emitido.Content.ReadAsStringAsync());
        var bytes = await http.GetByteArrayAsync($"/api/v1/informes/{informeId}/documento");
        await using (var db = fixture.CrearContexto())
        {
            var informe = await db.InformesResultados.SingleAsync(i => i.Id == informeId);
            Assert.Equal(firma2.Id, informe.FirmaUsuarioId); Assert.Equal(sello2.Id, informe.SelloUsuarioId);
        }
        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"/api/v1/firmas/{firma2.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"/api/v1/sellos/{sello2.Id}")).StatusCode);
        Assert.Single((await http.GetFromJsonAsync<FirmaUsuarioRespuesta[]>("/api/v1/firmas"))!);
        Assert.Single((await http.GetFromJsonAsync<FirmaUsuarioRespuesta[]>("/api/v1/sellos"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync($"/api/v1/firmas/{firma2.Id}/imagen")).StatusCode);
        Assert.Equal(bytes, await http.GetByteArrayAsync($"/api/v1/informes/{informeId}/documento"));
        using var repetida = await Emitir(http, informeId, firma2.Id, sello2.Id, "eleccion-b");
        Assert.Equal(HttpStatusCode.OK, repetida.StatusCode);
        using var distinta = await Emitir(http, informeId, firma1.Id, sello1.Id, "eleccion-b");
        Assert.Equal(HttpStatusCode.Conflict, distinta.StatusCode);
        await using (var db = fixture.CrearContexto())
        {
            Assert.False((await db.FirmasUsuario.SingleAsync(f => f.Id == firma2.Id)).Activa);
            Assert.False((await db.SellosUsuario.SingleAsync(s => s.Id == sello2.Id)).Activa);
            var siguiente = new InformeResultados(ordenId, plantillaId, 2, snapshot, usuarioId);
            db.InformesResultados.Add(siguiente); await db.SaveChangesAsync(); informeId = siguiente.Id;
        }
        using var retirada = await Emitir(http, informeId, firma2.Id, sello1.Id, "retirada");
        Assert.Equal(HttpStatusCode.Conflict, retirada.StatusCode);
    }

    private static async Task<FirmaUsuarioRespuesta> Agregar(HttpClient http, string ruta, string nombre)
    {
        using var form = new MultipartFormDataContent();
        var imagen = new ByteArrayContent(RecursosPlantilla.LogoPredeterminado());
        imagen.Headers.ContentType = new MediaTypeHeaderValue("image/png"); form.Add(imagen, "archivo", nombre);
        using var r = await http.PostAsync($"/api/v1/{ruta}", form);
        Assert.True(r.StatusCode == HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<FirmaUsuarioRespuesta>())!;
    }
    private static Task<HttpResponseMessage> Emitir(HttpClient http, Guid id, Guid? firma, Guid? sello, string clave)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/informes/{id}/emitir-final")
        { Content = JsonContent.Create(new { conFirmaYSello = true, firmaId = firma, selloId = sello }) };
        request.Headers.Add("Idempotency-Key", clave);
        return http.SendAsync(request);
    }
}
