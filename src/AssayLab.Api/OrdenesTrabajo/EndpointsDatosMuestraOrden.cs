using System.Data;
using System.Security.Claims;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AssayLab.Api.OrdenesTrabajo;

public static partial class EndpointsOrdenesTrabajo
{
    private static void MapearDatosMuestra(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/ot/{id:guid}/muestras", LeerDatosMuestra)
            .RequireAuthorization(Permisos.OtBandeja).WithTags("Órdenes de trabajo")
            .WithName("LeerDatosCompartidosMuestraOrdenTrabajo")
            .WithSummary("Consulta la muestra vigente sin exponer facturación ni precios.")
            .Produces<DatosMuestraOrdenRespuesta>().Produces(403).Produces(404);
        app.MapPut("/api/v1/ot/{id:guid}/muestras/{seccion}", GuardarDatosMuestra)
            .RequireAuthorization(Permisos.OtBandeja, Permisos.MuestraTrazabilidadEditar)
            .WithTags("Órdenes de trabajo").WithName("ActualizarDatosCompartidosMuestraOrdenTrabajo")
            .WithSummary("Completa identificación, recepción u organolépticos en el mismo registro de Solicitud.")
            .Produces<DatosMuestraOrdenRespuesta>().ProducesValidationProblem(422).Produces(403).Produces(404).Produces(409).Produces(412);
    }

    private static async Task<(bool Editar, bool Resultados)> PermisosDatosMuestra(
        OrdenTrabajo orden, ClaimsPrincipal principal, IAuthorizationService autorizacion)
    {
        if (orden.Estado == EstadoOrdenTrabajo.EnviadaAInforme) return (false, false);
        var trazabilidad = (await autorizacion.AuthorizeAsync(principal, Permisos.MuestraTrazabilidadEditar)).Succeeded;
        var superior = (await autorizacion.AuthorizeAsync(principal, Permisos.ResultadoCorregir)).Succeeded;
        var comercial = (await autorizacion.AuthorizeAsync(principal, Permisos.SolicitudEditar)).Succeeded;
        var tecnico = (await autorizacion.AuthorizeAsync(principal, Permisos.ResultadoRegistrar)).Succeeded;
        var asignado = ObtenerUsuarioId(principal, out var usuario) && orden.Asignaciones.Any(x => x.UsuarioId == usuario);
        return (trazabilidad && (superior || comercial || (tecnico && asignado)),
            trazabilidad && tecnico && (superior || asignado));
    }

    private static async Task<IResult> LeerDatosMuestra(Guid id, ClaimsPrincipal principal,
        IAuthorizationService autorizacion, AssayLabDbContext db, CancellationToken ct)
    {
        var orden = await db.OrdenesTrabajo.AsNoTracking().Include(x => x.Asignaciones).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (orden is null) return Results.NotFound();
        var origen = await db.Solicitudes.AsNoTracking().Include(x => x.Muestras).SingleAsync(x => x.Id == orden.SolicitudId, ct);
        var permisos = await PermisosDatosMuestra(orden, principal, autorizacion);
        return Results.Ok(DatosCompartidos(origen, permisos.Editar, permisos.Resultados));
    }

    private static async Task<IResult> GuardarDatosMuestra(Guid id, string seccion, DatosMuestraOrdenEntrada entrada,
        ClaimsPrincipal principal, HttpRequest http, IAuthorizationService autorizacion,
        AssayLabDbContext db, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var orden = await db.OrdenesTrabajo.Include(x => x.Asignaciones).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (orden is null) return Results.NotFound();
        var permisos = await PermisosDatosMuestra(orden, principal, autorizacion);
        if (!permisos.Editar || (seccion == "organolepticos" && !permisos.Resultados)) return Results.Forbid();
        var origen = await db.Solicitudes.Include(x => x.Muestras).SingleAsync(x => x.Id == orden.SolicitudId, ct);
        var recibido = http.Headers.IfMatch.ToString().Trim().Trim('"');
        if (!uint.TryParse(recibido, out var version) || version != origen.Version) return Results.StatusCode(412);
        if (entrada.Muestras is not { Count: > 0 } || entrada.Muestras.Count > origen.Muestras.Count
            || entrada.Muestras.Any(x => x is null)
            || entrada.Muestras.Select(x => x.MuestraId).Distinct().Count() != entrada.Muestras.Count)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["muestras"] = ["Indica muestras de la orden, sin repetir."] }, statusCode: 422);
        try
        {
            foreach (var muestra in entrada.Muestras)
            {
                CamposMuestraPorEtapa.Validar(muestra, seccion);
                if (seccion != "organolepticos") continue;
                var actual = origen.Muestras.FirstOrDefault(m => m.Id == muestra.MuestraId)
                    ?? throw new ArgumentException("La muestra no pertenece a esta orden.");
                CamposMuestraPorEtapa.ValidarSoloResultados(muestra.Organolepticos, actual);
            }
            origen.ActualizarTrazabilidad(entrada.Muestras);
            db.Entry(origen).Property(x => x.ActualizadoEn).IsModified = true;
            // Participar en la concurrencia del cierre: no aceptar una edición simultánea
            // después de que otro usuario haya enviado la orden a informe.
            db.Entry(orden).Property(x => x.ActualizadoEn).IsModified = true;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.Ok(DatosCompartidos(origen, permisos.Editar, permisos.Resultados));
        }
        catch (ArgumentException ex) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["muestras"] = [ex.Message] }, statusCode: 422); }
        catch (InvalidOperationException ex) { return Results.Conflict(new { title = ex.Message }); }
        catch (DbUpdateConcurrencyException) { return Results.StatusCode(412); }
        catch (Exception ex) when (ex is PostgresException { SqlState: "40001" or "40P01" }
            || ex is DbUpdateException { InnerException: PostgresException { SqlState: "40001" or "40P01" } })
        { return Results.StatusCode(412); }
    }

    private static DatosMuestraOrdenRespuesta DatosCompartidos(Solicitud solicitud, bool puedeEditar, bool puedeResultados) =>
        new(solicitud.Id, solicitud.Version, solicitud.Estado.ToString(), puedeEditar, puedeResultados,
            solicitud.Muestras.OrderBy(x => x.Id).Select(m => new MuestraCompartidaRespuesta(
                m.Id, m.Nombre, m.Matriz, m.Descripcion ?? m.Nombre, m.Lote,
                m.FechaElaboracion, m.FechaVencimiento, m.FechaHoraToma, m.LugarToma, m.MuestraTomadaPor,
                m.FechaRecepcion, m.PeriodoEnsayoInicio, m.PeriodoEnsayoFin, m.TemperaturaRecepcion,
                m.ContenidoDeclarado, m.ContenidoEncontrado, m.TipoEnvase, m.DatosDocumentales,
                new(m.Color, m.Olor, m.Sabor, m.Textura, m.Aspecto, m.EstadoOrganoleptico, m.Apariencia, m.OtrosOrganolepticos)))
            .ToArray());

    public sealed record DatosMuestraOrdenEntrada(IReadOnlyList<MuestraTrazabilidadEntrada> Muestras);
    public sealed record DatosMuestraOrdenRespuesta(Guid Id, uint Version, string Estado, bool PuedeEditar,
        bool PuedeResultados, IReadOnlyList<MuestraCompartidaRespuesta> Muestras);
    public sealed record MuestraCompartidaRespuesta(Guid Id, string Nombre, string? Matriz, string Descripcion,
        string? Lote, DateOnly? FechaElaboracion, DateOnly? FechaVencimiento, DateTime? FechaHoraToma,
        string? LugarToma, string? MuestraTomadaPor, DateOnly? FechaRecepcion, DateOnly? PeriodoEnsayoInicio,
        DateOnly? PeriodoEnsayoFin, string? TemperaturaRecepcion, string? ContenidoDeclarado,
        string? ContenidoEncontrado, string? TipoEnvase, DatosDocumentalesMuestra DatosDocumentales,
        OrganolepticosEntrada Organolepticos);
}
