using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AssayLab.Api.Correo;
using AssayLab.Api.Identidad;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Portal;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Correo;
using AssayLab.Infrastructure.Identidad;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Portal;

public sealed class ConflictoCuentaPortalException(string mensaje) : InvalidOperationException(mensaje);

public sealed record ResultadoActivacionPortal(bool Exitosa, bool TokenInvalido, IReadOnlyList<string> Errores)
{
    public static ResultadoActivacionPortal TokenNoValido() => new(false, true, []);
    public static ResultadoActivacionPortal ClaveNoValida(IEnumerable<string> errores) => new(false, false, errores.ToArray());
    public static ResultadoActivacionPortal Correcto() => new(true, false, []);
}

public sealed record ResultadoReenvioCotizacion(CorreoSalida Correo, bool Creado);

public sealed record EstadoCorreoRevision(string Destinatario, string Estado, DateTime? AceptadoEn);
public sealed record ResultadoReenvioAcceso(Guid? CorreoId, bool CuentaActivada);

public sealed class ServicioPortalCliente(
    UserManager<UsuarioAssayLab> usuarios,
    AssayLabDbContext db,
    ServicioBandejaCorreo bandejaCorreo,
    ServicioSesion sesiones,
    IAuditoria auditoria,
    TimeProvider reloj,
    IConfiguration configuracion)
{
    public async Task PrepararEmisionAsync(Cotizacion cotizacion, Guid clienteId, CancellationToken ct)
    {
        var contacto = await ContactoVigenteCliente.ObtenerAsync(db, clienteId, ct);
        var email = (contacto?.Email ?? cotizacion.ClienteEmail)?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
        {
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "Cotizacion", cotizacion.Id.ToString(), "CUENTA_PORTAL_PREPARADA", "RECHAZADO",
                DespuesJson: "{\"motivo\":\"correo_ausente\"}"));
            throw new ConflictoCuentaPortalException("La cotización debe incluir un correo de cliente para habilitar el portal.");
        }

        var (cuenta, cuentaNueva) = await AsegurarCuentaAsync(
            email,
            contacto?.Nombre ?? cotizacion.ClienteRazonSocial,
            clienteId,
            "Cotizacion",
            cotizacion.Id,
            ct);

        var baseUrl = (configuracion["Portal:UrlBase"] ?? "http://127.0.0.1:460").TrimEnd('/');
        var horasVigencia = Math.Clamp(configuracion.GetValue("Portal:Activacion:HorasVigencia", 24), 1, 168);
        var variablesComunes = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["portalUrl"] = $"{baseUrl}/portal/procesos/{Uri.EscapeDataString(cotizacion.NumeroOrden)}",
            ["manualUrl"] = $"{baseUrl}/api/v1/public/manual-cliente",
            ["clienteNombre"] = contacto?.Nombre ?? cotizacion.ClienteRazonSocial,
            ["numeroOrden"] = cotizacion.NumeroOrden,
            ["version"] = cotizacion.NumeroVersion.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["vigenciaHoras"] = horasVigencia.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };

        await EncolarActivacionAsync(cuenta, cuenta.ActivadaEn is null, email, variablesComunes, baseUrl, horasVigencia, ct);

        await bandejaCorreo.EncolarAsync(
            cotizacion.NumeroVersion == 1 ? TipoPlantillaCorreo.Cotizacion : TipoPlantillaCorreo.Recotizacion,
            email,
            variablesComunes,
            $"portal-cotizacion:{cotizacion.Id:N}",
            ct);
        auditoria.Registrar(new EventoAuditoriaNegocio(
            "CuentaPortal", cuenta.Id.ToString(), "CUENTA_PORTAL_PREPARADA", "OK",
            DespuesJson: JsonSerializer.Serialize(new { clienteId, cuentaNueva, cotizacionId = cotizacion.Id })));
    }

    public async Task<RevisionSolicitudCliente> PrepararRevisionSolicitudAsync(
        Solicitud solicitud,
        CancellationToken ct)
    {
        var contacto = await ContactoVigenteCliente.ObtenerAsync(db, solicitud.ClienteId, ct);
        var email = (contacto?.Email ?? solicitud.FacturacionEmail ?? solicitud.Cliente.Email)?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
        {
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "Solicitud", solicitud.Id.ToString(), "SOLICITUD_ENVIADA_REVISION", "RECHAZADO",
                DespuesJson: "{\"motivo\":\"correo_ausente\"}"));
            throw new ConflictoCuentaPortalException("La solicitud debe incluir un correo de cliente para enviarse a revisión.");
        }

        var clienteNombre = contacto?.Nombre ?? solicitud.FacturacionRazonSocial ?? solicitud.Cliente.RazonSocial;
        ValidarDestinatarioRevision(email);
        var (cuenta, cuentaNueva) = await AsegurarCuentaAsync(
            email,
            clienteNombre,
            solicitud.ClienteId,
            "Solicitud",
            solicitud.Id,
            ct);
        var numeroRevision = (await db.RevisionesSolicitudCliente
            .Where(x => x.SolicitudId == solicitud.Id)
            .MaxAsync(x => (int?)x.NumeroRevision, ct) ?? 0) + 1;
        var revision = new RevisionSolicitudCliente(
            solicitud.Id,
            cuenta.Id,
            numeroRevision,
            reloj.GetUtcNow().UtcDateTime);
        solicitud.EnviarARevisionCliente();
        db.RevisionesSolicitudCliente.Add(revision);

        await EncolarCorreoRevisionAsync(solicitud, revision, cuenta, cuenta.ActivadaEn is null, email, clienteNombre,
            ClaveCorreoRevision(revision.Id), ct);
        auditoria.Registrar(new EventoAuditoriaNegocio(
            "Solicitud", solicitud.Id.ToString(), "SOLICITUD_ENVIADA_REVISION", "OK",
            DespuesJson: JsonSerializer.Serialize(new { solicitud.NumeroOrden, numeroRevision, cuentaNueva, revisionId = revision.Id })));
        return revision;
    }

    public async Task<EstadoCorreoRevision?> ObtenerEstadoCorreoRevisionAsync(Guid solicitudId, CancellationToken ct)
    {
        var revisionId = await db.RevisionesSolicitudCliente.AsNoTracking().Where(x => x.SolicitudId == solicitudId)
            .OrderByDescending(x => x.NumeroRevision).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
        if (revisionId is null) return null;
        var correo = await ConsultarCorreosRevision(revisionId.Value).AsNoTracking().FirstOrDefaultAsync(ct);
        return correo is null ? null : MapearCorreoRevision(correo);
    }

    public async Task<EstadoCorreoRevision> ReenviarRevisionSolicitudAsync(Guid solicitudId, CancellationToken ct)
    {
        // Serializa reenvíos de la misma solicitud antes de verificar si todavía hay un envío activo.
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var solicitud = await db.Solicitudes
            .FromSqlInterpolated($"SELECT solicitud.*, solicitud.xmin FROM assaylab.solicitud WHERE id = {solicitudId} FOR UPDATE")
            .SingleOrDefaultAsync(ct) ?? throw new KeyNotFoundException();
        var revision = await db.RevisionesSolicitudCliente.Include(x => x.CuentaPortal)
            .Where(x => x.SolicitudId == solicitudId).OrderByDescending(x => x.NumeroRevision).FirstOrDefaultAsync(ct);
        if (solicitud.Estado != EstadoSolicitud.PendienteRevisionCliente
            || revision?.Estado != EstadoRevisionSolicitudCliente.Pendiente)
            throw new ConflictoCuentaPortalException("Solo se puede reenviar una solicitud que espera respuesta del cliente.");

        var anterior = await ConsultarCorreosRevision(revision.Id).FirstOrDefaultAsync(ct);
        if (anterior?.Estado is EstadoCorreoSalida.Pendiente or EstadoCorreoSalida.Procesando or EstadoCorreoSalida.Reintento)
            return MapearCorreoRevision(anterior);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (anterior is not null && anterior.EnviadoEn > ahora.AddMinutes(-1))
            return MapearCorreoRevision(anterior);

        var usuario = await usuarios.FindByIdAsync(revision.CuentaPortal.UsuarioId.ToString());
        var email = usuario?.Email;
        if (usuario is null || string.IsNullOrWhiteSpace(email))
            throw new ConflictoCuentaPortalException("Verifica el correo de la cuenta vinculada a esta revisión.");
        ValidarDestinatarioRevision(email);
        var correo = await EncolarCorreoRevisionAsync(solicitud, revision, revision.CuentaPortal,
            revision.CuentaPortal.ActivadaEn is null, email, usuario.Nombre,
            $"{ClaveCorreoRevision(revision.Id)}:{Guid.CreateVersion7():N}", ct, reenviarActivacion: true);
        auditoria.Registrar(new EventoAuditoriaNegocio("Solicitud", solicitud.Id.ToString(),
            "SOLICITUD_REENVIO_SOLICITADO", "OK",
            DespuesJson: JsonSerializer.Serialize(new { revision.NumeroRevision, correoId = correo.Id })));
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return MapearCorreoRevision(correo);
    }

    private static string ClaveCorreoRevision(Guid id) => $"portal-solicitud-revision:{id:N}";

    private IOrderedQueryable<CorreoSalida> ConsultarCorreosRevision(Guid id)
    {
        var clave = ClaveCorreoRevision(id);
        return db.CorreosSalida.Where(x => x.ClaveIdempotencia == clave || x.ClaveIdempotencia.StartsWith(clave + ":"))
            .OrderByDescending(x => x.CreadoEn).ThenByDescending(x => x.Id);
    }

    private static EstadoCorreoRevision MapearCorreoRevision(CorreoSalida correo) =>
        correo.IdProveedor?.StartsWith("local-", StringComparison.Ordinal) == true
            ? new(correo.Destinatario, "ArchivoLocal", null)
            : new(correo.Destinatario, correo.Estado.ToString(), correo.EnviadoEn);

    private void ValidarDestinatarioRevision(string email)
    {
        if (string.Equals(configuracion["Correo:Proveedor"], "Smtp", StringComparison.OrdinalIgnoreCase)
            && !ProveedorCorreoSmtp.DestinatarioPermitido(
                configuracion.GetSection("Correo:Smtp:DestinatariosPermitidos").Get<string[]>() ?? [], email))
            throw new ConflictoCuentaPortalException("El correo del cliente no está habilitado para envíos SMTP en este entorno.");
    }

    private async Task<CorreoSalida> EncolarCorreoRevisionAsync(
        Solicitud solicitud, RevisionSolicitudCliente revision, CuentaPortal cuenta, bool enviarActivacion,
        string email, string clienteNombre, string clave, CancellationToken ct, bool reenviarActivacion = false)
    {
        var baseUrl = (configuracion["Portal:UrlBase"] ?? "http://127.0.0.1:460").TrimEnd('/');
        var horasVigencia = Math.Clamp(configuracion.GetValue("Portal:Activacion:HorasVigencia", 24), 1, 168);
        var variables = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["portalUrl"] = $"{baseUrl}/portal/procesos/{Uri.EscapeDataString(solicitud.NumeroOrden)}",
            ["manualUrl"] = $"{baseUrl}/api/v1/public/manual-cliente",
            ["clienteNombre"] = clienteNombre,
            ["numeroOrden"] = solicitud.NumeroOrden,
            ["version"] = revision.NumeroRevision.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["vigenciaHoras"] = horasVigencia.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
        await EncolarActivacionAsync(cuenta, enviarActivacion, email, variables, baseUrl, horasVigencia, ct, reenviarActivacion);
        return await bandejaCorreo.EncolarAsync(TipoPlantillaCorreo.RevisionSolicitud, email, variables, clave, ct);
    }

    public async Task<ResultadoReenvioCotizacion> ReenviarCotizacionAsync(
        Cotizacion cotizacion,
        string claveIdempotencia,
        CancellationToken ct)
    {
        if (cotizacion.Estado != EstadoCotizacion.Emitida)
            throw new ConflictoCuentaPortalException("Solo la cotización emitida vigente puede reenviarse.");
        var clienteId = await db.Solicitudes.Where(x => x.Id == cotizacion.SolicitudId).Select(x => x.ClienteId).SingleAsync(ct);
        var contacto = await ContactoVigenteCliente.ObtenerAsync(db, clienteId, ct);
        var email = (contacto?.Email ?? cotizacion.ClienteEmail)?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
            throw new ConflictoCuentaPortalException("La cotización no contiene un correo de cliente.");
        ArgumentException.ThrowIfNullOrWhiteSpace(claveIdempotencia);

        var baseUrl = (configuracion["Portal:UrlBase"] ?? "http://127.0.0.1:460").TrimEnd('/');
        var claveCorreo = $"reenvio:{cotizacion.Id:N}:{claveIdempotencia}";
        var existia = db.CorreosSalida.Local.Any(x => x.ClaveIdempotencia == claveCorreo)
            || await db.CorreosSalida.AnyAsync(x => x.ClaveIdempotencia == claveCorreo, ct);
        var correo = await bandejaCorreo.EncolarAsync(
            cotizacion.NumeroVersion == 1 ? TipoPlantillaCorreo.Cotizacion : TipoPlantillaCorreo.Recotizacion,
            email,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["portalUrl"] = $"{baseUrl}/portal/procesos/{Uri.EscapeDataString(cotizacion.NumeroOrden)}",
                ["manualUrl"] = $"{baseUrl}/api/v1/public/manual-cliente",
                ["clienteNombre"] = contacto?.Nombre ?? cotizacion.ClienteRazonSocial,
                ["numeroOrden"] = cotizacion.NumeroOrden,
                ["version"] = cotizacion.NumeroVersion.ToString(System.Globalization.CultureInfo.InvariantCulture),
            },
            claveCorreo,
            ct);
        if (!existia)
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "Cotizacion",
                cotizacion.Id.ToString(),
                "COTIZACION_REENVIO_SOLICITADO",
                "OK",
                DespuesJson: JsonSerializer.Serialize(new { cotizacion.NumeroOrden, cotizacion.NumeroVersion, correoId = correo.Id })));
        return new ResultadoReenvioCotizacion(correo, !existia);
    }

    public async Task<ResultadoActivacionPortal> ActivarAsync(string? token, string? nuevaClave, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(nuevaClave))
            return ResultadoActivacionPortal.TokenNoValido();

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var titular = await (from activacion in db.TokensActivacionPortal.AsNoTracking()
                             join cuentaActual in db.CuentasPortal.AsNoTracking() on activacion.CuentaPortalId equals cuentaActual.Id
                             where activacion.Hash == Hash(token)
                             select (Guid?)cuentaActual.UsuarioId).SingleOrDefaultAsync(ct);
        if (titular is { } usuarioId) await sesiones.BloquearUsuarioAsync(usuarioId, ct);
        var tokenPersistido = await db.TokensActivacionPortal
            .FromSqlInterpolated($"SELECT * FROM assaylab.token_activacion_portal WHERE hash = {Hash(token)} FOR UPDATE")
            .SingleOrDefaultAsync(ct);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (tokenPersistido is null || !tokenPersistido.EstaActivo(ahora))
        {
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "CuentaPortal", "desconocida", "CUENTA_PORTAL_ACTIVADA", "RECHAZADO",
                DespuesJson: "{\"motivo\":\"token_invalido\"}"));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return ResultadoActivacionPortal.TokenNoValido();
        }

        var cuenta = await db.CuentasPortal.SingleAsync(x => x.Id == tokenPersistido.CuentaPortalId, ct);
        var usuario = await usuarios.FindByIdAsync(cuenta.UsuarioId.ToString());
        if (usuario is null || cuenta.ActivadaEn is not null)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "CuentaPortal", cuenta.Id.ToString(), "CUENTA_PORTAL_ACTIVADA", "RECHAZADO",
                DespuesJson: "{\"motivo\":\"cuenta_invalida\"}"));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return ResultadoActivacionPortal.TokenNoValido();
        }

        var resultadoClave = await usuarios.AddPasswordAsync(usuario, nuevaClave);
        if (!resultadoClave.Succeeded)
        {
            auditoria.Registrar(new EventoAuditoriaNegocio(
                "CuentaPortal", cuenta.Id.ToString(), "CUENTA_PORTAL_ACTIVADA", "RECHAZADO",
                DespuesJson: "{\"motivo\":\"clave_no_valida\"}"));
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return ResultadoActivacionPortal.ClaveNoValida(resultadoClave.Errors.Select(x => x.Description));
        }

        usuario.EmailConfirmed = true;
        usuario.LockoutEnd = null;
        usuario.AccessFailedCount = 0;
        var actualizacion = await usuarios.UpdateAsync(usuario);
        if (!actualizacion.Succeeded)
            throw new InvalidOperationException("No fue posible activar la cuenta del portal.");

        tokenPersistido.Consumir(ahora);
        cuenta.Activar(ahora);
        await sesiones.RevocarUsuarioAsync(usuario.Id, ct);
        auditoria.Registrar(new EventoAuditoriaNegocio(
            "CuentaPortal", cuenta.Id.ToString(), "CUENTA_PORTAL_ACTIVADA", "OK"));
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return ResultadoActivacionPortal.Correcto();
    }

    public async Task<CuentaPortal?> ObtenerCuentaActivaAsync(Guid usuarioId, CancellationToken ct) =>
        await db.CuentasPortal.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UsuarioId == usuarioId && x.ActivadaEn != null, ct);

    private async Task<(CuentaPortal Cuenta, bool CuentaNueva)> AsegurarCuentaAsync(
        string email,
        string nombre,
        Guid clienteId,
        string entidad,
        Guid entidadId,
        CancellationToken ct)
    {
        // Primero se resuelve el vínculo estable. Un documento con correo antiguo nunca crea otra cuenta.
        var usuarioVinculado = await (from enlace in db.CuentasPortalClientes
                                      join cuentaEnlazada in db.CuentasPortal on enlace.CuentaPortalId equals cuentaEnlazada.Id
                                      where enlace.ClienteId == clienteId
                                      select (Guid?)cuentaEnlazada.UsuarioId).SingleOrDefaultAsync(ct);
        var usuario = usuarioVinculado is { } vinculado
            ? await usuarios.FindByIdAsync(vinculado.ToString()) : await usuarios.FindByEmailAsync(email);
        CuentaPortal cuenta;
        var cuentaNueva = false;
        if (usuario is null)
        {
            usuario = new UsuarioAssayLab
            {
                Id = Guid.CreateVersion7(),
                Nombre = nombre,
                Email = email,
                UserName = email,
                EmailConfirmed = false,
                RequiereCambioClave = false,
                LockoutEnabled = true,
                LockoutEnd = DateTimeOffset.MaxValue,
            };
            var creacion = await usuarios.CreateAsync(usuario);
            if (!creacion.Succeeded)
                throw new ConflictoCuentaPortalException("No fue posible crear la cuenta del portal para el correo indicado.");
            var asignacion = await usuarios.AddToRoleAsync(usuario, "CLIENTE");
            if (!asignacion.Succeeded)
                throw new InvalidOperationException("No fue posible asignar el acceso de cliente.");
            cuenta = new CuentaPortal(usuario.Id);
            db.CuentasPortal.Add(cuenta);
            cuentaNueva = true;
        }
        else
        {
            var roles = await usuarios.GetRolesAsync(usuario);
            if (!roles.Contains("CLIENTE", StringComparer.Ordinal)
                || roles.Any(x => !string.Equals(x, "CLIENTE", StringComparison.Ordinal)))
            {
                auditoria.Registrar(new EventoAuditoriaNegocio(
                    entidad, entidadId.ToString(), "CUENTA_PORTAL_PREPARADA", "RECHAZADO",
                    DespuesJson: "{\"motivo\":\"correo_usuario_interno\"}"));
                throw new ConflictoCuentaPortalException("El correo del cliente ya pertenece a un usuario interno y no puede usarse en el portal.");
            }
            var cuentaExistente = await db.CuentasPortal.SingleOrDefaultAsync(x => x.UsuarioId == usuario.Id, ct);
            if (cuentaExistente is null)
            {
                if (!usuario.EmailConfirmed || !await usuarios.HasPasswordAsync(usuario))
                    throw new ConflictoCuentaPortalException("El correo corresponde a una cuenta de cliente incompleta; requiere revisión administrativa.");
                cuenta = new CuentaPortal(usuario.Id);
                cuenta.Activar(reloj.GetUtcNow().UtcDateTime);
                db.CuentasPortal.Add(cuenta);
            }
            else cuenta = cuentaExistente;
        }

        var enlaceExistente = await db.CuentasPortalClientes.SingleOrDefaultAsync(x => x.ClienteId == clienteId, ct);
        if (enlaceExistente is not null && enlaceExistente.CuentaPortalId != cuenta.Id)
            throw new ConflictoCuentaPortalException("El cliente ya está vinculado a otra cuenta del portal.");
        if (enlaceExistente is null)
            db.CuentasPortalClientes.Add(new CuentaPortalCliente(cuenta.Id, clienteId));
        return (cuenta, cuentaNueva);
    }

    public async Task<ResultadoReenvioAcceso> ReenviarAccesoAsync(string numeroOrden, string clave, CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var solicitud = await db.Solicitudes
            .FromSqlInterpolated($"SELECT solicitud.*, solicitud.xmin FROM assaylab.solicitud WHERE numero_orden = {numeroOrden} FOR UPDATE")
            .SingleOrDefaultAsync(ct) ?? throw new KeyNotFoundException();
        var cuenta = await (from enlace in db.CuentasPortalClientes
                            join portal in db.CuentasPortal on enlace.CuentaPortalId equals portal.Id
                            where enlace.ClienteId == solicitud.ClienteId
                            select portal).SingleOrDefaultAsync(ct)
            ?? throw new ConflictoCuentaPortalException("El cliente aún no tiene una invitación. Envía primero su solicitud o cotización.");
        if (cuenta.ActivadaEn is not null)
            return new ResultadoReenvioAcceso(null, true);
        var usuario = await usuarios.FindByIdAsync(cuenta.UsuarioId.ToString())
            ?? throw new ConflictoCuentaPortalException("No se encontró la cuenta vinculada al cliente.");
        var email = usuario.Email ?? throw new ConflictoCuentaPortalException("La cuenta no tiene un correo válido.");
        ValidarDestinatarioRevision(email);
        var claveCorreo = $"portal-reenvio-acceso:{cuenta.Id:N}:{clave}";
        var anterior = await db.CorreosSalida.SingleOrDefaultAsync(x => x.ClaveIdempotencia == claveCorreo, ct);
        if (anterior is not null) return new ResultadoReenvioAcceso(anterior.Id, false);
        var baseUrl = (configuracion["Portal:UrlBase"] ?? "http://127.0.0.1:460").TrimEnd('/');
        var horas = Math.Clamp(configuracion.GetValue("Portal:Activacion:HorasVigencia", 24), 1, 168);
        var variables = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["portalUrl"] = $"{baseUrl}/portal/procesos/{Uri.EscapeDataString(numeroOrden)}",
            ["manualUrl"] = $"{baseUrl}/api/v1/public/manual-cliente",
            ["clienteNombre"] = usuario.Nombre,
            ["numeroOrden"] = numeroOrden,
            ["vigenciaHoras"] = horas.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
        var correo = await EncolarActivacionAsync(cuenta, true, email, variables, baseUrl, horas, ct,
            reenviar: true, claveCorreo: claveCorreo);
        if (correo is null) return new ResultadoReenvioAcceso(null, true);
        auditoria.Registrar(new EventoAuditoriaNegocio("CuentaPortal", cuenta.Id.ToString(),
            "CUENTA_PORTAL_ACTIVACION_REENVIADA", "OK",
            DespuesJson: JsonSerializer.Serialize(new { solicitudId = solicitud.Id, numeroOrden, correoId = correo!.Id })));
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return new ResultadoReenvioAcceso(correo!.Id, false);
    }

    private async Task<CorreoSalida?> EncolarActivacionAsync(
        CuentaPortal cuenta,
        bool enviarActivacion,
        string email,
        IReadOnlyDictionary<string, string> variables,
        string baseUrl,
        int horasVigencia,
        CancellationToken ct,
        bool reenviar = false,
        string? claveCorreo = null)
    {
        if (!enviarActivacion || cuenta.ActivadaEn is not null) return null;
        var titular = await sesiones.BloquearUsuarioAsync(cuenta.UsuarioId, ct);
        if (titular is null || !string.Equals(titular.Email, email, StringComparison.OrdinalIgnoreCase))
            throw new ConflictoCuentaPortalException("El correo de la cuenta cambió. Vuelve a solicitar el envío con sus datos vigentes.");
        if (await db.CuentasPortal.AsNoTracking().AnyAsync(x => x.Id == cuenta.Id && x.ActivadaEn != null, ct))
            return null;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (!reenviar && await db.TokensActivacionPortal.AnyAsync(
                x => x.CuentaPortalId == cuenta.Id && x.ConsumidoEn == null && x.ExpiraEn > ahora, ct))
            return null;
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var tokenPersistido = new TokenActivacionPortal(cuenta.Id, Hash(token), ahora.AddHours(horasVigencia));
        db.TokensActivacionPortal.Add(tokenPersistido);
        var variablesActivacion = new Dictionary<string, string>(variables, StringComparer.Ordinal)
        {
            ["enlace"] = $"{baseUrl}/activar-cuenta?token={Uri.EscapeDataString(token)}&returnUrl={Uri.EscapeDataString($"/portal/procesos/{variables["numeroOrden"]}")}",
        };
        return await bandejaCorreo.EncolarAsync(
            TipoPlantillaCorreo.Activacion,
            email,
            variablesActivacion,
            claveCorreo ?? $"portal-activacion:{tokenPersistido.Id:N}",
            ct);
    }

    private static string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
