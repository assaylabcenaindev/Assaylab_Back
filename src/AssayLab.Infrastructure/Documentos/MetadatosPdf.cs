using QuestPDF.Infrastructure;

namespace AssayLab.Infrastructure.Documentos;

// Las fechas técnicas proceden del documento, nunca del instante de descarga.
internal static class MetadatosPdf
{
    public static DocumentMetadata Crear(DateTime fecha) => new()
    {
        CreationDate = DateTime.SpecifyKind(fecha, DateTimeKind.Utc),
        ModifiedDate = DateTime.SpecifyKind(fecha, DateTimeKind.Utc)
    };
}
