using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Formulas;
using AssayLab.Infrastructure.Documentos;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Cotizaciones;

/// <summary>Prepara borradores correctivos, nunca sustituye documentos emitidos ni
/// modifica capturas/resultados/OT. La confirmación comercial posterior es independiente.</summary>
public sealed class ServicioPreparacionCotizacionesOficiales(AssayLabDbContext db, IAuditoria auditoria)
{
    public async Task<PreparacionOficialRespuesta> PrepararAsync(IReadOnlyList<PreparacionOficialEntrada> entradas,
        Guid responsableId, string motivo, CancellationToken ct)
    {
        if (entradas.Count is 0 or > 50 || entradas.Select(e => e.CotizacionId).Distinct().Count() != entradas.Count)
            throw new ArgumentException("Selecciona entre 1 y 50 cotizaciones únicas.");
        if (string.IsNullOrWhiteSpace(motivo) || motivo.Length > 1000)
            throw new ArgumentException("Indica un motivo de hasta 1000 caracteres.");
        if (responsableId == Guid.Empty) throw new ArgumentException("El responsable es obligatorio.");
        var propia = db.Database.CurrentTransaction is null;
        await using var tx = propia ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var ahora = DateTime.UtcNow;
        var formulas = await db.FormulasVersion.Include(f => f.Variables).Include(f => f.Constantes)
            .Include(f => f.Dependencias).Include(f => f.CalculosDerivados).Include(f => f.CasosPrueba).ToListAsync(ct);
        var versiones = formulas.GroupBy(f => f.AnalisisId).ToDictionary(g => g.Key, g => g.Max(f => f.NumeroVersion));
        var productos = await db.Analisis.AsNoTracking().ToDictionaryAsync(a => a.Id, ct);
        var lista = await db.ListasPrecio.AsNoTracking().SingleOrDefaultAsync(l => l.Activa, ct)
            ?? throw new InvalidOperationException("No existe una lista de precios activa.");
        var precios = await db.PreciosAnalisis.AsNoTracking().Where(p => p.ListaPrecioId == lista.Id)
            .ToDictionaryAsync(p => p.AnalisisId, p => p.Precio, ct);
        var preparadas = new List<Guid>();
        var formulasNuevas = 0;
        foreach (var entrada in entradas)
        {
            var origen = await db.Cotizaciones.Include(c => c.Lineas).SingleOrDefaultAsync(c => c.Id == entrada.CotizacionId, ct)
                ?? throw new ArgumentException("Una cotización seleccionada ya no existe.");
            var clave = $"formato-oficial-20261206:{origen.Id:N}";
            var previa = await db.Cotizaciones.SingleOrDefaultAsync(c => c.CotizacionOrigenId == origen.Id
                && c.ClaveIdempotenciaNuevaVersion == clave, ct);
            if (previa is not null) { preparadas.Add(previa.Id); continue; }
            if (origen.Estado != EstadoCotizacion.Emitida || origen.Version != entrada.Version)
                throw new InvalidOperationException("La versión de origen cambió o no está emitida. Recarga antes de preparar.");
            if (await db.Cotizaciones.AnyAsync(c => c.SolicitudId == origen.SolicitudId && c.Estado == EstadoCotizacion.Borrador, ct))
                throw new InvalidOperationException("Una solicitud ya tiene un borrador pendiente; no se sobrescribe.");
            var solicitud = await db.Solicitudes.SingleAsync(s => s.Id == origen.SolicitudId, ct);
            var orden = await db.OrdenesTrabajo.Include(o => o.Analisis).ThenInclude(a => a.Resultado).ThenInclude(r => r.Campos)
                .SingleOrDefaultAsync(o => o.SolicitudId == origen.SolicitudId, ct)
                ?? throw new InvalidOperationException("La adaptación de expedientes requiere su OT de origen.");
            var snapshot = await db.InformesResultados.AsNoTracking().Where(i => i.OrdenTrabajoId == orden.Id)
                .OrderByDescending(i => i.NumeroVersion).Select(i => i.DatosSnapshotJson).FirstAsync(ct);
            using var json = JsonDocument.Parse(snapshot);
            var numero = json.RootElement.GetProperty("numeroInforme").GetString()!;
            var es4474 = numero == "4474-00-FQ1";
            var lineas = new List<LineaCotizacionEntrada>();
            var preciosPendientes = new List<Guid>();
            foreach (var linea in origen.Lineas.OrderBy(l => l.Orden).ThenBy(l => l.Codigo))
            {
                var detalles = orden.Analisis.Where(a => a.AnalisisId == linea.AnalisisId).ToArray();
                if (detalles.Length == 0 || detalles.Select(d => (d.Resultado.FormulaVersionId, d.Resultado.Metodo)).Distinct().Count() != 1)
                    throw new InvalidOperationException($"Revisa la trazabilidad por muestra del producto {linea.Codigo}.");
                var detalle = detalles[0];
                var fuente = formulas.SingleOrDefault(f => f.Id == detalle.Resultado.FormulaVersionId)
                    ?? throw new InvalidOperationException($"No se encontró la fórmula de origen de {linea.Codigo}.");
                var metodo = es4474 ? Metodo4474(linea.Codigo) ?? detalle.Resultado.Metodo : detalle.Resultado.Metodo;
                if (string.IsNullOrWhiteSpace(metodo))
                    throw new InvalidOperationException($"Falta un método verificable en el expediente para {linea.Codigo}.");
                var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"documentacion-cotizacion:{fuente.Id:N}:{metodo}"));
                var variante = new Guid(hash.AsSpan(0, 16));
                var formula = formulas.SingleOrDefault(f => f.VarianteId == variante && f.Estado == EstadoFormula.Activa);
                if (formula is null)
                {
                    versiones.TryGetValue(fuente.AnalisisId, out var ultima);
                    CasoPruebaFormula? casoVerificado = null;
                    if (!fuente.EsResultadoDirecto() && !fuente.EsValorConstante() && fuente.CasosPrueba.Count == 0)
                    {
                        var valores = detalle.Resultado.Campos.ToDictionary(c => c.Clave, c => c.Valor ?? "");
                        if (!decimal.TryParse(detalle.Resultado.ValorCalculado?.Replace(',', '.'),
                            System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var esperado))
                            throw new InvalidOperationException($"El resultado de origen de {linea.Codigo} no es un control numérico verificable.");
                        var tolerancia = 1m;
                        for (var e = 0; e < fuente.EscalaResultado; e++) tolerancia /= 10m;
                        casoVerificado = new CasoPruebaFormula(fuente.Id, "Control de la captura conservada del expediente",
                            JsonSerializer.Serialize(valores), esperado, tolerancia);
                    }
                    formula = FormulaVersion.CrearRevisionDocumental(fuente, ultima + 1,
                        fuente.Nombre ?? detalle.DescripcionAnalisis, metodo, responsableId, ahora, variante, casoVerificado);
                    ComprobarCasos(formula);
                    versiones[fuente.AnalisisId] = ultima + 1;
                    db.FormulasVersion.Add(formula); formulas.Add(formula); formulasNuevas++;
                    auditoria.Registrar(new EventoAuditoriaNegocio("FormulaVersion", formula.Id.ToString(),
                        "FORMULA_DOCUMENTACION_VERSIONADA", "OK", DespuesJson: JsonSerializer.Serialize(new
                        { OrigenId = fuente.Id, formula.NumeroVersion, formula.MetodoNorma, Motivo = motivo })));
                }
                var precioFuente = es4474 ? Precio4474(linea.Codigo) : null;
                var precio = precioFuente ?? precios.GetValueOrDefault(linea.AnalisisId);
                if (precioFuente is null && !precios.ContainsKey(linea.AnalisisId))
                {
                    precio = linea.PrecioUnitario;
                    preciosPendientes.Add(linea.AnalisisId);
                }
                var producto = productos[linea.AnalisisId];
                lineas.Add(new(linea.AnalisisId, linea.Codigo, formula.Nombre ?? linea.Descripcion,
                    metodo, formula.UnidadResultado, linea.Cantidad, precio, formula.Id, formula.LimiteCuantificacion,
                    false, GeneradorPdfCotizacionQuest.EsMetal(producto.Codigo, producto.Nombre) ? "METALES PESADOS" : "ANÁLISIS PARA TABLA NUTRICIONAL"));
            }
            if (es4474)
            {
                var ordenProductos = new[] { "PorCeni", "PROTEINA", "HUMEDAD", "CoCuant Instr",
                    "AZUCARES-TOTALES", "GRASA-TOTAL", "AGBib", "SODIO", "FiC", "CaNoFi", "ArCuant", "PlCuan" };
                lineas = lineas.OrderBy(l => Array.IndexOf(ordenProductos, l.Codigo) is var posicion && posicion >= 0 ? posicion : int.MaxValue).ToList();
                var tabla = productos.Values.SingleOrDefault(a => a.Codigo == ProductoTablaNutricional.Codigo && a.Activo)
                    ?? throw new InvalidOperationException("Prepara primero el servicio TN de USD 5 sin IVA.");
                var formula = formulas.SingleOrDefault(f => f.AnalisisId == tabla.Id && f.SoloCotizacion && f.Estado == EstadoFormula.Activa)
                    ?? throw new InvalidOperationException("Falta la fórmula comercial de Tabla Nutricional.");
                lineas.Insert(Math.Min(3, lineas.Count), new(tabla.Id, tabla.Codigo, "Tabla Nutricional", formula.MetodoNorma,
                    "", 1, 5, formula.Id, null, true, "ANÁLISIS PARA TABLA NUTRICIONAL"));
            }
            var version = (await db.Cotizaciones.Where(c => c.SolicitudId == origen.SolicitudId).MaxAsync(c => c.NumeroVersion, ct)) + 1;
            var nueva = Cotizacion.CrearNuevaVersion(origen, version, motivo.Trim(), clave);
            nueva.Actualizar(lineas, origen.Descuento, 15m, null, origen.Observaciones);
            nueva.CompletarDatos(new(
                solicitud.InformeRazonSocial ?? solicitud.FacturacionRazonSocial ?? origen.ClienteRazonSocial,
                solicitud.InformeDestinatario, solicitud.InformeEmail, solicitud.InformeTelefono,
                Introduccion: es4474 ? "A continuación presentamos a usted los precios de análisis con cambios solicitados en panela granulada. Según su pedido enviado por WhatsApp, aplica Norma INEN 2331:2022 Panela - Requisitos." : null,
                Nota: "(d) Ensayos subcontratados a laboratorio acreditado evaluado internamente.",
                FormaPago: "60% a la recepción de muestras, 40% a la entrega de resultados",
                ValidezOferta: "60 días",
                InformacionMuestras: es4474 ? "Se requieren al menos 3 envases de 100 g de producto, del mismo lote y en el material de empaque final de comercialización, correctamente cerrados." : null,
                TiempoEntrega: "Se entregarán en 15 días laborables.",
                PreciosPendientes: preciosPendientes.Count == 0 ? null : preciosPendientes),
                numero, ahora);
            db.Cotizaciones.Add(nueva); preparadas.Add(nueva.Id);
            auditoria.Registrar(new EventoAuditoriaNegocio("Cotizacion", nueva.Id.ToString(),
                "COTIZACION_OFICIAL_PREPARADA", "OK", DespuesJson: JsonSerializer.Serialize(new
                {
                    OrigenId = origen.Id,
                    nueva.NumeroDocumento,
                    nueva.NumeroVersion,
                    nueva.Total,
                    Motivo = motivo,
                    Emitida = false,
                    OrigenPrecios = es4474 ? "Plantilla aportada para 4474" : "Catálogo vigente; faltantes señalados"
                })));
        }
        await db.SaveChangesAsync(ct);
        if (tx is not null) await tx.CommitAsync(ct);
        return new(preparadas, formulasNuevas);
    }

    private static void ComprobarCasos(FormulaVersion formula)
    {
        if (formula.EsResultadoDirecto()) return;
        foreach (var caso in formula.CasosPrueba)
        {
            var textos = JsonSerializer.Deserialize<Dictionary<string, string>>(caso.ValoresJson)!;
            var nombres = formula.Variables.Where(v => v.Tipo != TipoVariableFormula.Texto).Select(v => v.Nombre)
                .Concat(formula.Dependencias.Select(v => v.Nombre));
            var valores = nombres.ToDictionary(n => n, n => decimal.Parse(textos[n].Replace(',', '.'),
                System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture));
            var resultado = EvaluadorFormulaVersion.Evaluar(formula, valores, new EvaluadorFormulaDecimal());
            if (Math.Abs(resultado - caso.ResultadoEsperado) > caso.Tolerancia)
                throw new InvalidOperationException("Una fórmula de origen no reprodujo su caso. No se prepararán cotizaciones.");
        }
    }

    private static string? Metodo4474(string codigo) => codigo switch
    {
        "PorCeni" => "Gravimétrico (Interno PEE/LC/04; Norma INEN 520)",
        "PROTEINA" => "Kjeldahl (Interno PEE/LC/06; Norma INEN 519)",
        "HUMEDAD" => "Gravimetría (Norma INEN 265)",
        "CoCuant Instr" or "GRASA-TOTAL" or "AGBib" => "Bibliografía - Cálculo",
        "AZUCARES-TOTALES" => "Volumétrico - Método de Lane y Eynon (AOAC 923.09)",
        "SODIO" or "ArCuant" or "PlCuan" => "E Absorción Atómica",
        "FiC" => "Gravimétrico (Norma INEN 522)",
        "CaNoFi" => "Cálculo por diferencia a 100",
        _ => null,
    };

    // Oferta concreta aportada por el usuario: no cambia la tarifa general.
    private static decimal? Precio4474(string codigo) => codigo switch
    {
        "PorCeni" => 9m,
        "PROTEINA" => 18m,
        "HUMEDAD" => 10m,
        "CoCuant Instr" or "GRASA-TOTAL" or "AGBib" or "CaNoFi" => 0m,
        "AZUCARES-TOTALES" => 28m,
        "SODIO" => 25m,
        "FiC" => 16m,
        "ArCuant" => 40m,
        "PlCuan" => 35m,
        _ => null,
    };
}

public sealed record PreparacionOficialEntrada(Guid CotizacionId, uint Version);
public sealed record PreparacionOficialRespuesta(IReadOnlyList<Guid> Cotizaciones, int FormulasNuevas);
