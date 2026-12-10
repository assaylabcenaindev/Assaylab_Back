using AssayLab.Domain.Documentos;
using AssayLab.Domain.Solicitudes;
namespace AssayLab.Application.Abstractions.Documentos;

public sealed record SolicitudCampoPdf(string Nombre, string? Valor);
public sealed record SolicitudMuestraPdf(Guid Id, string Nombre, IReadOnlyList<SolicitudCampoPdf> Datos);
public sealed record SolicitudProductoPdf(Guid? MuestraId, string Codigo, string Nombre);
public sealed record SolicitudPdfDatos(string NumeroOrden, int Revision, DateTime FechaRevision,
    IReadOnlyList<SolicitudCampoPdf> Facturacion, IReadOnlyList<SolicitudCampoPdf> Informe,
    IReadOnlyList<SolicitudMuestraPdf> Muestras, IReadOnlyList<SolicitudProductoPdf> Analisis)
{
    public static SolicitudPdfDatos Capturar(Solicitud s, IReadOnlyDictionary<Guid, (string Codigo, string Nombre)> productos, int revision)
        => new(s.NumeroOrden, revision, s.ActualizadoEn,
        [new("Cliente",s.FacturacionRazonSocial),new("Cédula / RUC",s.FacturacionIdentificacion),new("Dirección",s.FacturacionDireccion),
         new("Teléfono",s.FacturacionTelefono),new("Celular",s.FacturacionCelular),new("Correo",s.FacturacionEmail)],
        [new("Cliente del informe",s.InformeRazonSocial),new("Atención a",s.InformeDestinatario),new("Dirección",s.InformeDireccion),
         new("Cédula / RUC",s.InformeIdentificacion),new("Teléfono",s.InformeTelefono),new("Correo",s.InformeEmail)],
        s.Muestras.OrderBy(m => m.CreadoEn).ThenBy(m => m.Id).Select(m => new SolicitudMuestraPdf(m.Id, m.Nombre,
        new SolicitudCampoPdf[]{new("Matriz",m.Matriz),new("Descripción",m.Descripcion),new("Cantidad",m.Cantidad),new("Marca",m.Marca),
          new("Lote",m.Lote),new("Fecha de elaboración",m.FechaElaboracion?.ToString("dd-MM-yyyy")),new("Fecha de vencimiento",m.FechaVencimiento?.ToString("dd-MM-yyyy")),
          new("Conservación",m.Conservacion?.ToString()),new("Empaque",m.TipoEmpaque),new("Presentación",m.TamanosPresentacion),
          new("Vida útil",m.TiempoVidaUtil),new("Tamaño de porción",m.TamanoPorcion),new("Superficie",m.DescripcionSuperficie),
          new("Tipo de superficie",m.TipoSuperficie?.ToString()),new("Área muestreada",m.DimensionAreaMuestreada),new("Diluciones",m.Diluciones),
          new("Tiempos de acción",m.TiemposAccion),new("Fecha / hora de toma",FormatoFechaDocumento.Formatear(m.FechaHoraToma?.ToString("yyyy-MM-dd HH:mm"))),
          new("Lugar de toma",m.LugarToma),new("Muestra tomada por",m.MuestraTomadaPor),new("Observaciones",m.Observaciones)}
          .Where(d => !string.IsNullOrWhiteSpace(d.Valor)).ToArray())).ToArray(),
        s.AnalisisSolicitados.OrderBy(a => a.OrdenSeccion).ThenBy(a => productos[a.AnalisisId].Codigo, StringComparer.Ordinal).ThenBy(a => a.MuestraId).ThenBy(a => a.Id)
          .Select(a => new SolicitudProductoPdf(a.MuestraId, productos[a.AnalisisId].Codigo, productos[a.AnalisisId].Nombre)).ToArray());
}
public interface IGeneradorPdfSolicitud
{
    void ValidarConfiguracion(string configuracionJson);
    byte[] Generar(SolicitudPdfDatos datos, PlantillaDocumento plantilla, bool formatoAnterior = false);
}
