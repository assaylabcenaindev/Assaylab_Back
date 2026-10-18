using AssayLab.Domain.Common;

namespace AssayLab.Domain.Pagos;

[Auditable]
public sealed class RegistroPago : Entidad
{
    private RegistroPago() { }

    public RegistroPago(Guid solicitudId, bool pagado, DateOnly fecha, Guid registradoPor, string claveIdempotencia, string? referencia, string? observacion)
    {
        SolicitudId = solicitudId;
        Actualizar(pagado, fecha, registradoPor, claveIdempotencia, referencia, observacion);
    }

    public Guid SolicitudId { get; private set; }
    public bool Pagado { get; private set; }
    public DateOnly Fecha { get; private set; }
    public string? Referencia { get; private set; }
    public string? Observacion { get; private set; }
    public Guid RegistradoPor { get; private set; }
    public string ClaveIdempotencia { get; private set; } = null!;

    public void Actualizar(bool pagado, DateOnly fecha, Guid registradoPor, string claveIdempotencia, string? referencia, string? observacion)
    {
        if (fecha > DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1))
            throw new ArgumentException("La fecha de pago no puede estar en el futuro.", nameof(fecha));
        Pagado = pagado;
        Fecha = fecha;
        RegistradoPor = registradoPor;
        ClaveIdempotencia = Requerido(claveIdempotencia, nameof(claveIdempotencia), 120);
        Referencia = Limpiar(referencia, 100);
        Observacion = Limpiar(observacion, 500);
    }

    private static string Requerido(string? valor, string nombre, int maximo) =>
        string.IsNullOrWhiteSpace(valor) || valor.Trim().Length > maximo
            ? throw new ArgumentException($"El valor es obligatorio y admite hasta {maximo} caracteres.", nombre)
            : valor.Trim();
    private static string? Limpiar(string? valor, int maximo) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim().Length > maximo
            ? throw new ArgumentException($"El valor admite hasta {maximo} caracteres.") : valor.Trim();
}
