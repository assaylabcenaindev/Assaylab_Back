using AssayLab.Domain.Catalogo;
using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Documentos;
using AssayLab.Domain.Formulas;
using AssayLab.Domain.Informes;
using AssayLab.Domain.Notificaciones;
using AssayLab.Domain.Numeracion;
using AssayLab.Domain.OrdenesTrabajo;
using AssayLab.Domain.Pagos;
using AssayLab.Domain.Portal;
using AssayLab.Domain.Resultados;
using AssayLab.Domain.Solicitudes;
using AssayLab.Infrastructure.Auditoria;
using AssayLab.Infrastructure.Correo;
using AssayLab.Infrastructure.Identidad;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AssayLab.Infrastructure.Persistence;

public class AssayLabDbContext : IdentityDbContext<UsuarioAssayLab, RolAssayLab, Guid>, IDataProtectionKeyContext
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
    public DbSet<FormulaVersion> FormulasVersion => Set<FormulaVersion>();
    public DbSet<FormulaVariable> FormulasVariables => Set<FormulaVariable>();
    public DbSet<FormulaConstante> FormulasConstantes => Set<FormulaConstante>();
    public DbSet<FormulaDependencia> FormulasDependencias => Set<FormulaDependencia>();
    public DbSet<FormulaCalculoDerivado> FormulasCalculosDerivados => Set<FormulaCalculoDerivado>();
    public DbSet<CasoPruebaFormula> CasosPruebaFormula => Set<CasoPruebaFormula>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Solicitud> Solicitudes => Set<Solicitud>();
    public DbSet<Muestra> Muestras => Set<Muestra>();
    public DbSet<SolicitudAnalisis> SolicitudesAnalisis => Set<SolicitudAnalisis>();
    public DbSet<SecuenciaOrden> SecuenciasOrden => Set<SecuenciaOrden>();
    public DbSet<Cotizacion> Cotizaciones => Set<Cotizacion>();
    public DbSet<CotizacionLinea> CotizacionesLineas => Set<CotizacionLinea>();
    public DbSet<PlantillaCorreo> PlantillasCorreo => Set<PlantillaCorreo>();
    public DbSet<CorreoSalida> CorreosSalida => Set<CorreoSalida>();
    public DbSet<NotificacionCorreoFallido> NotificacionesCorreoFallido => Set<NotificacionCorreoFallido>();
    public DbSet<PlantillaDocumento> PlantillasDocumento => Set<PlantillaDocumento>();
    public DbSet<ArchivoDocumento> ArchivosDocumento => Set<ArchivoDocumento>();
    public DbSet<DocumentoReferencia> DocumentosReferencia => Set<DocumentoReferencia>();
    public DbSet<CuentaPortal> CuentasPortal => Set<CuentaPortal>();
    public DbSet<CuentaPortalCliente> CuentasPortalClientes => Set<CuentaPortalCliente>();
    public DbSet<TokenActivacionPortal> TokensActivacionPortal => Set<TokenActivacionPortal>();
    public DbSet<RevisionSolicitudCliente> RevisionesSolicitudCliente => Set<RevisionSolicitudCliente>();
    public DbSet<RespuestaCotizacionCliente> RespuestasCotizacionCliente => Set<RespuestaCotizacionCliente>();
    public DbSet<NotificacionInterna> NotificacionesInternas => Set<NotificacionInterna>();
    public DbSet<NotificacionDestinatario> NotificacionesDestinatarios => Set<NotificacionDestinatario>();
    public DbSet<RegistroPago> RegistrosPago => Set<RegistroPago>();
    public DbSet<OrdenTrabajo> OrdenesTrabajo => Set<OrdenTrabajo>();
    public DbSet<OrdenTrabajoAnalisis> OrdenesTrabajoAnalisis => Set<OrdenTrabajoAnalisis>();
    public DbSet<AsignacionOrdenTrabajo> AsignacionesOrdenTrabajo => Set<AsignacionOrdenTrabajo>();
    public DbSet<ResultadoAnalisis> ResultadosAnalisis => Set<ResultadoAnalisis>();
    public DbSet<ResultadoCampo> ResultadosCampos => Set<ResultadoCampo>();
    public DbSet<CorreccionResultado> CorreccionesResultado => Set<CorreccionResultado>();
    public DbSet<InformeResultados> InformesResultados => Set<InformeResultados>();
    public DbSet<RevisionInforme> RevisionesInforme => Set<RevisionInforme>();
    public DbSet<InformeHistorico> InformesHistoricos => Set<InformeHistorico>();
    public DbSet<RevisionInformeHistorico> RevisionesInformesHistoricos => Set<RevisionInformeHistorico>();
    public DbSet<FirmaUsuario> FirmasUsuario => Set<FirmaUsuario>();
    public DbSet<SelloUsuario> SellosUsuario => Set<SelloUsuario>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        AsignarNumerosVariantes();
        ProtegerDocumentosInmutables();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        AsignarNumerosVariantes();
        ProtegerDocumentosInmutables();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void AsignarNumerosVariantes()
    {
        var nuevas = ChangeTracker.Entries<FormulaVersion>().Where(e => e.State == EntityState.Added && e.Entity.NumeroVariante == 0)
            .Select(e => e.Entity).GroupBy(f => f.AnalisisId).ToArray();
        foreach (var grupo in nuevas)
        {
            var existentes = FormulasVersion.AsNoTracking().Where(f => f.AnalisisId == grupo.Key)
                .Select(f => new { f.VarianteId, f.NumeroVariante }).ToArray()
                .GroupBy(f => f.VarianteId).ToDictionary(g => g.Key, g => g.Max(f => f.NumeroVariante));
            var ultimo = existentes.Values.DefaultIfEmpty(0).Max();
            foreach (var formula in grupo)
            {
                if (!existentes.TryGetValue(formula.VarianteId, out var numero)) existentes[formula.VarianteId] = numero = ++ultimo;
                formula.AsignarNumeroVariante(numero);
            }
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("assaylab");
        base.OnModelCreating(modelBuilder);
        modelBuilder.Ignore<IdentityPasskeyData>();
        modelBuilder.Ignore<OrganolepticoAdicional>();
        modelBuilder.Ignore<DatosDocumentalesMuestra>();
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
            entidad.HasIndex(evento => evento.OcurridoEn);
            entidad.HasIndex(evento => new { evento.ActorId, evento.OcurridoEn });
            entidad.HasIndex(evento => new { evento.Accion, evento.OcurridoEn });
            entidad.HasIndex(evento => new { evento.Resultado, evento.OcurridoEn });
        });
        modelBuilder.Entity<CasoEstudio>(e => { e.HasIndex(x => x.Codigo).IsUnique(); e.Property(x => x.Codigo).HasMaxLength(50); e.Property(x => x.Nombre).HasMaxLength(200); });
        modelBuilder.Entity<Analisis>(e =>
        {
            e.HasIndex(x => x.Codigo).IsUnique();
            e.Property(x => x.Codigo).HasMaxLength(50);
            e.Property(x => x.Nombre).HasMaxLength(200);
            e.Property(x => x.MetodoNorma).HasMaxLength(200);
            e.Property(x => x.Unidad).HasMaxLength(50);
            e.Property(x => x.Referencia).HasMaxLength(200);
            e.Property(x => x.TipoResultado).HasConversion<string>().HasMaxLength(30);
        });
        modelBuilder.Entity<CasoEstudioAnalisis>(e => { e.HasIndex(x => new { x.CasoEstudioId, x.AnalisisId }).IsUnique(); e.HasOne(x => x.CasoEstudio).WithMany(x => x.Analisis).HasForeignKey(x => x.CasoEstudioId); e.HasOne(x => x.Analisis).WithMany(x => x.CasosEstudio).HasForeignKey(x => x.AnalisisId); });
        modelBuilder.Entity<ListaPrecio>(e => { e.Property(x => x.Nombre).HasMaxLength(200); e.HasIndex(x => x.Activa).HasFilter("activa = true").IsUnique(); e.HasIndex(x => new { x.Activa, x.VigenteDesde }); });
        modelBuilder.Entity<PrecioAnalisis>(e => { e.Property(x => x.Precio).HasPrecision(18, 4); e.HasIndex(x => new { x.ListaPrecioId, x.AnalisisId }).IsUnique(); e.HasOne(x => x.ListaPrecio).WithMany(x => x.Precios).HasForeignKey(x => x.ListaPrecioId); e.HasOne(x => x.Analisis).WithMany(x => x.Precios).HasForeignKey(x => x.AnalisisId); });
        modelBuilder.Entity<FormulaVersion>(e =>
        {
            e.ToTable("formula_version");
            e.Property(x => x.Nombre).HasMaxLength(200);
            e.Property(x => x.Expresion).HasMaxLength(2000);
            e.Property(x => x.MetodoNorma).HasMaxLength(500);
            e.Property(x => x.LimiteCuantificacion).HasMaxLength(200);
            e.Property(x => x.UnidadResultado).HasMaxLength(50);
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);

            e.HasIndex(x => new { x.AnalisisId, x.Estado });
            e.HasIndex(x => new { x.AnalisisId, x.VarianteId, x.NumeroVersion }).IsUnique();
            e.HasIndex(x => new { x.AnalisisId, x.NumeroVariante, x.NumeroVersion }).IsUnique();
            e.HasOne<Analisis>().WithMany().HasForeignKey(x => x.AnalisisId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Variables).WithOne(x => x.FormulaVersion)
                .HasForeignKey(x => x.FormulaVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Constantes).WithOne(x => x.FormulaVersion)
                .HasForeignKey(x => x.FormulaVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Dependencias).WithOne(x => x.FormulaVersion)
                .HasForeignKey(x => x.FormulaVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.CalculosDerivados).WithOne(x => x.FormulaVersion)
                .HasForeignKey(x => x.FormulaVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.CasosPrueba).WithOne(x => x.FormulaVersion)
                .HasForeignKey(x => x.FormulaVersionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<FormulaVariable>(e =>
        {
            e.ToTable("formula_variable");
            e.Property(x => x.Nombre).HasMaxLength(50);
            e.Property(x => x.Etiqueta).HasMaxLength(100);
            e.Property(x => x.Unidad).HasMaxLength(50);
            e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => new { x.FormulaVersionId, x.Nombre }).IsUnique();
            e.HasIndex(x => new { x.FormulaVersionId, x.Orden }).IsUnique();
        });
        modelBuilder.Entity<FormulaConstante>(e =>
        {
            e.ToTable("formula_constante");
            e.Property(x => x.Nombre).HasMaxLength(50);
            e.Property(x => x.Etiqueta).HasMaxLength(100);
            e.Property(x => x.Unidad).HasMaxLength(50);
            e.Property(x => x.Valor).HasPrecision(28, 12);
            e.HasIndex(x => new { x.FormulaVersionId, x.Nombre }).IsUnique();
            e.HasIndex(x => new { x.FormulaVersionId, x.Orden }).IsUnique();
        });
        modelBuilder.Entity<FormulaDependencia>(e =>
        {
            e.ToTable("formula_dependencia");
            e.Property(x => x.Nombre).HasMaxLength(50);
            e.Property(x => x.Etiqueta).HasMaxLength(100);
            e.Property(x => x.Unidad).HasMaxLength(50);
            e.HasIndex(x => new { x.FormulaVersionId, x.Nombre }).IsUnique();
            e.HasIndex(x => new { x.FormulaVersionId, x.Orden }).IsUnique();
            e.HasIndex(x => new { x.FormulaVersionId, x.AnalisisId });
            e.HasOne<Analisis>().WithMany().HasForeignKey(x => x.AnalisisId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<FormulaCalculoDerivado>(e =>
        {
            e.ToTable("formula_calculo_derivado");
            e.Property(x => x.Nombre).HasMaxLength(50);
            e.Property(x => x.Etiqueta).HasMaxLength(100);
            e.Property(x => x.Unidad).HasMaxLength(50);
            e.Property(x => x.Expresion).HasMaxLength(2000);
            e.Property(x => x.EsResultado).HasDefaultValue(false);
            e.HasIndex(x => new { x.FormulaVersionId, x.Nombre }).IsUnique();
            e.HasIndex(x => new { x.FormulaVersionId, x.Orden }).IsUnique();
        });
        modelBuilder.Entity<CasoPruebaFormula>(e =>
        {
            e.ToTable("formula_caso_prueba");
            e.Property(x => x.Nombre).HasMaxLength(150);
            e.Property(x => x.ValoresJson).HasColumnType("jsonb");
            e.Property(x => x.ResultadoEsperado).HasPrecision(28, 12);
            e.Property(x => x.Tolerancia).HasPrecision(28, 12);
            e.Property(x => x.ResultadoCalculado).HasPrecision(28, 12);
            e.HasIndex(x => new { x.FormulaVersionId, x.Nombre }).IsUnique();
        });
        modelBuilder.Entity<Cliente>(e =>
        {
            e.ToTable("cliente");
            e.Property(x => x.Identificacion).HasMaxLength(13);
            e.Property(x => x.RazonSocial).HasMaxLength(250);
            e.Property(x => x.Email).HasMaxLength(250);
            e.Property(x => x.Telefono).HasMaxLength(50);
            e.Property(x => x.Celular).HasMaxLength(50);
            e.Property(x => x.Direccion).HasMaxLength(500);
            e.Property(x => x.IdentificacionSimulada).HasDefaultValue(false);
            e.HasIndex(x => x.Identificacion).IsUnique();
        });
        modelBuilder.Entity<Solicitud>(e =>
        {
            e.ToTable("solicitud");
            e.Property(x => x.NumeroOrden).HasMaxLength(32);
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.TipoServicio).HasMaxLength(100);
            e.Property(x => x.FacturacionRazonSocial).HasMaxLength(250);
            e.Property(x => x.FacturacionDireccion).HasMaxLength(500);
            e.Property(x => x.FacturacionIdentificacion).HasMaxLength(13);
            e.Property(x => x.FacturacionTelefono).HasMaxLength(50);
            e.Property(x => x.FacturacionCelular).HasMaxLength(50);
            e.Property(x => x.FacturacionEmail).HasMaxLength(250);
            e.Property(x => x.InformeRazonSocial).HasMaxLength(250);
            e.Property(x => x.InformeDireccion).HasMaxLength(500);
            e.Property(x => x.InformeDestinatario).HasMaxLength(250);
            e.Property(x => x.InformeIdentificacion).HasMaxLength(13);
            e.Property(x => x.InformeTelefono).HasMaxLength(50);
            e.Property(x => x.InformeEmail).HasMaxLength(250);
            e.Property(x => x.NumeroOfertaServicios).HasMaxLength(100);
            e.Property(x => x.FormaEntregaInforme).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.EntregadoPor).HasMaxLength(250);
            e.Property(x => x.RecibidoPor).HasMaxLength(250);
            e.HasIndex(x => x.NumeroOrden).IsUnique();
            e.HasOne(x => x.Cliente).WithMany(x => x.Solicitudes).HasForeignKey(x => x.ClienteId);
            e.HasOne<CasoEstudio>().WithMany().HasForeignKey(x => x.CasoEstudioId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Muestra>(e =>
        {
            e.ToTable("muestra");
            e.Property(x => x.Nombre).HasMaxLength(250);
            e.Property(x => x.Matriz).HasMaxLength(250);
            e.Property(x => x.Cantidad).HasMaxLength(100);
            e.Property(x => x.Observaciones).HasMaxLength(1000);
            e.Property(x => x.Marca).HasMaxLength(200);
            e.Property(x => x.Lote).HasMaxLength(100);
            e.Property(x => x.Conservacion).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.TipoEmpaque).HasMaxLength(200);
            e.Property(x => x.TamanosPresentacion).HasMaxLength(500);
            e.Property(x => x.TiempoVidaUtil).HasMaxLength(200);
            e.Property(x => x.TamanoPorcion).HasMaxLength(200);
            e.Property(x => x.DescripcionSuperficie).HasMaxLength(500);
            e.Property(x => x.TipoSuperficie).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.DimensionAreaMuestreada).HasMaxLength(200);
            e.Property(x => x.Diluciones).HasMaxLength(500);
            e.Property(x => x.TiemposAccion).HasMaxLength(500);
            e.Property(x => x.OtrosOrganolepticosJson).HasColumnType("jsonb");
            e.Ignore(x => x.OtrosOrganolepticos);
            e.Property(x => x.DatosDocumentalesJson).HasColumnType("jsonb");
            e.Ignore(x => x.DatosDocumentales);
            e.HasOne(x => x.Solicitud).WithMany(x => x.Muestras).HasForeignKey(x => x.SolicitudId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<SolicitudAnalisis>(e => { e.ToTable("solicitud_analisis"); e.Property(x => x.Seccion).HasMaxLength(120); e.HasIndex(x => new { x.SolicitudId, x.MuestraId, x.AnalisisId }).IsUnique(); e.HasOne(x => x.Solicitud).WithMany(x => x.AnalisisSolicitados).HasForeignKey(x => x.SolicitudId).OnDelete(DeleteBehavior.Cascade); e.HasOne<Analisis>().WithMany().HasForeignKey(x => x.AnalisisId).OnDelete(DeleteBehavior.Restrict); e.HasOne<Muestra>().WithMany().HasForeignKey(x => x.MuestraId).OnDelete(DeleteBehavior.Restrict); });
        modelBuilder.Entity<SecuenciaOrden>(e => { e.ToTable("secuencia_orden"); e.HasKey(x => x.Anio); e.Property(x => x.Anio).ValueGeneratedNever(); });
        modelBuilder.Entity<Cotizacion>(e =>
        {
            e.ToTable("cotizacion");
            e.Property(x => x.NumeroOrden).HasMaxLength(32);
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.ClienteIdentificacion).HasMaxLength(13);
            e.Property(x => x.ClienteRazonSocial).HasMaxLength(250);
            e.Property(x => x.ClienteDireccion).HasMaxLength(500);
            e.Property(x => x.ClienteTelefono).HasMaxLength(50);
            e.Property(x => x.ClienteCelular).HasMaxLength(50);
            e.Property(x => x.ClienteEmail).HasMaxLength(250);
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.Descuento).HasPrecision(18, 2);
            e.Property(x => x.PorcentajeImpuesto).HasPrecision(9, 4);
            e.Property(x => x.Impuesto).HasPrecision(18, 2);
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.Property(x => x.Observaciones).HasMaxLength(2000);
            e.Property(x => x.DatosDocumentoJson).HasColumnType("jsonb");
            e.Property(x => x.NumeroDocumento).HasMaxLength(60);
            e.Property(x => x.ClaveIdempotenciaEmision).HasMaxLength(128);
            e.Property(x => x.MotivoVersion).HasMaxLength(1000);
            e.Property(x => x.ClaveIdempotenciaNuevaVersion).HasMaxLength(128);
            e.HasIndex(x => new { x.SolicitudId, x.NumeroVersion }).IsUnique();
            e.HasIndex(x => x.ClaveIdempotenciaEmision).IsUnique().HasFilter("clave_idempotencia_emision IS NOT NULL");
            e.HasIndex(x => new { x.CotizacionOrigenId, x.ClaveIdempotenciaNuevaVersion })
                .IsUnique()
                .HasFilter("cotizacion_origen_id IS NOT NULL AND clave_idempotencia_nueva_version IS NOT NULL");
            e.HasIndex(x => x.SolicitudId, "IX_cotizacion_solicitud_borrador_vigente").IsUnique().HasFilter("estado = 'Borrador'");
            e.HasIndex(x => x.SolicitudId, "IX_cotizacion_solicitud_emitida_vigente").IsUnique().HasFilter("estado = 'Emitida'");
            e.HasIndex(x => x.DocumentoId).IsUnique().HasFilter("documento_id IS NOT NULL");
            e.HasOne<Solicitud>().WithMany().HasForeignKey(x => x.SolicitudId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Cotizacion>().WithMany().HasForeignKey(x => x.CotizacionOrigenId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ArchivoDocumento>().WithMany().HasForeignKey(x => x.DocumentoId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Lineas).WithOne(x => x.Cotizacion).HasForeignKey(x => x.CotizacionId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CotizacionLinea>(e =>
        {
            e.ToTable("cotizacion_linea");
            e.Property(x => x.Codigo).HasMaxLength(50);
            e.Property(x => x.Descripcion).HasMaxLength(250);
            e.Property(x => x.MetodoNorma).HasMaxLength(500);
            e.Property(x => x.LimiteCuantificacion).HasMaxLength(200);
            e.Property(x => x.Grupo).HasMaxLength(120);
            e.HasOne<FormulaVersion>().WithMany().HasForeignKey(x => x.FormulaVersionId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Unidad).HasMaxLength(50);
            e.Property(x => x.Cantidad).HasPrecision(18, 4);
            e.Property(x => x.PrecioUnitario).HasPrecision(18, 4);
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.HasIndex(x => new { x.CotizacionId, x.AnalisisId }).IsUnique();
            e.HasOne<Analisis>().WithMany().HasForeignKey(x => x.AnalisisId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PlantillaCorreo>(e =>
        {
            e.ToTable("plantilla_correo");
            e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(50);
            e.Property(x => x.Asunto).HasMaxLength(300);
            e.Property(x => x.CuerpoTexto).HasMaxLength(10000);
            e.HasIndex(x => new { x.Tipo, x.NumeroVersion }).IsUnique();
            e.HasIndex(x => x.Tipo).IsUnique().HasFilter("activa = true");
        });
        modelBuilder.Entity<CorreoSalida>(e =>
        {
            e.ToTable("correo_salida");
            e.Property(x => x.Destinatario).HasMaxLength(320);
            e.Property(x => x.ContenidoProtegido).HasColumnType("text");
            e.Property(x => x.ClaveIdempotencia).HasMaxLength(200);
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.IdProveedor).HasMaxLength(200);
            e.Property(x => x.UltimoError).HasMaxLength(200);
            e.HasIndex(x => x.ClaveIdempotencia).IsUnique();
            e.HasIndex(x => new { x.Estado, x.ProximoIntentoEn, x.BloqueadoHasta });
            e.HasOne(x => x.Plantilla).WithMany().HasForeignKey(x => x.PlantillaCorreoId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<NotificacionCorreoFallido>(e =>
        {
            e.ToTable("notificacion_correo_fallido");
            e.Property(x => x.Titulo).HasMaxLength(300);
            e.HasIndex(x => x.CorreoSalidaId).IsUnique();
            e.HasOne<CorreoSalida>().WithMany().HasForeignKey(x => x.CorreoSalidaId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PlantillaDocumento>(e =>
        {
            e.ToTable("plantilla_documento");
            e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(50);
            e.Property(x => x.Nombre).HasMaxLength(200);
            e.Property(x => x.ConfiguracionJson).HasColumnType("jsonb");
            e.HasIndex(x => new { x.Tipo, x.NumeroVersion }).IsUnique();
            e.HasIndex(x => x.Tipo).IsUnique().HasFilter("activa = true");
        });
        modelBuilder.Entity<ArchivoDocumento>(e =>
        {
            e.ToTable("archivo_documento");
            e.Property(x => x.Categoria).HasConversion<string>().HasMaxLength(50);
            e.Property(x => x.EntidadTipo).HasMaxLength(100);
            e.Property(x => x.Nombre).HasMaxLength(255);
            e.Property(x => x.TipoContenido).HasMaxLength(100);
            e.Property(x => x.RutaRelativa).HasMaxLength(500);
            e.Property(x => x.Sha256).HasMaxLength(64);
            e.Property(x => x.OrigenGeneracionJson).HasColumnType("text");
            e.Property(x => x.HuellaOrigen).HasMaxLength(64);
            e.HasIndex(x => x.RutaRelativa).IsUnique();
            e.HasIndex(x => x.Sha256);
            e.Property(x => x.RevisionDocumento).HasDefaultValue(1);
            e.HasIndex(x => new { x.EntidadTipo, x.EntidadId, x.Categoria, x.RevisionDocumento }).IsUnique();
            e.HasOne(x => x.Plantilla).WithMany().HasForeignKey(x => x.PlantillaDocumentoId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<DocumentoReferencia>(e =>
        {
            e.ToTable("documento_referencia");
            e.Property(x => x.Titulo).HasMaxLength(250);
            e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(50);
            e.Property(x => x.Observaciones).HasMaxLength(2000);
            e.HasIndex(x => x.ArchivoId).IsUnique();
            e.HasIndex(x => new { x.Tipo, x.CreadoEn });
            e.HasOne<ArchivoDocumento>().WithMany().HasForeignKey(x => x.ArchivoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<OrdenTrabajo>().WithMany().HasForeignKey(x => x.OrdenTrabajoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.CreadoPor).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CuentaPortal>(e =>
        {
            e.ToTable("cuenta_portal");
            e.HasIndex(x => x.UsuarioId).IsUnique();
            e.HasOne<UsuarioAssayLab>().WithOne().HasForeignKey<CuentaPortal>(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CuentaPortalCliente>(e =>
        {
            e.ToTable("cuenta_portal_cliente");
            e.HasIndex(x => new { x.CuentaPortalId, x.ClienteId }).IsUnique();
            e.HasIndex(x => x.ClienteId).IsUnique();
            e.HasOne(x => x.CuentaPortal).WithMany().HasForeignKey(x => x.CuentaPortalId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Cliente>().WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<TokenActivacionPortal>(e =>
        {
            e.ToTable("token_activacion_portal");
            e.HasKey(x => x.Id);
            e.Property(x => x.Hash).HasMaxLength(64);
            e.HasIndex(x => x.Hash).IsUnique();
            e.HasIndex(x => new { x.CuentaPortalId, x.ExpiraEn });
            e.HasOne(x => x.CuentaPortal).WithMany().HasForeignKey(x => x.CuentaPortalId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<RespuestaCotizacionCliente>(e =>
        {
            e.HasQueryFilter(x => x.AnuladaEn == null);
            e.Property(x => x.MotivoAnulacion).HasMaxLength(500);
            e.ToTable("respuesta_cotizacion_cliente");
            e.Property(x => x.Decision).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Comentario).HasMaxLength(2000);
            e.Property(x => x.ClaveIdempotencia).HasMaxLength(128);
            e.HasIndex(x => x.CotizacionId).IsUnique().HasFilter("anulada_en IS NULL");
            e.HasIndex(x => x.ClaveIdempotencia).IsUnique().HasFilter("anulada_en IS NULL");
            e.HasOne(x => x.CuentaPortal).WithMany().HasForeignKey(x => x.CuentaPortalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Cotizacion>().WithMany().HasForeignKey(x => x.CotizacionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<RevisionSolicitudCliente>(e =>
        {
            e.ToTable("revision_solicitud_cliente");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Comentario).HasMaxLength(2000);
            e.Property(x => x.ClaveIdempotencia).HasMaxLength(128);
            e.HasIndex(x => new { x.SolicitudId, x.NumeroRevision }).IsUnique();
            e.HasIndex(x => x.ClaveIdempotencia).IsUnique().HasFilter("clave_idempotencia IS NOT NULL");
            e.HasOne<Solicitud>().WithMany(x => x.RevisionesCliente).HasForeignKey(x => x.SolicitudId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaPortal).WithMany().HasForeignKey(x => x.CuentaPortalId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<NotificacionInterna>(e =>
        {
            e.ToTable("notificacion");
            e.Property(x => x.Evento).HasMaxLength(100);
            e.Property(x => x.Titulo).HasMaxLength(200);
            e.Property(x => x.Mensaje).HasMaxLength(1000);
            e.Property(x => x.EntidadTipo).HasMaxLength(100);
            e.Property(x => x.EntidadId).HasMaxLength(100);
            e.HasIndex(x => new { x.Evento, x.EntidadTipo, x.EntidadId });
        });
        modelBuilder.Entity<NotificacionDestinatario>(e =>
        {
            e.ToTable("notificacion_destinatario");
            e.HasKey(x => new { x.NotificacionId, x.UsuarioId });
            e.HasIndex(x => new { x.UsuarioId, x.LeidaEn });
            e.HasOne(x => x.Notificacion).WithMany(x => x.Destinatarios)
                .HasForeignKey(x => x.NotificacionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RegistroPago>(e =>
        {
            e.ToTable("registro_pago");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.SolicitudId).IsUnique();
            e.HasIndex(x => x.ClaveIdempotencia).IsUnique();
            e.Property(x => x.Referencia).HasMaxLength(100);
            e.Property(x => x.Observacion).HasMaxLength(500);
            e.Property(x => x.ClaveIdempotencia).HasMaxLength(120);
            e.HasOne<Solicitud>().WithOne().HasForeignKey<RegistroPago>(x => x.SolicitudId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<OrdenTrabajo>(e =>
        {
            e.ToTable("orden_trabajo");
            e.Property(x => x.NumeroOrden).HasMaxLength(32);
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Prioridad).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(x => x.SolicitudId).IsUnique();
            e.HasIndex(x => x.NumeroOrden).IsUnique();
            e.HasIndex(x => x.DocumentoId).IsUnique().HasFilter("documento_id IS NOT NULL");
            e.HasOne<Solicitud>().WithOne().HasForeignKey<OrdenTrabajo>(x => x.SolicitudId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Cotizacion>().WithMany().HasForeignKey(x => x.CotizacionId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ArchivoDocumento>().WithMany().HasForeignKey(x => x.DocumentoId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.EnviadaAInformePorId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Analisis).WithOne(x => x.OrdenTrabajo)
                .HasForeignKey(x => x.OrdenTrabajoId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Asignaciones).WithOne(x => x.OrdenTrabajo)
                .HasForeignKey(x => x.OrdenTrabajoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<OrdenTrabajoAnalisis>(e =>
        {
            e.ToTable("ot_analisis");
            e.Property(x => x.MuestraNombre).HasMaxLength(250);
            e.Property(x => x.CodigoAnalisis).HasMaxLength(50);
            e.Property(x => x.DescripcionAnalisis).HasMaxLength(250);
            e.Property(x => x.MetodoNorma).HasMaxLength(500);
            e.Property(x => x.Unidad).HasMaxLength(50);
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(x => new { x.OrdenTrabajoId, x.MuestraId, x.AnalisisId }).IsUnique();
            e.HasIndex(x => x.AnalistaAsignadoId);
            e.HasOne<Muestra>().WithMany().HasForeignKey(x => x.MuestraId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Analisis>().WithMany().HasForeignKey(x => x.AnalisisId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.AnalistaAsignadoId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AsignacionOrdenTrabajo>(e =>
        {
            e.ToTable("ot_asignacion");
            e.HasIndex(x => new { x.OrdenTrabajoId, x.UsuarioId }).IsUnique();
            e.HasIndex(x => x.UsuarioId);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ResultadoAnalisis>(e =>
        {
            e.ToTable("resultado_analisis");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.ValorCalculado).HasMaxLength(200);
            e.Property(x => x.UnidadResultado).HasMaxLength(50);
            e.Property(x => x.Origen).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Operador).HasMaxLength(4);
            e.Property(x => x.Incertidumbre).HasMaxLength(100);
            e.Property(x => x.Simbolo).HasMaxLength(50);
            e.Property(x => x.Observacion).HasMaxLength(1000);
            e.Property(x => x.Metodo).HasMaxLength(500);
            e.Property(x => x.Referencia).HasMaxLength(500);
            e.HasIndex(x => x.OrdenTrabajoAnalisisId).IsUnique();
            e.HasOne(x => x.OrdenTrabajoAnalisis).WithOne(x => x.Resultado)
                .HasForeignKey<ResultadoAnalisis>(x => x.OrdenTrabajoAnalisisId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne<FormulaVersion>().WithMany().HasForeignKey(x => x.FormulaVersionId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.EditadoPorId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Campos).WithOne(x => x.ResultadoAnalisis)
                .HasForeignKey(x => x.ResultadoAnalisisId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Correcciones).WithOne(x => x.ResultadoAnalisis)
                .HasForeignKey(x => x.ResultadoAnalisisId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ResultadoCampo>(e =>
        {
            e.ToTable("resultado_campo");
            e.Property(x => x.Clave).HasMaxLength(50);
            e.Property(x => x.Etiqueta).HasMaxLength(100);
            e.Property(x => x.Unidad).HasMaxLength(50);
            e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Valor).HasMaxLength(4000);
            e.HasIndex(x => new { x.ResultadoAnalisisId, x.Clave }).IsUnique();
            e.HasIndex(x => new { x.ResultadoAnalisisId, x.Orden }).IsUnique();
        });
        modelBuilder.Entity<CorreccionResultado>(e =>
        {
            e.ToTable("correccion");
            e.Property(x => x.AntesJson).HasColumnType("jsonb");
            e.Property(x => x.DespuesJson).HasColumnType("jsonb");
            e.Property(x => x.Motivo).HasMaxLength(1000);
            e.HasIndex(x => new { x.ResultadoAnalisisId, x.CorregidoEn });
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.CorregidoPorId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<InformeResultados>(e =>
        {
            e.ToTable("informe_resultados");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.DatosSnapshotJson).HasColumnType("jsonb");
            e.Property(x => x.ClaveIdempotenciaEmision).HasMaxLength(128);
            e.Property(x => x.QrTokenHash).HasMaxLength(64);
            e.Property(x => x.MotivoAnulacion).HasMaxLength(1000);
            e.HasIndex(x => new { x.OrdenTrabajoId, x.NumeroVersion }).IsUnique();
            e.HasIndex(x => x.VistaPreviaDocumentoId).IsUnique().HasFilter("vista_previa_documento_id IS NOT NULL");
            e.HasIndex(x => x.DocumentoFinalId).IsUnique().HasFilter("documento_final_id IS NOT NULL");
            e.HasIndex(x => x.ClaveIdempotenciaEmision).IsUnique().HasFilter("clave_idempotencia_emision IS NOT NULL");
            e.HasIndex(x => x.QrTokenHash).IsUnique().HasFilter("qr_token_hash IS NOT NULL");
            e.HasOne<OrdenTrabajo>().WithMany().HasForeignKey(x => x.OrdenTrabajoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PlantillaDocumento>().WithMany().HasForeignKey(x => x.PlantillaDocumentoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ArchivoDocumento>().WithMany().HasForeignKey(x => x.VistaPreviaDocumentoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ArchivoDocumento>().WithMany().HasForeignKey(x => x.DocumentoFinalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<FirmaUsuario>().WithMany().HasForeignKey(x => x.FirmaUsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<SelloUsuario>().WithMany().HasForeignKey(x => x.SelloUsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.CreadoPorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.AutorizadoPorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.EmitidoPorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.AnuladoPorId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<RevisionInforme>(e =>
        {
            e.ToTable("revision_informe");
            e.Property(x => x.EstadoAnterior).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.EstadoNuevo).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.DatosSnapshotJson).HasColumnType("jsonb");
            e.Property(x => x.Motivo).HasMaxLength(2000);
            e.HasIndex(x => new { x.InformeId, x.CreadoEn });
            e.HasOne<InformeResultados>().WithMany().HasForeignKey(x => x.InformeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.CreadoPorId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<InformeHistorico>(e =>
        {
            e.ToTable("informe_historico");
            e.Property(x => x.NumeroOriginal).HasMaxLength(100);
            e.Property(x => x.Muestra).HasMaxLength(250);
            e.Property(x => x.PdfOriginal).HasColumnType("bytea");
            e.Property(x => x.PdfSha256).HasMaxLength(64);
            e.Property(x => x.DatosTranscritosJson).HasColumnType("jsonb");
            e.HasIndex(x => x.PdfSha256).IsUnique();
            e.HasIndex(x => new { x.ClienteId, x.FechaEmisionOriginal });
            e.HasOne<Cliente>().WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.ImportadoPorId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<RevisionInformeHistorico>(e =>
        {
            e.ToTable("revision_informe_historico");
            e.Property(x => x.DatosAntesJson).HasColumnType("jsonb");
            e.Property(x => x.DatosDespuesJson).HasColumnType("jsonb");
            e.Property(x => x.Motivo).HasMaxLength(1000);
            e.HasIndex(x => new { x.InformeHistoricoId, x.CreadoEn });
            e.HasOne<InformeHistorico>().WithMany().HasForeignKey(x => x.InformeHistoricoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.ModificadoPorId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<FirmaUsuario>(e =>
        {
            e.ToTable("firma_usuario");
            e.Property(x => x.NombreArchivo).HasMaxLength(255);
            e.Property(x => x.TipoContenido).HasMaxLength(100);
            e.Property(x => x.RutaRelativa).HasMaxLength(500);
            e.Property(x => x.Sha256).HasMaxLength(64);
            e.HasIndex(x => x.RutaRelativa).IsUnique();
            e.HasIndex(x => x.Sha256);
            e.HasIndex(x => x.UsuarioId);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SelloUsuario>(e =>
        {
            e.ToTable("sello_usuario");
            e.Property(x => x.NombreArchivo).HasMaxLength(255);
            e.Property(x => x.TipoContenido).HasMaxLength(100);
            e.Property(x => x.RutaRelativa).HasMaxLength(500);
            e.Property(x => x.Sha256).HasMaxLength(64);
            e.HasIndex(x => x.RutaRelativa).IsUnique();
            e.HasIndex(x => x.Sha256);
            e.HasIndex(x => x.UsuarioId);
            e.HasOne<UsuarioAssayLab>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<DataProtectionKey>(e =>
        {
            e.ToTable("data_protection_key");
            e.Property(x => x.FriendlyName).HasMaxLength(512);
        });
        modelBuilder.AplicarConvencionesAssayLab();
    }

    private void ProtegerDocumentosInmutables()
    {
        ProtegerFormulasInmutables();
        if (ChangeTracker.Entries<CorreccionResultado>().Any(x => x.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("El historial de correcciones es inmutable.");
        if (ChangeTracker.Entries<RevisionInforme>().Any(x => x.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("El historial de revisión de informes es inmutable.");
        if (ChangeTracker.Entries<RevisionInformeHistorico>().Any(x => x.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("El historial de transcripción de informes históricos es inmutable.");
        foreach (var entrada in ChangeTracker.Entries<InformeHistorico>().Where(x => x.State is EntityState.Modified or EntityState.Deleted))
        {
            var permitidos = new HashSet<string>
            {
                nameof(InformeHistorico.DatosTranscritosJson), nameof(InformeHistorico.DatosVerificados),
                nameof(InformeHistorico.ActualizadoEn),
            };
            if (entrada.State == EntityState.Deleted
                || entrada.Properties.Any(x => x.IsModified && !permitidos.Contains(x.Metadata.Name)))
                throw new InvalidOperationException("El informe histórico original es inmutable; solo admite revisión auditada de su transcripción.");
        }
        if (ChangeTracker.Entries<ArchivoDocumento>().Any(x => x.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Los documentos emitidos son inmutables y no se pueden modificar ni eliminar.");

        foreach (var entrada in ChangeTracker.Entries<InformeResultados>().Where(x => x.State is EntityState.Modified or EntityState.Deleted))
        {
            if (entrada.State == EntityState.Deleted)
                throw new InvalidOperationException("Las versiones de informe no se pueden eliminar.");
            var estadoAnterior = entrada.Property(x => x.Estado).OriginalValue;
            if (estadoAnterior == EstadoInformeResultados.Anulado)
                throw new InvalidOperationException("Un informe anulado es inmutable.");
            if (estadoAnterior != EstadoInformeResultados.Emitido) continue;
            if (entrada.Entity.Estado == EstadoInformeResultados.EnRevision)
            {
                var camposDeEmision = new HashSet<string>
                {
                    nameof(InformeResultados.DocumentoFinalId), nameof(InformeResultados.ClaveIdempotenciaEmision),
                    nameof(InformeResultados.QrTokenHash), nameof(InformeResultados.EmitidoPorId),
                    nameof(InformeResultados.EmitidoEn), nameof(InformeResultados.AutorizadoPorId),
                    nameof(InformeResultados.AutorizadoEn), nameof(InformeResultados.FirmaUsuarioId),
                    nameof(InformeResultados.SelloUsuarioId), nameof(InformeResultados.AnuladoPorId),
                    nameof(InformeResultados.AnuladoEn), nameof(InformeResultados.MotivoAnulacion),
                };
                var tieneRevision = ChangeTracker.Entries<RevisionInforme>().Any(revision =>
                    revision.State == EntityState.Added
                    && revision.Entity.InformeId == entrada.Entity.Id
                    && revision.Entity.EstadoAnterior == estadoAnterior
                    && revision.Entity.EstadoNuevo == entrada.Entity.Estado);
                if (!tieneRevision
                    || entrada.Properties.Any(x => camposDeEmision.Contains(x.Metadata.Name) && x.CurrentValue is not null)
                    || entrada.Properties.Any(x => x.IsModified && x.Metadata.Name != nameof(InformeResultados.Estado)
                        && !camposDeEmision.Contains(x.Metadata.Name)))
                    throw new InvalidOperationException("La reapertura debe registrar su revisión y liberar únicamente los datos de emisión.");
                continue;
            }
            var cambiosPermitidos = new HashSet<string>
            {
                nameof(InformeResultados.Estado), nameof(InformeResultados.AnuladoPorId),
                nameof(InformeResultados.AnuladoEn), nameof(InformeResultados.MotivoAnulacion),
            };
            if (entrada.Properties.Any(x => x.IsModified && !cambiosPermitidos.Contains(x.Metadata.Name))
                || entrada.Entity.Estado != EstadoInformeResultados.Anulado)
                throw new InvalidOperationException("Un informe emitido solo puede cambiar a estado anulado.");
        }

        foreach (var entrada in ChangeTracker.Entries<PlantillaDocumento>().Where(x => x.State is EntityState.Modified or EntityState.Deleted))
        {
            if (entrada.State == EntityState.Deleted)
                throw new InvalidOperationException("Las versiones de plantilla no se pueden eliminar.");
            var cambiosNoPermitidos = entrada.Properties
                .Where(x => x.IsModified && x.Metadata.Name != nameof(PlantillaDocumento.Activa))
                .Select(x => x.Metadata.Name)
                .ToArray();
            if (cambiosNoPermitidos.Length > 0)
                throw new InvalidOperationException("Una versión de plantilla solo puede cambiar su estado activo.");
        }

        foreach (var entrada in ChangeTracker.Entries<FirmaUsuario>().Where(x => x.State is EntityState.Modified or EntityState.Deleted))
        {
            if (entrada.State == EntityState.Deleted || entrada.Properties.Any(x => x.IsModified && x.Metadata.Name != nameof(FirmaUsuario.Activa)))
                throw new InvalidOperationException("Una firma registrada solo puede desactivarse.");
        }
        foreach (var entrada in ChangeTracker.Entries<SelloUsuario>().Where(x => x.State is EntityState.Modified or EntityState.Deleted))
        {
            if (entrada.State == EntityState.Deleted || entrada.Properties.Any(x => x.IsModified && x.Metadata.Name != nameof(SelloUsuario.Activa)))
                throw new InvalidOperationException("Un sello registrado solo puede desactivarse.");
        }
    }

    private void ProtegerFormulasInmutables()
    {
        if (ChangeTracker.Entries<FormulaVariable>().Any(x => x.State is EntityState.Modified or EntityState.Deleted)
            || ChangeTracker.Entries<FormulaConstante>().Any(x => x.State is EntityState.Modified or EntityState.Deleted)
            || ChangeTracker.Entries<FormulaDependencia>().Any(x => x.State is EntityState.Modified or EntityState.Deleted)
            || ChangeTracker.Entries<FormulaCalculoDerivado>().Any(x => x.State is EntityState.Modified or EntityState.Deleted)
            || ChangeTracker.Entries<CasoPruebaFormula>().Any(x => x.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("La definición y los casos de una fórmula versionada son inmutables.");

        foreach (var entrada in ChangeTracker.Entries<FormulaVersion>().Where(x => x.State is EntityState.Modified or EntityState.Deleted))
        {
            if (entrada.State == EntityState.Deleted)
                throw new InvalidOperationException("Las versiones de fórmula no se pueden eliminar.");
            var permitidas = new[]
            {
                nameof(FormulaVersion.Estado), nameof(FormulaVersion.VigenteDesde), nameof(FormulaVersion.VigenteHasta),
                nameof(FormulaVersion.ValidadaEn), nameof(FormulaVersion.AprobadaEn), nameof(FormulaVersion.AprobadaPorId),
            };
            if (entrada.Properties.Any(x => x.IsModified && !permitidas.Contains(x.Metadata.Name, StringComparer.Ordinal)))
                throw new InvalidOperationException("Una versión de fórmula solo puede cambiar su vigencia y estado.");
        }
    }
}
