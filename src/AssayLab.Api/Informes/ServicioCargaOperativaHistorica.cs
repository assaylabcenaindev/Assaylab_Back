using System.Data;
using System.Text.Json;
using AssayLab.Api.Documentos;
using AssayLab.Api.Solicitudes;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Pagos;
using AssayLab.Domain.Portal;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Informes;

public sealed record CargaOperativaHistoricaEntrada(
    Guid InformeHistoricoId,
    string NumeroInforme,
    string Cliente,
    string Direccion,
    string IdentificacionGenerada,
    string CorreoGenerado,
    MuestraEntrada Muestra,
    IReadOnlyList<Guid> AnalisisIds,
    bool AceptacionPreviaConfirmada,
    string Motivo,
    string FuenteSha256);

public sealed record CargaOperativaHistoricaRespuesta(
    Guid SolicitudId, Guid OrdenTrabajoId, string NumeroOrden, bool YaExistia);

/// <summary>Prepara el expediente previo, sin fingir una sesión o decisión del cliente en el portal.</summary>
public sealed class ServicioCargaOperativaHistorica(
    AssayLabDbContext db, IAuditoria auditoria, TimeProvider reloj,
    ServicioDocumentosOrdenTrabajo documentos)
{
    public async Task<CargaOperativaHistoricaRespuesta> PrepararAsync(
        CargaOperativaHistoricaEntrada entrada, Guid usuarioId, CancellationToken ct)
    {
        if (!entrada.AceptacionPreviaConfirmada || string.IsNullOrWhiteSpace(entrada.Motivo)
            || entrada.Motivo.Trim().Length < 20 || entrada.Motivo.Length > 1000)
            throw new ArgumentException("Confirma la aceptación previa y documenta su procedencia (20 a 1000 caracteres).");
        if (string.IsNullOrWhiteSpace(entrada.Cliente) || string.IsNullOrWhiteSpace(entrada.Direccion)
            || entrada.Cliente.Length > 250 || entrada.Direccion.Length > 500
            || string.IsNullOrWhiteSpace(entrada.CorreoGenerado)
            || entrada.CorreoGenerado.Length > 250
            || !System.Net.Mail.MailAddress.TryCreate(entrada.CorreoGenerado, out _))
            throw new ArgumentException("Indica cliente, dirección y correo de referencia.");
        if (entrada.Muestra is null || entrada.AnalisisIds is null
            || entrada.AnalisisIds.Count is < 1 or > 100
            || entrada.AnalisisIds.Any(id => id == Guid.Empty)
            || entrada.AnalisisIds.Count != entrada.AnalisisIds.Distinct().Count())
            throw new ArgumentException("Indica análisis únicos para la muestra.");

        var fuente = await db.InformesHistoricos.AsNoTracking()
            .SingleOrDefaultAsync(i => i.Id == entrada.InformeHistoricoId, ct)
            ?? throw new KeyNotFoundException("No existe el informe original de referencia.");
        if (!string.Equals(entrada.FuenteSha256, fuente.PdfSha256, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("La huella de la fuente no coincide con el PDF original registrado.");
        if (string.IsNullOrWhiteSpace(entrada.NumeroInforme) || entrada.NumeroInforme.Length > 60 || fuente.NumeroOriginal.Length < 4
            || !entrada.NumeroInforme.StartsWith(fuente.NumeroOriginal[..4] + "-", StringComparison.Ordinal))
            throw new ArgumentException("El número del informe debe corresponder al original de referencia.");

        // READ COMMITTED obtiene el expediente confirmado después de esperar el bloqueo.
        // SERIALIZABLE podría conservar una instantánea anterior al primer intento.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var marca = $"CARGA-OPERATIVA:{fuente.Id:N}";
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({marca}, 0))", ct);
        var existente = await db.Solicitudes.AsNoTracking().SingleOrDefaultAsync(s => s.NumeroOfertaServicios == marca, ct);
        if (existente is not null)
        {
            if (!string.Equals(existente.NumeroOrden, entrada.NumeroInforme, StringComparison.Ordinal))
                throw new InvalidOperationException("La fuente ya se cargó con otro número. No se modificará.");
            var ordenExistente = await db.OrdenesTrabajo.AsNoTracking()
                .SingleAsync(o => o.SolicitudId == existente.Id, ct);
            await tx.CommitAsync(ct);
            return new(existente.Id, ordenExistente.Id, existente.NumeroOrden, true);
        }
        if (await db.Solicitudes.AnyAsync(s => s.NumeroOrden == entrada.NumeroInforme, ct))
            throw new InvalidOperationException("Ya existe un expediente con ese número. No se reemplazará.");
        var analisis = await db.Analisis.AsNoTracking()
            .Where(a => entrada.AnalisisIds.Contains(a.Id) && a.Activo
                && db.FormulasVersion.Any(f => f.AnalisisId == a.Id && f.Estado == EstadoFormula.Activa))
            .ToListAsync(ct);
        if (analisis.Count != entrada.AnalisisIds.Count)
            throw new ArgumentException("Todos los análisis deben estar activos y tener una variante publicada.");

        var cliente = new Cliente(entrada.IdentificacionGenerada, entrada.Cliente,
            entrada.CorreoGenerado, direccion: entrada.Direccion, identificacionSimulada: true);
        if (await db.Clientes.AnyAsync(c => c.Identificacion == cliente.Identificacion, ct))
            throw new InvalidOperationException("La identificación generada ya pertenece a un cliente. No se alterará.");
        var solicitud = new Solicitud(cliente);
        var anio = fuente.FechaEmisionOriginal.Year;
        var secuencia = await EndpointsSolicitudes.SiguienteNumeroAsync(db, anio, ct);
        solicitud.AsignarNumero(anio, secuencia, entrada.NumeroInforme);
        solicitud.Actualizar("Carga operativa de expediente histórico", null,
            [entrada.Muestra with { AnalisisIds = entrada.AnalisisIds }], entrada.AnalisisIds,
            new(cliente.RazonSocial, cliente.Direccion, cliente.Identificacion, null, null, cliente.Email),
            new(cliente.RazonSocial, cliente.Direccion, cliente.RazonSocial, cliente.Identificacion, null, cliente.Email),
            new(FormaEntregaInforme.Digital, "Carga operativa", "Secretaría", null, entrada.Muestra.FechaRecepcion), marca);
        // Conserva la secuencia de parámetros y las secciones transcritas del original.
        var seleccion = solicitud.AnalisisSolicitados.ToDictionary(a => a.AnalisisId);
        if (seleccion.Count != entrada.AnalisisIds.Count || seleccion.Keys.Except(entrada.AnalisisIds).Any())
            throw new ArgumentException("Las secciones solo pueden contener los análisis solicitados.");
        solicitud.AnalisisSolicitados.Clear();
        for (var indice = 0; indice < entrada.AnalisisIds.Count; indice++)
        {
            var analisisId = entrada.AnalisisIds[indice];
            var anterior = seleccion[analisisId];
            solicitud.AnalisisSolicitados.Add(new SolicitudAnalisis(
                solicitud.Id, analisisId, anterior.MuestraId, anterior.Seccion, indice));
        }
        if (!solicitud.Validar())
            throw new ArgumentException("Faltan datos mínimos de la solicitud: " + string.Join(", ", solicitud.Faltantes()));
        solicitud.EnviarARevisionCliente();
        solicitud.RegistrarDecisionSolicitud(DecisionSolicitudCliente.Aprobar);

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var cotizacion = new Cotizacion(solicitud.Id, solicitud.NumeroOrden, 1,
            new(cliente.Identificacion, cliente.RazonSocial, cliente.Direccion, null, null, cliente.Email),
            analisis.Select(a => new LineaCotizacionEntrada(a.Id, a.Codigo, a.Nombre, a.MetodoNorma, a.Unidad, 1m, 0m)),
            porcentajeImpuesto: 0m,
            observaciones: "Documento técnico de carga histórica. Importes originales no disponibles; no constituye una oferta o cobro nuevo.");
        cotizacion.Emitir($"carga-cot:{fuente.Id:N}", usuarioId, ahora);
        solicitud.MarcarCotizada();
        solicitud.AprobarCotizacion();
        solicitud.RegistrarPago(true);
        var pago = new RegistroPago(solicitud.Id, true, DateOnly.FromDateTime(ahora), usuarioId,
            $"carga-pago:{fuente.Id:N}", fuente.NumeroOriginal,
            "Habilitación técnica del expediente histórico; no acredita una transferencia o cobro nuevo.");
        var muestra = solicitud.Muestras.Single();
        var orden = new OrdenTrabajo(solicitud.Id, cotizacion.Id, solicitud.NumeroOrden,
            analisis.Select(a => new AnalisisOrdenTrabajoEntrada(muestra.Id, muestra.Nombre, a.Id,
                a.Codigo, a.Nombre, a.MetodoNorma, a.Unidad)));

        db.Clientes.Add(cliente);
        db.Solicitudes.Add(solicitud);
        db.Cotizaciones.Add(cotizacion);
        db.RegistrosPago.Add(pago);
        db.OrdenesTrabajo.Add(orden);
        auditoria.Registrar(new EventoAuditoriaNegocio("Solicitud", solicitud.Id.ToString(),
            "CARGA_OPERATIVA_ACEPTACION_PREVIA", "OK", DespuesJson: JsonSerializer.Serialize(new
            {
                fuente.Id,
                fuente.NumeroOriginal,
                entrada.Motivo,
                Procedencia = "Aceptación previa confirmada por el responsable de la carga; no es una interacción del cliente en el portal.",
                IdentificacionGenerada = true,
                CorreoGeneradoNoVerificado = true,
                PrecioOriginalDesconocido = true,
                PagoSoloHabilitacionTecnica = true,
                SolicitudAceptada = true,
                CotizacionAceptada = true,
                Resultado = "Orden pendiente de captura por analistas; sin emisión de informe.",
            })));
        await db.SaveChangesAsync(ct);
        var archivo = await documentos.GenerarYGuardarAsync(orden, usuarioId, ct);
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await documentos.EliminarSiExisteAsync(archivo, CancellationToken.None);
            throw;
        }
        return new(solicitud.Id, orden.Id, solicitud.NumeroOrden, false);
    }
}
