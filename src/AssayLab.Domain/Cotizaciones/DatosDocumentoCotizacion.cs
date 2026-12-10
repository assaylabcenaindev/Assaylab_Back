using System.Net.Mail;

namespace AssayLab.Domain.Cotizaciones;

public sealed record DatosDocumentoCotizacion(
    string Titulo,
    string? Destinatario,
    string? Email,
    string? Telefono,
    string? Introduccion = null,
    string? Nota = null,
    string? FormaPago = null,
    string? ValidezOferta = null,
    string? InformacionMuestras = null,
    string? TiempoEntrega = null,
    IReadOnlyList<Guid>? PreciosPendientes = null)
{
    public DatosDocumentoCotizacion Normalizar()
    {
        static string? Texto(string? texto, int maximo)
        {
            var v = texto?.Trim();
            if (v?.Length > maximo) throw new ArgumentException($"El texto admite hasta {maximo} caracteres.");
            return string.IsNullOrEmpty(v) ? null : v;
        }
        var titulo = Texto(Titulo, 250) ?? throw new ArgumentException("El título del destinatario es obligatorio.");
        var email = Texto(Email, 250);
        if (email is not null && (!MailAddress.TryCreate(email, out var direccion) || direccion.Address != email))
            throw new ArgumentException("El correo de la cotización no es válido.");
        if (PreciosPendientes?.Count > 200) throw new ArgumentException("Hay demasiados precios pendientes.");
        return new(titulo, Texto(Destinatario, 250), email, Texto(Telefono, 50),
            Texto(Introduccion, 4000), Texto(Nota, 4000), Texto(FormaPago, 2000),
            Texto(ValidezOferta, 1000), Texto(InformacionMuestras, 4000), Texto(TiempoEntrega, 1000), PreciosPendientes);
    }
}
