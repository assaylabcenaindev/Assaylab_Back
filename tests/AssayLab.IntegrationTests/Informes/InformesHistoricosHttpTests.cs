using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using AssayLab.Api.Identidad;
using AssayLab.Api.Informes;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.Informes;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Informes;

[Trait("Categoria", "PostgreSQL")]
public sealed class InformesHistoricosHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task CargaOperativa_ExigeFuenteAceptacionYPermisos_EsIdempotenteYSinDecisionPortal()
    {
        await using (var migrador = fixture.CrearContexto()) await migrador.Database.MigrateAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "carga-secretaria", "SECRETARIA");
        var admin = await CrearUsuarioAsync(fabrica.Services, "carga-admin", "ADMIN");
        var analista = await CrearUsuarioAsync(fabrica.Services, "carga-analista", "ANALISTA");
        using var cliente = fabrica.CreateClient();
        Guid fuenteId;
        Guid analisisId;
        string hash;
        int correosAntes;
        using (var alcance = fabrica.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var receptor = new Cliente("9991234567001", "Archivo sintético", identificacionSimulada: true);
            var fuente = new InformeHistorico(receptor.Id, "4706-00-FQ1M1", new DateOnly(2026, 10, 1),
                "Muestra sintética", Encoding.ASCII.GetBytes("%PDF-1.4\n" + new string(' ', 120)),
                admin.Id, "{}");
            var analisis = Analisis.CrearBasico($"CARGA-{Guid.CreateVersion7():N}"[..20], "Ensayo sintético");
            var formula = FormulaVersion.CrearResultadoDirecto(analisis.Id, 1, "g/100g", DateTime.UtcNow);
            db.Clientes.Add(receptor);
            db.InformesHistoricos.Add(fuente);
            db.Analisis.Add(analisis);
            db.FormulasVersion.Add(formula);
            if (!await db.PlantillasDocumento.AnyAsync(p => p.Tipo == TipoPlantillaDocumento.OrdenTrabajo && p.Activa))
                db.PlantillasDocumento.Add(new PlantillaDocumento(TipoPlantillaDocumento.OrdenTrabajo, 1,
                    "PROTOTIPO — NO VÁLIDO PARA EMISIÓN", "{}", activa: true));
            await db.SaveChangesAsync();
            fuenteId = fuente.Id;
            analisisId = analisis.Id;
            hash = fuente.PdfSha256;
            correosAntes = await db.CorreosSalida.CountAsync();
        }
        var entrada = new CargaOperativaHistoricaEntrada(fuenteId, "4706-00-FQ1M1",
            "Cliente sintético", "Dirección sintética", "9991234568001", "carga@example.invalid",
            new MuestraEntrada("Muestra sintética", "Alimento", "1 unidad",
                Conservacion: ConservacionMuestra.Ambiente), [analisisId], true,
            "Aceptación previa confirmada por responsable de carga; expediente de prueba sintético.", hash);
        const string ruta = "/api/v1/informes-historicos/preparar-carga-operativa";
        var opciones = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        opciones.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase));
        Task<HttpResponseMessage> Cargar(CargaOperativaHistoricaEntrada cuerpo) => cliente.PostAsJsonAsync(ruta, cuerpo, opciones);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Cargar(entrada)).StatusCode);
        await AutenticarAsync(cliente, analista.Email!);
        Assert.Equal(HttpStatusCode.Forbidden, (await Cargar(entrada)).StatusCode);
        await AutenticarAsync(cliente, secretaria.Email!);
        var sinAceptacion = await Cargar(entrada with { AceptacionPreviaConfirmada = false });
        Assert.True(sinAceptacion.StatusCode == HttpStatusCode.UnprocessableEntity, await sinAceptacion.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await Cargar(entrada with { FuenteSha256 = new string('0', 64) })).StatusCode);
        var primera = await Cargar(entrada);
        Assert.Equal(HttpStatusCode.OK, primera.StatusCode);
        var creada = (await primera.Content.ReadFromJsonAsync<CargaOperativaHistoricaRespuesta>())!;
        Assert.False(creada.YaExistia);
        var repetida = (await (await Cargar(entrada))
            .Content.ReadFromJsonAsync<CargaOperativaHistoricaRespuesta>())!;
        Assert.True(repetida.YaExistia);
        Assert.Equal(creada.OrdenTrabajoId, repetida.OrdenTrabajoId);
        Assert.Equal(HttpStatusCode.Conflict, (await Cargar(
            entrada with { NumeroInforme = "4706-00-FQ2" })).StatusCode);
        await AutenticarAsync(cliente, admin.Email!);
        var fuentes = await cliente.GetFromJsonAsync<InformePortal[]>("/api/v1/informes-historicos/fuentes-carga");
        Assert.Contains(fuentes!, f => f.Id == fuenteId);
        await using var verificacion = fixture.CrearContexto();
        var solicitud = await verificacion.Solicitudes.Include(s => s.Cliente)
            .SingleAsync(s => s.Id == creada.SolicitudId);
        Assert.True(solicitud.Cliente.IdentificacionSimulada);
        Assert.Equal(EstadoSolicitud.Pagada, solicitud.Estado);
        Assert.False(await verificacion.RevisionesSolicitudCliente.AnyAsync(r => r.SolicitudId == solicitud.Id));
        Assert.False(await verificacion.InformesResultados.AnyAsync(i => i.OrdenTrabajoId == creada.OrdenTrabajoId));
        Assert.Equal(correosAntes, await verificacion.CorreosSalida.CountAsync());
        Assert.True(await verificacion.AuditoriaEventos.AnyAsync(a => a.EntidadId == solicitud.Id.ToString()
            && a.Accion == "CARGA_OPERATIVA_ACEPTACION_PREVIA"));
    }

    [Fact]
    public async Task Importacion_ConservaPdfOriginalYPortalAislaClientes()
    {
        await using (var migrador = fixture.CrearContexto()) await migrador.Database.MigrateAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        var admin = await CrearUsuarioAsync(fabrica.Services, "historico-admin", "ADMIN");
        var clienteA = await CrearUsuarioAsync(fabrica.Services, "historico-a", "CLIENTE");
        var clienteB = await CrearUsuarioAsync(fabrica.Services, "historico-b", "CLIENTE");
        using var interno = fabrica.CreateClient();
        using var portalA = fabrica.CreateClient();
        using var portalB = fabrica.CreateClient();
        await AutenticarAsync(interno, admin.Email!);
        await AutenticarAsync(portalA, clienteA.Email!);
        await AutenticarAsync(portalB, clienteB.Email!);

        var respuestaCliente = await interno.PostAsJsonAsync("/api/v1/clientes-historicos", new
        {
            razonSocial = $"Laboratorio de prueba {Guid.CreateVersion7():N}",
            correoCuentaPortal = clienteA.Email,
        });
        Assert.Equal(HttpStatusCode.OK, respuestaCliente.StatusCode);
        var cliente = (await respuestaCliente.Content.ReadFromJsonAsync<ClienteCreado>())!;
        Assert.True(cliente.IdentificacionSimulada);
        Assert.True(cliente.PortalAsociado);
        var respuestaClienteB = await interno.PostAsJsonAsync("/api/v1/clientes-historicos", new
        {
            razonSocial = $"Otro cliente de prueba {Guid.CreateVersion7():N}",
            correoCuentaPortal = clienteB.Email,
        });
        Assert.Equal(HttpStatusCode.OK, respuestaClienteB.StatusCode);

        var pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n" + new string(' ', 120) + "\n%%EOF\n");
        using var formulario = new MultipartFormDataContent();
        formulario.Add(new StringContent(cliente.Id.ToString()), "clienteId");
        formulario.Add(new StringContent("HIST-TEST-001"), "numeroOriginal");
        formulario.Add(new StringContent("2026-03-01"), "fechaEmisionOriginal");
        formulario.Add(new StringContent("Muestra de prueba"), "muestra");
        formulario.Add(new ByteArrayContent(pdf) { Headers = { ContentType = new MediaTypeHeaderValue("application/pdf") } },
            "archivo", "original.pdf");
        var respuestaImportacion = await interno.PostAsync("/api/v1/informes-historicos", formulario);
        Assert.Equal(HttpStatusCode.Created, respuestaImportacion.StatusCode);
        var informe = (await respuestaImportacion.Content.ReadFromJsonAsync<InformeCreado>())!;

        var visiblesInternos = await interno.GetFromJsonAsync<InformeInterno[]>("/api/v1/informes-historicos");
        var listado = Assert.Single(visiblesInternos!, x => x.Id == informe.Id);
        Assert.Equal("HIST-TEST-001", listado.NumeroOriginal);
        Assert.Equal(cliente.Id, listado.ClienteId);

        var visiblesA = await portalA.GetFromJsonAsync<InformePortal[]>("/api/v1/portal/informes-historicos");
        Assert.Equal(informe.Id, Assert.Single(visiblesA!).Id);
        var visiblesB = await portalB.GetFromJsonAsync<InformePortal[]>("/api/v1/portal/informes-historicos");
        Assert.Empty(visiblesB!);
        Assert.Equal(HttpStatusCode.NotFound,
            (await portalB.GetAsync($"/api/v1/portal/informes-historicos/{informe.Id}/documento")).StatusCode);
        Assert.Equal(pdf, await portalA.GetByteArrayAsync($"/api/v1/portal/informes-historicos/{informe.Id}/documento"));

        var incompleto = await interno.PutAsJsonAsync($"/api/v1/informes-historicos/{informe.Id}/transcripcion", new
        {
            datosTranscritosJson = "{\"resultados\":[{\"parametro\":\"pH\",\"valor\":\"7\"},{\"parametro\":\"Grasa\",\"valor\":\"  \"}]}",
            verificados = true,
            motivo = "Cotejo pendiente de la fila",
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, incompleto.StatusCode);

        var datos = "{\"observaciones\":\"Controlado con original\",\"resultados\":[{\"parametro\":\"pH\",\"valor\":\"7\",\"unidad\":\"\",\"metodo\":\"\",\"referencia\":\"\"}]}";
        var cambio = await interno.PutAsJsonAsync($"/api/v1/informes-historicos/{informe.Id}/transcripcion", new
        {
            datosTranscritosJson = datos,
            verificados = true,
            motivo = "Transcripción cotejada con PDF",
        });
        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        Assert.Equal(pdf, await interno.GetByteArrayAsync($"/api/v1/informes-historicos/{informe.Id}/documento"));
        var revisiones = await interno.GetFromJsonAsync<Revision[]>(
            $"/api/v1/informes-historicos/{informe.Id}/revisiones");
        Assert.Single(revisiones!);
        await using var db = fixture.CrearContexto();
        Assert.True(await db.InformesHistoricos.AnyAsync(x => x.Id == informe.Id && x.DatosVerificados));
    }

    private static async Task<UsuarioAssayLab> CrearUsuarioAsync(IServiceProvider servicios, string prefijo, string rol)
    {
        using var alcance = servicios.CreateScope();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var correo = $"{prefijo}-{Guid.CreateVersion7()}@prueba.local";
        var usuario = new UsuarioAssayLab
        {
            Id = Guid.CreateVersion7(),
            UserName = correo,
            Email = correo,
            EmailConfirmed = true,
            Nombre = prefijo,
            LockoutEnabled = true,
        };
        Assert.True((await usuarios.CreateAsync(usuario, Clave)).Succeeded);
        Assert.True((await usuarios.AddToRoleAsync(usuario, rol)).Succeeded);
        return usuario;
    }

    private static async Task AutenticarAsync(HttpClient cliente, string email)
    {
        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email, clave = Clave });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);
    }

    private const string Clave = "ClaveLocalPrueba!2026";
    private sealed record ClienteCreado(Guid Id, bool IdentificacionSimulada, bool PortalAsociado);
    private sealed record InformeCreado(Guid Id, string PdfSha256);
    private sealed record InformeInterno(Guid Id, string NumeroOriginal, Guid ClienteId);
    private sealed record InformePortal(Guid Id);
    private sealed record Revision(DateTime CreadaEn, string Motivo);
}
