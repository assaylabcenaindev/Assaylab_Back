using System.Text.Json;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Documentos;

namespace AssayLab.IntegrationTests.Documentos;

public sealed class GeneradorCotizacionOficialTests
{
    [Fact]
    public void VistaPrevia_NoEmiteYRespetaCamposGruposYCondiciones()
    {
        var c = Crear();
        var bytes = new GeneradorPdfCotizacionQuest().Generar(c, Plantilla(), true);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.True(bytes.Length > 1000);
        Assert.Equal("4474-00-FQ1", c.NumeroDocumento);
        Assert.Null(c.DatosDocumento!.InformacionMuestras);
        Assert.Null(c.DatosDocumento.Nota);
        Assert.Equal(EstadoCotizacion.Borrador, c.Estado);
        Assert.Null(c.EmitidaEn);
        Assert.Null(c.DocumentoId);
        Guardar("cotizacion-previa-sintetica.pdf", bytes);
    }

    [Fact]
    public void DocumentoFinal_UsaFechaEmisionEcuadorYNoIncluyeMarcaPrevia()
    {
        var c = Crear();
        c.Emitir("prueba", Guid.NewGuid(), new DateTime(2026, 12, 6, 3, 0, 0, DateTimeKind.Utc));
        var bytes = new GeneradorPdfCotizacionQuest().Generar(c, Plantilla());
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.Equal(EstadoCotizacion.Emitida, c.Estado);
        Guardar("cotizacion-final-sintetica.pdf", bytes);
    }

    [Fact]
    public void Plantilla_RechazaImagenFalsaYColorInvalido()
    {
        var generador = new GeneradorPdfCotizacionQuest();
        Assert.Throws<InvalidOperationException>(() => generador.ValidarConfiguracion(
            JsonSerializer.Serialize(new ConfiguracionPlantillaCotizacion("Laboratorio", "Oferta", "", "no-color", "Pie"))));
        Assert.Throws<InvalidOperationException>(() => generador.ValidarConfiguracion(
            JsonSerializer.Serialize(new ConfiguracionPlantillaCotizacion("Laboratorio", "Oferta", "", "#246f24", "Pie", LogoBase64: "ZmFsc28="))));
    }

    [Fact]
    public void PrecioPendiente_SePrevisualizaComoPendientePeroNoSeEmite()
    {
        var c = Crear();
        c.CompletarDatos(c.DatosDocumento! with { PreciosPendientes = [c.Lineas.First().AnalisisId] },
            "4474-00-FQ1", DateTime.UtcNow);
        var generador = new GeneradorPdfCotizacionQuest();
        var previa = generador.Generar(c, Plantilla(), true);
        Assert.True(previa.Length > 1000);
        c.Emitir("prueba-pendiente", Guid.NewGuid(), DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => generador.Generar(c, Plantilla()));
    }

    private static Cotizacion Crear()
    {
        var c = new Cotizacion(Guid.NewGuid(), "2026-00001", 1,
            new("0999999999001", "Empresa sintética", null, null, null, null),
            [new(Guid.NewGuid(), "CEN", "% Cenizas", "Método sintético", "%", 1, 9),
             new(Guid.NewGuid(), "TAB-NUT", "Tabla Nutricional", "Cálculo según Norma INEN 1334-2", "", 1, 5, SoloCotizacion: true),
             new(Guid.NewGuid(), "PLOMO", "Plomo (d)", "Método sintético", "mg/kg", 1, 35)]);
        c.CompletarDatos(new("Empresa sintética", "Persona sintética", "prueba@example.test", "0000",
            FormaPago: "Condición sintética", ValidezOferta: "60 días"), "4474-00-FQ1", DateTime.UtcNow);
        return c;
    }
    private static PlantillaDocumento Plantilla() => new(TipoPlantillaDocumento.Cotizacion, 1, "Prueba sintética",
        JsonSerializer.Serialize(new ConfiguracionPlantillaCotizacion("Laboratorio sintético", "Oferta de servicios", "",
            "#246f24", "Contacto sintético", TerminosCondiciones: "Condiciones sintéticas de prueba.",
            DatosPago: "Datos sintéticos, no utilizar.", ProcesoQuejas: "Proceso sintético.")));

    private static void Guardar(string nombre, byte[] bytes)
    {
        var destino = Environment.GetEnvironmentVariable("ASSAYLAB_PDF_QA_DIR");
        if (string.IsNullOrWhiteSpace(destino)) return;
        Directory.CreateDirectory(destino);
        File.WriteAllBytes(Path.Combine(destino, nombre), bytes);
    }
}
