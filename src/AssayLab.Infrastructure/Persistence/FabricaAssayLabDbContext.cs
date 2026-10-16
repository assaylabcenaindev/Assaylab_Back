using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AssayLab.Infrastructure.Persistence;

public sealed class FabricaAssayLabDbContext : IDesignTimeDbContextFactory<AssayLabDbContext>
{
    public AssayLabDbContext CreateDbContext(string[] args)
    {
        var conexion = Environment.GetEnvironmentVariable("ConnectionStrings__AssayLab");
        var opciones = new DbContextOptionsBuilder<AssayLabDbContext>()
            .UsarPostgreSqlAssayLab(conexion)
            .AddInterceptors(new FechasUtcInterceptor(TimeProvider.System))
            .Options;
        return new AssayLabDbContext(opciones);
    }
}
