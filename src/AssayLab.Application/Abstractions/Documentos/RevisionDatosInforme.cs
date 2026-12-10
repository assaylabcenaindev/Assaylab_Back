namespace AssayLab.Application.Abstractions.Documentos;

/// <summary>Revisión del documento que se va a emitir, no de la solicitud comercial.</summary>
public static class RevisionDatosInforme
{
    public static IReadOnlyList<string> Faltantes(InformeResultadosDatos datos)
    {
        var faltantes = new List<string>();
        void Exigir(string? valor, string etiqueta)
        {
            if (string.IsNullOrWhiteSpace(valor)) faltantes.Add(etiqueta);
        }
        Exigir(datos.Cliente, "cliente");
        Exigir(datos.DireccionCliente, "dirección del cliente");
        Exigir(datos.Muestra, "identificación de la muestra");
        Exigir(datos.Descripcion, "descripción");
        Exigir(datos.FechaRecepcion, "fecha de recepción");
        Exigir(datos.MuestraTomadaPor, "muestra tomada por");
        Exigir(datos.PeriodoEnsayo, "período de ensayo");
        Exigir(datos.TemperaturaRecepcion, "temperatura o condición térmica de recepción");
        Exigir(datos.ContenidoEncontrado, "contenido encontrado");
        Exigir(datos.TipoEnvase, "envase");
        // Lote, fechas del producto, toma y declaración pueden no constar en los originales.
        // Los organolépticos aplicables y los anexos dependen del servicio, no son universales.
        return faltantes;
    }
}
