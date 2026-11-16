using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AssayLab.Api.Persistencia;

internal sealed class MedicionLecturas
{
    internal double AutorizacionMs { get; private set; }
    internal double ConexionMs { get; private set; }
    internal double SqlMs { get; private set; }

    internal void RegistrarAutorizacion(TimeSpan tiempo) => AutorizacionMs = tiempo.TotalMilliseconds;
    internal void RegistrarConexion(TimeSpan tiempo) => ConexionMs += tiempo.TotalMilliseconds;
    internal void RegistrarSql(TimeSpan tiempo) => SqlMs += tiempo.TotalMilliseconds;

    internal string Encabezado(TimeSpan tiempo) => FormattableString.Invariant(
        $"auth;dur={AutorizacionMs:F2}, dbopen;dur={ConexionMs:F2}, sql;dur={SqlMs:F2}, api;dur={tiempo.TotalMilliseconds:F2}");

    internal static void Configurar(WebApplication app)
    {
        app.Use(async (http, siguiente) =>
        {
            if (!HttpMethods.IsGet(http.Request.Method) || !http.Request.Path.StartsWithSegments("/api/v1"))
            {
                await siguiente(http);
                return;
            }
            var reloj = Stopwatch.StartNew();
            var medicion = http.RequestServices.GetRequiredService<MedicionLecturas>();
            http.Response.OnStarting(() =>
            {
                http.Response.Headers.Append("Server-Timing", medicion.Encabezado(reloj.Elapsed));
                return Task.CompletedTask;
            });
            await siguiente(http);
        });
    }

    internal sealed class Conexion(IHttpContextAccessor http) : DbConnectionInterceptor
    {
        public override Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData,
            CancellationToken cancellationToken = default)
        {
            http.HttpContext?.RequestServices.GetService<MedicionLecturas>()?.RegistrarConexion(eventData.Duration);
            return Task.CompletedTask;
        }
    }

    internal sealed class Lectura(IHttpContextAccessor http) : DbCommandInterceptor
    {
        public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
            DbDataReader result, CancellationToken cancellationToken = default)
        {
            http.HttpContext?.RequestServices.GetService<MedicionLecturas>()?.RegistrarSql(eventData.Duration);
            return ValueTask.FromResult(result);
        }
    }
}
