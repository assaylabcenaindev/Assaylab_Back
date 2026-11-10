using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;
using AssayLab.Infrastructure.Documentos;
using QRCoder;

namespace AssayLab.IntegrationTests.Documentos;

public sealed class GeneradorPdfInformeResultadosTests
{
    private const string Configuracion = """
        {
          "organizacion": "Laboratorio CENAIN AssayLab Cía. Ltda.",
          "titulo": "INFORME DE RESULTADOS",
          "subtitulo": "Laboratorio de ensayo",
          "colorPrimario": "#44ad33",
          "piePagina": "Quito, Ecuador",
          "responsable": "Dirección Técnica",
          "cargoResponsable": "Responsable autorizado",
          "descripcionLaboratorio": "Análisis Físico - Químico y Microbiológico de Alimentos, Aguas y Afines. Servicios Profesionales",
          "notaAcreditacion": "Los métodos acreditados se identifican según el alcance oficial vigente.",
          "codigoFormato": "MC-4.7-F01 REV. 01",
          "contactoPie": "Laboratorio CENAIN AssayLab Cía. Ltda. · Quito, Ecuador",
          "acreditacionCabecera": "Información de acreditación según alcance oficial vigente"
        }
        """;

    [Fact]
    public void Genera_pdf_final_y_vista_previa_desde_datos_reales()
    {
        var plantilla = new PlantillaDocumento(
            TipoPlantillaDocumento.InformeResultados,
            1,
            "Informe institucional",
            Configuracion,
            activa: true);
        var datos = new InformeResultadosDatos(
            "AL-2026-00001",
            new DateOnly(2026, 10, 23),
            "Cliente real",
            "Quito",
            "Muestra 1",
            "Harina",
            "L-001",
            "20-10-2026",
            "20-11-2026",
            "21-10-2026",
            "Temperatura ambiente",
            "250 g",
            "248 g",
            "Bolsa sellada",
            [new InformeResultadoFila("Muestra 1", "Sodio", "mg/100 g", "125.40", "NTE INEN 51", "Máximo 200", "ENSAYOS FÍSICO-QUÍMICOS")],
            "Muestra apta",
            "Sin observaciones",
            "Dirección Técnica",
            "Responsable autorizado",
            FechaHoraTomaMuestra: "20-10-2026 09:00",
            LugarTomaMuestra: "Área de recepción",
            PeriodoEnsayo: "21-10-2026 al 23-10-2026",
            TemperaturaRecepcion: "22 °C",
            Organolepticos: [new InformeDatoOrganoleptico("Color", "Blanco"), new InformeDatoOrganoleptico("Olor", "Característico")],
            Equivalencias: "1 g = 1000 mg",
            Anexos: [new InformeAnexo(
                "Información nutricional",
                "Valores por 100 g de producto",
                [
                    new InformeAnexoDato("Energía", "350", "kcal"),
                    new InformeAnexoDato("Sodio", "125.40", "mg"),
                ],
                "Los valores corresponden a la muestra analizada.")],
            TituloComplementario: "Certificado de control de calidad");
        var generador = new GeneradorPdfInformeResultadosQuest();

        using var qrDatos = QRCodeGenerator.GenerateQrCode("https://example.test/portal/procesos/AL-2026-00001", QRCodeGenerator.ECCLevel.Q);
        var qr = new PngByteQRCode(qrDatos).GetGraphic(6);
        var final = generador.Generar(datos, plantilla, new OpcionesPdfInformeResultados(
            VistaPrevia: false,
            FirmaImagen: qr,
            QrImagen: qr,
            CodigoVerificacion: "abcdef123456"));
        var vistaPrevia = generador.Generar(datos, plantilla, new OpcionesPdfInformeResultados(VistaPrevia: true));

        Assert.True(final.Length > 1_000);
        Assert.True(vistaPrevia.Length > 1_000);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(final, 0, 4));
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(vistaPrevia, 0, 4));
        Assert.NotEqual(final, vistaPrevia);

        var directorioSalida = Environment.GetEnvironmentVariable("ASSAYLAB_PDF_QA_DIR");
        if (!string.IsNullOrWhiteSpace(directorioSalida))
        {
            Directory.CreateDirectory(directorioSalida);
            File.WriteAllBytes(Path.Combine(directorioSalida, "informe-final.pdf"), final);
            File.WriteAllBytes(Path.Combine(directorioSalida, "informe-vista-previa.pdf"), vistaPrevia);
        }
    }

    [Fact]
    public void Rechaza_una_plantilla_de_otro_tipo()
    {
        var plantilla = new PlantillaDocumento(
            TipoPlantillaDocumento.Cotizacion,
            1,
            "Cotización",
            Configuracion,
            activa: true);
        var datos = new InformeResultadosDatos(
            "AL-1", DateOnly.FromDateTime(DateTime.UtcNow), "Cliente", null, "Muestra", null, null,
            null, null, null, null, null, null, null,
            [new InformeResultadoFila("Muestra", "pH", "-", "7.0", "Método", "Referencia")],
            null, null, "Responsable", "Cargo");

        Assert.Throws<InvalidOperationException>(() =>
            new GeneradorPdfInformeResultadosQuest().Generar(datos, plantilla, new OpcionesPdfInformeResultados(VistaPrevia: false)));
    }
}
