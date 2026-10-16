using Microsoft.EntityFrameworkCore;

namespace AssayLab.Infrastructure.Persistence;

public static class ConfiguracionPostgreSql
{
    public const string Esquema = "assaylab";
    public const string TablaHistorialMigraciones = "__EFMigrationsHistory";

    public static DbContextOptionsBuilder UsarPostgreSqlAssayLab(
        this DbContextOptionsBuilder opciones,
        string? conexion,
        int tiempoEsperaSegundos = 30)
    {
        opciones.UseNpgsql(conexion, postgres => postgres
            .SetPostgresVersion(17, 0)
            .MigrationsHistoryTable(TablaHistorialMigraciones, Esquema)
            .CommandTimeout(tiempoEsperaSegundos));
        return opciones;
    }

    public static DbContextOptionsBuilder<TContext> UsarPostgreSqlAssayLab<TContext>(
        this DbContextOptionsBuilder<TContext> opciones,
        string? conexion,
        int tiempoEsperaSegundos = 30)
        where TContext : DbContext
    {
        opciones.UseNpgsql(conexion, postgres => postgres
            .SetPostgresVersion(17, 0)
            .MigrationsHistoryTable(TablaHistorialMigraciones, Esquema)
            .CommandTimeout(tiempoEsperaSegundos));
        return opciones;
    }
}
