using System.Text;
using AssayLab.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Infrastructure.Persistence;

public static class ConvencionesPersistencia
{
    public static void AplicarConvencionesAssayLab(this ModelBuilder modelBuilder)
    {
        foreach (var tipo in modelBuilder.Model.GetEntityTypes())
        {
            var entidad = modelBuilder.Entity(tipo.ClrType);
            entidad.ToTable(SnakeCase(tipo.GetTableName() ?? tipo.ClrType.Name));
            foreach (var propiedad in tipo.GetProperties())
            {
                propiedad.SetColumnName(SnakeCase(propiedad.Name));
            }

            if (!typeof(Entidad).IsAssignableFrom(tipo.ClrType))
            {
                continue;
            }

            entidad.HasKey(nameof(Entidad.Id));
            entidad.Property(nameof(Entidad.Id)).ValueGeneratedNever();
            entidad.Property(nameof(Entidad.CreadoEn)).HasColumnName("created_at");
            entidad.Property(nameof(Entidad.ActualizadoEn)).HasColumnName("updated_at");
            entidad.Property<uint>(nameof(Entidad.Version)).IsRowVersion().HasColumnName("xmin");
        }
    }

    private static string SnakeCase(string texto)
    {
        var resultado = new StringBuilder();
        for (var i = 0; i < texto.Length; i++)
        {
            var caracter = texto[i];
            if (char.IsUpper(caracter) && i > 0 &&
                (char.IsLower(texto[i - 1]) || char.IsDigit(texto[i - 1]) ||
                 (i + 1 < texto.Length && char.IsLower(texto[i + 1]))))
            {
                resultado.Append('_');
            }

            resultado.Append(char.ToLowerInvariant(caracter));
        }

        return resultado.ToString();
    }
}
