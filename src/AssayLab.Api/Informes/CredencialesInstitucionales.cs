using AssayLab.Application.Abstractions.Documentos;
using AssayLab.Domain.Informes;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Informes;

public sealed partial class ServicioInformesResultados
{
    public Task<FirmaUsuario[]> ListarFirmasAsync(CancellationToken ct) => FirmasInstitucionales().AsNoTracking()
        .Where(x => x.Activa).OrderByDescending(x => x.CreadoEn).ThenByDescending(x => x.Id).ToArrayAsync(ct);
    public Task<SelloUsuario[]> ListarSellosAsync(CancellationToken ct) => SellosInstitucionales().AsNoTracking()
        .Where(x => x.Activa).OrderByDescending(x => x.CreadoEn).ThenByDescending(x => x.Id).ToArrayAsync(ct);

    private async Task<FirmaUsuario> ResolverFirmaAsync(Guid? id, CancellationToken ct)
    {
        var disponibles = await FirmasInstitucionales().Where(x => x.Activa && (id == null || x.Id == id)).Take(2).ToArrayAsync(ct);
        return disponibles.Length == 1 ? disponibles[0] : throw new InvalidOperationException(id.HasValue
            ? "La firma seleccionada fue retirada o no está disponible. Selecciona una firma vigente."
            : "Selecciona la firma institucional que se utilizará en el informe.");
    }
    private async Task<SelloUsuario> ResolverSelloAsync(Guid? id, CancellationToken ct)
    {
        var disponibles = await SellosInstitucionales().Where(x => x.Activa && (id == null || x.Id == id)).Take(2).ToArrayAsync(ct);
        return disponibles.Length == 1 ? disponibles[0] : throw new InvalidOperationException(id.HasValue
            ? "El sello seleccionado fue retirado o no está disponible. Selecciona un sello vigente."
            : "Selecciona el sello institucional que se utilizará en el informe.");
    }

    public async Task<byte[]> LeerImagenInstitucionalAsync(Guid id, bool firma, CancellationToken ct) => firma
        ? await LeerFirmaVerificadaAsync(await ResolverFirmaAsync(id, ct), ct)
        : await LeerSelloVerificadoAsync(await ResolverSelloAsync(id, ct), ct);

    internal async Task<OpcionesPdfInformeResultados> OpcionesPdfHistoricoAsync(
        Guid? firmaId, Guid? selloId, CancellationToken ct)
    {
        if (firmaId is null && selloId is null)
            return new OpcionesPdfInformeResultados(VistaPrevia: false);

        // Una imagen retirada sigue siendo válida para reproducir el expediente que la registró.
        var firma = await db.FirmasUsuario.AsNoTracking().SingleOrDefaultAsync(x => x.Id == firmaId, ct)
            ?? throw new InvalidOperationException("La firma registrada para el informe histórico no está disponible.");
        var sello = await db.SellosUsuario.AsNoTracking().SingleOrDefaultAsync(x => x.Id == selloId, ct)
            ?? throw new InvalidOperationException("El sello registrado para el informe histórico no está disponible.");
        return new OpcionesPdfInformeResultados(VistaPrevia: false,
            FirmaImagen: await LeerFirmaVerificadaAsync(firma, ct),
            SelloImagen: await LeerSelloVerificadoAsync(sello, ct));
    }

    public async Task<bool> RetirarCredencialAsync(Guid id, bool firma,
        AssayLab.Application.Abstractions.Auditoria.IAuditoria auditoria, CancellationToken ct)
    {
        if (!firma) throw new InvalidOperationException("El sello institucional no se puede quitar. Reemplázalo por una imagen válida.");
        await using var transaccion = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        if (firma)
        {
            var registro = await FirmasInstitucionales().SingleOrDefaultAsync(x => x.Id == id, ct);
            if (registro is null) return false;
            if (registro.Activa && !await FirmasInstitucionales().AnyAsync(x => x.Activa && x.Id != id, ct))
                throw new InvalidOperationException("Debe conservarse al menos una firma institucional. Agrega otra antes de quitar esta.");
            registro.Desactivar();
        }
        // Se conserva el registro y la imagen: las emisiones anteriores siguen siendo reproducibles.
        auditoria.Registrar(new AssayLab.Application.Abstractions.Auditoria.EventoAuditoriaNegocio(
            firma ? "FirmaUsuario" : "SelloUsuario", id.ToString(), "CREDENCIAL_INSTITUCIONAL_RETIRADA", "OK"));
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return true;
    }
}
