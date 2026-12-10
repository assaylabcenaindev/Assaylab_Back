using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Formulas;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Catalogo;

public static class CorreccionCotizacionesLista
{
    private static readonly Dictionary<string, string> Equivalencias = new(StringComparer.OrdinalIgnoreCase)
    {
        ["PorCeni"] = "Cebase",
        ["PROTEINA"] = "Prot",
        ["HUMEDAD"] = "Hum",
        ["AZUCARES-TOTALES"] = "AzT",
        ["GRASA-TOTAL"] = "Grasa Tot",
        ["CoCuant Instr"] = "Col(Bib)",
    };

    public static async Task<(int BorradoresNuevos, int BorradoresActualizados)> AplicarAsync(
        AssayLabDbContext db, IAuditoria auditoria, bool aplicar, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var lista = await db.ListasPrecio.AsNoTracking().SingleAsync(x => x.Activa, ct);
        if (!lista.Nombre.StartsWith("Lista laboratorio sin IVA · ", StringComparison.Ordinal))
            throw new InvalidOperationException("Primero debe estar activa la lista del Excel adjunto.");
        var productos = await db.Analisis.AsNoTracking().ToListAsync(ct);
        var porCodigo = productos.ToDictionary(x => x.Codigo, StringComparer.OrdinalIgnoreCase);
        var porId = productos.ToDictionary(x => x.Id);
        var precios = await db.PreciosAnalisis.AsNoTracking().Where(x => x.ListaPrecioId == lista.Id)
            .ToDictionaryAsync(x => x.AnalisisId, x => x.Precio, ct);
        var formulas = await db.FormulasVersion.AsNoTracking().ToListAsync(ct);
        var porFormula = formulas.ToDictionary(x => x.Id);
        var cotizaciones = await db.Cotizaciones.Include(x => x.Lineas).ToListAsync(ct);
        var nuevas = 0;
        var actualizadas = 0;
        foreach (var origen in cotizaciones.GroupBy(x => x.SolicitudId)
            .Select(x => x.MaxBy(c => c.NumeroVersion)!).OrderBy(x => x.NumeroDocumento ?? x.NumeroOrden))
        {
            if (origen.ClaveIdempotenciaNuevaVersion?.StartsWith("lista-laboratorio-20261208:", StringComparison.Ordinal) == true)
                continue;
            if (origen.Estado is not (EstadoCotizacion.Emitida or EstadoCotizacion.Borrador))
                throw new InvalidOperationException($"La cotización {origen.NumeroDocumento} no admite corrección automática.");
            var lineas = new List<LineaCotizacionEntrada>();
            var pendientes = new List<Guid>();
            foreach (var linea in origen.Lineas.OrderBy(x => x.Orden))
            {
                var codigoDestino = Equivalencias.GetValueOrDefault(linea.Codigo, linea.Codigo);
                if (!porCodigo.TryGetValue(codigoDestino, out var producto) || !producto.Activo
                    || !precios.TryGetValue(producto.Id, out var precio))
                {
                    if (!porId.ContainsKey(linea.AnalisisId))
                        throw new InvalidOperationException($"Falta el análisis histórico {linea.Codigo}.");
                    pendientes.Add(linea.AnalisisId);
                    lineas.Add(new(linea.AnalisisId, linea.Codigo, linea.Descripcion, linea.MetodoNorma,
                        linea.Unidad, linea.Cantidad, linea.PrecioUnitario, linea.FormulaVersionId,
                        linea.LimiteCuantificacion, linea.SoloCotizacion, linea.Grupo));
                    continue;
                }
                FormulaVersion? variante = null;
                if (Equivalencias.ContainsKey(linea.Codigo))
                {
                    if (linea.Codigo.Equals("CoCuant Instr", StringComparison.OrdinalIgnoreCase))
                        variante = formulas.SingleOrDefault(x => x.AnalisisId == producto.Id && x.Estado == EstadoFormula.Activa);
                    else if (linea.FormulaVersionId is Guid id && porFormula.TryGetValue(id, out var fuente))
                    {
                        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"lista-laboratorio:{producto.Id:N}:{fuente.VarianteId:N}"));
                        var varianteId = new Guid(hash.AsSpan(0, 16));
                        variante = formulas.SingleOrDefault(x => x.AnalisisId == producto.Id && x.VarianteId == varianteId
                            && x.Estado == EstadoFormula.Activa);
                    }
                    if (variante is null)
                        throw new InvalidOperationException($"Falta la variante correspondiente de {linea.Codigo} en {producto.Codigo}.");
                }
                else if (linea.FormulaVersionId is Guid actualId)
                    variante = porFormula.GetValueOrDefault(actualId);
                lineas.Add(new(producto.Id, producto.Codigo, variante?.Nombre ?? linea.Descripcion,
                    variante?.MetodoNorma ?? linea.MetodoNorma, variante?.UnidadResultado ?? linea.Unidad,
                    linea.Cantidad, precio, variante?.Id ?? linea.FormulaVersionId,
                    variante?.LimiteCuantificacion ?? linea.LimiteCuantificacion,
                    linea.SoloCotizacion, linea.Grupo));
            }
            if (lineas.Select(x => x.AnalisisId).Distinct().Count() != lineas.Count)
                throw new InvalidOperationException($"La cotización {origen.NumeroDocumento} duplicaría un producto.");
            var cambio = origen.Lineas.OrderBy(x => x.Orden).Zip(lineas).Any(par =>
                par.First.AnalisisId != par.Second.AnalisisId || par.First.Codigo != par.Second.Codigo
                || par.First.PrecioUnitario != par.Second.PrecioUnitario
                || par.First.FormulaVersionId != par.Second.FormulaVersionId);
            if (!cambio) continue;
            Cotizacion destino;
            if (origen.Estado == EstadoCotizacion.Emitida)
            {
                var clave = $"lista-laboratorio-20261208:{origen.Id:N}";
                destino = Cotizacion.CrearNuevaVersion(origen, origen.NumeroVersion + 1,
                    "Corrección de códigos, variantes y precios según lista de laboratorio y oferta 4474.", clave);
                db.Cotizaciones.Add(destino);
                nuevas++;
            }
            else
            {
                destino = origen;
                actualizadas++;
            }
            destino.Actualizar(lineas, origen.Descuento, origen.PorcentajeImpuesto,
                origen.VigenteHasta, origen.Observaciones);
            if (destino.DatosDocumento is { } datos)
                destino.CompletarDatos(datos with { PreciosPendientes = pendientes.Count == 0 ? null : pendientes },
                    destino.NumeroDocumento ?? destino.NumeroOrden, DateTime.UtcNow);
            auditoria.Registrar(new EventoAuditoriaNegocio("Cotizacion", destino.Id.ToString(),
                "COTIZACION_LISTA_LABORATORIO_CORREGIDA_SIN_ENVIO", "OK", DespuesJson: JsonSerializer.Serialize(new
                {
                    destino.NumeroDocumento,
                    destino.NumeroVersion,
                    destino.Total,
                    Pendientes = pendientes.Count,
                    OrigenId = origen.Id,
                    ListaId = lista.Id
                })));
        }
        if (aplicar)
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        else await tx.RollbackAsync(ct);
        return (nuevas, actualizadas);
    }
}
