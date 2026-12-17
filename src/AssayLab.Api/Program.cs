using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AssayLab.Api.Auditoria;
using AssayLab.Api.Catalogo;
using AssayLab.Api.Contracts.Health;
using AssayLab.Api.Correo;
using AssayLab.Api.Cotizaciones;
using AssayLab.Api.Documentos;
using AssayLab.Api.Formulas;
using AssayLab.Api.Identidad;
using AssayLab.Api.Informes;
using AssayLab.Api.Middleware;
using AssayLab.Api.Notificaciones;
using AssayLab.Api.OpenApi;
using AssayLab.Api.OrdenesTrabajo;
using AssayLab.Api.Pagos;
using AssayLab.Api.Persistencia;
using AssayLab.Api.Portal;
using AssayLab.Api.Procesos;
using AssayLab.Api.Resultados;
using AssayLab.Api.Solicitudes;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Application.Abstractions.Correo;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Formulas;
using AssayLab.Infrastructure.Catalogo;
using AssayLab.Infrastructure.Documentos;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
    options.UseUtcTimestamp = true;
    options.JsonWriterOptions = new JsonWriterOptions
    {
        Indented = false,
    };
});

builder.Services.AddOpenApi(opciones =>
{
    opciones.AddDocumentTransformer<SeguridadOpenApiTransformer>();
    opciones.AddOperationTransformer<SeguridadOperacionOpenApiTransformer>();
    opciones.AddOperationTransformer<CotizacionesOpenApiTransformer>();
    opciones.AddOperationTransformer<ResultadosOpenApiTransformer>();
});
builder.Services.ConfigureHttpJsonOptions(opciones =>
    opciones.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false)));
builder.Services.AgregarPersistencia();
builder.Services.AgregarIdentidad();
builder.Services.AgregarProteccionDatos(builder.Configuration);
var origenesSpa = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(opciones => opciones.AddPolicy("Spa", politica =>
{
    if (origenesSpa.Length == 0) return;
    politica.WithOrigins(origenesSpa).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
}));
builder.Services.AddScoped<ServicioSesion>();
builder.Services.AddScoped<ServicioRecuperacionClave>();
builder.Services.AddScoped<ServicioBandejaCorreo>();
builder.Services.AddScoped<ProcesadorCorreo>();
var proveedorCorreo = builder.Configuration["Correo:Proveedor"] ?? "ArchivoLocal";
builder.Services.AddSingleton<IProveedorCorreo>(sp => proveedorCorreo.ToLowerInvariant() switch
{
    "archivolocal" => ActivatorUtilities.CreateInstance<ProveedorCorreoArchivoLocal>(sp),
    "smtp" => ActivatorUtilities.CreateInstance<ProveedorCorreoSmtp>(sp),
    _ => throw new InvalidOperationException("Correo:Proveedor debe ser ArchivoLocal o Smtp."),
});
builder.Services.AddSingleton<IGeneradorPdfCotizacion, GeneradorPdfCotizacionQuest>();
builder.Services.AddSingleton<IGeneradorPdfOrdenTrabajo, GeneradorPdfOrdenTrabajoQuest>();
builder.Services.AddSingleton<IGeneradorPdfInformeResultados, GeneradorPdfInformeResultadosQuest>();
var directorioDocumentos = builder.Configuration["Documentos:Directorio"];
if (string.IsNullOrWhiteSpace(directorioDocumentos))
    directorioDocumentos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AssayLab", "archivos");
builder.Services.AddSingleton<IAlmacenamientoArchivos>(new AlmacenamientoArchivosLocal(directorioDocumentos));
builder.Services.AddScoped<ServicioArchivosDocumento>();
builder.Services.AddScoped<ServicioDocumentosCotizacion>();
builder.Services.AddScoped<ServicioDocumentosSolicitud>();
builder.Services.AddSingleton<IGeneradorPdfSolicitud, GeneradorPdfSolicitudQuest>();
builder.Services.AddScoped<ServicioPreparacionCotizacionesOficiales>();
builder.Services.AddScoped<ServicioDocumentosOrdenTrabajo>();
builder.Services.AddScoped<ServicioInformesResultados>();
builder.Services.AddScoped<ServicioReconstruccionInformesHistoricos>();
builder.Services.AddScoped<ServicioCargaOperativaHistorica>();
builder.Services.AddScoped<ServicioPortalCliente>();
builder.Services.AddScoped<ServicioPerfil>();
builder.Services.AddScoped<ServicioNotificaciones>();
builder.Services.AddSingleton<EvaluadorFormulaDecimal>();
if (builder.Configuration.GetValue("Correo:Worker:Habilitado", true)
    && !string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("AssayLab")))
    builder.Services.AddHostedService<WorkerCorreo>();
builder.Services.AddScoped<IAuthorizationHandler, UsuarioVigenteHandler>();
var claveJwt = builder.Configuration["Identidad:Jwt:Clave"];
if (!string.IsNullOrWhiteSpace(claveJwt))
{
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(opciones =>
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(claveJwt)),
            ClockSkew = TimeSpan.FromSeconds(30),
        });
}
else builder.Services.AddAuthentication();
builder.Services.AddAuthorization(opciones =>
{
    opciones.DefaultPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .AddRequirements(new UsuarioVigenteRequirement())
        .Build();
    foreach (var permiso in Permisos.Todos)
        opciones.AddPolicy(permiso, politica => politica
            .RequireAuthenticatedUser()
            .AddRequirements(new UsuarioVigenteRequirement(permiso)));
    opciones.AddPolicy(Permisos.SolicitudConsultar, politica => politica
        .RequireAuthenticatedUser()
        .AddRequirements(new UsuarioVigenteRequirement(
            permisosAlternativos: [Permisos.SolicitudRegistrar, Permisos.SolicitudEditar])));
    opciones.AddPolicy(Permisos.AccederUsuarios, politica => politica
        .RequireAuthenticatedUser()
        .AddRequirements(new UsuarioVigenteRequirement(
            permisosAlternativos: [Permisos.GestionarUsuarios, Permisos.GestionarUsuariosOperativos])));
});
builder.Services.AddHttpContextAccessor();
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddScoped<MedicionLecturas>();
    builder.Services.AddSingleton<IInterceptor, MedicionLecturas.Conexion>();
    builder.Services.AddSingleton<IInterceptor, MedicionLecturas.Lectura>();
}
builder.Services.AddScoped<IContextoAuditoria, ContextoAuditoriaHttp>();
builder.Services.AddExceptionHandler<EntradaInvalidaExceptionHandler>();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.TraceIdentifier;
    };
});

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors("Spa");
if (app.Environment.IsDevelopment()) MedicionLecturas.Configurar(app);
app.UseAuthentication();
app.UseMiddleware<VigenciaSesionMiddleware>();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health/live", () => TypedResults.Ok(new HealthResponse("Healthy")))
    .WithName("GetLiveness")
    .WithSummary("Comprueba que el proceso de la API está activo.")
    .WithDescription("No consulta dependencias externas; esas comprobaciones pertenecen a /health/ready.");

app.MapGet("/health/ready", async (EstadoPersistencia persistencia, CancellationToken cancellationToken) =>
    {
        var lista = await persistencia.EstaListaAsync(cancellationToken);
        return Results.Json(new HealthResponse(lista ? "Healthy" : "Unhealthy"), statusCode: lista ? 200 : 503);
    })
    .WithName("GetReadiness")
    .WithSummary("Comprueba PostgreSQL y las migraciones aplicadas.")
    .Produces<HealthResponse>(200)
    .Produces<HealthResponse>(503);

app.MapearIdentidad();
app.MapearCatalogo();
app.MapearImportacionLista();
app.MapearSolicitudes();
app.MapearCotizaciones();
app.MapearCorreo();
app.MapearDocumentos();
app.MapearPortal();
app.MapearNotificaciones();
app.MapearPagos();
app.MapearOrdenesTrabajo();
app.MapearProcesos();
app.MapearFormulas();
app.MapearResultados();
app.MapearInformes();
app.MapearInformesHistoricos();
app.MapearAuditoria();

if (app.Environment.IsDevelopment()
    && app.Configuration.GetValue<bool>("Catalogo:SemillaDesarrollo:Habilitada")
    && !string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("AssayLab")))
{
    await SemillaCatalogo.AplicarAsync(app.Services);
}

if (app.Configuration.GetValue("Plantillas:SemillaInstitucional:Habilitada", true)
    && !string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("AssayLab")))
{
    var plantillasCreadas = await SemillaPlantillasInstitucionales.AplicarAsync(app.Services);
    if (plantillasCreadas > 0)
        app.Logger.LogInformation("Plantillas institucionales base creadas: {Creadas}.", plantillasCreadas);
}

if (app.Configuration.GetValue<bool>("Formulas:SemillaFormatosReales:Habilitada")
    && !string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("AssayLab")))
{
    await using var alcanceFormulas = app.Services.CreateAsyncScope();
    var dbFormulas = alcanceFormulas.ServiceProvider.GetRequiredService<AssayLabDbContext>();
    var cargaFormulas = await EndpointsFormulas.CargarFormatosRealesEnBaseAsync(dbFormulas);
    app.Logger.LogInformation(
        "Carga de fórmulas verificadas: {Creadas} creadas, {Omitidas} existentes, {Faltantes} sin análisis coincidente.",
        cargaFormulas.Creadas.Count,
        cargaFormulas.Omitidas.Count,
        cargaFormulas.Faltantes.Count);
}

app.Run();

public partial class Program;
