using System.Data;
using System.Security.Cryptography;
using AssayLab.Api.Notificaciones;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Application.Abstractions.Correo;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Infrastructure.Correo;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Correo;

public sealed class ProcesadorCorreo(
    AssayLabDbContext db,
    ServicioBandejaCorreo bandeja,
    IProveedorCorreo proveedor,
    IAlmacenamientoArchivos almacenamiento,
    AssayLab.Api.Documentos.ServicioArchivosDocumento documentos,
    IAuditoria auditoria,
    ServicioNotificaciones notificaciones,
    TimeProvider reloj,
    IConfiguration configuracion)
{
    public async Task<int> ProcesarLoteAsync(CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var tamano = Math.Clamp(configuracion.GetValue("Correo:Worker:TamanoLote", 10), 1, 100);
        var lease = TimeSpan.FromSeconds(Math.Clamp(configuracion.GetValue("Correo:Worker:SegundosLease", 60), 10, 600));
        List<(CorreoSalida Correo, Guid Lease)> reclamados = [];
        await using (var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct))
        {
            var candidatos = await db.CorreosSalida.FromSqlInterpolated($$"""
                SELECT correo_salida.*, correo_salida.xmin FROM assaylab.correo_salida
                WHERE estado IN ('Pendiente', 'Reintento', 'Procesando')
                  AND proximo_intento_en <= {{ahora}}
                  AND (bloqueado_hasta IS NULL OR bloqueado_hasta <= {{ahora}})
                ORDER BY proximo_intento_en, created_at
                FOR UPDATE SKIP LOCKED
                LIMIT {{tamano}}
                """).ToListAsync(ct);
            foreach (var correo in candidatos)
                reclamados.Add((correo, correo.Reclamar(ahora, lease)));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
        }

        foreach (var reclamado in reclamados)
        {
            try
            {
                var contenido = bandeja.Desproteger(reclamado.Correo);
                var adjuntos = new List<AdjuntoCorreoPreparado>();
                foreach (var adjunto in contenido.Adjuntos ?? [])
                {
                    var registro = await db.ArchivosDocumento.AsNoTracking().SingleOrDefaultAsync(
                        x => x.RutaRelativa == adjunto.RutaRelativa, ct);
                    if (registro?.OrigenGeneracionJson is not null)
                    {
                        if (registro.Sha256 != adjunto.Sha256 || registro.TamanoBytes != adjunto.TamanoBytes)
                            throw new InvalidDataException("La referencia del adjunto no coincide con el documento registrado.");
                        var generado = await documentos.LeerVerificadoAsync(registro.Id, ct)
                            ?? throw new InvalidDataException("No existe el documento adjunto.");
                        adjuntos.Add(new AdjuntoCorreoPreparado(adjunto.Nombre, adjunto.TipoContenido, generado.Contenido));
                        continue;
                    }
                    var bytes = await almacenamiento.LeerAsync(adjunto.RutaRelativa, ct);
                    var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
                    if (bytes.LongLength != adjunto.TamanoBytes || !CryptographicOperations.FixedTimeEquals(
                            Convert.FromHexString(hash), Convert.FromHexString(adjunto.Sha256)))
                        throw new InvalidDataException("Un adjunto no superó la verificación de integridad.");
                    adjuntos.Add(new AdjuntoCorreoPreparado(adjunto.Nombre, adjunto.TipoContenido, bytes));
                }
                var resultado = await proveedor.EnviarAsync(new(
                    reclamado.Correo.Id,
                    reclamado.Correo.Destinatario,
                    contenido.Asunto,
                    contenido.CuerpoTexto,
                    adjuntos,
                    contenido.CuerpoHtml), ct);
                reclamado.Correo.MarcarEnviado(reclamado.Lease, resultado.IdProveedor, reloj.GetUtcNow().UtcDateTime);
                auditoria.Registrar(new EventoAuditoriaNegocio("CorreoSalida", reclamado.Correo.Id.ToString(), "CORREO_ENVIADO", "OK"));
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                var demora = CalcularDemora(reclamado.Correo.Intentos);
                var definitivo = reclamado.Correo.RegistrarFallo(
                    reclamado.Lease,
                    ex.GetType().Name,
                    reloj.GetUtcNow().UtcDateTime,
                    demora);
                if (definitivo)
                {
                    if (!await db.NotificacionesCorreoFallido.AnyAsync(x => x.CorreoSalidaId == reclamado.Correo.Id, ct))
                        db.NotificacionesCorreoFallido.Add(new NotificacionCorreoFallido(reclamado.Correo.Id));
                    await notificaciones.PublicarParaRolesAsync(
                        ["ADMIN", "SECRETARIA"],
                        "CORREO_FALLIDO",
                        "Envío de correo fallido",
                        "Un mensaje agotó sus reintentos y requiere revisión manual.",
                        "CorreoSalida",
                        reclamado.Correo.Id.ToString(),
                        ct);
                    auditoria.Registrar(new EventoAuditoriaNegocio("CorreoSalida", reclamado.Correo.Id.ToString(), "CORREO_FALLIDO", "RECHAZADO"));
                }
                else
                    auditoria.Registrar(new EventoAuditoriaNegocio("CorreoSalida", reclamado.Correo.Id.ToString(), "CORREO_REINTENTO", "RECHAZADO"));
            }
            await db.SaveChangesAsync(ct);
        }
        return reclamados.Count;
    }

    private TimeSpan CalcularDemora(int intento)
    {
        var inicial = Math.Clamp(configuracion.GetValue("Correo:Worker:SegundosReintentoInicial", 30), 1, 3600);
        var maximo = Math.Clamp(configuracion.GetValue("Correo:Worker:SegundosReintentoMaximo", 3600), inicial, 86400);
        var factor = Math.Pow(2, Math.Max(0, intento - 1));
        return TimeSpan.FromSeconds(Math.Min(maximo, inicial * factor));
    }
}
