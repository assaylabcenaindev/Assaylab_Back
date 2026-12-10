using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Catalogo;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Catalogo;

public static class EndpointsImportacionLista
{
    public static IEndpointRouteBuilder MapearImportacionLista(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/catalogo/lista-laboratorio")
            .RequireAuthorization(Permisos.CatalogoGestionar);
        grupo.MapPost("/previsualizar", Previsualizar).DisableAntiforgery();
        grupo.MapPost("/importar", Importar)
            .RequireAuthorization(Permisos.PreciosGestionar).DisableAntiforgery();
        return app;
    }

    private static async Task<IResult> Previsualizar(IFormFile archivo, CancellationToken ct)
    {
        try { return Results.Ok(LectorListaAnalisisXlsx.Leer(await LeerArchivo(archivo, ct))); }
        catch (ArgumentException error) { return Results.BadRequest(new { title = error.Message }); }
        catch (InvalidDataException) { return Results.BadRequest(new { title = "El archivo no es un Excel válido." }); }
    }

    private static async Task<IResult> Importar(IFormFile archivo, AssayLabDbContext db,
        IAuditoria auditoria, CancellationToken ct)
    {
        VistaListaAnalisis vista;
        try { vista = LectorListaAnalisisXlsx.Leer(await LeerArchivo(archivo, ct)); }
        catch (ArgumentException error) { return Results.BadRequest(new { title = error.Message }); }
        catch (InvalidDataException) { return Results.BadRequest(new { title = "El archivo no es un Excel válido." }); }

        try { return Results.Ok(await AplicarAsync(vista, db, auditoria, ct)); }
        catch (ArgumentException error) { return Results.BadRequest(new { title = error.Message }); }
        catch (InvalidOperationException error) { return Results.Conflict(new { title = error.Message }); }
    }

    public static async Task<ResultadoImportacion> AplicarAsync(VistaListaAnalisis vista,
        AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct)
    {
        var repetidos = vista.Filas.GroupBy(x => x.Codigo.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(x => x.Count() > 1).Select(x => x.Key).ToArray();
        if (repetidos.Length > 0)
            throw new ArgumentException($"Resuelve los códigos repetidos antes de importar: {string.Join(", ", repetidos)}.");
        var nombreLista = $"Lista laboratorio sin IVA · {vista.Sha256}";
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var anterior = await db.ListasPrecio.Include(x => x.Precios)
            .SingleOrDefaultAsync(x => x.Nombre == nombreLista, ct);

        var existentes = await db.Analisis.ToListAsync(ct);
        var porCodigo = existentes.ToDictionary(x => x.Codigo.Trim(), StringComparer.OrdinalIgnoreCase);
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var lista = anterior ?? new ListaPrecio(nombreLista, hoy);
        var nuevos = 0;
        var sinPrecio = 0;
        foreach (var existente in existentes) existente.Desactivar();
        var caso = await db.CasosEstudio.Include(x => x.Analisis)
            .SingleOrDefaultAsync(x => x.Codigo == "ALIMENTOS", ct);
        if (caso is null)
        {
            caso = new CasoEstudio("ALIMENTOS", "Catálogo general del laboratorio");
            db.CasosEstudio.Add(caso);
        }
        foreach (var fila in vista.Filas)
        {
            var claveCodigo = fila.Codigo.Trim();
            var claveNombre = LectorListaAnalisisXlsx.Normalizar(fila.Nombre);
            Analisis analisis;
            if (porCodigo.TryGetValue(claveCodigo, out var porCodigoExistente))
            {
                if (LectorListaAnalisisXlsx.Normalizar(porCodigoExistente.Nombre) != claveNombre)
                    throw new InvalidOperationException($"Fila {fila.Fila}: el código ya pertenece a otro análisis.");
                analisis = porCodigoExistente;
                if (analisis.Codigo != fila.Codigo)
                    analisis.ActualizarDatosBasicos(fila.Codigo, fila.Nombre);
            }
            else
            {
                analisis = Analisis.PendienteDeLista(fila.Codigo, fila.Nombre);
                db.Analisis.Add(analisis);
                porCodigo.Add(claveCodigo, analisis);
                nuevos++;
            }
            if (caso.Analisis.All(x => x.AnalisisId != analisis.Id))
                caso.Analisis.Add(new CasoEstudioAnalisis(caso.Id, analisis.Id));
            if (fila.PrecioSinIva is >= 0)
            {
                analisis.IncorporarDesdeListaOficial(fila.Nombre, InferirTipo(fila.Nombre));
                if (lista.Precios.All(x => x.AnalisisId != analisis.Id))
                    lista.Precios.Add(new PrecioAnalisis(lista.Id, analisis.Id, fila.PrecioSinIva.Value));
            }
            else sinPrecio++;
        }
        if (lista.Precios.Select(x => x.AnalisisId).Distinct().Count() != lista.Precios.Count)
            throw new InvalidOperationException("Dos filas corresponden al mismo análisis. Revisa la lista antes de importar.");
        if (anterior is null) db.ListasPrecio.Add(lista);
        foreach (var actual in await db.ListasPrecio.Where(x => x.Activa && x.Id != lista.Id).ToListAsync(ct))
            actual.Desactivar(hoy.AddDays(-1));
        await db.SaveChangesAsync(ct);
        lista.Activar();
        var variantesNuevas = vista.EsListaAdjunta
            ? await VariantesListaLaboratorio.ReplicarAsync(db, auditoria, ct) : 0;
        auditoria.Registrar(new EventoAuditoriaNegocio("ListaPrecio", lista.Id.ToString(),
            "LISTA_LABORATORIO_IMPORTADA", "OK", DespuesJson: JsonSerializer.Serialize(new
            {
                fuenteSha256 = vista.Sha256,
                vista.Total,
                nuevos,
                precios = lista.Precios.Count,
                sinPrecio,
                variantesNuevas,
                activa = true,
            })));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new ResultadoImportacion(lista.Id, vista.Total, nuevos,
            lista.Precios.Count, sinPrecio, anterior is not null);
    }

    private static TipoAnalisis InferirTipo(string nombre)
    {
        var normalizado = LectorListaAnalisisXlsx.Normalizar(nombre);
        return normalizado.Contains("RECUENTO", StringComparison.Ordinal)
            || normalizado.Contains("DETECCION", StringComparison.Ordinal)
            || normalizado.Contains("SALMONELLA", StringComparison.Ordinal)
            || normalizado.Contains("ESCHERICHIA", StringComparison.Ordinal)
            || normalizado.Contains("MICROBIO", StringComparison.Ordinal)
                ? TipoAnalisis.Microbiologico
                : TipoAnalisis.Fisicoquimico;
    }

    private static async Task<byte[]> LeerArchivo(IFormFile archivo, CancellationToken ct)
    {
        if (archivo.Length is 0 or > 3_000_000 ||
            !archivo.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Selecciona un archivo .xlsx de hasta 3 MB.");
        await using var memoria = new MemoryStream();
        await archivo.CopyToAsync(memoria, ct);
        return memoria.ToArray();
    }

    public sealed record ResultadoImportacion(Guid ListaId, int Filas, int AnalisisNuevos,
        int PreciosCargados, int SinPrecio, bool YaExistia);
}
