using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using AssayLab.Api.Correo;
using AssayLab.Api.Documentos;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.Informes;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Resultados;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Correo;
using AssayLab.Infrastructure.Documentos;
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
    string? Comentarios);

public sealed record DatosInformeEditable(InformeResultadosDatos Datos, string SnapshotSha256);

public sealed class ServicioInformesResultados(
    AssayLabDbContext db,
    IGeneradorPdfInformeResultados generador,
    IAlmacenamientoArchivos almacenamiento,
    ServicioArchivosDocumento archivos,
    ServicioBandejaCorreo correos,
    TimeProvider reloj,
    IConfiguration configuracion)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<DatosInformeEditable> ObtenerDatosAsync(Guid informeId, CancellationToken ct)
    {
        var informe = await db.InformesResultados.AsNoTracking().SingleOrDefaultAsync(x => x.Id == informeId, ct)
            ?? throw new KeyNotFoundException("El informe no existe.");
        var datos = JsonSerializer.Deserialize<InformeResultadosDatos>(informe.DatosSnapshotJson, Json)
            ?? throw new InvalidOperationException("Los datos del informe no son válidos.");
        return new DatosInformeEditable(datos, Huella(informe.DatosSnapshotJson));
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
        if (vigenteId != informeId || informe.Estado != EstadoInformeResultados.EnRevision)
            throw new InvalidOperationException("Solo puede completarse la versión vigente en revisión.");
        if (!string.Equals(entrada.SnapshotSha256, Huella(informe.DatosSnapshotJson), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("El informe cambió desde que lo abriste. Recarga los datos antes de guardar.");

        var anterior = informe.DatosSnapshotJson;
        var datos = JsonSerializer.Deserialize<InformeResultadosDatos>(anterior, Json)
            ?? throw new InvalidOperationException("Los datos del informe no son válidos.");
        var organolepticos = entrada.Organolepticos?.ToArray() ?? [];
        if (organolepticos.Length > 30 || organolepticos.Any(x =>
            x is null || string.IsNullOrWhiteSpace(x.Parametro) || string.IsNullOrWhiteSpace(x.Resultado)
            || x.Parametro.Length > 100 || x.Resultado.Length > 200))
            throw new ArgumentException("Las características organolépticas deben estar completas y ser breves.");
        datos = datos with
        {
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
        };
        var plantilla = await db.PlantillasDocumento.SingleAsync(x => x.Id == informe.PlantillaDocumentoId, ct);
        var contenido = generador.Generar(datos, plantilla, new OpcionesPdfInformeResultados(VistaPrevia: true));
        var archivo = CrearArchivo(CategoriaDocumento.VistaPreviaInforme, informe.Id, usuarioId, plantilla.Id,
            $"vista-previa-informe-{datos.NumeroInforme}-v{informe.NumeroVersion}.pdf",
            $"informes/{informe.OrdenTrabajoId:N}/{informe.Id:N}/vista-previa-{Guid.NewGuid():N}.pdf", contenido);
        await almacenamiento.GuardarAsync(archivo.RutaRelativa, contenido, ct);
        try
        {
            var snapshot = JsonSerializer.Serialize(datos, Json);
            db.RevisionesInforme.Add(new RevisionInforme(informe.Id, informe.Estado, informe.Estado,
                anterior, usuarioId, "Complementos del informe actualizados antes de autorizar."));
            db.ArchivosDocumento.Add(archivo);
            informe.ActualizarBorrador(snapshot, archivo.Id);
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return new DatosInformeEditable(datos, Huella(snapshot));
        }
        catch
        {
            await almacenamiento.EliminarSiExisteAsync(archivo.RutaRelativa, ct);
            throw;
        }
    }

    private static string Huella(string valor) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(valor)));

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
        CancellationToken ct)
    {
        if (creadoPor == Guid.Empty) throw new ArgumentException("El usuario creador es obligatorio.", nameof(creadoPor));
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var ultima = await db.InformesResultados
            .Where(x => x.OrdenTrabajoId == ordenId)
            .OrderByDescending(x => x.NumeroVersion)
            .FirstOrDefaultAsync(ct);
        if (ultima is not null && ultima.Estado is not (EstadoInformeResultados.CorreccionSolicitada or EstadoInformeResultados.Anulado))
        {
            if (ultima.VistaPreviaDocumentoId is null)
                throw new InvalidOperationException("La versión vigente no tiene una vista previa íntegra asociada.");
            var existente = await archivos.LeerVerificadoAsync(ultima.VistaPreviaDocumentoId.Value, ct)
                ?? throw new InvalidOperationException("La vista previa registrada no está disponible.");
            await transaccion.CommitAsync(ct);
            return new VistaPreviaInformeGenerada(ultima, existente.Archivo, existente.Contenido);
        }

        var contexto = await CargarContextoAsync(ordenId, ct);
        var plantilla = await PlantillaActivaAsync(ct);
        var datos = CrearDatos(
            contexto.Orden,
            contexto.Solicitud,
            contexto.Analisis,
            plantilla,
            DateOnly.FromDateTime(reloj.GetUtcNow().UtcDateTime));
        if (ultima is not null)
        {
            var complementosPrevios = JsonSerializer.Deserialize<InformeResultadosDatos>(ultima.DatosSnapshotJson, Json)
                ?? throw new InvalidOperationException("Los datos de la versión anterior no son válidos.");
            datos = datos with
            {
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
            };
        }
        var snapshot = JsonSerializer.Serialize(datos, Json);
        var informe = new InformeResultados(ordenId, plantilla.Id, (ultima?.NumeroVersion ?? 0) + 1, snapshot, creadoPor);
        var contenido = generador.Generar(datos, plantilla, new OpcionesPdfInformeResultados(VistaPrevia: true));
        var archivo = CrearArchivo(
            CategoriaDocumento.VistaPreviaInforme,
            informe.Id,
            creadoPor,
            plantilla.Id,
            $"vista-previa-informe-{contexto.Orden.NumeroOrden}-v{informe.NumeroVersion}.pdf",
            $"informes/{ordenId:N}/{informe.Id:N}/vista-previa.pdf",
            contenido);
        await almacenamiento.GuardarAsync(archivo.RutaRelativa, contenido, ct);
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
        var informe = await db.InformesResultados.SingleOrDefaultAsync(x => x.Id == informeId, ct)
            ?? throw new KeyNotFoundException("El informe no existe.");
        var orden = await db.OrdenesTrabajo.SingleAsync(x => x.Id == informe.OrdenTrabajoId, ct);
        var anterior = informe.Estado;
        informe.SolicitarCorreccion();
        orden.ReabrirParaCorreccion();
        db.RevisionesInforme.Add(new RevisionInforme(
            informe.Id, anterior, informe.Estado, informe.DatosSnapshotJson, usuarioId, motivo));
        await db.SaveChangesAsync(ct);
    }

    public async Task AutorizarAsync(Guid informeId, Guid? firmaId, Guid usuarioId, CancellationToken ct)
    {
        var informe = await db.InformesResultados.SingleOrDefaultAsync(x => x.Id == informeId, ct)
            ?? throw new KeyNotFoundException("El informe no existe.");
        var firma = firmaId is { } id
            ? await db.FirmasUsuario.SingleOrDefaultAsync(x => x.Id == id, ct)
            : await db.FirmasUsuario.SingleOrDefaultAsync(x => x.UsuarioId == usuarioId && x.Activa, ct);
        if (firma is null) throw new InvalidOperationException("Registra una firma activa antes de autorizar el informe.");
        if (firma.UsuarioId != usuarioId) throw new UnauthorizedAccessException("Solo el titular puede utilizar su firma.");
        var anterior = informe.Estado;
        informe.Autorizar(firma.Id, usuarioId, reloj.GetUtcNow().UtcDateTime);
        db.RevisionesInforme.Add(new RevisionInforme(
            informe.Id, anterior, informe.Estado, informe.DatosSnapshotJson, usuarioId, "Autorización técnica con firma del titular."));
        await db.SaveChangesAsync(ct);
    }

    public async Task<InformeFinalEmitido> EmitirAsync(
        Guid informeId,
        Guid emitidoPor,
        string claveIdempotencia,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(claveIdempotencia) || claveIdempotencia.Trim().Length > 128)
            throw new ArgumentException("La cabecera Idempotency-Key es obligatoria y admite hasta 128 caracteres.", nameof(claveIdempotencia));
        claveIdempotencia = claveIdempotencia.Trim();
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var repetido = await db.InformesResultados.SingleOrDefaultAsync(x => x.ClaveIdempotenciaEmision == claveIdempotencia, ct);
        if (repetido is not null)
        {
            if (repetido.Id != informeId || repetido.DocumentoFinalId is null)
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
        if (informe.Estado != EstadoInformeResultados.Autorizado || informe.FirmaUsuarioId is null)
            throw new InvalidOperationException("El informe debe estar autorizado con una firma antes de emitirse.");

        var plantilla = await db.PlantillasDocumento.SingleAsync(x => x.Id == informe.PlantillaDocumentoId, ct);
        var datos = JsonSerializer.Deserialize<InformeResultadosDatos>(informe.DatosSnapshotJson, Json)
            ?? throw new InvalidOperationException("El snapshot del informe no es válido.");
        datos = datos with { FechaEmision = DateOnly.FromDateTime(reloj.GetUtcNow().UtcDateTime) };
        var firma = await db.FirmasUsuario.AsNoTracking().SingleAsync(x => x.Id == informe.FirmaUsuarioId.Value, ct);
        var firmaBytes = await LeerFirmaVerificadaAsync(firma, ct);
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var tokenHash = HashToken(token);
        var qrBase = configuracion["Informes:QrBaseUrl"]?.TrimEnd('/')
            ?? "http://127.0.0.1:5087/api/v1/qr";
        var urlQr = $"{qrBase}/{Uri.EscapeDataString(token)}";
        using var datosQr = QRCodeGenerator.GenerateQrCode(urlQr, QRCodeGenerator.ECCLevel.Q);
        var qrBytes = new PngByteQRCode(datosQr).GetGraphic(8);
        var contenido = generador.Generar(datos, plantilla, new OpcionesPdfInformeResultados(
            VistaPrevia: false,
            FirmaImagen: firmaBytes,
            QrImagen: qrBytes,
            CodigoVerificacion: tokenHash[..12]));
        var archivo = CrearArchivo(
            CategoriaDocumento.InformeResultados,
            informe.Id,
            emitidoPor,
            plantilla.Id,
            $"informe-resultados-{datos.NumeroInforme}-v{informe.NumeroVersion}.pdf",
            $"informes/{informe.OrdenTrabajoId:N}/{informe.Id:N}/final.pdf",
            contenido);
        await almacenamiento.GuardarAsync(archivo.RutaRelativa, contenido, ct);
        try
        {
            db.ArchivosDocumento.Add(archivo);
            var anterior = informe.Estado;
            informe.Emitir(archivo.Id, tokenHash, claveIdempotencia, emitidoPor, reloj.GetUtcNow().UtcDateTime);
            db.RevisionesInforme.Add(new RevisionInforme(
                informe.Id, anterior, informe.Estado, informe.DatosSnapshotJson, emitidoPor, "Emisión final inmutable."));
            var destinatario = await ObtenerDestinatarioAsync(informe.OrdenTrabajoId, ct);
            if (!string.IsNullOrWhiteSpace(destinatario))
            {
                await correos.EncolarAsync(
                    TipoPlantillaCorreo.InformeFinal,
                    destinatario,
                    new Dictionary<string, string>(),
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

    public async Task<Guid> EnviarVistaPreviaAsync(Guid informeId, Guid usuarioId, CancellationToken ct)
    {
        var informe = await db.InformesResultados.AsNoTracking().SingleOrDefaultAsync(x => x.Id == informeId, ct)
            ?? throw new KeyNotFoundException("El informe no existe.");
        if (informe.Estado != EstadoInformeResultados.EnRevision || informe.VistaPreviaDocumentoId is null)
            throw new InvalidOperationException("Solo una vista previa en revisión puede enviarse.");
        var destinatario = await ObtenerDestinatarioAsync(informe.OrdenTrabajoId, ct);
        if (string.IsNullOrWhiteSpace(destinatario))
            throw new InvalidOperationException("La solicitud no tiene un correo de informe válido.");
        var archivo = await db.ArchivosDocumento.AsNoTracking().SingleAsync(x => x.Id == informe.VistaPreviaDocumentoId.Value, ct);
        var correo = await correos.EncolarAsync(
            TipoPlantillaCorreo.VistaPrevia,
            destinatario,
            new Dictionary<string, string>(),
            $"vista-previa:{informe.Id:N}",
            ct,
            [Adjunto(archivo)]);
        db.RevisionesInforme.Add(new RevisionInforme(
            informe.Id, informe.Estado, informe.Estado, informe.DatosSnapshotJson, usuarioId, "Vista previa enviada al destinatario registrado."));
        await db.SaveChangesAsync(ct);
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

    public async Task<FirmaUsuario> RegistrarFirmaAsync(
        Guid usuarioId,
        string nombreArchivo,
        string tipoContenido,
        byte[] contenido,
        CancellationToken ct)
    {
        if (contenido.Length is 0 or > 2_000_000) throw new ArgumentException("La firma debe pesar entre 1 byte y 2 MB.", nameof(contenido));
        if (!EsImagenFirmaValida(tipoContenido, contenido))
            throw new ArgumentException("La firma debe ser una imagen PNG o JPEG válida.", nameof(contenido));
        var hash = Convert.ToHexStringLower(SHA256.HashData(contenido));
        var ruta = $"firmas/{usuarioId:N}/{Guid.CreateVersion7():N}{(tipoContenido == "image/png" ? ".png" : ".jpg")}";
        var firma = new FirmaUsuario(usuarioId, Path.GetFileName(nombreArchivo), tipoContenido, ruta, hash, contenido.LongLength);
        await almacenamiento.GuardarAsync(ruta, contenido, ct);
        try
        {
            var anteriores = await db.FirmasUsuario.Where(x => x.UsuarioId == usuarioId && x.Activa).ToListAsync(ct);
            foreach (var anterior in anteriores) anterior.Desactivar();
            db.FirmasUsuario.Add(firma);
            await db.SaveChangesAsync(ct);
            return firma;
        }
        catch
        {
            await almacenamiento.EliminarSiExisteAsync(ruta, ct);
            throw;
        }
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
        if (string.IsNullOrWhiteSpace(token) || token.Length > 200) return null;
        var hash = HashToken(token);
        return await db.InformesResultados.AsNoTracking()
            .SingleOrDefaultAsync(x => x.QrTokenHash == hash && x.Estado == EstadoInformeResultados.Emitido, ct);
    }

    private async Task<PlantillaDocumento> PlantillaActivaAsync(CancellationToken ct) =>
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
            .SingleAsync(x => x.Id == orden.SolicitudId, ct);
        var ids = orden.Analisis.Select(x => x.AnalisisId).Distinct().ToArray();
        var analisis = await db.Analisis.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        return new ContextoInforme(orden, solicitud, analisis);
    }

    private static InformeResultadosDatos CrearDatos(
        OrdenTrabajo orden,
        Solicitud solicitud,
        IReadOnlyDictionary<Guid, Analisis> catalogo,
        PlantillaDocumento plantilla,
        DateOnly fechaEmision)
    {
        var config = JsonSerializer.Deserialize<ConfiguracionPlantillaInformeResultados>(plantilla.ConfiguracionJson, Json)
            ?? throw new InvalidOperationException("La configuración de la plantilla no es válida.");
        var principal = solicitud.Muestras.OrderBy(x => x.CreadoEn).First();
        var filas = orden.Analisis.OrderBy(x => x.MuestraNombre, StringComparer.Ordinal)
            .ThenBy(x => x.CodigoAnalisis, StringComparer.Ordinal)
            .Select(x => new InformeResultadoFila(
                x.MuestraNombre,
                x.DescripcionAnalisis,
                x.Resultado.UnidadResultado ?? x.Unidad ?? "-",
                Resultado(x.Resultado),
                x.MetodoNorma ?? string.Empty,
                catalogo.TryGetValue(x.AnalisisId, out var item) ? item.Referencia ?? string.Empty : string.Empty,
                item?.Tipo == TipoAnalisis.Microbiologico ? "ENSAYOS MICROBIOLÓGICOS" : "ENSAYOS FÍSICO-QUÍMICOS"))
            .ToArray();
        return new InformeResultadosDatos(
            orden.NumeroOrden,
            fechaEmision,
            solicitud.InformeRazonSocial ?? solicitud.Cliente.RazonSocial,
            solicitud.InformeDireccion ?? solicitud.Cliente.Direccion,
            string.Join("; ", solicitud.Muestras.Select(x => x.Nombre)),
            principal.Matriz,
            principal.Lote,
            Fecha(principal.FechaElaboracion),
            Fecha(principal.FechaVencimiento),
            Fecha(solicitud.FechaRecepcion),
            null,
            principal.Cantidad,
            null,
            principal.TipoEmpaque,
            filas,
            null,
            null,
            config.Responsable,
            config.CargoResponsable);
    }

    private async Task<string?> ObtenerDestinatarioAsync(Guid ordenId, CancellationToken ct) =>
        await db.OrdenesTrabajo.AsNoTracking()
            .Where(x => x.Id == ordenId)
            .Select(x => db.Solicitudes.Where(s => s.Id == x.SolicitudId)
                .Select(s => s.InformeEmail ?? s.FacturacionEmail ?? s.Cliente.Email)
                .Single())
            .SingleAsync(ct);

    private async Task<byte[]> LeerFirmaVerificadaAsync(FirmaUsuario firma, CancellationToken ct)
    {
        var contenido = await almacenamiento.LeerAsync(firma.RutaRelativa, ct);
        var hash = Convert.ToHexStringLower(SHA256.HashData(contenido));
        if (contenido.LongLength != firma.TamanoBytes || !CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(hash), Convert.FromHexString(firma.Sha256)))
            throw new InvalidDataException("La firma no superó la verificación de integridad.");
        return contenido;
    }

    private static ArchivoDocumento CrearArchivo(
        CategoriaDocumento categoria,
        Guid informeId,
        Guid creadoPor,
        Guid plantillaId,
        string nombre,
        string ruta,
        byte[] contenido) => new(
            categoria,
            nameof(InformeResultados),
            informeId,
            creadoPor,
            plantillaId,
            nombre,
            "application/pdf",
            ruta,
            Convert.ToHexStringLower(SHA256.HashData(contenido)),
            contenido.LongLength);

    private static AdjuntoCorreoProtegido Adjunto(ArchivoDocumento archivo) => new(
        archivo.Nombre,
        archivo.TipoContenido,
        archivo.RutaRelativa,
        archivo.Sha256,
        archivo.TamanoBytes);

    private static bool EsImagenFirmaValida(string tipoContenido, byte[] contenido) =>
        tipoContenido switch
        {
            "image/png" => contenido.Length >= 8 && contenido.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            "image/jpeg" => contenido.Length >= 4 && contenido[0] == 0xFF && contenido[1] == 0xD8 && contenido[^2] == 0xFF && contenido[^1] == 0xD9,
            _ => false,
        };

    private static string HashToken(string token) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));

    private static string Resultado(ResultadoAnalisis resultado)
    {
        if (!string.IsNullOrWhiteSpace(resultado.ValorCalculado)) return resultado.ValorCalculado;
        var directo = resultado.Campos.OrderBy(x => x.Orden).Select(x => x.Valor).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
        return directo ?? "No consta";
    }

    private static string? Fecha(DateOnly? fecha) => fecha?.ToString("dd-MM-yyyy");

    private sealed record ContextoInforme(
        OrdenTrabajo Orden,
        Solicitud Solicitud,
        IReadOnlyDictionary<Guid, Analisis> Analisis);
}
