using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Informes;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Pagos;
using AssayLab.Domain.Resultados;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Informes;

public sealed record ReconstruccionHistoricaResultado(
    Guid InformeHistoricoId,
    string NumeroOriginal,
    Guid SolicitudId,
    Guid OrdenTrabajoId,
    Guid? InformeResultadosId,
    int AnalisisReconstruidos,
    int AnalisisCatalogo,
    int AnalisisHistoricosCreados,
    bool YaExistia,
    string Estado);

public sealed class ServicioReconstruccionInformesHistoricos(
    AssayLabDbContext db,
    ServicioInformesResultados informes,
    TimeProvider reloj)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly Regex Incertidumbre = new(
        @"\s*\(\s*U\s*:\s*(?<u>[^)]+)\)\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public async Task<ReconstruccionHistoricaResultado> ReconstruirAsync(
        Guid informeHistoricoId,
        Guid usuarioId,
        CancellationToken ct)
    {
        if (usuarioId == Guid.Empty)
            throw new ArgumentException("El usuario importador es obligatorio.", nameof(usuarioId));

        var informeHistorico = await db.InformesHistoricos.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == informeHistoricoId, ct)
            ?? throw new KeyNotFoundException("El informe histórico no existe.");
        var marca = Marca(informeHistorico.Id);
        var existente = await db.Solicitudes.AsNoTracking()
            .Where(x => x.NumeroOfertaServicios == marca)
            .Select(x => new { x.Id, x.NumeroOrden })
            .SingleOrDefaultAsync(ct);
        if (existente is not null)
            return await RespuestaExistente(informeHistorico, existente.Id, ct);

        var cliente = await db.Clientes.SingleAsync(x => x.Id == informeHistorico.ClienteId, ct);
        var datos = JsonSerializer.Deserialize<DatosHistoricos>(informeHistorico.DatosTranscritosJson, Json)
            ?? throw new InvalidOperationException("La transcripción histórica no es válida.");
        var resultados = datos.Resultados
            .Where(x => !string.IsNullOrWhiteSpace(x.Parametro) && !string.IsNullOrWhiteSpace(x.Valor))
            .ToArray();
        if (resultados.Length == 0)
            throw new InvalidOperationException("El informe histórico no contiene resultados transcritos para reconstruir.");

        var analisisCatalogo = await db.Analisis.Include(x => x.Precios).ToListAsync(ct);
        var asignaciones = ResolverAnalisis(resultados, analisisCatalogo, informeHistorico.NumeroOriginal);
        var nuevos = asignaciones.Where(x => x.Creado).Select(x => x.Analisis).DistinctBy(x => x.Id).ToArray();
        if (nuevos.Length > 0)
            db.Analisis.AddRange(nuevos);

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var anio = informeHistorico.FechaEmisionOriginal.Year;
        var secuencia = (await db.Solicitudes
            .Where(x => x.AnioOrden == anio)
            .MaxAsync(x => (int?)x.SecuenciaOrden, ct) ?? 0) + 1;
        var numero = await NumeroDisponible(informeHistorico.NumeroOriginal, ct);
        var solicitud = new Solicitud(cliente, "Reconstrucción histórica desde informe original");
        solicitud.AsignarNumero(anio, secuencia, numero);
        solicitud.Actualizar(
            "Reconstrucción histórica desde informe original",
            null,
            [new MuestraEntrada(
                informeHistorico.Muestra,
                informeHistorico.Muestra,
                Observaciones: $"Caso reconstruido desde el informe original {informeHistorico.NumeroOriginal}.")],
            asignaciones.Select(x => x.Analisis.Id),
            new DatosFacturacionEntrada(cliente.RazonSocial, cliente.Direccion, cliente.Identificacion,
                cliente.Telefono, cliente.Celular, cliente.Email),
            new DatosInformeEntrada(cliente.RazonSocial, cliente.Direccion, cliente.RazonSocial,
                cliente.Identificacion, cliente.Telefono, cliente.Email),
            new EntregaSolicitudEntrada(FormaEntregaInforme.Digital, "Migración histórica", "Sistema AssayLab",
                informeHistorico.FechaEmisionOriginal, informeHistorico.FechaEmisionOriginal),
            marca);
        if (!solicitud.Validar())
            throw new InvalidOperationException("No se pudo completar la solicitud histórica reconstruida.");

        var cotizacion = new Cotizacion(
            solicitud.Id,
            numero,
            1,
            new DatosClienteCotizacion(cliente.Identificacion, cliente.RazonSocial, cliente.Direccion,
                cliente.Telefono, cliente.Celular, cliente.Email),
            asignaciones.Select(x => new LineaCotizacionEntrada(
                x.Analisis.Id,
                x.Analisis.Codigo,
                x.Analisis.Nombre,
                x.Resultado.Metodo,
                x.Resultado.Unidad,
                1m,
                0m)),
            porcentajeImpuesto: 0m,
            observaciones: "Reconstrucción documental histórica: no representa una cotización comercial ni un pago nuevo.");
        cotizacion.Emitir($"historico-cotizacion:{informeHistorico.Id:N}", usuarioId,
            FechaUtc(informeHistorico.FechaEmisionOriginal));
        solicitud.MarcarCotizada();
        solicitud.AprobarCotizacion();
        solicitud.RegistrarPago(true);
        var pago = new RegistroPago(
            solicitud.Id,
            true,
            informeHistorico.FechaEmisionOriginal,
            usuarioId,
            $"historico-pago:{informeHistorico.Id:N}",
            informeHistorico.NumeroOriginal,
            "Registro técnico creado exclusivamente para reconstruir el flujo del informe histórico; no acredita un cobro actual.");

        var muestra = solicitud.Muestras.Single();
        var orden = new OrdenTrabajo(
            solicitud.Id,
            cotizacion.Id,
            numero,
            asignaciones.Select(x => new AnalisisOrdenTrabajoEntrada(
                muestra.Id,
                muestra.Nombre,
                x.Analisis.Id,
                x.Analisis.Codigo,
                x.Analisis.Nombre,
                Truncar(x.Resultado.Metodo, 250),
                Truncar(x.Resultado.Unidad, 50))));

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var porAnalisis = asignaciones.ToDictionary(x => x.Analisis.Id);
        foreach (var detalle in orden.Analisis)
        {
            var origen = porAnalisis[detalle.AnalisisId];
            orden.IniciarAnalisis(detalle.Id);
            detalle.Resultado.ConfigurarDirecto(Truncar(origen.Resultado.Unidad, 50) ?? string.Empty);
            var presentacion = Presentacion(origen.Resultado, informeHistorico, informeHistorico.DatosVerificados);
            var valor = SepararValor(origen.Resultado.Valor, out var operador, out var incertidumbre);
            presentacion = presentacion with { Operador = operador, Incertidumbre = incertidumbre };
            detalle.Resultado.Guardar(
                new Dictionary<string, string?> { ["valor"] = valor },
                null,
                usuarioId,
                ahora,
                presentacion);
            detalle.Resultado.Completar(usuarioId, ahora);
            orden.CompletarAnalisis(detalle.Id);
        }
        orden.EnviarAInforme(usuarioId, ahora);

        db.Solicitudes.Add(solicitud);
        db.Cotizaciones.Add(cotizacion);
        db.RegistrosPago.Add(pago);
        db.OrdenesTrabajo.Add(orden);
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        Guid? informeResultadosId = null;
        try
        {
            var previa = await informes.CrearVistaPreviaAsync(orden.Id, usuarioId, ct);
            var editable = await informes.ObtenerDatosAsync(previa.Informe.Id, ct);
            var estadoRevision = informeHistorico.DatosVerificados
                ? "Los resultados fueron cotejados contra el PDF original."
                : "La transcripción conserva revisión técnica pendiente; validar contra el PDF original antes de autorizar o emitir.";
            await informes.GuardarComplementosAsync(
                previa.Informe.Id,
                new ComplementosInforme(
                    editable.SnapshotSha256,
                    editable.Datos.FechaHoraTomaMuestra,
                    editable.Datos.LugarTomaMuestra,
                    editable.Datos.ResponsableToma,
                    editable.Datos.MuestraTomadaPor,
                    editable.Datos.PeriodoEnsayo,
                    editable.Datos.TemperaturaRecepcion,
                    editable.Datos.CondicionRecepcion,
                    editable.Datos.ContenidoEncontrado,
                    editable.Datos.Organolepticos,
                    editable.Datos.Equivalencias,
                    $"Reconstrucción histórica del informe {informeHistorico.NumeroOriginal}. {estadoRevision}",
                    editable.Datos.NotaDescargo,
                    datos.Observaciones,
                    editable.Datos.Anexos,
                    "RECONSTRUCCIÓN HISTÓRICA"),
                usuarioId,
                ct);
            informeResultadosId = await db.InformesResultados.AsNoTracking().Where(x => x.OrdenTrabajoId == orden.Id)
                .OrderByDescending(x => x.NumeroVersion).Select(x => x.Id).FirstAsync(ct);
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException)
        {
            // La orden y sus resultados permanecen íntegros. La vista previa podrá regenerarse
            // cuando exista una plantilla universal activa.
        }

        return new ReconstruccionHistoricaResultado(
            informeHistorico.Id,
            informeHistorico.NumeroOriginal,
            solicitud.Id,
            orden.Id,
            informeResultadosId,
            asignaciones.Count,
            asignaciones.Count(x => !x.Creado),
            asignaciones.Count(x => x.Creado),
            false,
            informeResultadosId is null ? "Orden reconstruida; vista previa pendiente" : "Orden y vista previa reconstruidas");
    }

    private async Task<ReconstruccionHistoricaResultado> RespuestaExistente(
        InformeHistorico informe,
        Guid solicitudId,
        CancellationToken ct)
    {
        var orden = await db.OrdenesTrabajo.AsNoTracking()
            .Where(x => x.SolicitudId == solicitudId)
            .Select(x => new { x.Id, Analisis = x.Analisis.Count })
            .SingleAsync(ct);
        var informeResultadoId = await db.InformesResultados.AsNoTracking()
            .Where(x => x.OrdenTrabajoId == orden.Id)
            .OrderByDescending(x => x.NumeroVersion)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(ct);
        return new ReconstruccionHistoricaResultado(
            informe.Id, informe.NumeroOriginal, solicitudId, orden.Id, informeResultadoId,
            orden.Analisis, orden.Analisis, 0, true, "La reconstrucción ya existía");
    }

    private async Task<string> NumeroDisponible(string original, CancellationToken ct)
    {
        var limpio = string.IsNullOrWhiteSpace(original) ? $"HIST-{Guid.NewGuid():N}" : original.Trim();
        limpio = Truncar(limpio, 32)!;
        if (!await db.Solicitudes.AnyAsync(x => x.NumeroOrden == limpio, ct)) return limpio;
        var sufijo = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(original)))[..8];
        return Truncar($"HIST-{original}-{sufijo}", 32)!;
    }

    private static List<AsignacionHistorica> ResolverAnalisis(
        IReadOnlyList<ResultadoHistorico> resultados,
        List<Analisis> catalogo,
        string numeroInforme)
    {
        var salida = new List<AsignacionHistorica>(resultados.Count);
        var usados = new HashSet<Guid>();
        for (var indice = 0; indice < resultados.Count; indice++)
        {
            var resultado = resultados[indice];
            var normalizado = Normalizar(resultado.Parametro);
            var candidato = catalogo
                .Where(x => !usados.Contains(x.Id))
                .Select(x => new { Analisis = x, Puntaje = Coincidencia(normalizado, Normalizar(x.Nombre)) })
                .Where(x => x.Puntaje >= 0.72m)
                .OrderByDescending(x => x.Puntaje)
                .ThenByDescending(x => x.Analisis.Activo)
                .ThenByDescending(x => x.Analisis.Precios.Count)
                .Select(x => x.Analisis)
                .FirstOrDefault();
            if (candidato is not null)
            {
                usados.Add(candidato.Id);
                salida.Add(new AsignacionHistorica(resultado, candidato, false));
                continue;
            }

            var codigo = CodigoHistorico(numeroInforme, resultado.Parametro, indice);
            var tipoResultado = InferirOrigen(resultado);
            var creado = new Analisis(
                codigo,
                Truncar(LimpiarParametro(resultado.Parametro), 200)!,
                tipoResultado is TipoOrigenResultado.Microbiologia or TipoOrigenResultado.PresenciaAusencia
                    ? TipoAnalisis.Microbiologico
                    : TipoAnalisis.Fisicoquimico,
                Truncar(resultado.Metodo, 200) ?? "Método consignado en informe histórico",
                Truncar(resultado.Unidad, 50) ?? "Sin unidad",
                Truncar(resultado.Referencia, 200) ?? $"Informe histórico {numeroInforme}",
                false,
                tipoResultado);
            catalogo.Add(creado);
            usados.Add(creado.Id);
            salida.Add(new AsignacionHistorica(resultado, creado, true));
        }
        return salida;
    }

    private static PresentacionResultado Presentacion(
        ResultadoHistorico resultado,
        InformeHistorico informe,
        bool verificado) => new(
        InferirOrigen(resultado),
        null,
        null,
        null,
        verificado
            ? $"Resultado reconstruido y cotejado con el informe original {informe.NumeroOriginal}."
            : $"Resultado reconstruido desde el informe original {informe.NumeroOriginal}; cotejo técnico pendiente.",
        Truncar(resultado.Metodo, 250),
        Truncar(resultado.Referencia, 500));

    private static TipoOrigenResultado InferirOrigen(ResultadoHistorico resultado)
    {
        var texto = Normalizar($"{resultado.Parametro} {resultado.Metodo} {resultado.Unidad}");
        if (texto.Contains("ausencia presencia", StringComparison.Ordinal)
            || texto.Contains("deteccion", StringComparison.Ordinal)) return TipoOrigenResultado.PresenciaAusencia;
        if (texto.Contains("recuento", StringComparison.Ordinal)
            || texto.Contains("placa", StringComparison.Ordinal)
            || texto.Contains("ufc", StringComparison.Ordinal)
            || texto.Contains("upm", StringComparison.Ordinal)) return TipoOrigenResultado.Microbiologia;
        if (texto.Contains("absorcion atomica", StringComparison.Ordinal)
            || texto.Contains("cromatografia", StringComparison.Ordinal)
            || texto.Contains("espectrofotometr", StringComparison.Ordinal)
            || texto.Contains("fluorescencia", StringComparison.Ordinal)) return TipoOrigenResultado.Instrumental;
        if (texto.Contains("bibliograf", StringComparison.Ordinal)) return TipoOrigenResultado.Bibliografico;
        if (texto.Contains("calculo", StringComparison.Ordinal)) return TipoOrigenResultado.Derivado;
        return TipoOrigenResultado.Externo;
    }

    private static string SepararValor(string original, out string? operador, out string? incertidumbre)
    {
        var valor = original.Trim();
        operador = null;
        incertidumbre = null;
        foreach (var posible in new[] { "≤", "≥", "<", ">", "=" })
        {
            if (!valor.StartsWith(posible, StringComparison.Ordinal)) continue;
            operador = posible;
            valor = valor[posible.Length..].Trim();
            break;
        }
        var match = Incertidumbre.Match(valor);
        if (match.Success)
        {
            incertidumbre = match.Groups["u"].Value.Trim();
            valor = valor[..match.Index].Trim();
        }
        return string.IsNullOrWhiteSpace(valor) ? original.Trim() : valor;
    }

    private static decimal Coincidencia(string izquierda, string derecha)
    {
        if (izquierda == derecha) return 1m;
        if (izquierda.Contains(derecha, StringComparison.Ordinal)
            || derecha.Contains(izquierda, StringComparison.Ordinal)) return 0.88m;
        var a = izquierda.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        var b = derecha.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        if (a.Count == 0 || b.Count == 0) return 0m;
        var interseccion = a.Count(x => b.Contains(x));
        return (decimal)(2 * interseccion) / (a.Count + b.Count);
    }

    private static string Normalizar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return string.Empty;
        var descompuesto = valor.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);
        foreach (var caracter in descompuesto)
        {
            var categoria = CharUnicodeInfo.GetUnicodeCategory(caracter);
            if (categoria == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(caracter) ? char.ToLowerInvariant(caracter) : ' ');
        }
        var texto = string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        texto = Regex.Replace(texto, @"\b(factor|d|a|max|min|interno|externo)\b", " ", RegexOptions.CultureInvariant);
        return string.Join(' ', texto.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static string LimpiarParametro(string valor) =>
        Regex.Replace(valor, @"\s*\(\s*[dDaA*]+\s*\)\s*", " ", RegexOptions.CultureInvariant).Trim();

    private static string CodigoHistorico(string numero, string parametro, int indice)
    {
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{numero}|{parametro}|{indice}")));
        return $"HIST-{hash[..12]}";
    }

    private static string Marca(Guid informeId) => $"MIGRACION-HISTORICA:{informeId:N}";

    private static DateTime FechaUtc(DateOnly fecha) =>
        DateTime.SpecifyKind(fecha.ToDateTime(TimeOnly.FromTimeSpan(TimeSpan.FromHours(12))), DateTimeKind.Utc);

    private static string? Truncar(string? valor, int maximo)
    {
        var limpio = valor?.Trim();
        if (string.IsNullOrWhiteSpace(limpio)) return null;
        return limpio.Length <= maximo ? limpio : limpio[..maximo];
    }

    private sealed record DatosHistoricos(string? Observaciones, List<ResultadoHistorico> Resultados)
    {
        public List<ResultadoHistorico> Resultados { get; init; } = Resultados ?? [];
    }

    private sealed record ResultadoHistorico(
        string Parametro,
        string Valor,
        string? Unidad,
        string? Metodo,
        string? Referencia);

    private sealed record AsignacionHistorica(ResultadoHistorico Resultado, Analisis Analisis, bool Creado);
}
