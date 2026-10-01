using Microsoft.EntityFrameworkCore;

namespace AssayLab.Infrastructure.Persistence;

public class AssayLabDbContext : DbContext
{
    public AssayLabDbContext(DbContextOptions<AssayLabDbContext> options) : base(options) { }

    protected AssayLabDbContext(DbContextOptions options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("assaylab");
        modelBuilder.AplicarConvencionesAssayLab();
    }
}
