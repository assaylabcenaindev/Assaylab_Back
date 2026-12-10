using System.Security.Cryptography;
using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Documentos;

public sealed class ServicioDocumentosOrdenTrabajo(
    AssayLabDbContext db,
    IGeneradorPdfOrdenTrabajo generador,
    ServicioArchivosDocumento archivos)
{
    public async Task<ArchivoDocumento> GenerarYGuardarAsync(
        OrdenTrabajo ordenTrabajo,
        Guid creadoPor,
        CancellationToken ct)
    {
        if (ordenTrabajo.DocumentoId is not null)
            throw new InvalidOperationException("La orden de trabajo ya tiene un documento asociado.");
        var plantilla = await db.PlantillasDocumento
            .SingleOrDefaultAsync(x => x.Tipo == TipoPlantillaDocumento.OrdenTrabajo && x.Activa, ct)
            ?? throw new InvalidOperationException("No existe una plantilla activa para la orden de trabajo.");
        var contenido = generador.Generar(ordenTrabajo, plantilla);
        var hash = Convert.ToHexStringLower(SHA256.HashData(contenido));
        var nombre = $"orden-trabajo-{ordenTrabajo.NumeroOrden}.pdf";
        var identificadorFisico = Guid.CreateVersion7().ToString("N");
        var archivo = new ArchivoDocumento(
            CategoriaDocumento.OrdenTrabajo,
            nameof(OrdenTrabajo),
            ordenTrabajo.Id,
            creadoPor,
            plantilla.Id,
            nombre,
            "application/pdf",
            $"ordenes-trabajo/{ordenTrabajo.Id:N}/{identificadorFisico}.pdf",
            hash,
            contenido.LongLength, OrigenDocumentoGenerado.Capturar(OrdenTrabajoPdfDatos.Capturar(ordenTrabajo), plantilla));

        try
        {
            db.ArchivosDocumento.Add(archivo);
            ordenTrabajo.AsociarDocumento(archivo.Id);
            return archivo;
        }
        catch
        {
            await archivos.EliminarSiExisteAsync(archivo, ct);
            throw;
        }
    }

    public Task EliminarSiExisteAsync(ArchivoDocumento archivo, CancellationToken ct) =>
        archivos.EliminarSiExisteAsync(archivo, ct);
}
