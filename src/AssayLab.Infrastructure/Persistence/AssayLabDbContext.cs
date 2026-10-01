using AssayLab.Infrastructure.Auditoria;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Infrastructure.Persistence;

public class AssayLabDbContext : DbContext
{
    public AssayLabDbContext(DbContextOptions<AssayLabDbContext> options) : base(options) { }

    protected AssayLabDbContext(DbContextOptions options) : base(options) { }

    public DbSet<AuditoriaEvento> AuditoriaEventos => Set<AuditoriaEvento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("assaylab");
        modelBuilder.Entity<AuditoriaEvento>(entidad =>
        {
            entidad.ToTable("auditoria_evento");
            entidad.HasKey(evento => evento.Id);
            entidad.Property(evento => evento.Id).ValueGeneratedNever();
            entidad.Property(evento => evento.TipoEntidad).HasMaxLength(200);
            entidad.Property(evento => evento.EntidadId).HasMaxLength(200);
            entidad.Property(evento => evento.Accion).HasMaxLength(100);
            entidad.Property(evento => evento.Resultado).HasMaxLength(20);
            entidad.Property(evento => evento.Rol).HasMaxLength(100);
            entidad.Property(evento => evento.DireccionIp).HasMaxLength(45);
            entidad.Property(evento => evento.IdCorrelacion).HasMaxLength(128);
            entidad.Property(evento => evento.AntesJson).HasColumnType("jsonb");
            entidad.Property(evento => evento.DespuesJson).HasColumnType("jsonb");
            entidad.HasIndex(evento => new { evento.TipoEntidad, evento.EntidadId, evento.OcurridoEn });
        });
        modelBuilder.AplicarConvencionesAssayLab();
    }
}
