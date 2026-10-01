using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AssayLab.Infrastructure.Persistence;

public sealed class FabricaAssayLabDbContext : IDesignTimeDbContextFactory<AssayLabDbContext>
{
    public AssayLabDbContext CreateDbContext(string[] args)
    {
        var conexion = Environment.GetEnvironmentVariable("ConnectionStrings__AssayLab");
        var opciones = new DbContextOptionsBuilder<AssayLabDbContext>()
            .UseNpgsql(conexion, postgres => postgres.SetPostgresVersion(17, 0))
            .AddInterceptors(new FechasUtcInterceptor(TimeProvider.System))
            .Options;
        return new AssayLabDbContext(opciones);
    }
}
