using System.Security.Cryptography;
using AssayLab.Domain.Common;

namespace AssayLab.Domain.Informes;

/// <summary>
/// Informe emitido por el laboratorio antes de registrarse en AssayLab.
/// El PDF original conserva su procedencia y nunca representa una emisión hecha por la plataforma.
/// </summary>
[Auditable]
public sealed class InformeHistorico : Entidad
{
    private InformeHistorico() { }

    public InformeHistorico(
        Guid clienteId,
        string numeroOriginal,
        DateOnly fechaEmisionOriginal,
        string muestra,
        byte[] pdfOriginal,
        Guid importadoPorId,
        string datosTranscritosJson = "{}")
    {
        if (clienteId == Guid.Empty) throw new ArgumentException("El cliente es obligatorio.", nameof(clienteId));
        if (importadoPorId == Guid.Empty) throw new ArgumentException("El usuario importador es obligatorio.", nameof(importadoPorId));
        if (fechaEmisionOriginal == default) throw new ArgumentException("La fecha original es obligatoria.", nameof(fechaEmisionOriginal));
        if (pdfOriginal.Length is < 100 or > 10_000_000 || !pdfOriginal.AsSpan().StartsWith("%PDF-"u8))
            throw new ArgumentException("El documento debe ser un PDF de hasta 10 MB.", nameof(pdfOriginal));
        ClienteId = clienteId;
        NumeroOriginal = Requerido(numeroOriginal, nameof(numeroOriginal), 100);
        FechaEmisionOriginal = fechaEmisionOriginal;
        Muestra = Requerido(muestra, nameof(muestra), 250);
        PdfOriginal = pdfOriginal.ToArray();
        PdfSha256 = Convert.ToHexStringLower(SHA256.HashData(pdfOriginal));
        ImportadoPorId = importadoPorId;
        DatosTranscritosJson = Requerido(datosTranscritosJson, nameof(datosTranscritosJson), 100_000);
    }

    public Guid ClienteId { get; private set; }
    public string NumeroOriginal { get; private set; } = null!;
    public DateOnly FechaEmisionOriginal { get; private set; }
    public string Muestra { get; private set; } = null!;
    public byte[] PdfOriginal { get; private set; } = null!;
    public string PdfSha256 { get; private set; } = null!;
    public Guid ImportadoPorId { get; private set; }
    public string DatosTranscritosJson { get; private set; } = "{}";
    public bool DatosVerificados { get; private set; }

    public void ActualizarTranscripcion(string datosJson, bool verificados)
    {
        DatosTranscritosJson = Requerido(datosJson, nameof(datosJson), 100_000);
        DatosVerificados = verificados;
    }

    private static string Requerido(string? valor, string nombre, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor) || valor.Length > maximo)
            throw new ArgumentException($"El campo {nombre} debe tener entre 1 y {maximo} caracteres.", nombre);
        return valor.Trim();
    }
}

[Auditable]
public sealed class RevisionInformeHistorico : Entidad
{
    private RevisionInformeHistorico() { }

    public RevisionInformeHistorico(Guid informeHistoricoId, Guid modificadoPorId, string datosAntesJson, string datosDespuesJson, string motivo)
    {
        if (informeHistoricoId == Guid.Empty || modificadoPorId == Guid.Empty)
            throw new ArgumentException("La revisión requiere informe y usuario.");
        if (string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length is < 5 or > 1000)
            throw new ArgumentException("El motivo debe tener entre 5 y 1000 caracteres.", nameof(motivo));
        InformeHistoricoId = informeHistoricoId;
        ModificadoPorId = modificadoPorId;
        DatosAntesJson = datosAntesJson;
        DatosDespuesJson = datosDespuesJson;
        Motivo = motivo.Trim();
    }

    public Guid InformeHistoricoId { get; private set; }
    public Guid ModificadoPorId { get; private set; }
    public string DatosAntesJson { get; private set; } = null!;
    public string DatosDespuesJson { get; private set; } = null!;
    public string Motivo { get; private set; } = null!;
}
