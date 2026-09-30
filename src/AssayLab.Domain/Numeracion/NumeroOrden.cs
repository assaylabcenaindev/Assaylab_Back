namespace AssayLab.Domain.Numeracion;

/// <summary>
/// Identificador legible de un proceso AssayLab con formato AAAA-NNNNN.
/// </summary>
public readonly record struct NumeroOrden
{
    public const int SecuenciaMinima = 1;
    public const int SecuenciaMaxima = 99_999;

    private NumeroOrden(int anio, int secuencia)
    {
        Anio = anio;
        Secuencia = secuencia;
    }

    public int Anio { get; }

    public int Secuencia { get; }

    public static NumeroOrden Crear(int anio, int secuencia)
    {
        if (anio is < 1 or > 9999)
        {
            throw new ArgumentOutOfRangeException(
                nameof(anio),
                anio,
                "El año debe tener entre 1 y 4 dígitos.");
        }

        if (secuencia is < SecuenciaMinima or > SecuenciaMaxima)
        {
            throw new ArgumentOutOfRangeException(
                nameof(secuencia),
                secuencia,
                $"La secuencia debe estar entre {SecuenciaMinima} y {SecuenciaMaxima}.");
        }

        return new NumeroOrden(anio, secuencia);
    }

    public override string ToString() => $"{Anio:0000}-{Secuencia:00000}";
}
