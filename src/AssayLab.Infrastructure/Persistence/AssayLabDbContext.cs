using AssayLab.Domain.Catalogo;
using AssayLab.Infrastructure.Auditoria;
using AssayLab.Infrastructure.Identidad;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Infrastructure.Persistence;

public class AssayLabDbContext : IdentityDbContext<UsuarioAssayLab, RolAssayLab, Guid>
{
    public AssayLabDbContext(DbContextOptions<AssayLabDbContext> options) : base(options) { }

    protected AssayLabDbContext(DbContextOptions options) : base(options) { }

    public DbSet<AuditoriaEvento> AuditoriaEventos => Set<AuditoriaEvento>();
    public DbSet<TokenActualizacion> TokensActualizacion => Set<TokenActualizacion>();
    public DbSet<TokenRecuperacionClave> TokensRecuperacionClave => Set<TokenRecuperacionClave>();
    public DbSet<CasoEstudio> CasosEstudio => Set<CasoEstudio>();
    public DbSet<Analisis> Analisis => Set<Analisis>();
    public DbSet<CasoEstudioAnalisis> CasoEstudioAnalisis => Set<CasoEstudioAnalisis>();
    public DbSet<ListaPrecio> ListasPrecio => Set<ListaPrecio>();
    public DbSet<PrecioAnalisis> PreciosAnalisis => Set<PrecioAnalisis>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("assaylab");
        base.OnModelCreating(modelBuilder);
        modelBuilder.Ignore<IdentityPasskeyData>();
        modelBuilder.Entity<UsuarioAssayLab>(entidad =>
        {
            entidad.ToTable("usuario");
            entidad.Property(usuario => usuario.Nombre).HasMaxLength(200);
            entidad.Property(usuario => usuario.RequiereCambioClave).HasDefaultValue(false);
        });
        modelBuilder.Entity<RolAssayLab>().ToTable("rol");
        modelBuilder.Entity<Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>>().ToTable("usuario_rol");
        modelBuilder.Entity<Microsoft.AspNetCore.Identity.IdentityUserClaim<Guid>>().ToTable("usuario_claim");
        modelBuilder.Entity<Microsoft.AspNetCore.Identity.IdentityUserLogin<Guid>>().ToTable("usuario_login");
        modelBuilder.Entity<Microsoft.AspNetCore.Identity.IdentityUserToken<Guid>>().ToTable("usuario_token");
        modelBuilder.Entity<Microsoft.AspNetCore.Identity.IdentityRoleClaim<Guid>>().ToTable("rol_claim");
        modelBuilder.Entity<TokenActualizacion>(entidad =>
        {
            entidad.ToTable("token_actualizacion");
            entidad.HasKey(token => token.Id);
            entidad.Property(token => token.Hash).HasMaxLength(128);
            entidad.Property(token => token.Familia).HasMaxLength(64);
            entidad.HasIndex(token => token.Hash).IsUnique();
            entidad.HasIndex(token => token.Familia);
            entidad.HasOne<UsuarioAssayLab>().WithMany(usuario => usuario.TokensActualizacion).HasForeignKey(token => token.UsuarioId);
        });
        modelBuilder.Entity<TokenRecuperacionClave>(entidad =>
        {
            entidad.ToTable("token_recuperacion_clave");
            entidad.HasKey(token => token.Id);
            entidad.Property(token => token.Hash).HasMaxLength(128);
            entidad.HasIndex(token => token.Hash).IsUnique();
            entidad.HasIndex(token => new { token.UsuarioId, token.ExpiraEn });
            entidad.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(token => token.UsuarioId);
        });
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
        modelBuilder.Entity<CasoEstudio>(e => { e.HasIndex(x => x.Codigo).IsUnique(); e.Property(x => x.Codigo).HasMaxLength(50); e.Property(x => x.Nombre).HasMaxLength(200); });
        modelBuilder.Entity<Analisis>(e => { e.HasIndex(x => x.Codigo).IsUnique(); e.Property(x => x.Codigo).HasMaxLength(50); e.Property(x => x.Nombre).HasMaxLength(200); e.Property(x => x.MetodoNorma).HasMaxLength(200); e.Property(x => x.Unidad).HasMaxLength(50); e.Property(x => x.Referencia).HasMaxLength(200); });
        modelBuilder.Entity<CasoEstudioAnalisis>(e => { e.HasIndex(x => new { x.CasoEstudioId, x.AnalisisId }).IsUnique(); e.HasOne(x => x.CasoEstudio).WithMany(x => x.Analisis).HasForeignKey(x => x.CasoEstudioId); e.HasOne(x => x.Analisis).WithMany(x => x.CasosEstudio).HasForeignKey(x => x.AnalisisId); });
        modelBuilder.Entity<ListaPrecio>(e => { e.Property(x => x.Nombre).HasMaxLength(200); e.HasIndex(x => x.Activa).HasFilter("activa = true").IsUnique(); e.HasIndex(x => new { x.Activa, x.VigenteDesde }); });
        modelBuilder.Entity<PrecioAnalisis>(e => { e.Property(x => x.Precio).HasPrecision(18, 4); e.HasIndex(x => new { x.ListaPrecioId, x.AnalisisId }).IsUnique(); e.HasOne(x => x.ListaPrecio).WithMany(x => x.Precios).HasForeignKey(x => x.ListaPrecioId); e.HasOne(x => x.Analisis).WithMany(x => x.Precios).HasForeignKey(x => x.AnalisisId); });
        modelBuilder.AplicarConvencionesAssayLab();
    }
}
