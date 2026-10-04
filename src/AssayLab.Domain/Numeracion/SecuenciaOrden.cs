namespace AssayLab.Domain.Numeracion;

public sealed class SecuenciaOrden
{
    private SecuenciaOrden() { }
    public SecuenciaOrden(int anio) { Anio = anio; UltimaSecuencia = 0; }
    public int Anio { get; private set; }
    public int UltimaSecuencia { get; private set; }
    public int Siguiente() => ++UltimaSecuencia;
}
