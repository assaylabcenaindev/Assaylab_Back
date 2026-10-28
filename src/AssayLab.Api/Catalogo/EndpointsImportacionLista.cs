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

        var nombreLista = $"Lista laboratorio sin IVA · {vista.Sha256}";
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var anterior = await db.ListasPrecio.AsNoTracking()
            .Where(x => x.Nombre == nombreLista).Select(x => new { x.Id, Cantidad = x.Precios.Count })
            .FirstOrDefaultAsync(ct);
        if (anterior is not null)
            return Results.Ok(new ResultadoImportacion(anterior.Id, vista.Total, 0, anterior.Cantidad,
                vista.SinPrecio + vista.PrecioCero, true));

        var existentes = await db.Analisis.ToListAsync(ct);
        var porCodigo = existentes.ToDictionary(x => LectorListaAnalisisXlsx.Normalizar(x.Codigo));
        var porNombre = existentes.GroupBy(x => LectorListaAnalisisXlsx.Normalizar(x.Nombre))
            .Where(x => x.Count() == 1).ToDictionary(x => x.Key, x => x.Single());
        var nombreRepetido = vista.Filas.GroupBy(x => LectorListaAnalisisXlsx.Normalizar(x.Nombre))
            .Where(x => x.Count() > 1).Select(x => x.Key).ToHashSet();
        var lista = new ListaPrecio(nombreLista, DateOnly.FromDateTime(DateTime.UtcNow));
        var nuevos = 0;
        var sinPrecio = 0;
        foreach (var fila in vista.Filas)
        {
            var claveCodigo = LectorListaAnalisisXlsx.Normalizar(fila.Codigo);
            var claveNombre = LectorListaAnalisisXlsx.Normalizar(fila.Nombre);
            Analisis analisis;
            if (porCodigo.TryGetValue(claveCodigo, out var porCodigoExistente))
            {
                if (LectorListaAnalisisXlsx.Normalizar(porCodigoExistente.Nombre) != claveNombre)
                    return Results.Conflict(new { title = $"Fila {fila.Fila}: el código ya pertenece a otro análisis." });
                analisis = porCodigoExistente;
            }
            else if (!nombreRepetido.Contains(claveNombre) && porNombre.TryGetValue(claveNombre, out var porNombreExistente))
            {
                analisis = porNombreExistente;
            }
            else
            {
                analisis = Analisis.PendienteDeLista(fila.Codigo, fila.Nombre);
                db.Analisis.Add(analisis);
                porCodigo.Add(claveCodigo, analisis);
                nuevos++;
            }
            if (fila.PrecioSinIva is > 0)
                lista.Precios.Add(new PrecioAnalisis(lista.Id, analisis.Id, fila.PrecioSinIva.Value));
            else sinPrecio++;
        }
        if (lista.Precios.Select(x => x.AnalisisId).Distinct().Count() != lista.Precios.Count)
            return Results.Conflict(new { title = "Dos filas corresponden al mismo análisis. Revisa la lista antes de importar." });
        db.ListasPrecio.Add(lista);
        auditoria.Registrar(new EventoAuditoriaNegocio("ListaPrecio", lista.Id.ToString(),
            "LISTA_LABORATORIO_IMPORTADA", "OK", DespuesJson: JsonSerializer.Serialize(new
            {
                fuenteSha256 = vista.Sha256,
                vista.Total,
                nuevos,
                precios = lista.Precios.Count,
                sinPrecio,
                activa = false,
            })));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Results.Ok(new ResultadoImportacion(lista.Id, vista.Total, nuevos,
            lista.Precios.Count, sinPrecio, false));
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
