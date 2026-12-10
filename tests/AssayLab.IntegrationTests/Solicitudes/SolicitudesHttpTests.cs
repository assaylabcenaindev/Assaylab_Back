using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AssayLab.Api.Identidad;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Auditoria;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using AssayLab.IntegrationTests.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.IntegrationTests.Solicitudes;

[Trait("Categoria", "HTTP")]
public sealed class SolicitudesHttpTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private const string Clave = "ClaveLocalPrueba!2026";

    [Fact]
    public async Task OtrosOrganolepticosYFechasMensuales_SeGuardanYReabrenSinInventarDia()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var http = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "organolepticos-otros", "SECRETARIA");
        await AutenticarAsync(http, usuario.Email!);
        using var crear = await http.PostAsJsonAsync("/api/v1/solicitudes", new
        {
            cliente = new { identificacion = $"09{Random.Shared.Next(10000000, 99999999)}", razonSocial = "Cliente sintético" },
            muestras = new[] { new MuestraEntrada("Producto sintético",
                Organolepticos: new(Otros: [new("Consistencia", "")]),
                DatosDocumentales: new("09/2026", "09/2028")) },
            analisisIds = Array.Empty<Guid>(),
        });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var respuesta = JsonNode.Parse(await crear.Content.ReadAsStringAsync())!;
        var id = respuesta["id"]!.GetValue<Guid>();
        var consulta = JsonNode.Parse(await http.GetStringAsync($"/api/v1/solicitudes/{id}"))!;
        var muestra = consulta["muestras"]![0]!;
        Assert.Null(muestra["fechaElaboracion"]);
        Assert.Equal("09/2026", muestra["datosDocumentales"]!["fechaElaboracion"]!.GetValue<string>());
        Assert.Equal("Consistencia", muestra["organolepticos"]!["otros"]![0]!["parametro"]!.GetValue<string>());
        var muestraId = muestra["id"]!.GetValue<Guid>();
        await using var db = fixture.CrearContexto();
        var persistida = await db.Muestras.AsNoTracking().SingleAsync(x => x.Id == muestraId);
        Assert.Equal(new OrganolepticoAdicional("Consistencia", ""), Assert.Single(persistida.OtrosOrganolepticos));
    }

    [Fact]
    public async Task Trazabilidad_ProtegeVersionDelAgregadoYNoCambiaAnalisis()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var http = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "muestra-etapas", "SECRETARIA");
        await AutenticarAsync(http, usuario.Email!);
        Guid id;
        Guid muestraId;
        await using (var db = fixture.CrearContexto())
        {
            var solicitud = new Solicitud(new Cliente($"09{Random.Shared.Next(10000000, 99999999)}", "Cliente sintético"));
            solicitud.AsignarNumero(2099, 99999, $"SINT-{Guid.NewGuid():N}"[..32]);
            solicitud.Actualizar("ENSAYO", null, [new MuestraEntrada("Producto", "Alimento", "1 unidad")], []);
            db.Solicitudes.Add(solicitud);
            // Fixture de etapa: no reemplaza las pruebas de aprobación del cliente.
            db.Entry(solicitud).Property(x => x.Estado).CurrentValue = EstadoSolicitud.Cotizada;
            await db.SaveChangesAsync();
            id = solicitud.Id;
            muestraId = Assert.Single(solicitud.Muestras).Id;
        }
        var consulta = await http.GetAsync($"/api/v1/solicitudes/{id}");
        var etag = consulta.Headers.ETag!.Tag;
        HttpRequestMessage Peticion() => new(HttpMethod.Put, $"/api/v1/solicitudes/{id}/muestras/trazabilidad")
        {
            Content = JsonContent.Create(new
            {
                muestras = new[] { new { muestraId, descripcion = "Descripción verificada", lote = "001" } },
            }),
        };
        using var editar = Peticion();
        editar.Headers.TryAddWithoutValidation("If-Match", etag);
        var actualizado = await http.SendAsync(editar);
        Assert.Equal(HttpStatusCode.OK, actualizado.StatusCode);
        Assert.NotEqual(etag, actualizado.Headers.ETag!.Tag);
        using var obsoleto = Peticion();
        obsoleto.Headers.TryAddWithoutValidation("If-Match", etag);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await http.SendAsync(obsoleto)).StatusCode);
        await using var verificar = fixture.CrearContexto();
        var muestra = await verificar.Muestras.SingleAsync(x => x.Id == muestraId);
        Assert.Equal("Descripción verificada", muestra.Descripcion);
        Assert.Equal("Producto", muestra.Nombre);
        Assert.Equal("1 unidad", muestra.Cantidad);
        Assert.Empty(await verificar.Solicitudes.Where(x => x.Id == id).SelectMany(x => x.AnalisisSolicitados).ToListAsync());
    }

    [Fact]
    public async Task Solicitud_ExponeEtag_AceptaWeakIfMatchYRechazaVersionObsoleta()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-qa", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);
        var crear = await cliente.PostAsJsonAsync("/api/v1/solicitudes", new { cliente = new { identificacion = "0991234567001", razonSocial = "Cliente sintético" }, tipoServicio = "AGUA", muestras = new[] { new { nombre = "Muestra A" } }, analisisIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var id = (await crear.Content.ReadFromJsonAsync<JsonSolicitud>())!.Id;
        var consulta = await cliente.GetAsync($"/api/v1/solicitudes/{id}");
        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
        var etag = consulta.Headers.ETag!.Tag;
        Assert.False(string.IsNullOrWhiteSpace(etag));
        var editar = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/solicitudes/{id}") { Content = JsonContent.Create(new { tipoServicio = "AGUA-CONTROL" }) };
        editar.Headers.TryAddWithoutValidation("If-Match", $"W/{etag}");
        var actualizado = await cliente.SendAsync(editar);
        Assert.Equal(HttpStatusCode.OK, actualizado.StatusCode);
        Assert.Contains("Muestra A", await actualizado.Content.ReadAsStringAsync());
        var obsoleto = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/solicitudes/{id}") { Content = JsonContent.Create(new { tipoServicio = "OBSOLETO" }) };
        obsoleto.Headers.TryAddWithoutValidation("If-Match", etag);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await cliente.SendAsync(obsoleto)).StatusCode);
        using var alcance = fabrica.Services.CreateScope();
        Assert.True(await alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>().AuditoriaEventos.AnyAsync(x => x.TipoEntidad == "Solicitud" && x.EntidadId == id.ToString() && x.Accion == "MODIFICACION"));
    }

    [Fact]
    public async Task Solicitud_BorradorSeListaSeparadoYAdmiteEliminacionConVersion()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-eliminar", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);
        var identificacion = $"09{Random.Shared.Next(10000000, 99999999)}";
        var crear = await cliente.PostAsJsonAsync("/api/v1/solicitudes", new
        {
            cliente = new { identificacion, razonSocial = "Borrador eliminable" },
            muestras = Array.Empty<object>(),
            analisisIds = Array.Empty<Guid>(),
        });
        var creada = (await crear.Content.ReadFromJsonAsync<JsonSolicitudCompleta>())!;
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);

        var borradores = await cliente.GetFromJsonAsync<PaginaSolicitudes>($"/api/v1/solicitudes?pagina=1&tamano=20&filtro={identificacion}&grupoEstado=borradores");
        var seguimiento = await cliente.GetFromJsonAsync<PaginaSolicitudes>($"/api/v1/solicitudes?pagina=1&tamano=20&filtro={identificacion}&grupoEstado=seguimiento");
        Assert.Single(borradores!.Items);
        Assert.Empty(seguimiento!.Items);

        var eliminar = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/solicitudes/{creada.Id}");
        eliminar.Headers.TryAddWithoutValidation("If-Match", $"\"{creada.Version}\"");
        Assert.Equal(HttpStatusCode.NoContent, (await cliente.SendAsync(eliminar)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync($"/api/v1/solicitudes/{creada.Id}")).StatusCode);
    }

    [Fact]
    public async Task Solicitudes_PendientesDeCotizacion_FiltraEnServidorAntesDePaginar()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var http = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "tabla-cotizar", "SECRETARIA");
        await AutenticarAsync(http, usuario.Email!);
        var identificacion = $"09{Random.Shared.Next(10000000, 99999999)}";
        var nombre = $"Cliente tabla {Guid.NewGuid():N}";
        var esperadas = new HashSet<Guid>();
        var anio = Random.Shared.Next(2060, 2099);
        var secuencia = Random.Shared.Next(10000, 90000);
        await using (var db = fixture.CrearContexto())
        {
            var cliente = new Cliente(identificacion, nombre);
            for (var indice = 1; indice <= 23; indice++)
            {
                var solicitud = new Solicitud(cliente);
                solicitud.AsignarNumero(anio, secuencia + indice, $"{anio}-{secuencia + indice:00000}");
                db.Solicitudes.Add(solicitud);
                // Estados de fixture: el escenario verifica la consulta, no sustituye el flujo de aprobación.
                db.Entry(solicitud).Property(x => x.Estado).CurrentValue = indice <= 21
                    ? EstadoSolicitud.SolicitudAprobada : indice == 22 ? EstadoSolicitud.Cotizada : EstadoSolicitud.Borrador;
                if (indice <= 21) esperadas.Add(solicitud.Id);
            }
            await db.SaveChangesAsync();
        }
        var filtros = $"tamano=20&grupoEstado=pendientesCotizacion&cliente={Uri.EscapeDataString(nombre)}&identificacion={identificacion}";
        var primera = (await http.GetFromJsonAsync<PaginaSolicitudes>($"/api/v1/solicitudes?pagina=1&{filtros}"))!;
        var segunda = (await http.GetFromJsonAsync<PaginaSolicitudes>($"/api/v1/solicitudes?pagina=2&{filtros}"))!;
        Assert.Equal(21, primera.Total);
        Assert.Equal(21, segunda.Total);
        Assert.Equal(20, primera.Items.Count);
        Assert.Single(segunda.Items);
        Assert.True(esperadas.SetEquals(primera.Items.Concat(segunda.Items).Select(x => x.Id)));
        var numero = primera.Items[0].NumeroOrden;
        var porOrden = (await http.GetFromJsonAsync<PaginaSolicitudes>($"/api/v1/solicitudes?pagina=1&{filtros}&numeroOrden={numero}"))!;
        Assert.Equal(1, porOrden.Total);
        Assert.Equal(numero, Assert.Single(porOrden.Items).NumeroOrden);
        var sinCoincidencia = (await http.GetFromJsonAsync<PaginaSolicitudes>(
            $"/api/v1/solicitudes?pagina=1&tamano=20&grupoEstado=pendientesCotizacion&cliente=Nombre-inexistente&identificacion={identificacion}"))!;
        Assert.Equal(0, sinCoincidencia.Total);
        Assert.Empty(sinCoincidencia.Items);
    }

    [Fact]
    public async Task Solicitudes_ExigenPermisoExplicito()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var anonimo = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync($"/api/v1/solicitudes/{Guid.CreateVersion7()}")).StatusCode);
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-permiso", "ANALISTA");
        await AutenticarAsync(cliente, usuario.Email!);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync($"/api/v1/solicitudes/{Guid.CreateVersion7()}")).StatusCode);
    }

    [Fact]
    public async Task Clientes_RechazanIdentificacionInvalida()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "cliente-validacion", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await cliente.GetAsync("/api/v1/clientes?identificacion=abc")).StatusCode);
    }

    [Fact]
    public async Task Solicitud_DevuelveClienteTipoServicioYListadoPersistente()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-listado", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);
        Guid casoEstudioId;
        Guid analisisId;
        using (var alcance = fabrica.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var relacion = await db.CasoEstudioAnalisis.AsNoTracking()
                .FirstAsync(x => db.FormulasVersion.Any(f => f.AnalisisId == x.AnalisisId
                    && f.Estado == EstadoFormula.Activa));
            casoEstudioId = relacion.CasoEstudioId;
            analisisId = relacion.AnalisisId;
        }
        var identificacion = $"09{Random.Shared.Next(10000000, 99999999)}";
        var crear = await cliente.PostAsJsonAsync("/api/v1/solicitudes", new
        {
            cliente = new { identificacion, razonSocial = "Cliente listado", email = "lista@prueba.local" },
            tipoServicio = "MICROBIOLOGIA",
            casoEstudioId,
            muestras = new[] { new { nombre = "Muestra persistida", matriz = "Agua" } },
            analisisIds = new[] { analisisId }
        });
        var creada = await crear.Content.ReadFromJsonAsync<JsonSolicitudCompleta>();
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        Assert.Equal(identificacion, creada!.Cliente.Identificacion);
        Assert.Equal("MICROBIOLOGIA", creada.TipoServicio);
        Assert.Equal(casoEstudioId, creada.CasoEstudioId);
        Assert.Contains(analisisId, creada.AnalisisIds);
        var listado = await cliente.GetFromJsonAsync<PaginaSolicitudes>($"/api/v1/solicitudes?pagina=1&tamano=10&filtro={identificacion}");
        var persistida = Assert.Single(listado!.Items);
        Assert.Equal(creada.Id, persistida.Id);
        Assert.Equal("Cliente listado", persistida.Cliente.RazonSocial);
        Assert.Equal("MICROBIOLOGIA", persistida.TipoServicio);
        Assert.Equal(casoEstudioId, persistida.CasoEstudioId);
    }

    [Fact]
    public async Task Solicitud_ConservaUuidDeMuestraDuranteEdicion()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-muestra", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);
        var crear = await cliente.PostAsJsonAsync("/api/v1/solicitudes", new { cliente = new { identificacion = $"09{Random.Shared.Next(10000000, 99999999)}", razonSocial = "Cliente UUID" }, muestras = new[] { new { nombre = "Original" } }, analisisIds = Array.Empty<Guid>() });
        var creada = (await crear.Content.ReadFromJsonAsync<JsonSolicitudCompleta>())!;
        var editar = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/solicitudes/{creada.Id}")
        {
            Content = JsonContent.Create(new { muestras = new[] { new { id = creada.Muestras[0].Id, nombre = "Actualizada" } } })
        };
        editar.Headers.TryAddWithoutValidation("If-Match", $"\"{creada.Version}\"");
        var respuesta = await cliente.SendAsync(editar);
        var actualizada = await respuesta.Content.ReadFromJsonAsync<JsonSolicitudCompleta>();
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(creada.Muestras[0].Id, actualizada!.Muestras[0].Id);
        Assert.Equal("Actualizada", actualizada.Muestras[0].Nombre);
    }

    [Fact]
    public async Task Solicitud_FormatoS09_PersisteRecargaYPreservaSnapshotYBloquesOmitidos()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var clienteHttp = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-s09", "SECRETARIA");
        await AutenticarAsync(clienteHttp, usuario.Email!);
        Guid casoEstudioId;
        Guid analisisId;
        using (var alcance = fabrica.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var relacion = await db.CasoEstudioAnalisis.AsNoTracking()
                .FirstAsync(x => db.FormulasVersion.Any(f => f.AnalisisId == x.AnalisisId
                    && f.Estado == EstadoFormula.Activa));
            casoEstudioId = relacion.CasoEstudioId;
            analisisId = relacion.AnalisisId;
        }
        var identificacion = $"09{Random.Shared.Next(10000000, 99999999)}";
        var crear = await clienteHttp.PostAsJsonAsync("/api/v1/solicitudes", new
        {
            cliente = new
            {
                identificacion,
                razonSocial = "Facturación sintética",
                direccion = "Dirección de prueba 1",
                telefono = "022000001",
                celular = "0990000001",
                email = "facturacion@prueba.local",
            },
            datosInforme = new
            {
                razonSocial = "Informe sintético",
                direccion = "Dirección de prueba 2",
                destinatario = "Responsable de calidad",
                identificacion = "0999999999001",
                telefono = "022000002",
                email = "informe@prueba.local",
            },
            tipoServicio = "MICROBIOLOGIA",
            numeroOfertaServicios = "OFERTA-PROTOTIPO-001",
            casoEstudioId,
            muestras = new[]
            {
                new
                {
                    nombre = "Muestra S09",
                    matriz = "Alimento",
                    cantidad = "250 g",
                    descripcion = "Muestra sintética para ensayo",
                    muestraTomadaPor = "Cliente",
                    observaciones = "Dato sintético",
                    marca = "Marca sintética",
                    lote = "LOTE-001",
                    fechaElaboracion = "2026-01-10",
                    fechaVencimiento = "2026-12-10",
                    conservacion = "refrigeracion",
                    informacionSanitariaNutricional = new { aplica = true, tipoEmpaque = "Frasco", tamanosPresentacion = "250 g", tiempoVidaUtil = "11 meses", tamanoPorcion = "25 g" },
                    superficie = new { aplica = true, descripcion = "Mesa de proceso", tipo = "inerte", dimensionAreaMuestreada = "100 cm2", diluciones = "1:10" },
                    validacionDesinfectante = new { aplica = true, tiemposAccion = "5 min" },
                },
            },
            analisisIds = new[] { analisisId },
            entrega = new { formaInforme = "fisicoYDigital", entregadoPor = "Secretaría", recibidoPor = "Cliente", fechaEnvio = "2026-02-01", fechaRecepcion = "2026-02-02" },
        });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var creada = JsonNode.Parse(await crear.Content.ReadAsStringAsync())!.AsObject();
        var solicitudId = Guid.Parse(creada["id"]!.GetValue<string>());
        var muestraId = Guid.Parse(creada["muestras"]![0]!["id"]!.GetValue<string>());
        Assert.Equal("fisicoYDigital", creada["entrega"]!["formaInforme"]!.GetValue<string>());
        Assert.Equal("refrigeracion", creada["muestras"]![0]!["conservacion"]!.GetValue<string>());
        Assert.Equal("inerte", creada["muestras"]![0]!["superficie"]!["tipo"]!.GetValue<string>());

        var consultar = await clienteHttp.GetAsync($"/api/v1/solicitudes/{solicitudId}");
        var consultada = JsonNode.Parse(await consultar.Content.ReadAsStringAsync());
        Assert.True(JsonNode.DeepEquals(creada, consultada));

        using (var alcance = fabrica.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var maestro = await db.Clientes.SingleAsync(x => x.Identificacion == identificacion);
            maestro.Actualizar("Maestro modificado", "otro@prueba.local", "000", "Otra dirección", "111");
            await db.SaveChangesAsync();
        }
        var snapshot = await clienteHttp.GetFromJsonAsync<JsonNode>($"/api/v1/solicitudes/{solicitudId}");
        Assert.Equal("Facturación sintética", snapshot!["cliente"]!["razonSocial"]!.GetValue<string>());
        Assert.Equal("0990000001", snapshot["cliente"]!["celular"]!.GetValue<string>());

        var validar = await clienteHttp.PostAsync($"/api/v1/solicitudes/{solicitudId}/validar", null);
        Assert.Equal(HttpStatusCode.OK, validar.StatusCode);
        var validacion = JsonNode.Parse(await validar.Content.ReadAsStringAsync())!;
        Assert.True(validacion["completa"]!.GetValue<bool>());
        var versionValidada = validacion["version"]!.GetValue<uint>();
        Assert.Equal($"\"{versionValidada}\"", validar.Headers.ETag!.Tag);

        var editar = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/solicitudes/{solicitudId}")
        {
            Content = JsonContent.Create(new { muestras = new[] { new { id = muestraId, nombre = "Muestra S09 editada" } } }),
        };
        editar.Headers.TryAddWithoutValidation("If-Match", $"\"{versionValidada}\"");
        var editadaHttp = await clienteHttp.SendAsync(editar);
        Assert.Equal(HttpStatusCode.OK, editadaHttp.StatusCode);
        var editada = JsonNode.Parse(await editadaHttp.Content.ReadAsStringAsync())!;
        Assert.Equal("Informe sintético", editada["datosInforme"]!["razonSocial"]!.GetValue<string>());
        Assert.Equal("Marca sintética", editada["muestras"]![0]!["marca"]!.GetValue<string>());
        Assert.True(editada["muestras"]![0]!["informacionSanitariaNutricional"]!["aplica"]!.GetValue<bool>());
        Assert.Equal("Frasco", editada["muestras"]![0]!["informacionSanitariaNutricional"]!["tipoEmpaque"]!.GetValue<string>());
    }

    [Fact]
    public async Task Solicitud_FormatoS09_RechazaEnumOrdinalYFechasInconsistentes()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-s09-validacion", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);
        var identificacion = $"09{Random.Shared.Next(10000000, 99999999)}";

        var enumOrdinal = await cliente.PostAsJsonAsync("/api/v1/solicitudes", new
        {
            cliente = new { identificacion, razonSocial = "Cliente enum" },
            muestras = new[] { new { nombre = "Muestra", conservacion = 1 } },
        });
        Assert.Equal(HttpStatusCode.BadRequest, enumOrdinal.StatusCode);
        Assert.Equal("application/problem+json", enumOrdinal.Content.Headers.ContentType?.MediaType);
        var problemaEnum = JsonNode.Parse(await enumOrdinal.Content.ReadAsStringAsync())!;
        Assert.Equal(400, problemaEnum["status"]!.GetValue<int>());
        Assert.False(string.IsNullOrWhiteSpace(problemaEnum["correlationId"]!.GetValue<string>()));

        var fechas = await cliente.PostAsJsonAsync("/api/v1/solicitudes", new
        {
            cliente = new { identificacion, razonSocial = "Cliente fechas" },
            muestras = new[] { new { nombre = "Muestra", fechaElaboracion = "2026-12-01", fechaVencimiento = "2026-01-01" } },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, fechas.StatusCode);
    }

    [Fact]
    public async Task Solicitudes_CincuentaAltasConcurrentesGeneranNumerosUnicosYConsecutivos()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-concurrencia", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);
        var prefijo = Random.Shared.Next(1000, 8999);
        var tareas = Enumerable.Range(0, 50).Select(i => cliente.PostAsJsonAsync("/api/v1/solicitudes", new
        {
            cliente = new { identificacion = $"09{prefijo:0000}{i:0000}", razonSocial = $"Cliente concurrente {i}" },
            tipoServicio = "CONCURRENCIA",
            muestras = new[] { new { nombre = $"Muestra {i}" } },
            analisisIds = Array.Empty<Guid>()
        })).ToArray();
        var respuestas = await Task.WhenAll(tareas);
        Assert.All(respuestas, respuesta => Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode));
        var creadas = await Task.WhenAll(respuestas.Select(x => x.Content.ReadFromJsonAsync<JsonSolicitudCompleta>()));
        var secuencias = creadas.Select(x => int.Parse(x!.NumeroOrden.Split('-')[1])).Order().ToArray();
        Assert.Equal(50, secuencias.Distinct().Count());
        Assert.Equal(Enumerable.Range(secuencias[0], 50), secuencias);
    }

    [Fact]
    public async Task Solicitud_PersisteYDevuelveAnalisisSeparadosPorMuestra()
    {
        await PrepararBaseAsync();
        using var fabrica = new FabricaApi(fixture.Conexion, "Development");
        using var cliente = fabrica.CreateClient();
        var usuario = await CrearUsuarioAsync(fabrica.Services, "solicitud-por-muestra", "SECRETARIA");
        await AutenticarAsync(cliente, usuario.Email!);
        Guid casoEstudioId;
        Guid humedad;
        Guid grasa;
        using (var alcance = fabrica.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AssayLabDbContext>();
            var relaciones = await db.CasoEstudioAnalisis.AsNoTracking()
                .Where(x => x.Analisis.Activo
                    && db.FormulasVersion.Any(f => f.AnalisisId == x.AnalisisId && f.Estado == EstadoFormula.Activa))
                .ToListAsync();
            var grupo = relaciones.GroupBy(x => x.CasoEstudioId).First(x => x.Select(y => y.AnalisisId).Distinct().Count() >= 2);
            casoEstudioId = grupo.Key;
            (humedad, grasa) = (grupo.ElementAt(0).AnalisisId, grupo.ElementAt(1).AnalisisId);
        }

        var respuesta = await cliente.PostAsJsonAsync("/api/v1/solicitudes", new
        {
            cliente = new { identificacion = $"09{Random.Shared.Next(10000000, 99999999)}", razonSocial = "Cliente por muestra" },
            casoEstudioId,
            muestras = new object[]
            {
                new { nombre = "Panela", analisisIds = new[] { humedad, grasa } },
                new { nombre = "Agua", analisisIds = new[] { humedad } },
            },
            analisisIds = new[] { humedad, grasa },
        });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var creada = JsonNode.Parse(await respuesta.Content.ReadAsStringAsync())!;
        Assert.Equal(2, creada["muestras"]![0]!["analisisIds"]!.AsArray().Count);
        Assert.Single(creada["muestras"]![1]!["analisisIds"]!.AsArray());
        using var verificacion = fabrica.Services.CreateScope();
        var dbVerificacion = verificacion.ServiceProvider.GetRequiredService<AssayLabDbContext>();
        var solicitudId = Guid.Parse(creada["id"]!.GetValue<string>());
        var asignaciones = await dbVerificacion.SolicitudesAnalisis.AsNoTracking()
            .Where(x => x.SolicitudId == solicitudId).ToListAsync();
        Assert.Equal(3, asignaciones.Count);
        Assert.All(asignaciones, x => Assert.NotNull(x.MuestraId));
    }

    private async Task PrepararBaseAsync() { await using var db = fixture.CrearContexto(); await db.Database.MigrateAsync(); }
    private static async Task<UsuarioAssayLab> CrearUsuarioAsync(IServiceProvider servicios, string prefijo, string rol)
    { using var scope = servicios.CreateScope(); var users = scope.ServiceProvider.GetRequiredService<UserManager<UsuarioAssayLab>>(); var email = $"{prefijo}-{Guid.CreateVersion7()}@prueba.local"; var user = new UsuarioAssayLab { Id = Guid.CreateVersion7(), UserName = email, Email = email, EmailConfirmed = true, Nombre = prefijo, LockoutEnabled = true }; Assert.True((await users.CreateAsync(user, Clave)).Succeeded); Assert.True((await users.AddToRoleAsync(user, rol)).Succeeded); return user; }
    private static async Task AutenticarAsync(HttpClient cliente, string email) { var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email, clave = Clave }); var sesion = await login.Content.ReadFromJsonAsync<SesionRespuesta>(); cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.AccessToken); }
    private sealed record JsonSolicitud(Guid Id);
    private sealed record JsonCliente(string Identificacion, string RazonSocial);
    private sealed record JsonMuestra(Guid Id, string Nombre);
    private sealed record JsonSolicitudCompleta(Guid Id, string NumeroOrden, JsonCliente Cliente, string? TipoServicio, Guid? CasoEstudioId, IReadOnlyList<JsonMuestra> Muestras, IReadOnlyList<Guid> AnalisisIds, uint Version);
    private sealed record PaginaSolicitudes(IReadOnlyList<JsonSolicitudCompleta> Items, int Pagina, int Tamano, int Total);
}
