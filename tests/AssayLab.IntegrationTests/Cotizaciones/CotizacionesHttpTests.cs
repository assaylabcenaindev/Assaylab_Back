using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AssayLab.Api.Identidad;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Cotizaciones;

[Trait("Categoria", "HTTP")]
public sealed class CotizacionesHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private const string Clave = "ClaveLocalPrueba!2026";

    [Fact]
    public async Task Cotizacion_CongelaPrecios_EmiteIdempotenteYQuedaInmutable()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "cotizacion-qa", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);

        var solicitud = await CrearSolicitudAsync(cliente, fabrica.Services, completa: true);
        var crear = await cliente.PostAsJsonAsync($"/api/v1/solicitudes/{solicitud.Id}/cotizaciones", new { });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var cotizacion = (await crear.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        Assert.Equal("borrador", cotizacion.Estado);
        Assert.Equal(solicitud.NumeroOrden, cotizacion.NumeroOrden);
        Assert.Equal("Cliente cotización sintético", cotizacion.Cliente.RazonSocial);
        var lineaInicial = Assert.Single(cotizacion.Lineas);
        Assert.True(lineaInicial.PrecioUnitario > 0m);
        Assert.Equal(lineaInicial.Subtotal, cotizacion.Subtotal);
        Assert.Equal(cotizacion.Subtotal, cotizacion.Total);

        await CambiarListaVigenteAsync(fabrica.Services, lineaInicial.AnalisisId, 99m);
        var actualizar = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/cotizaciones/{cotizacion.Id}")
        {
            Content = JsonContent.Create(new
            {
                lineas = new[] { new { analisisId = lineaInicial.AnalisisId, cantidad = 2m } },
                descuento = 1m,
                porcentajeImpuesto = 15m,
                observaciones = "BORRADOR - DATOS SINTÉTICOS",
            }),
        };
        actualizar.Headers.TryAddWithoutValidation("If-Match", $"\"{cotizacion.Version}\"");
        var actualizadaHttp = await cliente.SendAsync(actualizar);
        Assert.Equal(HttpStatusCode.OK, actualizadaHttp.StatusCode);
        var actualizada = (await actualizadaHttp.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        Assert.Equal(lineaInicial.PrecioUnitario, Assert.Single(actualizada.Lineas).PrecioUnitario);
        Assert.Equal(decimal.Round((lineaInicial.PrecioUnitario * 2m - 1m) * .15m, 2, MidpointRounding.AwayFromZero), actualizada.Impuesto);
        Assert.Equal(actualizada.Subtotal - actualizada.Descuento + actualizada.Impuesto, actualizada.Total);

        const string claveIdempotencia = "emitir-cotizacion-prueba-001";
        var emitir = CrearEmision(cotizacion.Id, actualizada.Version, claveIdempotencia);
        var emitidaHttp = await cliente.SendAsync(emitir);
        Assert.Equal(HttpStatusCode.OK, emitidaHttp.StatusCode);
        var emitida = (await emitidaHttp.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        Assert.Equal("emitida", emitida.Estado);
        Assert.NotNull(emitida.EmitidaEn);
        Assert.Equal(lineaInicial.PrecioUnitario, Assert.Single(emitida.Lineas).PrecioUnitario);

        var repetida = await cliente.SendAsync(CrearEmision(cotizacion.Id, actualizada.Version, claveIdempotencia));
        Assert.Equal(HttpStatusCode.OK, repetida.StatusCode);
        var emitidaRepetida = (await repetida.Content.ReadFromJsonAsync<JsonCotizacion>())!;
        Assert.Equal(emitida.Id, emitidaRepetida.Id);
        Assert.Equal(emitida.Version, emitidaRepetida.Version);
        Assert.Equal(emitida.EmitidaEn!.Value, emitidaRepetida.EmitidaEn!.Value, TimeSpan.FromMilliseconds(1));
        Assert.Equal(emitida.Total, emitidaRepetida.Total);

        var otraClave = await cliente.SendAsync(CrearEmision(cotizacion.Id, emitida.Version, "otra-clave"));
        Assert.Equal(HttpStatusCode.Conflict, otraClave.StatusCode);

        var editarEmitida = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/cotizaciones/{cotizacion.Id}")
        {
            Content = JsonContent.Create(new { lineas = new[] { new { analisisId = lineaInicial.AnalisisId, cantidad = 3m } } }),
        };
        editarEmitida.Headers.TryAddWithoutValidation("If-Match", $"\"{emitida.Version}\"");
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.SendAsync(editarEmitida)).StatusCode);

        var historial = await cliente.GetFromJsonAsync<IReadOnlyList<JsonCotizacion>>($"/api/v1/procesos/{solicitud.NumeroOrden}/cotizaciones");
        var registrada = Assert.Single(historial!);
        Assert.Equal(emitida.Id, registrada.Id);
        Assert.Equal(emitida.Version, registrada.Version);
        Assert.Equal(emitida.Total, registrada.Total);
        await using var db = fixture.CrearContexto();
        Assert.Equal(EstadoSolicitud.Cotizada, (await db.Solicitudes.SingleAsync(x => x.Id == solicitud.Id)).Estado);
        Assert.True(await db.AuditoriaEventos.AnyAsync(x => x.EntidadId == cotizacion.Id.ToString() && x.Accion == "COTIZACION_EMITIDA"));
    }

    [Fact]
    public async Task Cotizacion_RechazaSolicitudIncompletaYUsuariosSinPermiso()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var secretaria = await CrearUsuarioAsync(fabrica.Services, "cotizacion-incompleta", "SECRETARIA");
        await AutenticarAsync(cliente, secretaria.Email!);
        var solicitud = await CrearSolicitudAsync(cliente, fabrica.Services, completa: false);

        var incompleta = await cliente.PostAsJsonAsync($"/api/v1/solicitudes/{solicitud.Id}/cotizaciones", new { });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, incompleta.StatusCode);

        var anonimo = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync($"/api/v1/cotizaciones/{Guid.CreateVersion7()}")).StatusCode);
        var analista = await CrearUsuarioAsync(fabrica.Services, "cotizacion-sin-permiso", "ANALISTA");
        await AutenticarAsync(cliente, analista.Email!);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync($"/api/v1/cotizaciones/{Guid.CreateVersion7()}")).StatusCode);
    }

    private static HttpRequestMessage CrearEmision(Guid id, uint version, string clave)
    {
        var mensaje = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/cotizaciones/{id}/emitir");
        mensaje.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        mensaje.Headers.TryAddWithoutValidation("Idempotency-Key", clave);
        return mensaje;
    }

    private static async Task<JsonSolicitud> CrearSolicitudAsync(HttpClient cliente, IServiceProvider servicios, bool completa)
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
                razonSocial = "Cliente cotización sintético",
                direccion = "Dirección sintética",
                telefono = "022000001",
                celular = "0990000001",
                email = "cotizacion@prueba.local",
            },
            datosInforme = completa ? new { razonSocial = "Cliente cotización sintético", destinatario = "Calidad", email = "informe@prueba.local" } : null,
            tipoServicio = completa ? "FISICOQUIMICO" : null,
            casoEstudioId = completa ? casoEstudioId : (Guid?)null,
            muestras = completa ? new[] { new { nombre = "Muestra para cotización", matriz = "Agua", cantidad = "1 L" } } : Array.Empty<object>(),
            analisisIds = completa ? new[] { analisisId } : Array.Empty<Guid>(),
        });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var solicitud = (await crear.Content.ReadFromJsonAsync<JsonSolicitud>())!;
        if (!completa) return solicitud;
        var validar = await cliente.PostAsync($"/api/v1/solicitudes/{solicitud.Id}/validar", null);
        Assert.Equal(HttpStatusCode.OK, validar.StatusCode);
        Assert.True((await validar.Content.ReadFromJsonAsync<JsonValidacion>())!.Completa);
        return solicitud;
    }

    private static async Task CambiarListaVigenteAsync(IServiceProvider servicios, Guid objetivoId, decimal precioNuevo)
    {
        using var alcance = servicios.CreateScope();
        var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        var fecha = DateOnly.FromDateTime(DateTime.UtcNow);
        foreach (var activa in await db.ListasPrecio.Where(x => x.Activa).ToListAsync()) activa.Desactivar(fecha.AddDays(-1));
        var analisis = await db.Analisis.Where(x => x.Activo).Select(x => x.Id).ToListAsync();
        var lista = new ListaPrecio($"Lista sintética {Guid.CreateVersion7()}", fecha);
        foreach (var id in analisis) lista.Precios.Add(new PrecioAnalisis(lista.Id, id, id == objetivoId ? precioNuevo : 77m));
        lista.Activar();
        db.ListasPrecio.Add(lista);
        await db.SaveChangesAsync();
    }

    private async Task PrepararBaseAsync()
    {
        await using var db = fixture.CrearContexto();
        await db.Database.MigrateAsync();
    }

    private static async Task<UsuarioAssayLab> CrearUsuarioAsync(IServiceProvider servicios, string prefijo, string rol)
    {
        using var scope = servicios.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>();
        var email = $"{prefijo}-{Guid.CreateVersion7()}@prueba.local";
        var user = new UsuarioAssayLab { Id = Guid.CreateVersion7(), UserName = email, Email = email, EmailConfirmed = true, Nombre = prefijo, LockoutEnabled = true };
        Assert.True((await users.CreateAsync(user, Clave)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, rol)).Succeeded);
        return user;
    }

    private static async Task AutenticarAsync(HttpClient cliente, string email)
    {
        cliente.DefaultRequestHeaders.Authorization = null;
        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email, clave = Clave });
        var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken);
    }

    private sealed record JsonSolicitud(Guid Id, string NumeroOrden);
    private sealed record JsonValidacion(bool Completa, uint Version);
    private sealed record JsonCliente(string Identificacion, string RazonSocial);
    private sealed record JsonLinea(Guid Id, Guid AnalisisId, string Codigo, decimal Cantidad, decimal PrecioUnitario, decimal Subtotal);
    private sealed record JsonCotizacion(Guid Id, Guid SolicitudId, string NumeroOrden, int NumeroVersion, string Estado, JsonCliente Cliente, IReadOnlyList<JsonLinea> Lineas, decimal Subtotal, decimal Descuento, decimal PorcentajeImpuesto, decimal Impuesto, decimal Total, DateOnly? VigenteHasta, string? Observaciones, DateTime? EmitidaEn, Guid? EmitidaPor, uint Version);
}
