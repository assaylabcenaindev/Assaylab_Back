using System.Text.Json;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AssayLab.Infrastructure.Documentos;

public sealed record ConfiguracionPlantillaInformeResultados(
    string Organizacion,
    string Titulo,
    string Subtitulo,
    string ColorPrimario,
    string PiePagina,
    string Responsable,
    string CargoResponsable,
    string? DescripcionLaboratorio = null,
    string? TituloComplementario = null,
    string? NotaAcreditacion = null,
    string? CodigoFormato = null,
    string? ContactoPie = null,
    string? AcreditacionCabecera = null);

public sealed class GeneradorPdfInformeResultadosQuest : IGeneradorPdfInformeResultados
{
    private const string PieInstitucional =
        "Av. Real Audiencia N66-97 y De Los Eucaliptos, Piso 3 • Teléfonos: 248 3333 / 350 0276/ 346 5302 Cel: 0997101449 e-mail: assaylabcenain@gmail.com •Pagina Web: www.assaylabcenain.com.ec Quito - Ecuador";
    private const string AvisoMuestraAnalizada = "Los resultados se refieren únicamente a las muestras analizadas.";
    private const string SinDato = "No consta";
    private static readonly string[] ParametrosOrganolepticos =
        ["Color", "Olor", "Sabor", "Textura", "Aspecto", "Estado", "Apariencia"];
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly Lazy<bool> Fuentes = new(() =>
    {
        var ensamblado = typeof(GeneradorPdfInformeResultadosQuest).Assembly;
        foreach (var archivo in new[] { "NotoSerif-Regular.ttf", "NotoSerif-Bold.ttf" })
        {
            var nombre = ensamblado.GetManifestResourceNames().Single(x => x.EndsWith(archivo, StringComparison.Ordinal));
            using var flujo = ensamblado.GetManifestResourceStream(nombre)
                ?? throw new InvalidOperationException("La tipografía del informe no está disponible.");
            FontManager.RegisterFontFromStream(flujo);
        }
        return true;
    });
    private static readonly Lazy<byte[]> Logo = new(() =>
    {
        var ensamblado = typeof(GeneradorPdfInformeResultadosQuest).Assembly;
        var nombre = ensamblado.GetManifestResourceNames()
            .Single(x => x.EndsWith(".assaylab-logo.png", StringComparison.Ordinal));
        using var flujo = ensamblado.GetManifestResourceStream(nombre)
            ?? throw new InvalidOperationException("El logotipo institucional no está disponible.");
        using var memoria = new MemoryStream();
        flujo.CopyTo(memoria);
        return memoria.ToArray();
    });

    public GeneradorPdfInformeResultadosQuest()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = false;
        _ = Fuentes.Value;
    }

    public byte[] Generar(
        InformeResultadosDatos datos,
        PlantillaDocumento plantilla,
        OpcionesPdfInformeResultados opciones)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(plantilla);
        ArgumentNullException.ThrowIfNull(opciones);
        if (plantilla.Tipo != TipoPlantillaDocumento.InformeResultados)
            throw new InvalidOperationException("La plantilla no corresponde a un informe de resultados.");
        if (datos.Resultados.Count == 0)
            throw new InvalidOperationException("El informe no contiene resultados.");

        var config = ObtenerConfiguracion(plantilla.ConfiguracionJson);
        var documento = Document.Create(contenedor =>
        {
            var paginas = contenedor.Page(pagina =>
            {
                pagina.Size(PageSizes.A4);
                pagina.MarginHorizontal(31);
                pagina.MarginVertical(24);
                pagina.DefaultTextStyle(x => x.FontFamily("Noto Serif").FontSize(8).FontColor(Colors.Black));
                pagina.Header().Element(x => Cabecera(x, datos, config, opciones));
                pagina.Content().PaddingTop(8).Column(columna => Contenido(columna, datos, config, opciones));
                pagina.Footer().Element(x => Pie(x, config, opciones));
            });
            paginas = paginas.Page(pagina =>
            {
                pagina.Size(PageSizes.A4);
                pagina.MarginHorizontal(31);
                pagina.MarginVertical(24);
                pagina.DefaultTextStyle(x => x.FontFamily("Noto Serif").FontSize(8).FontColor(Colors.Black));
                pagina.Header().Element(x => Cabecera(x, datos, config, opciones));
                pagina.Content().PaddingTop(12).Element(x => Cierre(x, datos, opciones));
                pagina.Footer().Element(x => Pie(x, config, opciones));
            });
            var anexos = datos.Anexos ?? [];
            for (var indiceAnexo = 0; indiceAnexo < anexos.Count; indiceAnexo++)
            {
                var anexo = anexos[indiceAnexo];
                var numeroAnexo = indiceAnexo + 1;
                paginas = paginas.Page(pagina =>
                {
                    pagina.Size(PageSizes.A4);
                    pagina.MarginHorizontal(31);
                    pagina.MarginVertical(24);
                    pagina.DefaultTextStyle(x => x.FontFamily("Noto Serif").FontSize(8).FontColor(Colors.Black));
                    pagina.Content().Element(x => Anexo(x, anexo, numeroAnexo, datos, config, opciones));
                    pagina.Footer().Element(x => Pie(x, config, opciones));
                });
            }
        });
        return documento.GeneratePdf();
    }

    public void ValidarConfiguracion(string configuracionJson) => ObtenerConfiguracion(configuracionJson);

    private static void Cabecera(
        IContainer contenedor,
        InformeResultadosDatos datos,
        ConfiguracionPlantillaInformeResultados config,
        OpcionesPdfInformeResultados opciones)
    {
        contenedor.Column(columna =>
        {
            columna.Item().Row(fila =>
            {
                if (opciones.MostrarLogo)
                    fila.ConstantItem(125).Height(45).Image(Logo.Value).FitArea();
                fila.RelativeItem().PaddingHorizontal(8).AlignMiddle().AlignCenter()
                    .Text(config.DescripcionLaboratorio ?? "Análisis Físico - Químico y Microbiológico de Alimentos, Aguas y Afines. Servicios Profesionales")
                    .FontSize(8).FontColor(config.ColorPrimario);
                if (!string.IsNullOrWhiteSpace(config.AcreditacionCabecera))
                    fila.ConstantItem(120).AlignMiddle().AlignCenter().Text(config.AcreditacionCabecera)
                        .FontSize(6.2f).FontColor(config.ColorPrimario);
            });
            columna.Item().PaddingTop(3).LineHorizontal(0.9f).LineColor(config.ColorPrimario);
            columna.Item().PaddingTop(4).Text($"N° {datos.NumeroInforme}").Bold().FontSize(9);
            if (opciones.VistaPrevia)
                columna.Item().AlignRight().Text(opciones.PrevisualizacionFinal
                    ? "VISTA PREVIA INTERNA · SIN VALIDEZ"
                    : "BORRADOR PARA REVISIÓN · SIN FIRMA").Bold().FontSize(6.5f);
        });
    }

    private static void Contenido(
        ColumnDescriptor columna,
        InformeResultadosDatos datos,
        ConfiguracionPlantillaInformeResultados config,
        OpcionesPdfInformeResultados opciones)
    {
        columna.Spacing(6);
        columna.Item().AlignCenter().Column(titulos =>
        {
            titulos.Item().AlignCenter().Text(config.Titulo.ToUpperInvariant()).Bold().FontSize(12);
            var tituloComplementario = datos.TituloComplementario ?? config.TituloComplementario;
            if (!string.IsNullOrWhiteSpace(tituloComplementario))
                titulos.Item().AlignCenter().Text(tituloComplementario.ToUpperInvariant()).Bold().FontSize(10);
        });

        columna.Item().AlignCenter().Width(430).Table(tabla =>
        {
            tabla.ColumnsDefinition(columnas =>
            {
                columnas.ConstantColumn(190);
                columnas.RelativeColumn();
            });
            Dato(tabla, "FECHA DE EMISIÓN DEL INFORME:", datos.FechaEmision.ToString("dd-MM-yyyy"));
            Dato(tabla, "CLIENTE:", datos.Cliente);
            Dato(tabla, "DIRECCIÓN DEL CLIENTE:", datos.DireccionCliente);
            Dato(tabla, "MUESTRA:", datos.Muestra);
            Dato(tabla, "DESCRIPCIÓN:", datos.Descripcion);
            Dato(tabla, "LOTE/IDENTIFICACIÓN:", datos.Lote);
            Dato(tabla, "FECHA DE ELABORACIÓN:", datos.FechaElaboracion);
            Dato(tabla, "FECHA DE VENCIMIENTO:", datos.FechaVencimiento);
            Dato(tabla, "FECHA/HORA DE TOMA DE MUESTRA:", datos.FechaHoraTomaMuestra);
            Dato(tabla, "LUGAR DE TOMA DE MUESTRA:", datos.LugarTomaMuestra);
            Dato(tabla, "RESPONSABLE:", datos.ResponsableToma);
            Dato(tabla, "MUESTRA TOMADA POR:", datos.MuestraTomadaPor);
            Dato(tabla, "FECHA DE RECEPCIÓN:", datos.FechaRecepcion);
            Dato(tabla, "PERIODO DE REALIZACIÓN DE ENSAYO:", datos.PeriodoEnsayo);
            Titulo(tabla, "CONDICIONES AMBIENTALES DE RECEPCIÓN EN EL LABORATORIO");
            Dato(tabla, "TEMPERATURA:", datos.TemperaturaRecepcion);
            Dato(tabla, "CONTENIDO DECLARADO:", datos.ContenidoDeclarado);
            Dato(tabla, "CONTENIDO ENCONTRADO:", datos.ContenidoEncontrado);
            Dato(tabla, "TIPO DE ENVASE:", datos.TipoEnvase);
        });

        columna.Item().PaddingTop(6).PaddingBottom(2).AlignCenter().Text("INFORME").Bold().FontSize(14);
        var organolepticos = FilasOrganolepticas(datos.Organolepticos);
        if (organolepticos.Count > 0)
        {
            columna.Item().AlignCenter().Width(300).Table(tabla =>
            {
                tabla.ColumnsDefinition(columnas => { columnas.RelativeColumn(); columnas.RelativeColumn(); });
                tabla.Cell().ColumnSpan(2).Element(CeldaEncabezado).Text("CARACTERÍSTICAS ORGANOLÉPTICAS").Bold().FontSize(8);
                tabla.Cell().Element(CeldaEncabezado).Text("PARÁMETROS").Bold().FontSize(8);
                tabla.Cell().Element(CeldaEncabezado).Text("RESULTADO").Bold().FontSize(8);
                foreach (var dato in organolepticos)
                {
                    tabla.Cell().Element(Celda).AlignCenter().Text(dato.Parametro).FontSize(8);
                    tabla.Cell().Element(Celda).AlignCenter().Text(dato.Resultado).FontSize(8);
                }
            });
        }

        if (!string.IsNullOrWhiteSpace(config.NotaAcreditacion))
            columna.Item().AlignCenter().Text(config.NotaAcreditacion).Italic().Bold().FontSize(7);

        columna.Item().Table(tabla =>
        {
            tabla.ColumnsDefinition(columnas =>
            {
                columnas.RelativeColumn(1.7f);
                columnas.ConstantColumn(57);
                columnas.ConstantColumn(72);
                columnas.RelativeColumn(2.35f);
                columnas.RelativeColumn(1.15f);
            });
            tabla.Header(encabezado =>
            {
                foreach (var texto in new[] { "PARÁMETROS", "UNIDAD", "RESULTADO", "MÉTODO", "VALORES DE REFERENCIA" })
                    encabezado.Cell().Element(CeldaEncabezado).Text(texto).Bold().FontSize(7);
            });
            var variasMuestras = datos.Resultados.Select(x => x.Muestra).Distinct(StringComparer.Ordinal).Skip(1).Any();
            foreach (var muestra in datos.Resultados.GroupBy(x => x.Muestra, StringComparer.Ordinal))
            {
                if (variasMuestras)
                    tabla.Cell().ColumnSpan(5).Element(Celda).Text($"MUESTRA: {muestra.Key}").Bold();
                string? grupoAnterior = null;
                foreach (var resultado in muestra)
                {
                    if (!string.IsNullOrWhiteSpace(resultado.Grupo) && resultado.Grupo != grupoAnterior)
                        tabla.Cell().ColumnSpan(5).Element(Celda).Text(resultado.Grupo).Bold().FontSize(7);
                    grupoAnterior = resultado.Grupo;
                    tabla.Cell().Element(Celda).Column(parametro =>
                    {
                        parametro.Item().Text(resultado.Parametro);
                        if (!string.IsNullOrWhiteSpace(resultado.Observacion))
                            parametro.Item().PaddingTop(1).Text(resultado.Observacion).Italic().FontSize(6);
                    });
                    tabla.Cell().Element(CeldaCentrada).Text(resultado.Unidad);
                    tabla.Cell().Element(CeldaCentrada).Text(resultado.Resultado).Bold();
                    tabla.Cell().Element(CeldaCentrada).Text(resultado.Metodo);
                    tabla.Cell().Element(CeldaCentrada).Text(resultado.Referencia);
                }
            }
        });

        TextoAdicional(columna, "EQUIVALENCIAS", datos.Equivalencias);
    }

    private static void Cierre(
        IContainer contenedor,
        InformeResultadosDatos datos,
        OpcionesPdfInformeResultados opciones)
    {
        contenedor.Column(columna =>
        {
            columna.Spacing(10);
            TextoAdicional(columna, "NOTAS", datos.Notas);
            TextoAdicional(columna, "NOTA DE DESCARGO", datos.NotaDescargo);
            TextoAdicional(columna, "COMENTARIOS", datos.Comentarios);
            if (!ContieneAvisoMuestra(datos))
                columna.Item().Text(AvisoMuestraAnalizada).FontSize(7.5f);
            if (!opciones.VistaPrevia || opciones.PrevisualizacionFinal)
            {
                if (opciones.FirmaImagen is { Length: > 0 } || opciones.SelloImagen is { Length: > 0 })
                    columna.Item().PaddingTop(4).Text("RESPONSABLE:").Bold().Underline().FontSize(8);
                columna.Item().Element(x => Firmas(x, opciones));
            }
        });
    }

    private static void Anexo(
        IContainer contenedor,
        InformeAnexo anexo,
        int numero,
        InformeResultadosDatos datos,
        ConfiguracionPlantillaInformeResultados config,
        OpcionesPdfInformeResultados opciones)
    {
        contenedor.Column(columna =>
        {
            columna.Spacing(7);
            columna.Item().Element(x => Cabecera(x, datos, config, opciones));
            columna.Item().PaddingTop(8).AlignCenter().Text($"ANEXO {numero}").Bold().FontSize(12);
            columna.Item().AlignCenter().Text(anexo.Titulo.ToUpperInvariant()).Bold().FontSize(11)
                .FontColor(Colors.Black);
            if (!string.IsNullOrWhiteSpace(anexo.Subtitulo))
                columna.Item().AlignCenter().Text(anexo.Subtitulo.ToUpperInvariant()).Bold().FontSize(9);
            if (anexo.Nutricional is { } nutricional)
                CuadroNutricional(columna, nutricional);
            else
                TablaAnexo(columna, anexo);
            TextoAdicional(columna, "NOTAS", anexo.Notas);
        });
    }

    private static void TablaAnexo(ColumnDescriptor columna, InformeAnexo anexo)
    {
        columna.Item().Table(tabla =>
        {
            tabla.ColumnsDefinition(columnas =>
            {
                columnas.RelativeColumn(2.4f);
                columnas.RelativeColumn(1.2f);
                columnas.RelativeColumn(0.7f);
            });
            tabla.Header(encabezado =>
            {
                foreach (var texto in new[] { "PARÁMETRO", "VALOR", "UNIDAD" })
                    encabezado.Cell().Element(CeldaEncabezado).Text(texto).Bold().FontSize(7);
            });
            foreach (var dato in anexo.Datos)
            {
                tabla.Cell().Element(Celda).Text(dato.Etiqueta);
                tabla.Cell().Element(CeldaCentrada).Text(dato.Valor).Bold();
                tabla.Cell().Element(CeldaCentrada).Text(dato.Unidad ?? string.Empty);
            }
        });
    }

    /// <summary>
    /// Reproduce el cuadro de información nutricional del formato físico: encabezado,
    /// tamaño y porciones, energía, % de valor diario, nutrientes y comentarios.
    /// </summary>
    private static void CuadroNutricional(ColumnDescriptor columna, InformeAnexoNutricional nutricional)
    {
        columna.Item().PaddingTop(10).AlignCenter().Width(270)
            .Border(0.7f).BorderColor(Colors.Black).Padding(4)
            .Column(caja =>
            {
                caja.Item().Text("Información Nutricional").Bold().FontSize(9);
                caja.Item().Text($"Tamaño por porción: {nutricional.TamanioPorcion}").FontSize(6.4f);
                caja.Item().PaddingVertical(1.6f).LineHorizontal(1.2f).LineColor(Colors.Black);
                caja.Item().Text($"Porciones por envase: {nutricional.PorcionesPorEnvase}").FontSize(6.4f);
                caja.Item().PaddingVertical(1.6f).LineHorizontal(1.2f).LineColor(Colors.Black);
                caja.Item().Text("Cantidad por porción").FontSize(6.4f);
                caja.Item().LineHorizontal(0.45f).LineColor(Colors.Grey.Darken2);
                caja.Item().Text(Energia(nutricional.EnergiaUnidad, nutricional.EnergiaKj,
                    nutricional.EnergiaValor, "Energía")).FontSize(6.4f);
                caja.Item().LineHorizontal(0.45f).LineColor(Colors.Grey.Darken2);
                caja.Item().Text(Energia(nutricional.EnergiaGrasaUnidad, nutricional.EnergiaGrasaKj,
                    nutricional.EnergiaGrasaValor, "Energía de la grasa")).FontSize(6.4f);
                caja.Item().PaddingVertical(1.6f).LineHorizontal(1.2f).LineColor(Colors.Black);
                caja.Item().AlignRight().Text("% Valor Diario").FontSize(6.2f);
                caja.Item().LineHorizontal(0.45f).LineColor(Colors.Grey.Darken2);
                foreach (var fila in nutricional.Filas)
                {
                    caja.Item().Row(renglon =>
                    {
                        var unidad = string.IsNullOrWhiteSpace(fila.Unidad) ? string.Empty : $" {fila.Unidad.Trim()}";
                        renglon.RelativeItem().Text($"{fila.Etiqueta}  {fila.Valor}{unidad}").FontSize(6.4f);
                        renglon.ConstantItem(46).AlignRight()
                            .Text(string.IsNullOrWhiteSpace(fila.Porcentaje) ? string.Empty : $"{fila.Porcentaje.Trim()} %")
                            .FontSize(6.4f);
                    });
                    caja.Item().LineHorizontal(0.45f).LineColor(Colors.Grey.Darken2);
                }
                if (!string.IsNullOrWhiteSpace(nutricional.Comentarios))
                    caja.Item().PaddingTop(2).Text(nutricional.Comentarios.Trim()).FontSize(6.1f);
            });
    }

    private static string Energia(string unidad, string kj, string valor, string etiqueta)
    {
        var sufijo = unidad.Contains("kilo", StringComparison.OrdinalIgnoreCase) ? "kcal" : "Cal";
        return $"{etiqueta} ({unidad}): {kj} kJ ({valor} {sufijo})";
    }

    private static void Firmas(IContainer contenedor, OpcionesPdfInformeResultados opciones)
    {
        contenedor.AlignCenter().Width(330).Row(fila =>
        {
            if (opciones.FirmaImagen is { Length: > 0 })
                fila.RelativeItem().Height(78).PaddingHorizontal(8).Image(opciones.FirmaImagen).FitArea();
            if (opciones.SelloImagen is { Length: > 0 })
                fila.RelativeItem().Height(78).PaddingHorizontal(8).Image(opciones.SelloImagen).FitArea();

        });
    }

    private static void Pie(IContainer contenedor, ConfiguracionPlantillaInformeResultados config, OpcionesPdfInformeResultados opciones)
    {
        var mostrarQr = (!opciones.VistaPrevia || opciones.PrevisualizacionFinal) && opciones.QrImagen is { Length: > 0 };
        contenedor.Column(columna =>
        {
            columna.Item().Row(fila =>
            {
                fila.RelativeItem().Text(config.CodigoFormato ?? "").FontSize(5.5f);
                fila.ConstantItem(80).AlignRight().DefaultTextStyle(estilo => estilo.FontSize(6)).Text(x =>
                {
                    x.Span("Página "); x.CurrentPageNumber(); x.Span(" de "); x.TotalPages();
                });
            });
            columna.Item().PaddingTop(2).LineHorizontal(0.7f).LineColor(config.ColorPrimario);
            columna.Item().PaddingTop(3).Row(fila =>
            {
                if (mostrarQr)
                    fila.ConstantItem(58);
                fila.RelativeItem().AlignMiddle().PaddingHorizontal(8).AlignCenter().Text(PieInstitucional)
                    .FontSize(6.2f).FontColor(config.ColorPrimario);
                if (mostrarQr)
                    fila.ConstantItem(58).AlignRight().Column(qr =>
                    {
                        qr.Item().AlignCenter().Width(48).Height(48).Image(opciones.QrImagen!).FitArea();
                        qr.Item().AlignCenter().Text(opciones.VistaPrevia ? "QR de vista previa" : "Verificar informe").FontSize(5.2f);
                        if (!opciones.VistaPrevia && !string.IsNullOrWhiteSpace(opciones.CodigoVerificacion))
                            qr.Item().AlignCenter().Text(opciones.CodigoVerificacion).FontSize(4.8f);
                    });
            });
        });
    }

    private static void Dato(TableDescriptor tabla, string etiqueta, string? valor)
    {
        tabla.Cell().PaddingVertical(0.45f).PaddingRight(8).Text(etiqueta).Bold().FontSize(7.2f);
        tabla.Cell().PaddingVertical(0.45f).Text(ValorInforme(valor)).FontSize(7.2f);
    }

    /// <summary>
    /// Encabezado de sección sin valor: "CONDICIONES AMBIENTALES DE RECEPCIÓN EN EL
    /// LABORATORIO" es un título fijo del formato, no un dato con contenido propio.
    /// </summary>
    private static void Titulo(TableDescriptor tabla, string etiqueta)
    {
        tabla.Cell().ColumnSpan(2).PaddingVertical(0.45f).AlignLeft()
            .Text(etiqueta).Bold().FontSize(7.2f);
    }

    private static IReadOnlyList<InformeDatoOrganoleptico> FilasOrganolepticas(
        IReadOnlyList<InformeDatoOrganoleptico>? registrados)
    {
        var valores = (registrados ?? [])
            .Where(x => !string.IsNullOrWhiteSpace(x.Parametro) && !string.IsNullOrWhiteSpace(x.Resultado))
            .GroupBy(x => x.Parametro.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                x => x.Key,
                x => ValorInforme(x.Select(y => y.Resultado).FirstOrDefault(y => !string.IsNullOrWhiteSpace(y))),
                StringComparer.OrdinalIgnoreCase);
        var filas = ParametrosOrganolepticos
            .Where(valores.ContainsKey)
            .Select(parametro => new InformeDatoOrganoleptico(parametro, valores[parametro]))
            .ToList();
        filas.AddRange(valores
            .Where(x => !ParametrosOrganolepticos.Contains(x.Key, StringComparer.OrdinalIgnoreCase))
            .Select(x => new InformeDatoOrganoleptico(x.Key, x.Value)));
        return filas;
    }

    private static void TextoAdicional(ColumnDescriptor columna, string etiqueta, string? valor)
    {
        if (!string.IsNullOrWhiteSpace(valor))
            columna.Item().Text(texto =>
            {
                texto.Span($"{etiqueta}: ").Bold().FontSize(7);
                texto.Span(valor.Trim()).FontSize(7);
            });
    }

    private static string ValorInforme(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? SinDato : valor.Trim();

    private static bool ContieneAvisoMuestra(InformeResultadosDatos datos) =>
        new[] { datos.Equivalencias, datos.Notas, datos.NotaDescargo, datos.Comentarios }
            .Any(texto => !string.IsNullOrWhiteSpace(texto)
                && (texto.Contains(AvisoMuestraAnalizada, StringComparison.OrdinalIgnoreCase)
                    || texto.Contains("Los resultados se refieren", StringComparison.OrdinalIgnoreCase)));

    private static IContainer Celda(IContainer contenedor) =>
        contenedor.Border(0.45f).BorderColor(Colors.Grey.Darken3).Padding(3);

    private static IContainer CeldaCentrada(IContainer contenedor) => Celda(contenedor).AlignCenter();

    private static IContainer CeldaEncabezado(IContainer contenedor) => Celda(contenedor).AlignCenter();

    private static ConfiguracionPlantillaInformeResultados ObtenerConfiguracion(string configuracionJson)
    {
        try
        {
            var config = JsonSerializer.Deserialize<ConfiguracionPlantillaInformeResultados>(configuracionJson, Json)
                ?? throw new InvalidOperationException("La configuración de la plantilla no es válida.");
            if (new[] { config.Organizacion, config.Titulo, config.Subtitulo, config.ColorPrimario, config.PiePagina, config.Responsable, config.CargoResponsable }.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException("La plantilla tiene campos obligatorios vacíos.");
            if (!config.ColorPrimario.StartsWith('#') || config.ColorPrimario.Length is not (4 or 7)
                || config.ColorPrimario[1..].Any(c => !Uri.IsHexDigit(c)))
                throw new InvalidOperationException("El color primario debe usar notación hexadecimal.");
            return config;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("La configuración JSON de la plantilla no es válida.", ex);
        }
    }
}
