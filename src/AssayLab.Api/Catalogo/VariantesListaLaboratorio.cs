using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AssayLab.Application.Abstractions.Auditoria;
using AssayLab.Domain.Formulas;
using AssayLab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Api.Catalogo;

public static class VariantesListaLaboratorio
{
    private static readonly (string Origen, string Destino)[] Equivalencias =
    [
        ("PorCeni", "Cebase"),
        ("PROTEINA", "Prot"),
        ("HUMEDAD", "Hum"),
        ("AZUCARES-TOTALES", "AzT"),
        ("GRASA-TOTAL", "Grasa Tot"),
    ];

    public static async Task<int> ReplicarAsync(AssayLabDbContext db, IAuditoria auditoria, CancellationToken ct)
    {
        var analisis = await db.Analisis.AsNoTracking().ToDictionaryAsync(x => x.Codigo, StringComparer.OrdinalIgnoreCase, ct);
        var versiones = await db.FormulasVersion.Include(x => x.Variables).Include(x => x.Constantes)
            .Include(x => x.Dependencias).Include(x => x.CalculosDerivados).Include(x => x.CasosPrueba)
            .ToListAsync(ct);
        var reemplazos = Equivalencias.Where(x => analisis.ContainsKey(x.Origen) && analisis.ContainsKey(x.Destino))
            .ToDictionary(x => analisis[x.Origen].Id, x => analisis[x.Destino].Id);
        var nuevas = 0;
        var ahora = DateTime.UtcNow;
        foreach (var (codigoOrigen, codigoDestino) in Equivalencias)
        {
            if (!analisis.TryGetValue(codigoOrigen, out var origen) || !analisis.TryGetValue(codigoDestino, out var destino)) continue;
            var numero = versiones.Where(x => x.AnalisisId == destino.Id).Select(x => x.NumeroVersion).DefaultIfEmpty().Max();
            foreach (var fuente in versiones.Where(x => x.AnalisisId == origen.Id && x.Estado == EstadoFormula.Activa
                && !string.IsNullOrWhiteSpace(x.MetodoNorma)).ToArray())
            {
                var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"lista-laboratorio:{destino.Id:N}:{fuente.VarianteId:N}"));
                var varianteId = new Guid(hash.AsSpan(0, 16));
                if (versiones.Any(x => x.AnalisisId == destino.Id && x.VarianteId == varianteId)) continue;
                var copia = FormulaVersion.DuplicarPublicadaParaAnalisis(fuente, destino.Id, ++numero,
                    varianteId, id => reemplazos.GetValueOrDefault(id, id), ahora);
                db.FormulasVersion.Add(copia);
                versiones.Add(copia);
                nuevas++;
                auditoria.Registrar(new EventoAuditoriaNegocio("FormulaVersion", copia.Id.ToString(),
                    "VARIANTE_COPIADA_A_CODIGO_LISTA", "OK", DespuesJson: JsonSerializer.Serialize(new
                    { OrigenId = fuente.Id, CodigoOrigen = codigoOrigen, CodigoDestino = codigoDestino, copia.VarianteId })));
            }
        }
        if (analisis.TryGetValue("Col(Bib)", out var colesterol)
            && !versiones.Any(x => x.AnalisisId == colesterol.Id))
        {
            var directa = FormulaVersion.CrearResultadoDirecto(colesterol.Id, 1, "%", ahora,
                nombre: "Colesterol por Bibliografía");
            directa.Documentar("Bibliografía - Cálculo", null);
            db.FormulasVersion.Add(directa);
            nuevas++;
            auditoria.Registrar(new EventoAuditoriaNegocio("FormulaVersion", directa.Id.ToString(),
                "VARIANTE_BIBLIOGRAFICA_CREADA", "OK", DespuesJson: JsonSerializer.Serialize(new
                { Codigo = colesterol.Codigo, directa.Nombre, directa.MetodoNorma })));
        }
        await db.SaveChangesAsync(ct);
        return nuevas;
    }
}
