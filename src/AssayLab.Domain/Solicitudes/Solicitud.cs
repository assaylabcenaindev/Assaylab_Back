using AssayLab.Domain.Common;

namespace AssayLab.Domain.Solicitudes;

public enum EstadoSolicitud { Borrador, Incompleta, Completa, Cotizada, Aprobada, Pagada, EnAnalisis, EnInforme, Finalizada, CerradaRechazada }

[Auditable]
public sealed class Cliente : Entidad
{
    private Cliente() { }
    public Cliente(string identificacion, string razonSocial, string? email = null, string? telefono = null, string? direccion = null)
    { Identificacion = Normalizar(identificacion); RazonSocial = Requerido(razonSocial, nameof(razonSocial)); Email = email?.Trim(); Telefono = telefono?.Trim(); Direccion = direccion?.Trim(); }
    public string Identificacion { get; private set; } = null!;
    public string RazonSocial { get; private set; } = null!;
    public string? Email { get; private set; }
    public string? Telefono { get; private set; }
    public string? Direccion { get; private set; }
    public ICollection<Solicitud> Solicitudes { get; } = [];
    public void Actualizar(string razonSocial, string? email, string? telefono, string? direccion) { RazonSocial = Requerido(razonSocial, nameof(razonSocial)); Email = email?.Trim(); Telefono = telefono?.Trim(); Direccion = direccion?.Trim(); }
    public static string Normalizar(string valor) { var v = valor?.Trim().Replace("-", "", StringComparison.Ordinal) ?? ""; if (v.Length is < 10 or > 13 || !v.All(char.IsDigit)) throw new ArgumentException("La identificación debe contener entre 10 y 13 dígitos.", nameof(valor)); return v; }
    private static string Requerido(string valor, string nombre) => string.IsNullOrWhiteSpace(valor) ? throw new ArgumentException("El valor es obligatorio.", nombre) : valor.Trim();
}

[Auditable]
public sealed class Solicitud : Entidad
{
    private Solicitud() { }
    public Solicitud(Cliente cliente, string? tipoServicio = null, Guid? casoEstudioId = null) { Cliente = cliente; ClienteId = cliente.Id; TipoServicio = tipoServicio?.Trim(); CasoEstudioId = casoEstudioId; Estado = EstadoSolicitud.Borrador; }
    public Guid ClienteId { get; private set; }
    public Cliente Cliente { get; private set; } = null!;
    public string NumeroOrden { get; private set; } = null!;
    public int AnioOrden { get; private set; }
    public int SecuenciaOrden { get; private set; }
    public EstadoSolicitud Estado { get; private set; }
    public string? TipoServicio { get; private set; }
    public Guid? CasoEstudioId { get; private set; }
    public ICollection<Muestra> Muestras { get; } = [];
    public ICollection<SolicitudAnalisis> AnalisisSolicitados { get; } = [];
    public void AsignarNumero(int anio, int secuencia, string numero) { if (!string.IsNullOrWhiteSpace(NumeroOrden)) throw new InvalidOperationException("El número de orden es inmutable."); AnioOrden = anio; SecuenciaOrden = secuencia; NumeroOrden = numero; }
    public void Actualizar(string? tipoServicio, Guid? casoEstudioId, IEnumerable<MuestraEntrada>? muestras, IEnumerable<Guid>? analisis)
    {
        if (tipoServicio is not null) TipoServicio = tipoServicio.Trim();
        CasoEstudioId = casoEstudioId;
        if (muestras is not null)
        {
            var entradas = muestras.ToList();
            var idsConservados = entradas.Where(x => x.Id.HasValue).Select(x => x.Id!.Value).ToHashSet();
            foreach (var eliminada in Muestras.Where(x => !idsConservados.Contains(x.Id)).ToList()) Muestras.Remove(eliminada);
            foreach (var entrada in entradas)
            {
                if (entrada.Id is { } id)
                {
                    var existente = Muestras.SingleOrDefault(x => x.Id == id)
                        ?? throw new ArgumentException("La muestra indicada no pertenece a la solicitud.", nameof(muestras));
                    existente.Actualizar(entrada.Nombre, entrada.Matriz, entrada.Cantidad, entrada.Observaciones);
                }
                else Muestras.Add(new Muestra(Id, entrada.Nombre, entrada.Matriz, entrada.Cantidad, entrada.Observaciones));
            }
        }
        if (analisis is not null) { AnalisisSolicitados.Clear(); foreach (var id in analisis.Distinct()) AnalisisSolicitados.Add(new SolicitudAnalisis(Id, id)); }
        Estado = EstadoSolicitud.Incompleta;
    }
    public IReadOnlyList<string> Faltantes() { var faltantes = new List<string>(); if (Cliente is null || string.IsNullOrWhiteSpace(Cliente.RazonSocial)) faltantes.Add("cliente.razonSocial"); if (Muestras.Count == 0) faltantes.Add("muestras"); else if (Muestras.Any(x => string.IsNullOrWhiteSpace(x.Nombre))) faltantes.Add("muestras.nombre"); if (AnalisisSolicitados.Count == 0) faltantes.Add("analisis"); return faltantes; }
    public bool Validar() { var f = Faltantes(); Estado = f.Count == 0 ? EstadoSolicitud.Completa : EstadoSolicitud.Incompleta; return f.Count == 0; }
}

public sealed record MuestraEntrada(string Nombre, string? Matriz = null, string? Cantidad = null, string? Observaciones = null, Guid? Id = null);

[Auditable]
public sealed class Muestra : Entidad
{
    private Muestra() { }
    public Muestra(Guid solicitudId, string nombre, string? matriz, string? cantidad, string? observaciones) { SolicitudId = solicitudId; Nombre = nombre?.Trim() ?? ""; Matriz = matriz?.Trim(); Cantidad = cantidad?.Trim(); Observaciones = observaciones?.Trim(); }
    public Guid SolicitudId { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string? Matriz { get; private set; }
    public string? Cantidad { get; private set; }
    public string? Observaciones { get; private set; }
    public Solicitud Solicitud { get; private set; } = null!;
    public void Actualizar(string nombre, string? matriz, string? cantidad, string? observaciones)
    { Nombre = nombre?.Trim() ?? ""; Matriz = matriz?.Trim(); Cantidad = cantidad?.Trim(); Observaciones = observaciones?.Trim(); }
}

[Auditable]
public sealed class SolicitudAnalisis : Entidad
{
    private SolicitudAnalisis() { }
    public SolicitudAnalisis(Guid solicitudId, Guid analisisId, Guid? muestraId = null) { SolicitudId = solicitudId; AnalisisId = analisisId; MuestraId = muestraId; }
    public Guid SolicitudId { get; private set; }
    public Guid AnalisisId { get; private set; }
    public Guid? MuestraId { get; private set; }
    public Solicitud Solicitud { get; private set; } = null!;
}
