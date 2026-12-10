namespace AssayLab.Infrastructure.Documentos;

public static class RecursosPlantilla
{
    public static byte[] LogoPredeterminado()
    {
        var assembly = typeof(RecursosPlantilla).Assembly;
        using var stream = assembly.GetManifestResourceStream(assembly.GetManifestResourceNames()
            .Single(n => n.EndsWith(".assaylab-logo.png", StringComparison.Ordinal)))!;
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    public static byte[]? Imagen(string? base64)
    {
        if (string.IsNullOrWhiteSpace(base64)) return null;
        if (base64.Length > 2_700_000) throw new InvalidOperationException("Cada imagen debe pesar como máximo 2 MB.");
        byte[] bytes;
        try { bytes = Convert.FromBase64String(base64); }
        catch (FormatException) { throw new InvalidOperationException("La imagen no contiene Base64 válido."); }
        if (bytes.Length is 0 or > 2_000_000)
            throw new InvalidOperationException("Cada imagen debe pesar entre 1 byte y 2 MB.");
        var png = bytes.Length >= 24 && bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var jpeg = bytes.Length >= 4 && bytes[0] == 255 && bytes[1] == 216 && bytes[^2] == 255 && bytes[^1] == 217;
        if (!png && !jpeg) throw new InvalidOperationException("Solo se admiten imágenes PNG o JPEG.");
        if (png)
        {
            var ancho = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16, 4));
            var alto = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20, 4));
            if (ancho == 0 || alto == 0 || (ulong)ancho * alto > 20_000_000)
                throw new InvalidOperationException("La imagen excede 20 megapíxeles o no tiene dimensiones válidas.");
        }
        try
        {
            _ = QuestPDF.Infrastructure.Image.FromBinaryData(bytes);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            throw new InvalidOperationException("No se pudo decodificar la imagen PNG/JPEG.", ex);
        }
        return bytes;
    }
}
