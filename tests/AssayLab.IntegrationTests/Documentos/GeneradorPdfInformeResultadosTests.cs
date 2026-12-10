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
          "contactoPie": "Av. Real Audiencia N66-97 y De Los Eucaliptos, Piso 3 • Teléfonos: 248 3333 / 350 0276/ 346 5302 Cel: 0997101449 e-mail: assaylabcenain@gmail.com •Pagina Web: www.assaylabcenain.com.ec Quito - Ecuador",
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
            "4474-00-FQ1",
            new DateOnly(2026, 3, 4),
            "Cliente de prueba",
            "Dirección de prueba",
            "Azúcar y derivados",
            "Panela molida CANAPÉ",
            "020612",
            "06-02-2026",
            "06-02-2027",
            "09-02-2026",
            "Envase íntegro",
            "4 unidades de 100 g c/u",
            "4 unidades de 100 g c/u",
            "Funda plástica",
            [
                new InformeResultadoFila("Panela molida CANAPÉ", "Humedad", "g/100 g", "1.87", "NTE INEN 265", "Según especificación", "ENSAYOS FÍSICO-QUÍMICOS",
                    "Carga operativa histórica 4474-00-FQ1. Procedencia administrativa de prueba."),
                new InformeResultadoFila("Panela molida CANAPÉ", "Grasa total", "g/100 g", "0.10", "NTE INEN 523", "Según especificación", "ENSAYOS FÍSICO-QUÍMICOS",
                    "Observación analítica real de prueba."),
                new InformeResultadoFila("Panela molida CANAPÉ", "Cenizas", "g/100 g", "1.08", "NTE INEN 520", "Según especificación", "ENSAYOS FÍSICO-QUÍMICOS"),
                new InformeResultadoFila("Panela molida CANAPÉ", "Proteína", "g/100 g", "0.67", "NTE INEN 519", "Según especificación", "ENSAYOS FÍSICO-QUÍMICOS"),
                new InformeResultadoFila("Panela molida CANAPÉ", "Fibra", "g/100 g", "0", "NTE INEN 522", "Según especificación", "ENSAYOS FÍSICO-QUÍMICOS"),
                new InformeResultadoFila("Panela molida CANAPÉ", "Carbohidratos totales", "g/100 g", "96.28", "Cálculo por diferencia", "Según especificación", "ENSAYOS FÍSICO-QUÍMICOS"),
                new InformeResultadoFila("Panela molida CANAPÉ", "Sodio", "mg/100 g", "< 20", "NTE INEN 163", "Según especificación", "ENSAYOS FÍSICO-QUÍMICOS"),
                new InformeResultadoFila("Panela molida CANAPÉ", "Azúcares totales", "g/100 g", "93.73", "AOAC", "Según especificación", "ENSAYOS FÍSICO-QUÍMICOS"),
                new InformeResultadoFila("Panela molida CANAPÉ", "Colesterol", "mg/100 g", "0", "NTE INEN 729", "Según especificación", "ENSAYOS FÍSICO-QUÍMICOS"),
                new InformeResultadoFila("Panela molida CANAPÉ", "Ácidos grasos saturados", "g/100 g", "0", "AOAC 996.06", "Según especificación", "ENSAYOS FÍSICO-QUÍMICOS"),
                new InformeResultadoFila("Panela molida CANAPÉ", "Arsénico", "mg/kg", "< 0.001", "AOAC 999.11", "Según especificación", "ENSAYOS FÍSICO-QUÍMICOS"),
                new InformeResultadoFila("Panela molida CANAPÉ", "Plomo", "mg/kg", "< 0.1", "AOAC 999.11", "Según especificación", "ENSAYOS FÍSICO-QUÍMICOS"),
            ],
            "Los análisis subcontratados se identifican conforme al alcance aplicable.",
            "La muestra cumple con los valores de referencia indicados.",
            "Dirección Técnica",
            "Responsable autorizado",
            FechaHoraTomaMuestra: "No consta",
            LugarTomaMuestra: "No consta",
            ResponsableToma: "N/A",
            MuestraTomadaPor: "Cliente",
            PeriodoEnsayo: "09-02-2026 — 04-03-2026",
            TemperaturaRecepcion: "Ambiente",
            Organolepticos:
            [
                new InformeDatoOrganoleptico("Color", "Característico"),
                new InformeDatoOrganoleptico("Olor", "Característico"),
                new InformeDatoOrganoleptico("Sabor", "Característico"),
                new InformeDatoOrganoleptico("Textura", "Blanda"),
                new InformeDatoOrganoleptico("Aspecto", "Homogéneo"),
                new InformeDatoOrganoleptico("Estado", "Sólido"),
                new InformeDatoOrganoleptico("Apariencia", "Homogénea"),
            ],
            Equivalencias: "1 g/100 g = 1 % · 1 mg/100 g = 10 mg/kg = 10 ppm · 1 mg/kg = 1 ppm",
            NotaDescargo: "Los datos declarados por el cliente se conservan como información de origen.",
            Anexos: [new InformeAnexo(
                "Información nutricional",
                "Panela molida CANAPÉ · presentación 450 g",
                [
                    new InformeAnexoDato("Humedad", "1.87", "g/100 g"),
                    new InformeAnexoDato("Grasa total", "0.10", "g/100 g"),
                    new InformeAnexoDato("Proteína", "0.67", "g/100 g"),
                    new InformeAnexoDato("Carbohidratos totales", "96.28", "g/100 g"),
                    new InformeAnexoDato("Sodio", "< 20", "mg/100 g"),
                ],
                "Los valores corresponden a la muestra analizada."),
                new InformeAnexo(
                    "Información nutricional",
                    "Panela molida CANAPÉ\nPresentación 450 g",
                    [],
                    null,
                    new InformeAnexoNutricional(
                        "5 g", "90", "Calorías", "84", "20", "Calorías", "0", "0",
                        [
                            new InformeAnexoNutricionalFila("Grasa Total", "0", "g", "0"),
                            new InformeAnexoNutricionalFila("Ácidos Grasos Saturados", "0", "g", "0"),
                            new InformeAnexoNutricionalFila("Colesterol", "0", "mg", "0"),
                            new InformeAnexoNutricionalFila("Sodio", "0", "mg", "0"),
                            new InformeAnexoNutricionalFila("Carbohidratos Totales", "5", "g", "2"),
                            new InformeAnexoNutricionalFila("Fibra", "0", "g", "0"),
                            new InformeAnexoNutricionalFila("Azucares", "5", "g", "0"),
                            new InformeAnexoNutricionalFila("Proteina", "0", "g", "0"),
                            new InformeAnexoNutricionalFila("Vitamina C", "15", "mg", "20"),
                        ],
                        "Los porcentajes de los valores diarios están basados en una dieta de 8380kJ (2.000 calorías). Sus valores diarios pueden ser más altos o más bajos dependiendo de sus necesidades calóricas."))],
            TituloComplementario: "Certificado de control de calidad");
        var generador = new GeneradorPdfInformeResultadosQuest();

        using var qrDatos = QRCodeGenerator.GenerateQrCode("https://example.test/portal/procesos/AL-2026-00001", QRCodeGenerator.ECCLevel.Q);
        var qr = new PngByteQRCode(qrDatos).GetGraphic(6);
        var final = generador.Generar(datos, plantilla, new OpcionesPdfInformeResultados(
            VistaPrevia: false,
            FirmaImagen: qr,
            SelloImagen: qr,
            QrImagen: qr,
            CodigoVerificacion: "abcdef123456"));
        var sinCredenciales = generador.Generar(datos, plantilla, new OpcionesPdfInformeResultados(
            VistaPrevia: false, QrImagen: qr, CodigoVerificacion: "abcdef123456", MostrarLogo: false));
        var vistaPrevia = generador.Generar(datos, plantilla, new OpcionesPdfInformeResultados(VistaPrevia: true));
        var formatoConCredenciales = generador.Generar(datos, plantilla, new OpcionesPdfInformeResultados(
            VistaPrevia: true, FirmaImagen: qr, SelloImagen: qr, QrImagen: qr, PrevisualizacionFinal: true));
        var formatoSinCredenciales = generador.Generar(datos, plantilla, new OpcionesPdfInformeResultados(
            VistaPrevia: true, QrImagen: qr, MostrarLogo: false, PrevisualizacionFinal: true));
        var sinOrganolepticos = generador.Generar(datos with { Organolepticos = [] }, plantilla,
            new OpcionesPdfInformeResultados(VistaPrevia: false, QrImagen: qr, CodigoVerificacion: "abcdef123456"));

        Assert.True(final.Length > 1_000);
        Assert.True(vistaPrevia.Length > 1_000);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(final, 0, 4));
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(vistaPrevia, 0, 4));
        Assert.NotEqual(final, vistaPrevia);
        Assert.NotEqual(final, sinCredenciales);
        Assert.NotEqual(sinCredenciales, vistaPrevia);
        Assert.NotEqual(formatoSinCredenciales, formatoConCredenciales);
        Assert.True(sinOrganolepticos.Length > 1_000);

        var directorioSalida = Environment.GetEnvironmentVariable("ASSAYLAB_PDF_QA_DIR");
        if (!string.IsNullOrWhiteSpace(directorioSalida))
        {
            Directory.CreateDirectory(directorioSalida);
            File.WriteAllBytes(Path.Combine(directorioSalida, "informe-final.pdf"), final);
            File.WriteAllBytes(Path.Combine(directorioSalida, "informe-final-sin-credenciales.pdf"), sinCredenciales);
            File.WriteAllBytes(Path.Combine(directorioSalida, "informe-vista-previa.pdf"), vistaPrevia);
            File.WriteAllBytes(Path.Combine(directorioSalida, "formato-vista-previa-con-credenciales.pdf"), formatoConCredenciales);
            File.WriteAllBytes(Path.Combine(directorioSalida, "formato-vista-previa-sin-credenciales.pdf"), formatoSinCredenciales);
            File.WriteAllBytes(Path.Combine(directorioSalida, "informe-final-sin-datos-organolepticos.pdf"), sinOrganolepticos);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(40)]
    public void Compone_resultados_y_cierre_continuos_con_textos_y_firmas(int cantidad)
    {
        var plantilla = new PlantillaDocumento(
            TipoPlantillaDocumento.InformeResultados, 1, "PROTOTIPO — NO VÁLIDO PARA EMISIÓN", Configuracion, activa: true);
        var observacionLarga = string.Join(' ', Enumerable.Repeat("Observación analítica de prueba.", 30));
        var resultados = Enumerable.Range(1, cantidad).Select(n => new InformeResultadoFila(
            "Muestra sintética", $"Parámetro sintético {n:D2}", "mg/kg", n.ToString(),
            "Método sintético con una descripción completa que ocupa varias líneas.",
            "Referencia sintética", Grupo: cantidad > 2 ? n <= 20 ? "GRUPO SINTÉTICO A" : "GRUPO SINTÉTICO B" : null,
            Observacion: cantidad > 2 && n == cantidad ? observacionLarga : null)).ToArray();
        var notas = cantidad <= 2 ? "Nota breve de prueba." : string.Join(' ', Enumerable.Repeat("Nota analítica de prueba.", 70));
        var datos = new InformeResultadosDatos(
            "SINTETICO-PAGINACION", new DateOnly(2026, 11, 30), "Cliente sintético", null, "Muestra sintética",
            null, null, null, null, null, null, null, null, null, resultados, notas, "Comentario de prueba.",
            "Responsable sintético", "Cargo sintético",
            Organolepticos: cantidad == 2
                ? [new("Color", "Característico"), new("Olor", "Característico"), new("Estado", "Líquido")]
                : null,
            Equivalencias: "g: gramos.",
            NotaDescargo: "Los campos declarados por el cliente se conservan como información de origen; no constituyen una medición.");
        using var qrDatos = QRCodeGenerator.GenerateQrCode("https://example.test/sintetico", QRCodeGenerator.ECCLevel.Q);
        var imagen = new PngByteQRCode(qrDatos).GetGraphic(4);
        var pdf = new GeneradorPdfInformeResultadosQuest().Generar(datos, plantilla, new OpcionesPdfInformeResultados(
            VistaPrevia: true, FirmaImagen: imagen, SelloImagen: imagen, QrImagen: imagen, PrevisualizacionFinal: true));

        Assert.True(pdf.Length > 1_000);
        var directorioSalida = Environment.GetEnvironmentVariable("ASSAYLAB_PDF_QA_DIR");
        if (!string.IsNullOrWhiteSpace(directorioSalida))
        {
            Directory.CreateDirectory(directorioSalida);
            File.WriteAllBytes(Path.Combine(directorioSalida, $"paginacion-{cantidad}-resultados.pdf"), pdf);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Compone_tres_anexos_separados_con_firma_solo_al_final_de_cada_uno(bool conCredenciales)
    {
        var plantilla = new PlantillaDocumento(TipoPlantillaDocumento.InformeResultados, 1,
            "PROTOTIPO — NO VÁLIDO PARA EMISIÓN", Configuracion, activa: true);
        var filasLargas = Enumerable.Range(1, 80).Select(n =>
            new InformeAnexoDato(n == 80 ? "FIN-ANEXO-2" : $"ANEXO-2-FILA-{n:D2}", "Valor sintético", "mg")).ToArray();
        var datos = new InformeResultadosDatos(
            "SINTETICO-ANEXOS", new DateOnly(2026, 11, 30), "Cliente sintético", null, "Muestra sintética",
            null, null, null, null, null, null, null, null, null,
            [new InformeResultadoFila("Muestra sintética", "pH", "-", "7", "Método sintético", "Referencia sintética")],
            null, null, "Responsable sintético", "Cargo sintético",
            Anexos:
            [
                new("Anexo sintético primero", null, [new("FIN-ANEXO-1", "Valor sintético", "mg")]),
                new("Anexo sintético extenso", null, filasLargas),
                new("Anexo sintético tercero", null, [new("FIN-ANEXO-3", "Valor sintético", "mg")]),
            ]);
        using var qrDatos = QRCodeGenerator.GenerateQrCode("https://example.test/anexos-sinteticos", QRCodeGenerator.ECCLevel.Q);
        var imagen = new PngByteQRCode(qrDatos).GetGraphic(4);
        var pdf = new GeneradorPdfInformeResultadosQuest().Generar(datos, plantilla, new OpcionesPdfInformeResultados(
            VistaPrevia: true, FirmaImagen: conCredenciales ? imagen : null, SelloImagen: conCredenciales ? imagen : null,
            QrImagen: imagen, MostrarLogo: conCredenciales, PrevisualizacionFinal: true));
        Assert.True(pdf.Length > 1_000);
        var directorioSalida = Environment.GetEnvironmentVariable("ASSAYLAB_PDF_QA_DIR");
        if (!string.IsNullOrWhiteSpace(directorioSalida))
        {
            Directory.CreateDirectory(directorioSalida);
            File.WriteAllBytes(Path.Combine(directorioSalida,
                $"anexos-multiples-{(conCredenciales ? "con" : "sin")}-credenciales.pdf"), pdf);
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
