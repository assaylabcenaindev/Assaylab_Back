namespace AssayLab.Domain.Solicitudes;

/// <summary>Campos de la matriz validada: no permite mezclar secciones ni editar fechas automáticas.</summary>
public static class CamposMuestraPorEtapa
{
    public static void Validar(MuestraTrazabilidadEntrada entrada, string seccion)
    {
        var d = entrada.DatosDocumentales;
        var identificacion = new MuestraTrazabilidadEntrada(entrada.MuestraId,
            Descripcion: entrada.Descripcion, Lote: entrada.Lote,
            FechaElaboracion: entrada.FechaElaboracion, FechaVencimiento: entrada.FechaVencimiento,
            FechaHoraToma: entrada.FechaHoraToma, LugarToma: entrada.LugarToma,
            MuestraTomadaPor: entrada.MuestraTomadaPor, Matriz: entrada.Matriz,
            DatosDocumentales: d is null ? null : new(FechaElaboracion: d.FechaElaboracion,
                FechaVencimiento: d.FechaVencimiento, FechaHoraToma: d.FechaHoraToma, ResponsableToma: d.ResponsableToma));
        var permitida = seccion switch
        {
            "identificacion" => identificacion,
            "preanalitica" => identificacion with { Organolepticos = entrada.Organolepticos },
            "recepcion" => new(entrada.MuestraId, TemperaturaRecepcion: entrada.TemperaturaRecepcion,
                ContenidoDeclarado: entrada.ContenidoDeclarado, ContenidoEncontrado: entrada.ContenidoEncontrado,
                TipoEnvase: entrada.TipoEnvase),
            "organolepticos" => new(entrada.MuestraId, Organolepticos: entrada.Organolepticos),
            _ => throw new ArgumentException("La sección no existe en la matriz de datos de muestra."),
        };
        if (entrada != permitida)
            throw new ArgumentException("Solo se pueden modificar los campos de esta sección. Recepción y período se generan al avanzar la orden.");
        foreach (var (valor, maximo) in new (string?, int)[]
        {
            (entrada.Matriz, 250), (entrada.Descripcion, 500), (entrada.Lote, 100),
            (entrada.LugarToma, 250), (entrada.MuestraTomadaPor, 200),
            (entrada.TemperaturaRecepcion, 100), (entrada.ContenidoDeclarado, 150),
            (entrada.ContenidoEncontrado, 100), (entrada.TipoEnvase, 250),
        })
            if (valor?.Length > maximo) throw new ArgumentException($"Un campo de muestra excede {maximo} caracteres.");
    }

    public static void ValidarCapturaInicial(MuestraEntrada entrada, Muestra? actual = null)
    {
        Validar(new(actual?.Id ?? Guid.Empty, FechaRecepcion: entrada.FechaRecepcion,
            PeriodoEnsayoInicio: entrada.PeriodoEnsayoInicio, PeriodoEnsayoFin: entrada.PeriodoEnsayoFin,
            CondicionesRecepcion: entrada.CondicionesRecepcion, TemperaturaRecepcion: entrada.TemperaturaRecepcion,
            ContenidoDeclarado: entrada.ContenidoDeclarado, ContenidoEncontrado: entrada.ContenidoEncontrado,
            TipoEnvase: entrada.TipoEnvase, DatosDocumentales: entrada.DatosDocumentales), "preanalitica");
        ValidarSoloParametros(entrada.Organolepticos, actual);
    }

    public static void ValidarSoloParametros(OrganolepticosEntrada? propuesta, Muestra? actual)
    {
        if (propuesta is null) return;
        var previos = actual is null ? [] : Filas(OrganolepticosActuales(actual));
        var nuevos = Filas(propuesta);
        if (nuevos.Any(f => !string.IsNullOrWhiteSpace(f.Resultado)
            && !previos.Any(p => string.Equals(p.Parametro.Trim(), f.Parametro.Trim(), StringComparison.OrdinalIgnoreCase)
                && p.Resultado.Trim() == f.Resultado.Trim())))
            throw new ArgumentException("En Solicitud y Cotización solo se seleccionan parámetros. Los resultados se registran en la orden de trabajo.");
        // No permitir que una pantalla comercial borre un resultado técnico ya obtenido.
        if (previos.Where(p => !string.IsNullOrWhiteSpace(p.Resultado)).Any(p =>
            !nuevos.Any(f => string.Equals(p.Parametro.Trim(), f.Parametro.Trim(), StringComparison.OrdinalIgnoreCase)
                && p.Resultado.Trim() == f.Resultado.Trim())))
            throw new ArgumentException("Los resultados organolépticos existentes solo se corrigen desde la etapa técnica.");
    }

    public static void ValidarSoloResultados(OrganolepticosEntrada? propuesta, Muestra actual)
    {
        if (propuesta is null) return;
        var previos = Filas(OrganolepticosActuales(actual)).Select(f => f.Parametro.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var nuevos = Filas(propuesta).Select(f => f.Parametro.Trim());
        if (!previos.SetEquals(nuevos))
            throw new ArgumentException("En Orden de trabajo solo se registran los resultados de los parámetros solicitados.");
    }

    private static OrganolepticosEntrada OrganolepticosActuales(Muestra actual) =>
        new(actual.Color, actual.Olor, actual.Sabor, actual.Textura, actual.Aspecto,
            actual.EstadoOrganoleptico, actual.Apariencia, actual.OtrosOrganolepticos);

    private static IReadOnlyList<OrganolepticoAdicional> Filas(OrganolepticosEntrada datos)
    {
        if (datos.Otros?.Any(x => x is null || string.IsNullOrWhiteSpace(x.Parametro) || x.Resultado is null) == true)
            throw new ArgumentException("Cada parámetro organoléptico debe tener nombre y un resultado, aunque todavía esté vacío.");
        var campos = new[] { ("Color", datos.Color), ("Olor", datos.Olor), ("Sabor", datos.Sabor),
            ("Textura", datos.Textura), ("Aspecto", datos.Aspecto), ("Estado", datos.Estado), ("Apariencia", datos.Apariencia) };
        return campos.Where(x => !string.IsNullOrWhiteSpace(x.Item2))
            .Select(x => new OrganolepticoAdicional(x.Item1, x.Item2!)).Concat(datos.Otros ?? []).ToArray();
    }
}
