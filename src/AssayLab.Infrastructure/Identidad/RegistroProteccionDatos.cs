using System.Security.Cryptography.X509Certificates;
using AssayLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AssayLab.Infrastructure.Identidad;

public static class RegistroProteccionDatos
{
    public static IServiceCollection AgregarProteccionDatos(
        this IServiceCollection servicios,
        IConfiguration configuracion)
    {
        var constructor = servicios.AddDataProtection()
            .SetApplicationName("AssayLab")
            .PersistKeysToDbContext<AssayLabDbContext>();

        var rutaCertificado = configuracion["Identidad:ProteccionDatos:CertificadoRuta"];
        if (!string.IsNullOrWhiteSpace(rutaCertificado))
        {
            var claveCertificado = configuracion["Identidad:ProteccionDatos:CertificadoClave"];
            var certificado = X509CertificateLoader.LoadPkcs12FromFile(
                rutaCertificado,
                claveCertificado,
                X509KeyStorageFlags.EphemeralKeySet);
            constructor.ProtectKeysWithCertificate(certificado);
        }

        return servicios;
    }
}
