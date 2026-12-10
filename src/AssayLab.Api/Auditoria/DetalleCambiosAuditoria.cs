using System.Text.Json;
using System.Text.Json.Nodes;

namespace AssayLab.Api.Auditoria;

public sealed record CambioCampoAuditoria(string Ruta, string Campo, string Tipo, bool AntesRegistrado,
    bool DespuesRegistrado, string? Antes, string? Despues);
public sealed record ComparacionAuditoria(string? AntesJson, string? DespuesJson,
    IReadOnlyCollection<CambioCampoAuditoria> Cambios, IReadOnlyCollection<string> Advertencias, string? Motivo);

/// <summary>Proyección de consulta: nunca modifica el registro original ni expone credenciales en el detalle técnico.</summary>
public static class DetalleCambiosAuditoria
{
    private static readonly string[] Sensibles =
    [
        "password", "contrasena", "contraseña", "secret", "apikey", "token", "clave", "securitystamp",
        "concurrencystamp", "firma", "sello", "imagen", "base64",
    ];
    private static readonly Dictionary<string, string> Nombres = new(StringComparer.OrdinalIgnoreCase)
    {
        ["nombre"] = "Nombre",
        ["email"] = "Correo",
        ["roles"] = "Roles asignados",
        ["permisos"] = "Permisos",
        ["activo"] = "Acceso habilitado",
        ["estado"] = "Estado",
        ["numeroOrden"] = "Número de orden",
        ["numeroInforme"] = "Número de informe",
        ["numeroVersion"] = "Versión",
        ["motivo"] = "Motivo",
        ["descripcion"] = "Descripción",
        ["muestra"] = "Muestra",
        ["cliente"] = "Cliente",
        ["lote"] = "Lote",
        ["datosSnapshotJson"] = "Datos documentales",
        ["organolepticos"] = "Características organolépticas",
        ["valor"] = "Valor",
        ["resultado"] = "Resultado",
        ["unidad"] = "Unidad",
        ["metodo"] = "Método",
        ["referencia"] = "Referencia",
        ["observacion"] = "Observación",
        ["comentarios"] = "Comentarios",
        ["fechaElaboracion"] = "Elaboración",
        ["fechaVencimiento"] = "Vencimiento",
        ["fechaRecepcion"] = "Recepción",
        ["temperaturaRecepcion"] = "Temperatura",
        ["datosDocumentales"] = "Fechas y datos documentales",
        ["datosDocumentalesJson"] = "Fechas y datos documentales",
        ["otrosOrganolepticosJson"] = "Otras características",
        ["resultados"] = "Resultados",
        ["anexos"] = "Anexos",
        ["precio"] = "Precio",
        ["cantidad"] = "Cantidad",
        ["total"] = "Total",
        ["notas"] = "Notas",
        ["proposito"] = "Responsabilidad",
        ["codigo"] = "Código",
        ["creadoEn"] = "Fecha de creación",
        ["actualizadoEn"] = "Última actualización",
        ["direccionCliente"] = "Dirección del cliente",
    };

    public static ComparacionAuditoria Construir(string? antes, string? despues, string accion)
    {
        var advertencias = new HashSet<string>(StringComparer.Ordinal);
        var a = Leer(antes, advertencias);
        var d = Leer(despues, advertencias);
        var valoresAntes = new Dictionary<string, (string Campo, string? Valor)>(StringComparer.Ordinal);
        var valoresDespues = new Dictionary<string, (string Campo, string? Valor)>(StringComparer.Ordinal);
        Aplanar(a, "", "", valoresAntes, 0);
        Aplanar(d, "", "", valoresDespues, 0);
        var cambios = new List<CambioCampoAuditoria>();
        foreach (var ruta in valoresAntes.Keys.Concat(valoresDespues.Keys).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            var tieneAntes = valoresAntes.TryGetValue(ruta, out var previo);
            var tieneDespues = valoresDespues.TryGetValue(ruta, out var posterior);
            if (tieneAntes && tieneDespues && previo.Valor == posterior.Valor) continue;
            var tipo = !tieneAntes ? accion == "CREACION" || accion.EndsWith("_CREADO", StringComparison.Ordinal)
                || accion.EndsWith("_CREADA", StringComparison.Ordinal) ? "registro" : "sin_anterior"
                : !tieneDespues ? accion == "ELIMINACION" ? "eliminacion" : "sin_posterior" : "modificacion";
            cambios.Add(new(ruta, tieneDespues ? posterior.Campo : previo.Campo, tipo, tieneAntes, tieneDespues,
                previo.Valor, posterior.Valor));
        }
        if (antes is null) advertencias.Add("Este evento no registró un estado anterior. No se reconstruye a partir de datos actuales.");
        if (despues is null) advertencias.Add("Este evento no registró un estado posterior.");
        if (cambios.Count == 0) advertencias.Add("No hay diferencias de campos disponibles; puede tratarse de una acción funcional sin modificación de datos.");
        var motivo = valoresDespues.Concat(valoresAntes)
            .FirstOrDefault(x => x.Key.Split('.').Last() is "motivo" or "razon" or "justificacion").Value.Valor;
        return new(a?.ToJsonString(), d?.ToJsonString(), cambios, advertencias.ToArray(), motivo);
    }

    public static string? Proteger(string? json) => Leer(json, [])?.ToJsonString();

    private static JsonNode? Leer(string? valor, HashSet<string> advertencias)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        try
        {
            return Limpiar(JsonNode.Parse(valor, documentOptions: new JsonDocumentOptions { MaxDepth = 48 }), advertencias, 0);
        }
        catch (JsonException)
        {
            advertencias.Add("El registro legado no tiene una estructura JSON válida; no se interpreta ni se expone como datos técnicos.");
            return JsonValue.Create("Registro legado sin estructura verificable.");
        }
    }

    private static JsonNode? Limpiar(JsonNode? nodo, HashSet<string> advertencias, int nivel)
    {
        if (nivel > 40) return JsonValue.Create("Estructura anidada; consultar el registro original mediante el procedimiento institucional.");
        if (nodo is JsonObject objeto)
        {
            var limpio = new JsonObject();
            foreach (var par in objeto)
            {
                var clave = new string(par.Key.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
                if (Sensibles.Any(x => clave.Contains(x, StringComparison.Ordinal)))
                {
                    advertencias.Add("Se omiten credenciales, tokens e imágenes protegidas, también en el detalle técnico y en la exportación.");
                    continue;
                }
                limpio[par.Key] = Limpiar(par.Value, advertencias, nivel + 1);
            }
            return limpio;
        }
        if (nodo is JsonArray array)
            return new JsonArray(array.Select(x => Limpiar(x, advertencias, nivel + 1)).ToArray());
        if (nodo is JsonValue valor && valor.TryGetValue<string>(out var texto)
            && (texto.TrimStart().StartsWith('{') || texto.TrimStart().StartsWith('[')))
        {
            var serializado = nodo!.GetValue<string>();
            try
            {
                return Limpiar(JsonNode.Parse(serializado, documentOptions: new JsonDocumentOptions { MaxDepth = 48 }), advertencias, nivel + 1);
            }
            catch (JsonException)
            {
                advertencias.Add("Se omitió contenido JSON anidado no verificable para evitar revelar datos protegidos.");
                return JsonValue.Create("Contenido anidado sin estructura verificable.");
            }
        }
        return nodo?.DeepClone();
    }

    private static void Aplanar(JsonNode? nodo, string ruta, string nombre,
        Dictionary<string, (string Campo, string? Valor)> salida, int nivel)
    {
        if (nodo is null)
        {
            if (ruta.Length > 0) salida[ruta] = (nombre, null);
            return;
        }
        if (nodo is JsonObject objeto && objeto.Count > 0 && nivel < 32)
        {
            foreach (var par in objeto)
            {
                var campo = Nombres.TryGetValue(par.Key, out var etiqueta) ? etiqueta : CatalogoAuditoria.Etiqueta(par.Key);
                Aplanar(par.Value, ruta.Length == 0 ? par.Key : ruta + "." + par.Key,
                    nombre.Length == 0 ? campo : nombre + " → " + campo, salida, nivel + 1);
            }
            return;
        }
        if (nodo is JsonArray array && array.Count > 0 && nivel < 32)
        {
            for (var i = 0; i < array.Count; i++)
                Aplanar(array[i], ruta + $"[{i}]", nombre + $" → {i + 1}", salida, nivel + 1);
            return;
        }
        var texto = nodo is JsonValue valor && valor.TryGetValue<string>(out var cadena) ? cadena : nodo.ToJsonString();
        salida[ruta.Length == 0 ? "registro" : ruta] = (nombre.Length == 0 ? "Información registrada" : nombre, texto);
    }
}
