using System.Text.Json;
using AssayLab.Infrastructure.Correo;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Correo;

public sealed record AdjuntoCorreoProtegido(
    string Nombre,
    string TipoContenido,
    string RutaRelativa,
    string Sha256,
    long TamanoBytes);

public sealed record ContenidoCorreoProtegido(
    string Asunto,
    string CuerpoTexto,
    IReadOnlyList<AdjuntoCorreoProtegido>? Adjuntos = null,
    string? CuerpoHtml = null);

public sealed class ServicioBandejaCorreo(
    AssayLabDbContext db,
    IDataProtectionProvider proteccion,
    TimeProvider reloj,
    IConfiguration configuracion)
{
    private readonly IDataProtector protector = proteccion.CreateProtector("AssayLab.CorreoSalida.v1");

    public Task<CorreoSalida> EncolarRecuperacionAsync(
        string destinatario,
        string nombreUsuario,
        string token,
        Guid tokenRecuperacionId,
        CancellationToken ct)
    {
        var baseUrl = configuracion["Identidad:Recuperacion:BaseUrl"]
            ?? "http://127.0.0.1:460/restablecer-clave";
        return EncolarAsync(
            TipoPlantillaCorreo.RecuperacionClave,
            destinatario,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["enlace"] = $"{baseUrl}?token={Uri.EscapeDataString(token)}",
                ["nombreUsuario"] = nombreUsuario,
            },
            $"recuperacion:{tokenRecuperacionId:N}",
            ct);
    }

    public Task<CorreoSalida> EncolarConfiguracionUsuarioAsync(
        string destinatario,
        string nombreUsuario,
        string token,
        Guid tokenRecuperacionId,
        CancellationToken ct)
    {
        var baseUrl = configuracion["Identidad:Recuperacion:BaseUrl"]
            ?? "http://127.0.0.1:460/restablecer-clave";
        return EncolarAsync(
            TipoPlantillaCorreo.ConfiguracionUsuario,
            destinatario,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["enlace"] = $"{baseUrl}?token={Uri.EscapeDataString(token)}",
                ["nombreUsuario"] = nombreUsuario,
            },
            $"configuracion-usuario:{tokenRecuperacionId:N}",
            ct);
    }

    public async Task<CorreoSalida> EncolarAsync(
        TipoPlantillaCorreo tipo,
        string destinatario,
        IReadOnlyDictionary<string, string> variables,
        string claveIdempotencia,
        CancellationToken ct,
        IReadOnlyList<AdjuntoCorreoProtegido>? adjuntos = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinatario);
        ArgumentException.ThrowIfNullOrWhiteSpace(claveIdempotencia);
        var existente = db.CorreosSalida.Local.FirstOrDefault(x => x.ClaveIdempotencia == claveIdempotencia)
            ?? await db.CorreosSalida
            .SingleOrDefaultAsync(x => x.ClaveIdempotencia == claveIdempotencia, ct);
        if (existente is not null) return existente;

        var plantilla = await db.PlantillasCorreo
            .SingleOrDefaultAsync(x => x.Tipo == tipo && x.Activa, ct)
            ?? throw new InvalidOperationException($"No existe una plantilla activa para {tipo}.");
        var asunto = Renderizar(plantilla.Asunto, variables);
        var cuerpoBase = Renderizar(plantilla.CuerpoTexto, variables);
        var cuerpo = PlantillasCorreoHtml.CrearTexto(plantilla.Tipo, variables, cuerpoBase);
        var cuerpoHtml = PlantillasCorreoHtml.Crear(plantilla.Tipo, variables);
        var contenido = protector.Protect(JsonSerializer.Serialize(
            new ContenidoCorreoProtegido(asunto, cuerpo, adjuntos, cuerpoHtml)));
        var correo = new CorreoSalida(
            plantilla.Id,
            destinatario,
            contenido,
            claveIdempotencia,
            reloj.GetUtcNow().UtcDateTime,
            configuracion.GetValue("Correo:Worker:MaximoIntentos", 3));
        db.CorreosSalida.Add(correo);
        return correo;
    }

    public ContenidoCorreoProtegido Desproteger(CorreoSalida correo)
        => JsonSerializer.Deserialize<ContenidoCorreoProtegido>(protector.Unprotect(correo.ContenidoProtegido))
            ?? throw new InvalidOperationException("El contenido protegido del correo no es válido.");

    private static string Renderizar(string plantilla, IReadOnlyDictionary<string, string> variables)
    {
        var resultado = plantilla;
        foreach (var variable in variables)
            resultado = resultado.Replace($"{{{{{variable.Key}}}}}", variable.Value, StringComparison.Ordinal);
        if (resultado.Contains("{{", StringComparison.Ordinal) || resultado.Contains("}}", StringComparison.Ordinal))
            throw new InvalidOperationException("La plantilla contiene variables sin resolver.");
        return resultado;
    }
}
