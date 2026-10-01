namespace AssayLab.Domain.Common;

/// <summary>Metadatos comunes; el dominio no depende de EF Core.</summary>
public abstract class Entidad
{
    public Guid Id { get; private set; } = Guid.CreateVersion7();

    public DateTime CreadoEn { get; private set; }

    public DateTime ActualizadoEn { get; private set; }

    public uint Version { get; private set; }
}
