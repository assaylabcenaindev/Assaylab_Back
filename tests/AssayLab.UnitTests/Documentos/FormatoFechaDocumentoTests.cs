using AssayLab.Domain.Documentos;

namespace AssayLab.UnitTests.Documentos;

public sealed class FormatoFechaDocumentoTests
{
    [Theory]
    [InlineData("2026-09-23", "23-09-2026")]
    [InlineData("23/09/2026", "23-09-2026")]
    [InlineData("2026-09", "09-2026")]
    [InlineData("09/2026", "09-2026")]
    [InlineData("09-2026", "09-2026")]
    [InlineData("2026-09-23T13:05", "23-09-2026 / 01:05 pm")]
    [InlineData("2026-09-23T00:00:00", "23-09-2026 / 12:00 am")]
    [InlineData("2026-09-23T12:00:00.000Z", "23-09-2026 / 12:00 pm")]
    [InlineData("2026-09-23T23:59:00+00:00", "23-09-2026 / 11:59 pm")]
    [InlineData("23-09-2026 13:05", "23-09-2026 / 01:05 pm")]
    [InlineData("23-09-2026 / 01:05 pm", "23-09-2026 / 01:05 pm")]
    [InlineData("2026-09-23 — 2026-10-02", "23-09-2026 — 02-10-2026")]
    [InlineData("Desde 2026-09", "Desde 09-2026")]
    [InlineData("Hasta 2026-09-23", "Hasta 23-09-2026")]
    [InlineData("No consta", "No consta")]
    [InlineData("", "")]
    [InlineData(null, null)]
    public void FormateaSinModificarLaPrecisionNiInventarDatos(string? entrada, string? esperado)
    {
        Assert.Equal(esperado, FormatoFechaDocumento.Formatear(entrada));
    }
}
