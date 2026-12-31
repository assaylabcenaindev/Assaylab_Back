using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using AssayLab.Api.Correo;
using AssayLab.Api.Documentos;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.Informes;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Resultados;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Correo;
using AssayLab.Infrastructure.Documentos;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using QRCoder;

namespace AssayLab.Api.Informes;

public sealed record VistaPreviaInformeGenerada(
    InformeResultados Informe,
    ArchivoDocumento Archivo,
    byte[] Contenido);

public sealed record InformeFinalEmitido(
    InformeResultados Informe,
    ArchivoDocumento Archivo);

public sealed record ComplementosInforme(
    string SnapshotSha256,
    string? FechaHoraTomaMuestra,
    string? LugarTomaMuestra,
    string? ResponsableToma,
    string? MuestraTomadaPor,
    string? PeriodoEnsayo,
    string? TemperaturaRecepcion,
    string? CondicionRecepcion,
    string? ContenidoEncontrado,
    IReadOnlyList<InformeDatoOrganoleptico>? Organolepticos,
    string? Equivalencias,
    string? Notas,
    string? NotaDescargo,
    string? Comentarios,
    IReadOnlyList<InformeAnexo>? Anexos = null,
    string? TituloComplementario = null,
    DatosDescriptivosInforme? DatosDescriptivos = null,
    string? NumeroInforme = null,
    bool SincronizarOrigen = false,
    string? OrigenSha256 = null,
    Guid? FirmaInstitucionalId = null,
    Guid? SelloInstitucionalId = null);

public sealed record DatosDescriptivosInforme(string Cliente, string? DireccionCliente, string Muestra,
    string? Descripcion, string? Lote, string? FechaElaboracion, string? FechaVencimiento,
    string? FechaRecepcion, string? ContenidoDeclarado, string? TipoEnvase);

public sealed record OrigenInformeEditable(Guid SolicitudId, string Sha256, int CantidadMuestras, bool PuedeSincronizar);
public sealed record DatosInformeEditable(InformeResultadosDatos Datos, string SnapshotSha256,
    OrigenInformeEditable? Origen = null, Guid? InformeId = null, bool OrigenActualizado = false);

public sealed partial class ServicioInformesResultados(
    AssayLabDbContext db,
    IGeneradorPdfInformeResultados generador,
    IAlmacenamientoArchivos almacenamiento,
    ServicioArchivosDocumento archivos,
    ServicioBandejaCorreo correos,
    TimeProvider reloj,
    IConfiguration configuracion)
{
    public const string VersionFormatoPdfActual = "4474-2026-11-30-flujo-continuo-v7";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    internal const string PrefijoObservacionCliente = "Observación del cliente: ";

    internal static bool VolvioDeAnalisis(EstadoOrdenTrabajo estado, DateTime? enviadaEn, DateTime? correccionEn) =>
        estado == EstadoOrdenTrabajo.EnviadaAInforme && enviadaEn.HasValue && correccionEn.HasValue && enviadaEn > correccionEn;

    internal const string PrefijoVistaPrevia = "Vista previa compartida: ";
    internal static string MarcaVistaPrevia(Guid documentoId) => $"{PrefijoVistaPrevia}{documentoId}";

    public async Task<DatosInformeEditable> ObtenerDatosAsync(Guid informeId, CancellationToken ct)
    {
        var informe = await db.InformesResultados.AsNoTracking().SingleOrDefaultAsync(x => x.Id == informeId, ct)
            ?? throw new KeyNotFoundException("El informe no existe.");
        var datos = JsonSerializer.Deserialize<InformeResultadosDatos>(informe.DatosSnapshotJson, Json)
            ?? throw new InvalidOperationException("Los datos del informe no son válidos.");
        var organolepticosRegistrados = FiltrarOrganolepticos(datos.Organolepticos);
        if (organolepticosRegistrados.Count > 0)
            datos = datos with { Organolepticos = organolepticosRegistrados };
        else if (informe.Estado is EstadoInformeResultados.EnRevision or EstadoInformeResultados.CorreccionSolicitada)
        {
            var contexto = await CargarContextoAsync(informe.OrdenTrabajoId, ct);
            var principal = contexto.Solicitud.Muestras.OrderBy(x => x.CreadoEn).First();
            var organolepticosSolicitud = Organolepticos(principal);
            if (organolepticosSolicitud.Count > 0)
                datos = datos with { Organolepticos = organolepticosSolicitud };
        }
        var origen = await CargarOrigenAsync(informe.OrdenTrabajoId, ct);
        var origenActualizado = informe.Estado == EstadoInformeResultados.EnRevision && origen.Muestras.Count == 1
            && (origen.ActualizadoEn > informe.CreadoEn || origen.Muestras.Single().ActualizadoEn > informe.CreadoEn)
            && !await db.InformesResultados.AnyAsync(x => x.OrdenTrabajoId == informe.OrdenTrabajoId
                && x.NumeroVersion > informe.NumeroVersion, ct);
        if (origenActualizado) datos = AplicarOrigenActual(datos, origen);
        return new DatosInformeEditable(datos, Huella(informe.DatosSnapshotJson), IdentificarOrigen(origen), informe.Id, origenActualizado);
    }

    public async Task<DatosInformeEditable> GuardarComplementosAsync(
        Guid informeId, ComplementosInforme entrada, Guid usuarioId, CancellationToken ct)
    {
        if (usuarioId == Guid.Empty) throw new ArgumentException("El usuario es obligatorio.", nameof(usuarioId));
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var informe = await db.InformesResultados.SingleOrDefaultAsync(x => x.Id == informeId, ct)
            ?? throw new KeyNotFoundException("El informe no existe.");
        var vigenteId = await db.InformesResultados.Where(x => x.OrdenTrabajoId == informe.OrdenTrabajoId)
            .OrderByDescending(x => x.NumeroVersion).Select(x => x.Id).FirstAsync(ct);
        var aplicarObservacion = informe.Estado == EstadoInformeResultados.CorreccionSolicitada
            && await PuedeResolverObservacionAsync(informe, ct);
        if (vigenteId != informeId || (informe.Estado != EstadoInformeResultados.EnRevision && !aplicarObservacion))
            throw new InvalidOperationException("Solo puede completarse el informe vigente mientras está en revisión o tiene una observación pendiente.");
        if (!string.Equals(entrada.SnapshotSha256, Huella(informe.DatosSnapshotJson), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("El informe cambió desde que lo abriste. Recarga los datos antes de guardar.");

        var anterior = informe.DatosSnapshotJson;
        var datosAnteriores = JsonSerializer.Deserialize<InformeResultadosDatos>(anterior, Json)
            ?? throw new InvalidOperationException("Los datos del informe no son válidos.");
        var origenActual = await CargarOrigenAsync(informe.OrdenTrabajoId, ct);
        if (entrada.NumeroInforme is not null && ValidarNumeroInforme(entrada.NumeroInforme) != origenActual.NumeroOrden)
            throw new ArgumentException("El número del informe debe coincidir con el número de la solicitud y la orden de trabajo.");
        var datos = datosAnteriores;
        if (entrada.FirmaInstitucionalId.HasValue != entrada.SelloInstitucionalId.HasValue)
            throw new ArgumentException("Selecciona firma y sello institucionales juntos.");
        if (entrada.FirmaInstitucionalId.HasValue)
        {
            await ResolverFirmaAsync(entrada.FirmaInstitucionalId, ct);
            await ResolverSelloAsync(entrada.SelloInstitucionalId, ct);
            datos = datos with { FirmaInstitucionalId = entrada.FirmaInstitucionalId, SelloInstitucionalId = entrada.SelloInstitucionalId };
        }
        if (entrada.DatosDescriptivos is { } campos)
        {
            datos = datos with
            {
                Cliente = Opcional(campos.Cliente, 250) ?? throw new ArgumentException("El nombre del cliente es obligatorio."),
                DireccionCliente = Opcional(campos.DireccionCliente, 500),
                Muestra = Opcional(campos.Muestra, 250) ?? throw new ArgumentException("La identificación de la muestra es obligatoria."),
                Descripcion = Opcional(campos.Descripcion, 500),
                Lote = Opcional(campos.Lote, 100),
                FechaElaboracion = Opcional(campos.FechaElaboracion, 100),
                FechaVencimiento = Opcional(campos.FechaVencimiento, 100),
                FechaRecepcion = Opcional(campos.FechaRecepcion, 100),
                ContenidoDeclarado = Opcional(campos.ContenidoDeclarado, 150),
                TipoEnvase = Opcional(campos.TipoEnvase, 250),
            };
        }
        var organolepticos = FiltrarOrganolepticos(entrada.Organolepticos);
        if (organolepticos.Count > 30 || organolepticos.Any(x =>
            string.IsNullOrWhiteSpace(x.Parametro) || string.IsNullOrWhiteSpace(x.Resultado)
            || x.Parametro.Length > 100 || x.Resultado.Length > 200))
            throw new ArgumentException("Las características organolépticas deben estar completas y ser breves.");
        if (organolepticos.Select(x => x.Parametro.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != organolepticos.Count)
            throw new ArgumentException("No se pueden repetir parámetros organolépticos.");
        var anexos = ValidarAnexos(entrada.Anexos);
        datos = datos with
        {
            NumeroInforme = origenActual.NumeroOrden,
            FechaHoraTomaMuestra = Opcional(entrada.FechaHoraTomaMuestra, 100),
            LugarTomaMuestra = Opcional(entrada.LugarTomaMuestra, 250),
            ResponsableToma = Opcional(entrada.ResponsableToma, 200),
            MuestraTomadaPor = Opcional(entrada.MuestraTomadaPor, 200),
            PeriodoEnsayo = Opcional(entrada.PeriodoEnsayo, 100),
            TemperaturaRecepcion = Opcional(entrada.TemperaturaRecepcion, 100),
            CondicionRecepcion = Opcional(entrada.CondicionRecepcion, 500),
            ContenidoEncontrado = Opcional(entrada.ContenidoEncontrado, 100),
            Organolepticos = organolepticos,
            Equivalencias = Opcional(entrada.Equivalencias, 2000),
            Notas = Opcional(entrada.Notas, 2000),
            NotaDescargo = Opcional(entrada.NotaDescargo, 2000),
            Comentarios = Opcional(entrada.Comentarios, 2000),
            Anexos = anexos,
            TituloComplementario = Opcional(entrada.TituloComplementario, 150),
            Resultados = datos.Resultados.Select(fila => fila with
            {
                Muestra = origenActual.Muestras.Count == 1 ? datos.Descripcion ?? datos.Muestra : fila.Muestra,
                Observacion = ObservacionesInforme.ParaDocumento(fila.Observacion),
            }).ToArray(),
            VersionFormato = VersionFormatoPdfActual,
        };
        var snapshot = JsonSerializer.Serialize(datos, Json);
        Solicitud? origen = null;
        var origenCambiado = false;
        var puedeSincronizar = IdentificarOrigen(origenActual).PuedeSincronizar;
        if (puedeSincronizar || entrada.SincronizarOrigen)
        {
            origen = origenActual;
            if (!puedeSincronizar)
                throw new InvalidOperationException("El origen no admite sincronización automática. Revisa las muestras y la etapa del expediente.");
            if (!string.Equals(entrada.OrigenSha256, IdentificarOrigen(origen).Sha256, StringComparison.Ordinal))
                throw new InvalidOperationException("Los datos de origen cambiaron en Solicitud, Cotización u OT. Reabre el editor para no sobrescribir cambios de otra sesión.");
            var estadoOrden = await db.OrdenesTrabajo.Where(x => x.Id == informe.OrdenTrabajoId).Select(x => x.Estado).SingleAsync(ct);
            if (estadoOrden != EstadoOrdenTrabajo.EnviadaAInforme)
                throw new InvalidOperationException("La orden debe estar cerrada y enviada a informe para sincronizar sus datos.");
            origen.VerificarDatosDesdeInforme(datos.Cliente, datos.DireccionCliente, CrearDatosMuestraVerificados(datos),
                revisarProcesoFinalizado: true);
            db.ChangeTracker.DetectChanges();
            origenCambiado = db.ChangeTracker.Entries().Any(x => x.State == EntityState.Modified);
            if (origenCambiado) db.Entry(origen).Property(x => x.ActualizadoEn).IsModified = true;
        }
        else if (DatosCompartidosInforme(datos) != DatosCompartidosInforme(datosAnteriores))
            throw new InvalidOperationException("No se pueden corregir datos compartidos de un informe agrupado sin identificar su muestra de origen.");
        if (snapshot == JsonSerializer.Serialize(datosAnteriores with
        { Organolepticos = datosAnteriores.Organolepticos ?? [], Anexos = datosAnteriores.Anexos ?? [] }, Json) && !origenCambiado)
        {
            if (aplicarObservacion)
                throw new InvalidOperationException("Modifica los datos señalados antes de aplicar la corrección.");
            await transaccion.CommitAsync(ct);
            return new DatosInformeEditable(datosAnteriores, Huella(anterior),
                origen is null ? null : IdentificarOrigen(origen), informe.Id);
        }
        var destino = new InformeResultados(informe.OrdenTrabajoId, informe.PlantillaDocumentoId,
            informe.NumeroVersion + 1, snapshot, usuarioId);
        var plantilla = await db.PlantillasDocumento.SingleAsync(x => x.Id == destino.PlantillaDocumentoId, ct);
        var opcionesPdf = new OpcionesPdfInformeResultados(VistaPrevia: true, MostrarLogo: false);
        var contenido = generador.Generar(datos, plantilla, opcionesPdf);
        var archivo = CrearArchivo(CategoriaDocumento.VistaPreviaInforme, destino.Id, usuarioId, plantilla.Id,
            $"vista-previa-informe-{datos.NumeroInforme}-v{destino.NumeroVersion}.pdf",
            $"informes/{destino.OrdenTrabajoId:N}/{destino.Id:N}/vista-previa-{Guid.NewGuid():N}.pdf", contenido, OrigenDocumentoGenerado.Capturar(datos, plantilla, opcionesPdf));

        try
        {
            db.RevisionesInforme.Add(new RevisionInforme(informe.Id, informe.Estado, informe.Estado,
                anterior, usuarioId, aplicarObservacion
                    ? $"Observación atendida en los datos del informe. Nueva versión: {destino.NumeroVersion}."
                    : datos.NumeroInforme != datosAnteriores.NumeroInforme
                        ? $"Identificación del informe cambiada de {datosAnteriores.NumeroInforme} a {datos.NumeroInforme}. Nueva versión: {destino.NumeroVersion}."
                        : $"Complementos del informe actualizados. Nueva versión: {destino.NumeroVersion}."));
            db.ArchivosDocumento.Add(archivo);
            db.InformesResultados.Add(destino);
            destino.AsociarVistaPrevia(archivo.Id);
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return new DatosInformeEditable(datos, Huella(snapshot),
                origen is null ? null : IdentificarOrigen(origen), destino.Id);
        }
        catch
        {
            await almacenamiento.EliminarSiExisteAsync(archivo.RutaRelativa, ct);
            throw;
        }
    }

    private static string Huella(string valor) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(valor)));

    private static string DatosCompartidosInforme(InformeResultadosDatos datos) =>
        JsonSerializer.Serialize(new { datos.Cliente, datos.DireccionCliente, Muestra = CrearDatosMuestraVerificados(datos) }, Json);

    private async Task<Solicitud> CargarOrigenAsync(Guid ordenId, CancellationToken ct)
    {
        var solicitudId = await db.OrdenesTrabajo.Where(x => x.Id == ordenId).Select(x => x.SolicitudId).SingleAsync(ct);
        return await db.Solicitudes.Include(x => x.Muestras).SingleAsync(x => x.Id == solicitudId, ct);
    }

    private static OrigenInformeEditable IdentificarOrigen(Solicitud solicitud) => new(solicitud.Id,
        Huella(JsonSerializer.Serialize(new
        {
            solicitud.Id,
            solicitud.Version,
            Muestras = solicitud.Muestras.OrderBy(x => x.Id).Select(x => new { x.Id, x.Version }),
        }, Json)), solicitud.Muestras.Count, (solicitud.Estado is EstadoSolicitud.EnInforme or EstadoSolicitud.Finalizada)
            && solicitud.Muestras.Count == 1);

    private static InformeResultadosDatos AplicarOrigenActual(InformeResultadosDatos datos, Solicitud solicitud)
    {
        var m = solicitud.Muestras.Single();
        var organolepticos = Organolepticos(m);
        return datos with
        {
            Cliente = solicitud.InformeRazonSocial ?? datos.Cliente,
            DireccionCliente = solicitud.InformeDireccion,
            Muestra = m.Matriz ?? m.Nombre,
            Descripcion = m.Descripcion ?? m.Nombre,
            Lote = m.Lote,
            FechaElaboracion = m.DatosDocumentales.FechaElaboracion ?? Fecha(m.FechaElaboracion) ?? datos.FechaElaboracion,
            FechaVencimiento = m.DatosDocumentales.FechaVencimiento ?? Fecha(m.FechaVencimiento) ?? datos.FechaVencimiento,
            FechaRecepcion = m.DatosDocumentales.FechaRecepcion ?? Fecha(m.FechaRecepcion) ?? datos.FechaRecepcion,
            FechaHoraTomaMuestra = m.DatosDocumentales.FechaHoraToma ?? FechaHora(m.FechaHoraToma) ?? datos.FechaHoraTomaMuestra,
            PeriodoEnsayo = m.DatosDocumentales.PeriodoEnsayo ?? Periodo(m.PeriodoEnsayoInicio, m.PeriodoEnsayoFin) ?? datos.PeriodoEnsayo,
            ResponsableToma = m.DatosDocumentales.ResponsableToma ?? datos.ResponsableToma,
            LugarTomaMuestra = m.LugarToma,
            MuestraTomadaPor = m.MuestraTomadaPor,
            TipoEnvase = m.TipoEnvase,
            ContenidoDeclarado = m.ContenidoDeclarado,
            ContenidoEncontrado = m.ContenidoEncontrado,
            CondicionRecepcion = m.CondicionesRecepcion,
            TemperaturaRecepcion = m.TemperaturaRecepcion,
            Organolepticos = organolepticos.Count > 0 || m.OtrosOrganolepticosJson is not null ? organolepticos : datos.Organolepticos,
            Resultados = datos.Resultados.Select(fila => fila with { Muestra = m.Descripcion ?? m.Nombre }).ToArray(),
        };
    }

    private static DatosMuestraVerificados CrearDatosMuestraVerificados(InformeResultadosDatos datos)
    {
        var organolepticos = (datos.Organolepticos ?? []).ToDictionary(x => x.Parametro.Trim(), x => x.Resultado.Trim(),
            StringComparer.OrdinalIgnoreCase);
        var conocidos = new[] { "Color", "Olor", "Sabor", "Textura", "Aspecto", "Estado", "Apariencia" };
        return new(datos.Muestra, datos.Descripcion, datos.Lote, datos.TipoEnvase, datos.ContenidoDeclarado,
            datos.ContenidoEncontrado, datos.LugarTomaMuestra, datos.MuestraTomadaPor, datos.TemperaturaRecepcion,
            datos.CondicionRecepcion, new(datos.FechaElaboracion ?? "", datos.FechaVencimiento ?? "",
                datos.FechaRecepcion ?? "", datos.FechaHoraTomaMuestra ?? "", datos.PeriodoEnsayo ?? "", datos.ResponsableToma ?? ""),
            new(organolepticos.GetValueOrDefault("Color", ""), organolepticos.GetValueOrDefault("Olor", ""),
                organolepticos.GetValueOrDefault("Sabor", ""), organolepticos.GetValueOrDefault("Textura", ""),
                organolepticos.GetValueOrDefault("Aspecto", ""), organolepticos.GetValueOrDefault("Estado", ""),
                organolepticos.GetValueOrDefault("Apariencia", ""),
                organolepticos.Where(x => !conocidos.Contains(x.Key, StringComparer.OrdinalIgnoreCase))
                    .Select(x => new OrganolepticoAdicional(x.Key, x.Value)).ToArray()));
    }

    private static string ValidarNumeroInforme(string valor)
    {
        var numero = valor.Trim();
        if (numero.Length is < 1 or > 100
            || numero.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_' or '.'))
            || !char.IsAsciiLetterOrDigit(numero[0]))
            throw new ArgumentException("La identificación del informe debe tener entre 1 y 100 caracteres alfanuméricos, guiones, puntos o guiones bajos.");
        return numero;
    }

    private static string? Opcional(string? valor, int maximo)
    {
        var limpio = valor?.Trim();
        if (string.IsNullOrEmpty(limpio)) return null;
        if (limpio.Length > maximo) throw new ArgumentException($"Un campo del informe excede {maximo} caracteres.");
        return limpio;
    }

    public async Task<VistaPreviaInformeGenerada> CrearVistaPreviaAsync(
        Guid ordenId,
        Guid creadoPor,
        CancellationToken ct,
        bool actualizarResultados = false)
    {
        if (creadoPor == Guid.Empty) throw new ArgumentException("El usuario creador es obligatorio.", nameof(creadoPor));
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var ultima = await db.InformesResultados
            .Where(x => x.OrdenTrabajoId == ordenId)
            .OrderByDescending(x => x.NumeroVersion)
            .FirstOrDefaultAsync(ct);
        if (!actualizarResultados && ultima is not null && ultima.Estado is not (EstadoInformeResultados.CorreccionSolicitada or EstadoInformeResultados.Anulado))
        {
            if (ultima.VistaPreviaDocumentoId is null)
                throw new InvalidOperationException("La versión vigente no tiene una vista previa íntegra asociada.");
            var existente = await archivos.LeerVerificadoAsync(ultima.VistaPreviaDocumentoId.Value, ct)
                ?? throw new InvalidOperationException("La vista previa registrada no está disponible.");
            await transaccion.CommitAsync(ct);
            return new VistaPreviaInformeGenerada(ultima, existente.Archivo, existente.Contenido);
        }

        if (!actualizarResultados && ultima?.Estado == EstadoInformeResultados.CorreccionSolicitada)
        {
            var estadoOrden = await db.OrdenesTrabajo.Where(x => x.Id == ordenId)
                .Select(x => new { x.Estado, x.EnviadaAInformeEn }).SingleAsync(ct);
            var correccionEn = await UltimaCorreccionAsync(ultima.Id, ct);
            if (!VolvioDeAnalisis(estadoOrden.Estado, estadoOrden.EnviadaAInformeEn, correccionEn))
                throw new InvalidOperationException("Atiende la observación en el informe o espera el regreso de la orden desde análisis.");
        }

        var contexto = await CargarContextoAsync(ordenId, ct);
        var plantilla = await PlantillaActivaAsync(ct);
        var datos = CrearDatos(
            contexto.Orden,
            contexto.Solicitud,
            contexto.Analisis,
            contexto.Formulas,
            plantilla,
            DateOnly.FromDateTime(reloj.GetUtcNow().UtcDateTime.AddHours(-5)));
        if (ultima is not null)
        {
            var complementosPrevios = JsonSerializer.Deserialize<InformeResultadosDatos>(ultima.DatosSnapshotJson, Json)
                ?? throw new InvalidOperationException("Los datos de la versión anterior no son válidos.");
            datos = datos with
            {
                NumeroInforme = contexto.Orden.NumeroOrden,
                Cliente = complementosPrevios.Cliente,
                DireccionCliente = complementosPrevios.DireccionCliente,
                Muestra = complementosPrevios.Muestra,
                Descripcion = complementosPrevios.Descripcion,
                Lote = complementosPrevios.Lote,
                FechaElaboracion = complementosPrevios.FechaElaboracion,
                FechaVencimiento = complementosPrevios.FechaVencimiento,
                FechaRecepcion = complementosPrevios.FechaRecepcion,
                ContenidoDeclarado = complementosPrevios.ContenidoDeclarado,
                TipoEnvase = complementosPrevios.TipoEnvase,
                FechaHoraTomaMuestra = complementosPrevios.FechaHoraTomaMuestra,
                LugarTomaMuestra = complementosPrevios.LugarTomaMuestra,
                ResponsableToma = complementosPrevios.ResponsableToma,
                MuestraTomadaPor = complementosPrevios.MuestraTomadaPor,
                PeriodoEnsayo = complementosPrevios.PeriodoEnsayo,
                TemperaturaRecepcion = complementosPrevios.TemperaturaRecepcion,
                CondicionRecepcion = complementosPrevios.CondicionRecepcion,
                ContenidoEncontrado = complementosPrevios.ContenidoEncontrado,
                Organolepticos = complementosPrevios.Organolepticos,
                Equivalencias = complementosPrevios.Equivalencias,
                Notas = complementosPrevios.Notas,
                NotaDescargo = complementosPrevios.NotaDescargo,
                Comentarios = complementosPrevios.Comentarios,
                Anexos = complementosPrevios.Anexos,
                TituloComplementario = complementosPrevios.TituloComplementario,
                FirmaInstitucionalId = complementosPrevios.FirmaInstitucionalId,
                SelloInstitucionalId = complementosPrevios.SelloInstitucionalId,
            };
        }
        var snapshot = JsonSerializer.Serialize(datos, Json);
        var informe = new InformeResultados(ordenId, plantilla.Id, (ultima?.NumeroVersion ?? 0) + 1, snapshot, creadoPor);
        var opcionesPdf = new OpcionesPdfInformeResultados(VistaPrevia: true, MostrarLogo: false);
        var contenido = generador.Generar(datos, plantilla, opcionesPdf);
        var archivo = CrearArchivo(
            CategoriaDocumento.VistaPreviaInforme,
            informe.Id,
            creadoPor,
            plantilla.Id,
            $"vista-previa-informe-{contexto.Orden.NumeroOrden}-v{informe.NumeroVersion}.pdf",
            $"informes/{ordenId:N}/{informe.Id:N}/vista-previa.pdf",
            contenido, OrigenDocumentoGenerado.Capturar(datos, plantilla, opcionesPdf));

        try
        {
            db.InformesResultados.Add(informe);
            db.ArchivosDocumento.Add(archivo);
            informe.AsociarVistaPrevia(archivo.Id);
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return new VistaPreviaInformeGenerada(informe, archivo, contenido);
        }
        catch
        {
            await almacenamiento.EliminarSiExisteAsync(archivo.RutaRelativa, ct);
            throw;
        }
    }

    public async Task SolicitarCorreccionAsync(Guid informeId, string motivo, Guid usuarioId, CancellationToken ct)
    {
        if (motivo.Trim().Length is < 5 or > 500)
            throw new ArgumentException("Describe el motivo de la devolución entre 5 y 500 caracteres.");
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var informe = await db.InformesResultados.SingleOrDefaultAsync(x => x.Id == informeId, ct)
            ?? throw new KeyNotFoundException("El informe no existe.");
        var orden = await db.OrdenesTrabajo.SingleAsync(x => x.Id == informe.OrdenTrabajoId, ct);
        if (await db.InformesResultados.AnyAsync(x => x.OrdenTrabajoId == orden.Id && x.NumeroVersion > informe.NumeroVersion, ct))
            throw new InvalidOperationException("Solo se puede devolver la versión vigente.");
        var anterior = informe.Estado;
        if (anterior == EstadoInformeResultados.EnRevision) informe.SolicitarCorreccion();
        else if (!await PuedeResolverObservacionAsync(informe, ct))
            throw new InvalidOperationException("Esta versión ya fue devuelta o no tiene observaciones pendientes.");
        orden.ReabrirParaCorreccion();
        db.RevisionesInforme.Add(new RevisionInforme(
            informe.Id, anterior, informe.Estado, informe.DatosSnapshotJson, usuarioId, motivo));
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
    }

    internal async Task RegistrarObservacionClienteAsync(InformeResultados informe, string observacion, Guid usuarioId, CancellationToken ct)
    {
        var anterior = informe.Estado;
        informe.SolicitarCorreccion();
        db.RevisionesInforme.Add(new RevisionInforme(informe.Id, anterior, informe.Estado,
            informe.DatosSnapshotJson, usuarioId, observacion));
        await db.SaveChangesAsync(ct);
    }

    private Task<DateTime?> UltimaCorreccionAsync(Guid informeId, CancellationToken ct) =>
        db.RevisionesInforme.Where(x => x.InformeId == informeId && x.EstadoNuevo == EstadoInformeResultados.CorreccionSolicitada)
            .MaxAsync(x => (DateTime?)x.CreadoEn, ct);

    private async Task<bool> PuedeResolverObservacionAsync(InformeResultados informe, CancellationToken ct)
    {
        if (informe.Estado != EstadoInformeResultados.CorreccionSolicitada) return false;
        var orden = await db.OrdenesTrabajo.AsNoTracking().Where(x => x.Id == informe.OrdenTrabajoId)
            .Select(x => new { x.Estado, x.EnviadaAInformeEn }).SingleAsync(ct);
        var ultima = await db.RevisionesInforme.Where(x => x.InformeId == informe.Id
                && x.EstadoNuevo == EstadoInformeResultados.CorreccionSolicitada)
            .OrderByDescending(x => x.CreadoEn).ThenByDescending(x => x.Id)
            .Select(x => new { x.Motivo, x.CreadoEn }).FirstOrDefaultAsync(ct);
        return orden.Estado == EstadoOrdenTrabajo.EnviadaAInforme
            && ultima?.Motivo?.StartsWith(PrefijoObservacionCliente, StringComparison.Ordinal) == true
            && !VolvioDeAnalisis(orden.Estado, orden.EnviadaAInformeEn, ultima.CreadoEn);
    }

    private static void ValidarDatosFinales(InformeResultados informe)
    {
        var datos = JsonSerializer.Deserialize<InformeResultadosDatos>(informe.DatosSnapshotJson, Json)
            ?? throw new InvalidOperationException("El snapshot del informe no es válido.");
        var faltantes = RevisionDatosInforme.Faltantes(datos);
        if (faltantes.Count > 0)
            throw new InvalidOperationException("Completa los datos del informe antes de autorizar o emitir: "
                + string.Join(", ", faltantes) + ". Puedes guardar datos incompletos mientras está en revisión.");
    }

    public async Task AutorizarAsync(Guid informeId, Guid? firmaId, Guid? selloId, Guid usuarioId, CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var informe = await db.InformesResultados.SingleOrDefaultAsync(x => x.Id == informeId, ct)
            ?? throw new KeyNotFoundException("El informe no existe.");
        if (await db.InformesResultados.AnyAsync(x => x.OrdenTrabajoId == informe.OrdenTrabajoId && x.NumeroVersion > informe.NumeroVersion, ct))
            throw new InvalidOperationException("Solo se puede autorizar la versión vigente del informe.");
        ValidarDatosFinales(informe);
        await AutorizarConCredencialesAsync(informe, firmaId, selloId, usuarioId, ct);
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
    }

    private async Task AutorizarConCredencialesAsync(InformeResultados informe, Guid? firmaId, Guid? selloId, Guid usuarioId, CancellationToken ct)
    {
        var preferencias = JsonSerializer.Deserialize<InformeResultadosDatos>(informe.DatosSnapshotJson, Json)!;
        var firma = await ResolverFirmaAsync(firmaId ?? preferencias.FirmaInstitucionalId, ct);
        var sello = await ResolverSelloAsync(selloId, ct);
        var anterior = informe.Estado;
        informe.Autorizar(firma.Id, sello.Id, usuarioId, reloj.GetUtcNow().UtcDateTime);
        db.RevisionesInforme.Add(new RevisionInforme(
            informe.Id, anterior, informe.Estado, informe.DatosSnapshotJson, usuarioId, "Autorización con firma y sello institucionales."));
    }

    public async Task<InformeFinalEmitido> EmitirAsync(
        Guid informeId,
        Guid emitidoPor,
        string claveIdempotencia,
        CancellationToken ct,
        bool? conFirmaYSello = null, Guid? firmaId = null, Guid? selloId = null)
    {
        if (string.IsNullOrWhiteSpace(claveIdempotencia) || claveIdempotencia.Trim().Length > 128)
            throw new ArgumentException("La cabecera Idempotency-Key es obligatoria y admite hasta 128 caracteres.", nameof(claveIdempotencia));
        claveIdempotencia = claveIdempotencia.Trim();
        if (conFirmaYSello == false && (firmaId.HasValue || selloId.HasValue))
            throw new ArgumentException("El formato sin imágenes no admite firma ni sello seleccionados.");
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var repetido = await db.InformesResultados.SingleOrDefaultAsync(x => x.ClaveIdempotenciaEmision == claveIdempotencia, ct);
        if (repetido is not null)
        {
            if (repetido.Id != informeId || repetido.DocumentoFinalId is null
                || (conFirmaYSello.HasValue && conFirmaYSello != repetido.FirmaUsuarioId.HasValue)
                || (firmaId.HasValue && firmaId != repetido.FirmaUsuarioId)
                || (selloId.HasValue && selloId != repetido.SelloUsuarioId))
                throw new InvalidOperationException("La clave de idempotencia ya se utilizó para otra emisión.");
            var archivoRepetido = await db.ArchivosDocumento.SingleAsync(x => x.Id == repetido.DocumentoFinalId.Value, ct);
            await transaccion.CommitAsync(ct);
            return new InformeFinalEmitido(repetido, archivoRepetido);
        }

        var informe = await db.InformesResultados.SingleOrDefaultAsync(x => x.Id == informeId, ct)
            ?? throw new KeyNotFoundException("El informe no existe.");
        var vigenteId = await db.InformesResultados
            .Where(x => x.OrdenTrabajoId == informe.OrdenTrabajoId)
            .OrderByDescending(x => x.NumeroVersion)
            .Select(x => x.Id)
            .FirstAsync(ct);
        if (vigenteId != informe.Id)
            throw new InvalidOperationException("Solo la versión más reciente del informe puede emitirse.");
        ValidarDatosFinales(informe);
        var ordenCerrada = await db.OrdenesTrabajo.AnyAsync(x => x.Id == informe.OrdenTrabajoId
            && x.Estado == EstadoOrdenTrabajo.EnviadaAInforme, ct);
        if (!ordenCerrada) throw new InvalidOperationException("La orden debe estar enviada a informes.");
        if (informe.Estado == EstadoInformeResultados.EnRevision && conFirmaYSello is bool firmar)
        {
            if (firmar)
                await AutorizarConCredencialesAsync(informe, firmaId, selloId, emitidoPor, ct);
            else
            {
                informe.Autorizar(null, null, emitidoPor, reloj.GetUtcNow().UtcDateTime);
                db.RevisionesInforme.Add(new RevisionInforme(informe.Id, EstadoInformeResultados.EnRevision,
                    informe.Estado, informe.DatosSnapshotJson, emitidoPor, "Autorización técnica para emisión sin logo, firma ni sello."));
            }
        }
        if (informe.Estado != EstadoInformeResultados.Autorizado
            || informe.FirmaUsuarioId.HasValue != informe.SelloUsuarioId.HasValue
            || (conFirmaYSello.HasValue && conFirmaYSello != informe.FirmaUsuarioId.HasValue)
            || (firmaId.HasValue && firmaId != informe.FirmaUsuarioId)
            || (selloId.HasValue && selloId != informe.SelloUsuarioId))
            throw new InvalidOperationException("El informe debe estar en revisión sin observaciones pendientes o autorizado en el formato elegido.");

        var plantilla = await db.PlantillasDocumento.SingleAsync(x => x.Id == informe.PlantillaDocumentoId, ct);
        var datos = JsonSerializer.Deserialize<InformeResultadosDatos>(informe.DatosSnapshotJson, Json)
            ?? throw new InvalidOperationException("El snapshot del informe no es válido.");
        var origenEmision = await CargarOrigenAsync(informe.OrdenTrabajoId, ct);
        if (origenEmision.Muestras.Count == 1
            && DatosCompartidosInforme(datos) != DatosCompartidosInforme(AplicarOrigenActual(datos, origenEmision)))
            throw new InvalidOperationException("Los datos compartidos cambiaron. Reabre y guarda la revisión antes de emitir.");
        var ahoraEmision = reloj.GetUtcNow().UtcDateTime;
        datos = datos with
        {
            FechaEmision = DateOnly.FromDateTime(ahoraEmision.AddHours(-5)),
            FirmaInstitucionalId = informe.FirmaUsuarioId,
            SelloInstitucionalId = informe.SelloUsuarioId
        };
        byte[]? firmaBytes = null;
        byte[]? selloBytes = null;
        if (informe.FirmaUsuarioId is Guid firmaSeleccionadaId && informe.SelloUsuarioId is Guid selloSeleccionadoId)
        {
            var firma = await ResolverFirmaAsync(firmaSeleccionadaId, ct);
            firmaBytes = await LeerFirmaVerificadaAsync(firma, ct);
            var sello = await ResolverSelloAsync(selloSeleccionadoId, ct);
            selloBytes = await LeerSelloVerificadoAsync(sello, ct);
        }
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var tokenHash = HashToken(token);
        var qrBytes = GenerarQr(token);
        var opcionesPdf = new OpcionesPdfInformeResultados(
            VistaPrevia: false,
            FirmaImagen: firmaBytes,
            SelloImagen: selloBytes,
            QrImagen: qrBytes,
            CodigoVerificacion: tokenHash[..12],
            MostrarLogo: firmaBytes is not null);
        var contenido = generador.Generar(datos, plantilla, opcionesPdf);
        var archivo = CrearArchivo(
            CategoriaDocumento.InformeResultados,
            informe.Id,
            emitidoPor,
            plantilla.Id,
            $"informe-resultados-{datos.NumeroInforme}-v{informe.NumeroVersion}.pdf",
            $"informes/{informe.OrdenTrabajoId:N}/{informe.Id:N}/final-{Guid.NewGuid():N}.pdf",
            contenido, OrigenDocumentoGenerado.Capturar(datos, plantilla, opcionesPdf));

        try
        {
            db.ArchivosDocumento.Add(archivo);
            var anterior = informe.Estado;
            informe.Emitir(archivo.Id, tokenHash, claveIdempotencia, emitidoPor, ahoraEmision,
                JsonSerializer.Serialize(datos, Json));
            var solicitudProceso = await (from solicitud in db.Solicitudes
                                          join orden in db.OrdenesTrabajo on solicitud.Id equals orden.SolicitudId
                                          where orden.Id == informe.OrdenTrabajoId
                                          select solicitud).SingleAsync(ct);
            if (solicitudProceso.Estado != EstadoSolicitud.EnInforme)
                solicitudProceso.EnviarAInforme();
            solicitudProceso.Finalizar();
            db.RevisionesInforme.Add(new RevisionInforme(
                informe.Id, anterior, informe.Estado, informe.DatosSnapshotJson, emitidoPor, "Emisión final inmutable."));
            var datosCorreo = await ObtenerDatosCorreoAsync(informe.OrdenTrabajoId, ct);
            if (!string.IsNullOrWhiteSpace(datosCorreo.Destinatario))
            {
                await correos.EncolarAsync(
                    TipoPlantillaCorreo.InformeFinal,
                    datosCorreo.Destinatario,
                    VariablesCorreo(datosCorreo, archivo.Nombre),
                    $"informe-final:{informe.Id:N}",
                    ct,
                    [Adjunto(archivo)]);
            }
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return new InformeFinalEmitido(informe, archivo);
        }
        catch
        {
            await almacenamiento.EliminarSiExisteAsync(archivo.RutaRelativa, ct);
            throw;
        }
    }

    public async Task<InformeFinalEmitido> ReemitirConFormatoVigenteAsync(
        Guid informeId,
        Guid emitidoPor,
        string claveIdempotencia,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(claveIdempotencia) || claveIdempotencia.Trim().Length > 128)
            throw new ArgumentException("La cabecera Idempotency-Key es obligatoria y admite hasta 128 caracteres.", nameof(claveIdempotencia));
        claveIdempotencia = claveIdempotencia.Trim();

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var fuente = await db.InformesResultados.SingleOrDefaultAsync(x => x.Id == informeId, ct)
            ?? throw new KeyNotFoundException("El informe no existe.");
        var repetido = await db.InformesResultados.SingleOrDefaultAsync(x => x.ClaveIdempotenciaEmision == claveIdempotencia, ct);
        if (repetido is not null)
        {
            if (repetido.OrdenTrabajoId != fuente.OrdenTrabajoId || repetido.DocumentoFinalId is null)
                throw new InvalidOperationException("La clave de idempotencia ya se utilizó para otra emisión.");
            var archivoRepetido = await db.ArchivosDocumento.SingleAsync(x => x.Id == repetido.DocumentoFinalId.Value, ct);
            await transaccion.CommitAsync(ct);
            return new InformeFinalEmitido(repetido, archivoRepetido);
        }

        if (fuente.Estado != EstadoInformeResultados.Emitido)
            throw new InvalidOperationException("Solo un informe final vigente puede actualizarse al formato institucional actual.");
        var vigenteId = await db.InformesResultados
            .Where(x => x.OrdenTrabajoId == fuente.OrdenTrabajoId)
            .OrderByDescending(x => x.NumeroVersion)
            .Select(x => x.Id)
            .FirstAsync(ct);
        if (vigenteId != fuente.Id)
            throw new InvalidOperationException("Este informe ya tiene una versión posterior. Actualiza la bandeja para abrirla.");

        var plantilla = await PlantillaActivaAsync(ct);
        var datos = JsonSerializer.Deserialize<InformeResultadosDatos>(fuente.DatosSnapshotJson, Json)
            ?? throw new InvalidOperationException("El snapshot del informe no es válido.");
        if (fuente.PlantillaDocumentoId == plantilla.Id
            && string.Equals(datos.VersionFormato, VersionFormatoPdfActual, StringComparison.Ordinal))
        {
            var archivoVigente = await db.ArchivosDocumento.SingleAsync(
                x => x.Id == fuente.DocumentoFinalId, ct);
            await transaccion.CommitAsync(ct);
            return new InformeFinalEmitido(fuente, archivoVigente);
        }

        var contexto = await CargarContextoAsync(fuente.OrdenTrabajoId, ct);
        var principal = contexto.Solicitud.Muestras.OrderBy(x => x.CreadoEn).First();
        var organolepticosSolicitud = Organolepticos(principal);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        datos = datos with
        {
            FechaEmision = DateOnly.FromDateTime(ahora.AddHours(-5)),
            Organolepticos = organolepticosSolicitud.Count > 0
                ? organolepticosSolicitud
                : datos.Organolepticos,
            VersionFormato = VersionFormatoPdfActual,
        };
        var snapshot = JsonSerializer.Serialize(datos, Json);
        var nuevo = new InformeResultados(
            fuente.OrdenTrabajoId,
            plantilla.Id,
            fuente.NumeroVersion + 1,
            snapshot,
            emitidoPor);

        byte[]? firmaBytes = null;
        byte[]? selloBytes = null;
        if (fuente.FirmaUsuarioId is Guid firmaId && fuente.SelloUsuarioId is Guid selloId)
        {
            var firma = await db.FirmasUsuario.AsNoTracking().SingleAsync(x => x.Id == firmaId, ct);
            firmaBytes = await LeerFirmaVerificadaAsync(firma, ct);
            var sello = await db.SellosUsuario.AsNoTracking().SingleAsync(x => x.Id == selloId, ct);
            selloBytes = await LeerSelloVerificadoAsync(sello, ct);
        }

        nuevo.Autorizar(fuente.FirmaUsuarioId, fuente.SelloUsuarioId, emitidoPor, ahora);
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var tokenHash = HashToken(token);
        var opcionesPdf = new OpcionesPdfInformeResultados(
            VistaPrevia: false,
            FirmaImagen: firmaBytes,
            SelloImagen: selloBytes,
            QrImagen: GenerarQr(token),
            CodigoVerificacion: tokenHash[..12],
            MostrarLogo: firmaBytes is not null);
        var contenido = generador.Generar(datos, plantilla, opcionesPdf);
        var archivo = CrearArchivo(
            CategoriaDocumento.InformeResultados,
            nuevo.Id,
            emitidoPor,
            plantilla.Id,
            $"informe-resultados-{datos.NumeroInforme}-v{nuevo.NumeroVersion}.pdf",
            $"informes/{nuevo.OrdenTrabajoId:N}/{nuevo.Id:N}/final-{Guid.NewGuid():N}.pdf",
            contenido, OrigenDocumentoGenerado.Capturar(datos, plantilla, opcionesPdf));


        try
        {
            db.InformesResultados.Add(nuevo);
            db.RevisionesInforme.Add(new RevisionInforme(
                nuevo.Id,
                EstadoInformeResultados.EnRevision,
                EstadoInformeResultados.Autorizado,
                nuevo.DatosSnapshotJson,
                emitidoPor,
                "Autorización conservada durante la reemisión con el formato institucional vigente."));
            db.ArchivosDocumento.Add(archivo);
            nuevo.Emitir(archivo.Id, tokenHash, claveIdempotencia, emitidoPor, ahora);
            db.RevisionesInforme.Add(new RevisionInforme(
                nuevo.Id,
                EstadoInformeResultados.Autorizado,
                EstadoInformeResultados.Emitido,
                nuevo.DatosSnapshotJson,
                emitidoPor,
                $"Reemisión final inmutable desde la versión {fuente.NumeroVersion}, con el formato institucional vigente."));

            var motivo = $"Sustituido por la versión {nuevo.NumeroVersion}, reemitida con el formato institucional vigente.";
            fuente.Anular(motivo, emitidoPor, ahora);
            db.RevisionesInforme.Add(new RevisionInforme(
                fuente.Id,
                EstadoInformeResultados.Emitido,
                EstadoInformeResultados.Anulado,
                fuente.DatosSnapshotJson,
                emitidoPor,
                motivo));

            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return new InformeFinalEmitido(nuevo, archivo);
        }
        catch
        {
            await almacenamiento.EliminarSiExisteAsync(archivo.RutaRelativa, ct);
            throw;
        }
    }

    public async Task<Guid> EnviarVistaPreviaAsync(Guid informeId, Guid usuarioId, CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var informe = await db.InformesResultados.AsNoTracking().SingleOrDefaultAsync(x => x.Id == informeId, ct)
            ?? throw new KeyNotFoundException("El informe no existe.");
        if (informe.Estado != EstadoInformeResultados.EnRevision || informe.VistaPreviaDocumentoId is null)
            throw new InvalidOperationException("Solo una vista previa en revisión puede enviarse.");
        if (await db.InformesResultados.AnyAsync(x => x.OrdenTrabajoId == informe.OrdenTrabajoId && x.NumeroVersion > informe.NumeroVersion, ct))
            throw new InvalidOperationException("Esta vista previa tiene una versión posterior. Abre la versión vigente para enviarla.");
        var datosCorreo = await ObtenerDatosCorreoAsync(informe.OrdenTrabajoId, ct);
        if (string.IsNullOrWhiteSpace(datosCorreo.Destinatario))
            throw new InvalidOperationException("La solicitud no tiene un correo de informe válido.");
        var archivo = await db.ArchivosDocumento.AsNoTracking().SingleAsync(x => x.Id == informe.VistaPreviaDocumentoId.Value, ct);
        var correo = await correos.EncolarAsync(
            TipoPlantillaCorreo.VistaPrevia,
            datosCorreo.Destinatario,
            VariablesCorreo(datosCorreo, archivo.Nombre),
            $"vista-previa:{informe.Id:N}:{archivo.Id:N}",
            ct,
            [Adjunto(archivo)]);
        var marca = MarcaVistaPrevia(archivo.Id);
        if (!await db.RevisionesInforme.AnyAsync(x => x.InformeId == informe.Id && x.Motivo == marca, ct))
            db.RevisionesInforme.Add(new RevisionInforme(informe.Id, informe.Estado, informe.Estado,
                informe.DatosSnapshotJson, usuarioId, marca));
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return correo.Id;
    }

    public async Task AnularAsync(Guid informeId, string motivo, Guid usuarioId, CancellationToken ct)
    {
        var informe = await db.InformesResultados.SingleOrDefaultAsync(x => x.Id == informeId, ct)
            ?? throw new KeyNotFoundException("El informe no existe.");
        var anterior = informe.Estado;
        informe.Anular(motivo, usuarioId, reloj.GetUtcNow().UtcDateTime);
        db.RevisionesInforme.Add(new RevisionInforme(
            informe.Id, anterior, informe.Estado, informe.DatosSnapshotJson, usuarioId, motivo));
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Reabre un informe emitido para completar datos o anexos. El PDF final y su
    /// código de verificación se descartan porque dejan de representar la versión
    /// vigente; el informe debe emitirse de nuevo.
    /// </summary>
    public async Task<InformeResultados> ReabrirAsync(
        Guid informeId, string? motivo, Guid usuarioId, CancellationToken ct)
    {
        if (usuarioId == Guid.Empty) throw new ArgumentException("El usuario es obligatorio.", nameof(usuarioId));
        var razon = string.IsNullOrWhiteSpace(motivo)
            ? "Informe reabierto para completar datos y anexos."
            : $"Informe reabierto para corrección: {motivo.Trim()}";
        if (razon.Length > 1000) throw new ArgumentException("El motivo admite hasta 1000 caracteres.", nameof(motivo));

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var informe = await db.InformesResultados.SingleOrDefaultAsync(x => x.Id == informeId, ct)
            ?? throw new KeyNotFoundException("El informe no existe.");
        var vigenteId = await db.InformesResultados
            .Where(x => x.OrdenTrabajoId == informe.OrdenTrabajoId)
            .OrderByDescending(x => x.NumeroVersion)
            .Select(x => x.Id)
            .FirstAsync(ct);
        if (vigenteId != informe.Id)
            throw new InvalidOperationException("Solo la versión vigente puede reabrirse.");
        if (informe.Estado != EstadoInformeResultados.Emitido)
            throw new InvalidOperationException("Solo un informe emitido puede reabrirse para corrección.");

        var documentoFinalId = informe.DocumentoFinalId;
        var archivo = documentoFinalId is null ? null
            : await db.ArchivosDocumento.SingleOrDefaultAsync(x => x.Id == documentoFinalId.Value, ct);

        var anterior = informe.Estado;
        informe.Reabrir();
        db.RevisionesInforme.Add(new RevisionInforme(
            informe.Id, anterior, informe.Estado, informe.DatosSnapshotJson, usuarioId, razon));

        var solicitud = await (from solicitudDb in db.Solicitudes
                               join orden in db.OrdenesTrabajo on solicitudDb.Id equals orden.SolicitudId
                               where orden.Id == informe.OrdenTrabajoId
                               select solicitudDb).SingleAsync(ct);
        solicitud.ReabrirParaInforme();

        // Se persiste la liberación del documento final. El registro de archivo se
        // conserva (no se elimina) porque los documentos emitidos son inmutables;
        // solo se borra el archivo físico del disco.
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        if (archivo is not null)
        {
            try { await almacenamiento.EliminarSiExisteAsync(archivo.RutaRelativa, ct); }
            catch { /* El archivo físico ya no existe; no bloquea la corrección. */ }
        }
        return informe;
    }

    public async Task<FirmaUsuario> RegistrarFirmaAsync(
        Guid usuarioId,
        string nombreArchivo,
        string tipoContenido,
        byte[] contenido,
        CancellationToken ct)
    {
        if (contenido.Length is 0 or > 2_000_000) throw new ArgumentException("La firma debe pesar entre 1 byte y 2 MB.", nameof(contenido));
        if (!EsImagenInstitucionalValida(tipoContenido, contenido))
            throw new ArgumentException("La firma debe ser una imagen PNG o JPEG válida.", nameof(contenido));
        var hash = Convert.ToHexStringLower(SHA256.HashData(contenido));
        var ruta = $"firmas/{usuarioId:N}/{Guid.CreateVersion7():N}{(tipoContenido == "image/png" ? ".png" : ".jpg")}";
        var firma = new FirmaUsuario(usuarioId, Path.GetFileName(nombreArchivo), tipoContenido, ruta, hash, contenido.LongLength);
        await almacenamiento.GuardarAsync(ruta, contenido, ct);
        try
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            db.FirmasUsuario.Add(firma);
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return firma;
        }
        catch
        {
            await almacenamiento.EliminarSiExisteAsync(ruta, ct);
            throw;
        }
    }

    public async Task<SelloUsuario> RegistrarSelloAsync(
        Guid usuarioId,
        string nombreArchivo,
        string tipoContenido,
        byte[] contenido,
        CancellationToken ct)
    {
        if (contenido.Length is 0 or > 2_000_000) throw new ArgumentException("El sello debe pesar entre 1 byte y 2 MB.", nameof(contenido));
        if (!EsImagenInstitucionalValida(tipoContenido, contenido))
            throw new ArgumentException("El sello debe ser una imagen PNG o JPEG válida.", nameof(contenido));
        var hash = Convert.ToHexStringLower(SHA256.HashData(contenido));
        var ruta = $"sellos/{usuarioId:N}/{Guid.CreateVersion7():N}{(tipoContenido == "image/png" ? ".png" : ".jpg")}";
        var sello = new SelloUsuario(usuarioId, Path.GetFileName(nombreArchivo), tipoContenido, ruta, hash, contenido.LongLength);
        await almacenamiento.GuardarAsync(ruta, contenido, ct);
        try
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            // El reemplazo es atómico: el sello vigente solo se retira al guardar el nuevo.
            var anteriores = await SellosInstitucionales().Where(x => x.Activa).ToArrayAsync(ct);
            foreach (var anterior in anteriores) anterior.Desactivar();
            db.SellosUsuario.Add(sello);
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return sello;
        }
        catch
        {
            await almacenamiento.EliminarSiExisteAsync(ruta, ct);
            throw;
        }
    }

    private IQueryable<Guid> ResponsablesCredenciales()
    {
        var institucionales = Permisos.Roles.Where(x => x.Value.Contains(Permisos.InformeFirmar)).Select(x => x.Key).ToArray();
        var todosInstitucionales = Permisos.Roles.Keys.ToArray();
        return from usuarioRol in db.UserRoles
               join rol in db.Roles on usuarioRol.RoleId equals rol.Id
               where rol.Name != null && (institucionales.Contains(rol.Name)
                   || !todosInstitucionales.Contains(rol.Name) && db.RoleClaims.Any(c => c.RoleId == rol.Id
                       && c.ClaimType == "permiso" && c.ClaimValue == Permisos.InformeFirmar))
               select usuarioRol.UserId;
    }

    private IQueryable<FirmaUsuario> FirmasInstitucionales() =>
        db.FirmasUsuario.Where(x => ResponsablesCredenciales().Contains(x.UsuarioId));

    private IQueryable<SelloUsuario> SellosInstitucionales() =>
        db.SellosUsuario.Where(x => ResponsablesCredenciales().Contains(x.UsuarioId));

    public Task<FirmaUsuario?> ObtenerFirmaActivaAsync(CancellationToken ct) => FirmasInstitucionales().AsNoTracking()
        .Where(x => x.Activa).OrderByDescending(x => x.CreadoEn).ThenByDescending(x => x.Id).FirstOrDefaultAsync(ct);

    public Task<SelloUsuario?> ObtenerSelloActivoAsync(CancellationToken ct) => SellosInstitucionales().AsNoTracking()
        .Where(x => x.Activa).OrderByDescending(x => x.CreadoEn).ThenByDescending(x => x.Id).FirstOrDefaultAsync(ct);

    public async Task<(FirmaUsuario Firma, byte[] Contenido)?> LeerFirmaActivaAsync(CancellationToken ct)
    {
        var firma = await ObtenerFirmaActivaAsync(ct);
        return firma is null ? null : (firma, await LeerFirmaVerificadaAsync(firma, ct));
    }

    public async Task<(SelloUsuario Sello, byte[] Contenido)?> LeerSelloActivoAsync(CancellationToken ct)
    {
        var sello = await ObtenerSelloActivoAsync(ct);
        return sello is null ? null : (sello, await LeerSelloVerificadoAsync(sello, ct));
    }

    public async Task<byte[]> GenerarPrevisualizacionFinalAsync(Guid ordenId, bool conFirmaYSello, CancellationToken ct,
        Guid? firmaId = null, Guid? selloId = null)
    {
        var vigente = await db.InformesResultados.AsNoTracking().Where(x => x.OrdenTrabajoId == ordenId)
            .OrderByDescending(x => x.NumeroVersion).FirstOrDefaultAsync(ct);
        if (vigente is not null && vigente.Estado is not (EstadoInformeResultados.EnRevision or EstadoInformeResultados.Autorizado))
            throw new InvalidOperationException("Prepara la versión vigente para revisar su formato final.");
        if (vigente?.Estado == EstadoInformeResultados.Autorizado &&
            (conFirmaYSello != vigente.FirmaUsuarioId.HasValue || firmaId.HasValue && firmaId != vigente.FirmaUsuarioId
                || selloId.HasValue && selloId != vigente.SelloUsuarioId))
            throw new InvalidOperationException("La vista previa debe conservar las imágenes de la autorización registrada.");
        var plantilla = vigente is null ? await PlantillaActivaAsync(ct)
            : await db.PlantillasDocumento.SingleAsync(x => x.Id == vigente.PlantillaDocumentoId, ct);
        InformeResultadosDatos datos;
        var fecha = DateOnly.FromDateTime(reloj.GetUtcNow().UtcDateTime.AddHours(-5));
        if (vigente is null)
        {
            var contexto = await CargarContextoAsync(ordenId, ct);
            datos = CrearDatos(contexto.Orden, contexto.Solicitud, contexto.Analisis, contexto.Formulas, plantilla, fecha);
        }
        else
        {
            datos = JsonSerializer.Deserialize<InformeResultadosDatos>(vigente.DatosSnapshotJson, Json)
                ?? throw new InvalidOperationException("No se pudieron leer los datos del informe.");
            datos = datos with { FechaEmision = FechaEmisionDelInforme(datos.FechaEmision) };
        }
        byte[]? firma = null;
        byte[]? sello = null;
        if (conFirmaYSello)
        {
            if (vigente?.Estado == EstadoInformeResultados.Autorizado)
            {
                if (vigente.FirmaUsuarioId is Guid firmaAutorizadaId && vigente.SelloUsuarioId is Guid selloAutorizadoId)
                {
                    try
                    {
                        firma = await LeerFirmaVerificadaAsync(await ResolverFirmaAsync(firmaAutorizadaId, ct), ct);
                    }
                    catch (Exception ex) when (ex is InvalidDataException or FileNotFoundException)
                    {
                        firma = null;
                    }
                    try
                    {
                        sello = await LeerSelloVerificadoAsync(await ResolverSelloAsync(selloAutorizadoId, ct), ct);
                    }
                    catch (Exception ex) when (ex is InvalidDataException or FileNotFoundException)
                    {
                        sello = null;
                    }
                }
            }
            else
            {
                firma = await LeerFirmaVerificadaAsync(await ResolverFirmaAsync(firmaId ?? datos.FirmaInstitucionalId, ct), ct);
                sello = await LeerSelloVerificadoAsync(await ResolverSelloAsync(selloId, ct), ct);
            }
            if (firma is null || sello is null)
                throw new InvalidOperationException("La firma o el sello institucional activo no están disponibles o no superaron su verificación. Corrígelos y vuelve a intentar.");
        }
        return generador.Generar(datos, plantilla, new OpcionesPdfInformeResultados(
            VistaPrevia: true, FirmaImagen: firma, SelloImagen: sello, QrImagen: GenerarQr("vista-previa"),
            MostrarLogo: conFirmaYSello, PrevisualizacionFinal: true));
    }

    private byte[] GenerarQr(string identificador)
    {
        var qrBase = configuracion["Informes:QrBaseUrl"]?.TrimEnd('/')
            ?? $"{(configuracion["Portal:UrlBase"] ?? "http://127.0.0.1:460").TrimEnd('/')}/verificar-informe";
        using var datosQr = QRCodeGenerator.GenerateQrCode(
            $"{qrBase}/{Uri.EscapeDataString(identificador)}", QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(datosQr).GetGraphic(8);
    }

    public async Task<(ArchivoDocumento Archivo, byte[] Contenido)?> LeerDocumentoFinalVerificadoAsync(Guid informeId, CancellationToken ct)
    {
        var documentoId = await db.InformesResultados.AsNoTracking()
            .Where(x => x.Id == informeId
                && (x.Estado == EstadoInformeResultados.Emitido || x.Estado == EstadoInformeResultados.Anulado))
            .Select(x => x.DocumentoFinalId)
            .SingleOrDefaultAsync(ct);
        return documentoId is null ? null : await archivos.LeerVerificadoAsync(documentoId.Value, ct);
    }

    public async Task<(ArchivoDocumento Archivo, byte[] Contenido)?> LeerVistaPreviaVerificadaAsync(Guid informeId, CancellationToken ct)
    {
        var documentoId = await db.InformesResultados.AsNoTracking()
            .Where(x => x.Id == informeId)
            .Select(x => x.VistaPreviaDocumentoId)
            .SingleOrDefaultAsync(ct);
        return documentoId is null ? null : await archivos.LeerVerificadoAsync(documentoId.Value, ct);
    }

    public async Task<InformeResultados?> ResolverQrAsync(string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length is < 32 or > 200
            || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_'))) return null;
        var hash = HashToken(token);
        return await db.InformesResultados.AsNoTracking()
            .SingleOrDefaultAsync(x => x.QrTokenHash == hash
                && (x.Estado == EstadoInformeResultados.Emitido || x.Estado == EstadoInformeResultados.Anulado), ct);
    }

    internal async Task<PlantillaDocumento> PlantillaActivaAsync(CancellationToken ct) =>
        await db.PlantillasDocumento.SingleOrDefaultAsync(
            x => x.Tipo == TipoPlantillaDocumento.InformeResultados && x.Activa, ct)
        ?? throw new InvalidOperationException("No existe una plantilla activa para el informe de resultados.");

    private async Task<ContextoInforme> CargarContextoAsync(Guid ordenId, CancellationToken ct)
    {
        var orden = await db.OrdenesTrabajo
            .AsNoTracking()
            .Include(x => x.Analisis).ThenInclude(x => x.Resultado).ThenInclude(x => x.Campos)
            .SingleOrDefaultAsync(x => x.Id == ordenId, ct)
            ?? throw new KeyNotFoundException("La orden de trabajo no existe.");
        if (orden.Estado != EstadoOrdenTrabajo.EnviadaAInforme)
            throw new InvalidOperationException("La orden debe estar cerrada y enviada a informe.");
        if (orden.Analisis.Count == 0 || orden.Analisis.Any(x => x.Resultado.Estado != EstadoResultadoAnalisis.Completado))
            throw new InvalidOperationException("Todos los análisis deben tener resultados completos.");

        var solicitud = await db.Solicitudes.AsNoTracking()
            .Include(x => x.Cliente)
            .Include(x => x.Muestras)
            .Include(x => x.AnalisisSolicitados)
            .SingleAsync(x => x.Id == orden.SolicitudId, ct);
        var ids = orden.Analisis.Select(x => x.AnalisisId).Distinct().ToArray();
        var analisis = await db.Analisis.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var formulaIds = orden.Analisis.Select(x => x.Resultado.FormulaVersionId)
            .Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToArray();
        var formulas = await db.FormulasVersion.AsNoTracking()
            .Include(x => x.Variables)
            .Where(x => formulaIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, ct);
        return new ContextoInforme(orden, solicitud, analisis, formulas);
    }

    private static InformeResultadosDatos CrearDatos(
        OrdenTrabajo orden,
        Solicitud solicitud,
        IReadOnlyDictionary<Guid, Analisis> catalogo,
        IReadOnlyDictionary<Guid, FormulaVersion> formulas,
        PlantillaDocumento plantilla,
        DateOnly fechaEmision)
    {
        var config = JsonSerializer.Deserialize<ConfiguracionPlantillaInformeResultados>(plantilla.ConfiguracionJson, Json)
            ?? throw new InvalidOperationException("La configuración de la plantilla no es válida.");
        var muestras = solicitud.Muestras.OrderBy(x => x.CreadoEn).ToArray();
        var principal = muestras.First();
        var secciones = solicitud.AnalisisSolicitados.Where(a => a.MuestraId.HasValue)
            .ToDictionary(a => (a.MuestraId!.Value, a.AnalisisId), a => a);
        var filas = orden.Analisis.OrderBy(x => x.MuestraNombre, StringComparer.Ordinal)
            .ThenBy(x => secciones.GetValueOrDefault((x.MuestraId, x.AnalisisId))?.Seccion is null ? 0 : 1)
            .ThenBy(x => secciones.GetValueOrDefault((x.MuestraId, x.AnalisisId))?.OrdenSeccion ?? 0)
            .ThenBy(x => x.CodigoAnalisis, StringComparer.Ordinal)
            .SelectMany(x =>
            {
                catalogo.TryGetValue(x.AnalisisId, out var item);
                var grupo = secciones.GetValueOrDefault((x.MuestraId, x.AnalisisId))?.Seccion;
                var metodo = x.Resultado.Metodo ?? x.MetodoNorma ?? string.Empty;
                var referencia = x.Resultado.Referencia ?? item?.Referencia ?? string.Empty;
                var formula = x.Resultado.FormulaVersionId is { } formulaId
                    && formulas.TryGetValue(formulaId, out var encontrada)
                    ? encontrada
                    : null;
                if (formula is not null
                    && formula.EsResultadoDirecto()
                    && formula.Variables.Count > 1)
                {
                    var campos = x.Resultado.Campos.ToDictionary(c => c.Clave, StringComparer.Ordinal);
                    return formula.Variables.OrderBy(v => v.Orden).Select(variable =>
                        new InformeResultadoFila(
                            muestras.Single(m => m.Id == x.MuestraId).Descripcion ?? muestras.Single(m => m.Id == x.MuestraId).Nombre,
                            variable.Etiqueta,
                            variable.Unidad,
                            Resultado(x.Resultado, campos.GetValueOrDefault(variable.Nombre)?.Valor),
                            metodo,
                            referencia,
                            grupo,
                            ObservacionesInforme.ParaDocumento(x.Resultado.Observacion),
                            x.Resultado.Origen.ToString()));
                }
                var parametro = string.IsNullOrWhiteSpace(formula?.Nombre)
                    ? x.DescripcionAnalisis
                    : formula!.Nombre!.Trim();
                return
                [
                    new InformeResultadoFila(
                        muestras.Single(m => m.Id == x.MuestraId).Descripcion ?? muestras.Single(m => m.Id == x.MuestraId).Nombre,
                        parametro,
                        x.Resultado.UnidadResultado ?? x.Unidad ?? "-",
                        Resultado(x.Resultado),
                        metodo,
                        referencia,
                        grupo,
                        ObservacionesInforme.ParaDocumento(x.Resultado.Observacion),
                        x.Resultado.Origen.ToString()),
                ];
            })
            .ToArray();
        return new InformeResultadosDatos(
            orden.NumeroOrden,
            fechaEmision,
            solicitud.InformeRazonSocial ?? solicitud.Cliente.RazonSocial,
            solicitud.InformeDireccion ?? solicitud.Cliente.Direccion,
            Unir(muestras.Select(x => x.Matriz ?? x.Nombre)),
            Unir(muestras.Select(x => x.Descripcion ?? x.Nombre)),
            principal.Lote,
            principal.DatosDocumentales.FechaElaboracion ?? Fecha(principal.FechaElaboracion),
            principal.DatosDocumentales.FechaVencimiento ?? Fecha(principal.FechaVencimiento),
            principal.DatosDocumentales.FechaRecepcion ?? Fecha(principal.FechaRecepcion),
            principal.CondicionesRecepcion,
            principal.ContenidoDeclarado,
            principal.ContenidoEncontrado,
            principal.TipoEnvase,
            filas,
            null,
            null,
            config.Responsable,
            config.CargoResponsable,
            principal.DatosDocumentales.FechaHoraToma ?? FechaHora(principal.FechaHoraToma),
            principal.LugarToma ?? "No consta",
            principal.DatosDocumentales.ResponsableToma ?? (string.Equals(principal.MuestraTomadaPor, "Cliente", StringComparison.OrdinalIgnoreCase) ? "N/A" : null),
            principal.MuestraTomadaPor,
            principal.DatosDocumentales.PeriodoEnsayo ?? Periodo(principal.PeriodoEnsayoInicio, principal.PeriodoEnsayoFin),
            principal.TemperaturaRecepcion,
            Organolepticos(principal),
            Equivalencias(filas),
            "Los datos declarados por el cliente se conservan como información de origen y no forman parte de la medición del laboratorio.",
            VersionFormato: VersionFormatoPdfActual);
    }

    private async Task<DatosCorreoInforme> ObtenerDatosCorreoAsync(Guid ordenId, CancellationToken ct)
    {
        var origen = await (from orden in db.OrdenesTrabajo.AsNoTracking()
                            join solicitud in db.Solicitudes.AsNoTracking() on orden.SolicitudId equals solicitud.Id
                            join cliente in db.Clientes.AsNoTracking() on solicitud.ClienteId equals cliente.Id
                            where orden.Id == ordenId
                            select new
                            {
                                cliente.Id,
                                Email = solicitud.InformeEmail ?? solicitud.FacturacionEmail ?? cliente.Email,
                                Nombre = solicitud.InformeRazonSocial ?? solicitud.FacturacionRazonSocial ?? cliente.RazonSocial,
                                orden.NumeroOrden
                            })
             .SingleAsync(ct);
        var actual = await AssayLab.Api.Portal.ContactoVigenteCliente.ObtenerAsync(db, origen.Id, ct);
        return new DatosCorreoInforme(actual?.Email ?? origen.Email, actual?.Nombre ?? origen.Nombre, origen.NumeroOrden);
    }

    private Dictionary<string, string> VariablesCorreo(DatosCorreoInforme datos, string archivoNombre)
    {
        var portal = (configuracion["Portal:UrlBase"] ?? "http://127.0.0.1:460").TrimEnd('/');
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["clienteNombre"] = datos.ClienteNombre,
            ["numeroOrden"] = datos.NumeroOrden,
            ["archivoNombre"] = archivoNombre,
            ["portalUrl"] = $"{portal}/portal/procesos/{Uri.EscapeDataString(datos.NumeroOrden)}",
            ["manualUrl"] = $"{portal}/api/v1/public/manual-cliente",
        };
    }

    private async Task<byte[]> LeerFirmaVerificadaAsync(FirmaUsuario firma, CancellationToken ct)
    {
        var contenido = await almacenamiento.LeerAsync(firma.RutaRelativa, ct);
        var hash = Convert.ToHexStringLower(SHA256.HashData(contenido));
        if (contenido.LongLength != firma.TamanoBytes || !CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(hash), Convert.FromHexString(firma.Sha256)))
            throw new InvalidDataException("La firma no superó la verificación de integridad.");
        return contenido;
    }

    private async Task<byte[]> LeerSelloVerificadoAsync(SelloUsuario sello, CancellationToken ct)
    {
        var contenido = await almacenamiento.LeerAsync(sello.RutaRelativa, ct);
        var hash = Convert.ToHexStringLower(SHA256.HashData(contenido));
        if (contenido.LongLength != sello.TamanoBytes || !CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(hash), Convert.FromHexString(sello.Sha256)))
            throw new InvalidDataException("El sello no superó la verificación de integridad.");
        return contenido;
    }

    private static ArchivoDocumento CrearArchivo(
        CategoriaDocumento categoria,
        Guid informeId,
        Guid creadoPor,
        Guid plantillaId,
        string nombre,
        string ruta,
        byte[] contenido, string origenGeneracionJson) => new(
            categoria,
            nameof(InformeResultados),
            informeId,
            creadoPor,
            plantillaId,
            nombre,
            "application/pdf",
            ruta,
            Convert.ToHexStringLower(SHA256.HashData(contenido)),
            contenido.LongLength, origenGeneracionJson);

    private static AdjuntoCorreoProtegido Adjunto(ArchivoDocumento archivo) => new(
        archivo.Nombre,
        archivo.TipoContenido,
        archivo.RutaRelativa,
        archivo.Sha256,
        archivo.TamanoBytes);

    private static bool EsImagenInstitucionalValida(string tipoContenido, byte[] contenido) =>
        tipoContenido switch
        {
            "image/png" => contenido.Length >= 8 && contenido.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            "image/jpeg" => contenido.Length >= 4 && contenido[0] == 0xFF && contenido[1] == 0xD8 && contenido[^2] == 0xFF && contenido[^1] == 0xD9,
            _ => false,
        };

    /// <summary>
    /// El informe conserva la fecha de emisión que trae su snapshot; solo se usa la fecha
    /// actual cuando el informe aún no tiene una definida.
    /// </summary>
    private DateOnly FechaEmisionDelInforme(DateOnly delSnapshot) =>
        delSnapshot == default ? DateOnly.FromDateTime(reloj.GetUtcNow().UtcDateTime.AddHours(-5)) : delSnapshot;

    private static string HashToken(string token) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));

    private static string Resultado(ResultadoAnalisis resultado)
    {
        var valor = resultado.ValorCalculado;
        var directo = resultado.Campos.OrderBy(x => x.Orden).Select(x => x.Valor).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
        valor ??= directo ?? "No consta";
        return Resultado(resultado, valor);
    }

    private static string Resultado(ResultadoAnalisis resultado, string? valor)
    {
        valor = string.IsNullOrWhiteSpace(valor) ? "No consta" : valor.Trim();
        if (resultado.Simbolo?.Contains("{resultado:coma}", StringComparison.Ordinal) == true)
            return resultado.Simbolo.Replace("{resultado:coma}", valor.Replace('.', ','), StringComparison.Ordinal);
        if (resultado.Simbolo?.Contains("{resultado}", StringComparison.Ordinal) == true)
            return resultado.Simbolo.Replace("{resultado}", valor, StringComparison.Ordinal);
        var prefijo = string.IsNullOrWhiteSpace(resultado.Operador) || resultado.Operador == "="
            ? string.Empty
            : $"{resultado.Operador} ";
        var incertidumbre = string.IsNullOrWhiteSpace(resultado.Incertidumbre)
            ? string.Empty
            : $" ({resultado.Incertidumbre})";
        var simbolo = string.IsNullOrWhiteSpace(resultado.Simbolo)
            ? string.Empty
            : $" {resultado.Simbolo}";
        return $"{prefijo}{valor}{incertidumbre}{simbolo}";
    }

    private static IReadOnlyList<InformeAnexo> ValidarAnexos(IReadOnlyList<InformeAnexo>? entrada)
    {
        if (entrada is null) return [];
        if (entrada.Count > 5) throw new ArgumentException("El informe admite hasta cinco anexos.");
        return entrada.Select(anexo =>
        {
            if (string.IsNullOrWhiteSpace(anexo.Titulo) || anexo.Titulo.Length > 150)
                throw new ArgumentException("Cada anexo requiere un título breve.");
            var nutricional = ValidarAnexoNutricional(anexo.Nutricional);
            var datos = anexo.Datos ?? [];
            if (nutricional is null)
            {
                if (datos.Count == 0 || datos.Count > 80)
                    throw new ArgumentException("Cada anexo debe contener entre uno y ochenta datos.");
                datos = datos.Select(dato =>
                {
                    if (string.IsNullOrWhiteSpace(dato.Etiqueta) || dato.Etiqueta.Length > 150
                        || string.IsNullOrWhiteSpace(dato.Valor) || dato.Valor.Length > 250)
                        throw new ArgumentException("Los datos del anexo deben tener etiqueta y valor breves.");
                    return new InformeAnexoDato(
                        dato.Etiqueta.Trim(),
                        dato.Valor.Trim(),
                        Opcional(dato.Unidad, 50));
                }).ToArray();
            }
            else
            {
                datos = datos.Take(80).Select(dato => new InformeAnexoDato(
                    dato.Etiqueta.Trim(), dato.Valor.Trim(), Opcional(dato.Unidad, 50))).ToArray();
            }
            return new InformeAnexo(
                anexo.Titulo.Trim(),
                Opcional(anexo.Subtitulo, 300),
                datos,
                Opcional(anexo.Notas, 2000),
                nutricional);
        }).ToArray();
    }

    private static InformeAnexoNutricional? ValidarAnexoNutricional(InformeAnexoNutricional? entrada)
    {
        if (entrada is null) return null;
        static string RequeridoNutricional(string? valor, string campo, int maximo)
        {
            var limpio = valor?.Trim();
            if (string.IsNullOrWhiteSpace(limpio))
                throw new ArgumentException($"El anexo nutricional requiere {campo}.");
            if (limpio.Length > maximo)
                throw new ArgumentException($"El campo {campo} admite hasta {maximo} caracteres.");
            return limpio;
        }
        var unidadEnergia = NormalizarUnidadEnergia(entrada.EnergiaUnidad);
        var unidadEnergiaGrasa = NormalizarUnidadEnergia(entrada.EnergiaGrasaUnidad);
        var filas = entrada.Filas ?? [];
        if (filas.Count > 11)
            throw new ArgumentException("El anexo nutricional admite hasta once nutrientes.");
        var filasValidadas = filas.Select(fila =>
        {
            if (string.IsNullOrWhiteSpace(fila.Etiqueta) || fila.Etiqueta.Length > 150)
                throw new ArgumentException("Cada nutriente requiere una etiqueta breve.");
            if (string.IsNullOrWhiteSpace(fila.Valor) || fila.Valor.Length > 50)
                throw new ArgumentException("Cada nutriente requiere un valor breve.");
            return new InformeAnexoNutricionalFila(
                fila.Etiqueta.Trim(),
                fila.Valor.Trim(),
                Opcional(fila.Unidad, 20),
                Opcional(fila.Porcentaje, 20));
        }).ToArray();
        return new InformeAnexoNutricional(
            RequeridoNutricional(entrada.TamanioPorcion, "el tamaño por porción", 60),
            RequeridoNutricional(entrada.PorcionesPorEnvase, "las porciones por envase", 40),
            unidadEnergia,
            RequeridoNutricional(entrada.EnergiaKj, "la energía en kJ", 40),
            RequeridoNutricional(entrada.EnergiaValor, "la energía en calorías", 40),
            unidadEnergiaGrasa,
            RequeridoNutricional(entrada.EnergiaGrasaKj, "la energía de la grasa en kJ", 40),
            RequeridoNutricional(entrada.EnergiaGrasaValor, "la energía de la grasa en calorías", 40),
            filasValidadas,
            Opcional(entrada.Comentarios, 2000));
    }

    private static string NormalizarUnidadEnergia(string? valor)
    {
        var limpio = valor?.Trim() ?? string.Empty;
        if (limpio.StartsWith("kilo", StringComparison.OrdinalIgnoreCase))
            return "Kilocalorías";
        if (limpio.StartsWith("cal", StringComparison.OrdinalIgnoreCase))
            return "Calorías";
        throw new ArgumentException("La unidad de energía debe ser Calorías o Kilocalorías.");
    }

    private static string? Fecha(DateOnly? fecha) => fecha?.ToString("dd-MM-yyyy");

    private static string FechaHora(DateTime? fecha) => fecha?.ToString("dd-MM-yyyy HH:mm") ?? "No consta";

    private static string? Periodo(DateOnly? inicio, DateOnly? fin) => (inicio, fin) switch
    {
        ({ } desde, { } hasta) => $"{Fecha(desde)} — {Fecha(hasta)}",
        ({ } desde, null) => $"Desde {Fecha(desde)}",
        (null, { } hasta) => $"Hasta {Fecha(hasta)}",
        _ => null,
    };

    private static string Unir(IEnumerable<string?> valores) => string.Join("; ", valores
        .Where(x => !string.IsNullOrWhiteSpace(x))
        .Select(x => x!.Trim())
        .Distinct(StringComparer.OrdinalIgnoreCase));

    private static IReadOnlyList<InformeDatoOrganoleptico> Organolepticos(Muestra muestra)
    {
        var valores = new (string Etiqueta, string? Valor)[]
        {
            ("Color", muestra.Color), ("Olor", muestra.Olor), ("Sabor", muestra.Sabor),
            ("Textura", muestra.Textura), ("Aspecto", muestra.Aspecto),
            ("Estado", muestra.EstadoOrganoleptico), ("Apariencia", muestra.Apariencia),
        };
        return valores.Where(x => !string.IsNullOrWhiteSpace(x.Valor))
            .Select(x => new InformeDatoOrganoleptico(x.Etiqueta, x.Valor!.Trim()))
            .Concat(muestra.OtrosOrganolepticos.Select(x => new InformeDatoOrganoleptico(x.Parametro, x.Resultado))).ToArray();
    }

    private static IReadOnlyList<InformeDatoOrganoleptico> FiltrarOrganolepticos(
        IReadOnlyList<InformeDatoOrganoleptico>? valores) => (valores ?? [])
        .Where(x => !string.IsNullOrWhiteSpace(x.Parametro) && !string.IsNullOrWhiteSpace(x.Resultado))
        .Select(x => new InformeDatoOrganoleptico(x.Parametro.Trim(), x.Resultado.Trim()))
        .ToArray();

    private static string? Equivalencias(IReadOnlyList<InformeResultadoFila> filas)
    {
        var unidades = filas.Select(x => x.Unidad.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var equivalencias = new List<string>();
        if (unidades.Contains("g/100g")) equivalencias.Add("1 g/100 g = 1 %");
        if (unidades.Contains("mg/100g") || unidades.Contains("mg/100 g"))
            equivalencias.Add("1 mg/100 g = 10 mg/kg = 10 ppm");
        if (unidades.Contains("mg/kg")) equivalencias.Add("1 mg/kg = 1 ppm = 0.1 mg/100 g");
        return equivalencias.Count == 0 ? null : string.Join(" · ", equivalencias);
    }

    private sealed record ContextoInforme(
        OrdenTrabajo Orden,
        Solicitud Solicitud,
        IReadOnlyDictionary<Guid, Analisis> Analisis,
        IReadOnlyDictionary<Guid, FormulaVersion> Formulas);

    private sealed record DatosCorreoInforme(
        string? Destinatario,
        string ClienteNombre,
        string NumeroOrden);
}
