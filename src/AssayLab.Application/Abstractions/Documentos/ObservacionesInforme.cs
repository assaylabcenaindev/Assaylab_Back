namespace AssayLab.Application.Abstractions.Documentos;

public static class ObservacionesInforme
{
    /// <summary>La procedencia administrativa de una carga no es una observación analítica pública.</summary>
    public static string? ParaDocumento(string? observacion)
    {
        var texto = observacion?.TrimStart();
        return texto?.StartsWith("Carga operativa histórica ", StringComparison.OrdinalIgnoreCase) == true
            || texto?.StartsWith("Carga operativa historica ", StringComparison.OrdinalIgnoreCase) == true
            ? null : observacion;
    }
}
