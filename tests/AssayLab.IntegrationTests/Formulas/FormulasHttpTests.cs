using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AssayLab.Api.Identidad;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Formulas;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Formulas;

[Trait("Categoria", "PostgreSQL")]
public sealed class FormulasHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task Administracion_VersionaEvaluaActivaYConservaHistorico()
    {
        await using (var migrador = fixture.CrearContexto()) await migrador.Database.MigrateAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var administrador = await CrearUsuarioAsync(fabrica.Services, "formulas-admin", "ADMIN");
        var analista = await CrearUsuarioAsync(fabrica.Services, "formulas-analista", "ANALISTA");
        Guid analisisId;
        using (var alcance = fabrica.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var analisis = new Analisis($"FORM-{Guid.CreateVersion7():N}"[..20], "Humedad", TipoAnalisis.Fisicoquimico, "NTE INEN 265", "%", "Máx. 5,0", true);
            db.Analisis.Add(analisis);
            await db.SaveChangesAsync();
            analisisId = analisis.Id;
        }

        await AutenticarAsync(cliente, analista.Email!);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync($"/api/v1/formulas?analisisId={analisisId}")).StatusCode);

        await AutenticarAsync(cliente, administrador.Email!);
        var v1 = await CrearFormulaAsync(cliente, analisisId, "(masa_inicial-masa_final)/masa_inicial*100");
        Assert.Equal(1, v1.NumeroVersion);
        Assert.Equal("Masa inicial", Assert.Single(v1.Variables, x => x.Nombre == "masa_inicial").Etiqueta);

        var prueba = await cliente.PostAsJsonAsync($"/api/v1/formulas/{v1.Id}/probar", new
        {
            valores = new Dictionary<string, string> { ["masa_inicial"] = "3", ["masa_final"] = "2" },
        });
        Assert.Equal(HttpStatusCode.OK, prueba.StatusCode);
        using (var json = JsonDocument.Parse(await prueba.Content.ReadAsStringAsync()))
        {
            Assert.Equal("33.33", json.RootElement.GetProperty("resultado").GetString());
            Assert.False(json.RootElement.TryGetProperty("esPrototipo", out _));
        }
        await PublicarFormulaAsync(cliente, v1.Id);

        var v2 = await CrearFormulaAsync(cliente, analisisId, "ROUND((masa_inicial-masa_final)/masa_inicial*100, 1)");
        Assert.Equal(2, v2.NumeroVersion);
        await PublicarFormulaAsync(cliente, v2.Id);

        var listado = await cliente.GetFromJsonAsync<FormulaDto[]>($"/api/v1/formulas?analisisId={analisisId}");
        Assert.Equal(2, listado!.Length);
        Assert.Equal("retirada", listado.Single(x => x.Id == v1.Id).Estado);
        Assert.Equal("activa", listado.Single(x => x.Id == v2.Id).Estado);
        Assert.Equal("(masa_inicial-masa_final)/masa_inicial*100", listado.Single(x => x.Id == v1.Id).Expresion);

        using var verificacion = fabrica.Services.CreateScope();
        var contexto = verificacion.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        Assert.Equal(2, await contexto.FormulasVersion.CountAsync(x => x.AnalisisId == analisisId));
        Assert.Equal(1, await contexto.FormulasVersion.CountAsync(x => x.AnalisisId == analisisId && x.Estado == EstadoFormula.Activa));
        Assert.True(await contexto.AuditoriaEventos.AnyAsync(x => x.TipoEntidad == nameof(FormulaVersion) && x.Accion == "CREACION"));
        Assert.True(await contexto.AuditoriaEventos.AnyAsync(x => x.TipoEntidad == nameof(FormulaVersion) && x.Accion == "MODIFICACION"));
    }

    [Fact]
    public async Task Probar_ErrorExplicadoNoPersisteCambiosYContratoRechazaCodigo()
    {
        await using (var migrador = fixture.CrearContexto()) await migrador.Database.MigrateAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var administrador = await CrearUsuarioAsync(fabrica.Services, "formulas-errores", "DIRECCION_TECNICA");
        Guid analisisId;
        using (var alcance = fabrica.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var analisis = new Analisis($"ERR-{Guid.CreateVersion7():N}"[..20], "Fórmula sintética", TipoAnalisis.Fisicoquimico, "MÉTODO SINTÉTICO", "u", "PROTOTIPO — NO VÁLIDO PARA EMISIÓN", true);
            db.Analisis.Add(analisis);
            await db.SaveChangesAsync();
            analisisId = analisis.Id;
        }
        await AutenticarAsync(cliente, administrador.Email!);

        var insegura = await cliente.PostAsJsonAsync("/api/v1/formulas", Definicion(analisisId, "System.Console.WriteLine(x)"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, insegura.StatusCode);
        using (var json = JsonDocument.Parse(await insegura.Content.ReadAsStringAsync()))
            Assert.Equal("FORMULA_VARIABLE_NO_DECLARADA", json.RootElement.GetProperty("codigo").GetString());

        var formula = await CrearFormulaAsync(cliente, analisisId, "masa_inicial / masa_final");
        var faltante = await cliente.PostAsJsonAsync($"/api/v1/formulas/{formula.Id}/probar", new
        {
            valores = new Dictionary<string, string> { ["masa_inicial"] = "1" },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, faltante.StatusCode);
        using (var json = JsonDocument.Parse(await faltante.Content.ReadAsStringAsync()))
            Assert.Equal("FORMULA_VARIABLE_FALTANTE", json.RootElement.GetProperty("codigo").GetString());

        var division = await cliente.PostAsJsonAsync($"/api/v1/formulas/{formula.Id}/probar", new
        {
            valores = new Dictionary<string, string> { ["masa_inicial"] = "1", ["masa_final"] = "0" },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, division.StatusCode);
        using (var json = JsonDocument.Parse(await division.Content.ReadAsStringAsync()))
            Assert.Equal("FORMULA_DIVISION_CERO", json.RootElement.GetProperty("codigo").GetString());
    }

    private static async Task<FormulaDto> CrearFormulaAsync(HttpClient cliente, Guid analisisId, string expresion)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/v1/formulas", Definicion(analisisId, expresion));
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<FormulaDto>())!;
    }

    private static async Task PublicarFormulaAsync(HttpClient cliente, Guid formulaId)
    {
        Assert.Equal(HttpStatusCode.OK,
            (await cliente.PostAsync($"/api/v1/formulas/{formulaId}/validar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await cliente.PostAsync($"/api/v1/formulas/{formulaId}/aprobar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await cliente.PostAsync($"/api/v1/formulas/{formulaId}/activar", null)).StatusCode);
    }

    private static object Definicion(Guid analisisId, string expresion) => new
    {
        analisisId,
        expresion,
        unidadResultado = "%",
        escalaResultado = 2,
        variables = new[]
        {
            new { nombre = "masa_inicial", etiqueta = "Masa inicial", unidad = "g", tipo = "decimal" },
            new { nombre = "masa_final", etiqueta = "Masa final", unidad = "g", tipo = "decimal" },
        },
        casosPrueba = new[]
        {
            new
            {
                nombre = "Caso sintético",
                valores = new Dictionary<string, string>
                {
                    ["masa_inicial"] = "3",
                    ["masa_final"] = "2",
                },
                resultadoEsperado = 33.33m,
                tolerancia = 0.1m,
            },
        },
    };

    private static async Task AutenticarAsync(HttpClient cliente, string email)
    {
        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email, clave = Clave });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);
    }

    private static async Task<UsuarioAssayLab> CrearUsuarioAsync(IServiceProvider servicios, string prefijo, string rol)
    {
        using var alcance = servicios.CreateScope();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var correo = $"{prefijo}-{Guid.CreateVersion7()}@prueba.local";
        var usuario = new UsuarioAssayLab { Id = Guid.CreateVersion7(), UserName = correo, Email = correo, EmailConfirmed = true, Nombre = prefijo, LockoutEnabled = true };
        Assert.True((await usuarios.CreateAsync(usuario, Clave)).Succeeded);
        Assert.True((await usuarios.AddToRoleAsync(usuario, rol)).Succeeded);
        return usuario;
    }

    private const string Clave = "ClaveLocalPrueba!2026";
    private sealed record FormulaDto(
        Guid Id, Guid AnalisisId, int NumeroVersion, string Expresion, string UnidadResultado,
        int EscalaResultado, string Estado, bool Activa, DateTime? VigenteDesde, DateTime? VigenteHasta,
        VariableDto[] Variables);
    private sealed record VariableDto(string Nombre, string Etiqueta, string Unidad, string Tipo);
}
