using Microsoft.EntityFrameworkCore;
using SmartPantry.Authors;
using SmartPantry.Books;
using SmartPantry.Despensa;
using SmartPantry.IntegracionExterna;
using SmartPantry.Preferencias;
using SmartPantry.Productos;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.BlobStoring.Database.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;

namespace SmartPantry.EntityFrameworkCore;

[ReplaceDbContext(typeof(IIdentityDbContext))]
[ReplaceDbContext(typeof(ITenantManagementDbContext))]
[ConnectionStringName("Default")]
public class SmartPantryDbContext :
    AbpDbContext<SmartPantryDbContext>,
    ITenantManagementDbContext,
    IIdentityDbContext
{
    /* Add DbSet properties for your Aggregate Roots / Entities here. */

    public DbSet<Author> Authors { get; set; }

    public DbSet<Book> Books { get; set; }

    public DbSet<Producto> Productos { get; set; }

    public DbSet<DespensaItem> DespensaItems { get; set; }

    public DbSet<AdvertenciaVencimiento> AdvertenciasVencimiento { get; set; }

    public DbSet<PreferenciaAlimentaria> PreferenciasAlimentarias { get; set; }

    public DbSet<RegistroLlamadaExterna> RegistrosLlamadasExternas { get; set; }

    #region Entities from the modules

    // Identity
    public DbSet<IdentityUser> Users { get; set; }
    public DbSet<IdentityRole> Roles { get; set; }
    public DbSet<IdentityClaimType> ClaimTypes { get; set; }
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; }
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; }
    public DbSet<IdentityLinkUser> LinkUsers { get; set; }
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; }
    public DbSet<IdentitySession> Sessions { get; set; }

    // Tenant Management
    public DbSet<Tenant> Tenants { get; set; }
    public DbSet<TenantConnectionString> TenantConnectionStrings { get; set; }

    #endregion

    public SmartPantryDbContext(DbContextOptions<SmartPantryDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        /* Include modules to your migration db context */

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureBackgroundJobs();
        builder.ConfigureAuditLogging();
        builder.ConfigureFeatureManagement();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureTenantManagement();
        builder.ConfigureBlobStoring();

        builder.Entity<Author>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "Authors",
                SmartPantryConsts.DbSchema);
            b.ConfigureByConvention(); //auto configure for the base class props
            b.Property(x => x.Name).IsRequired().HasMaxLength(AuthorConsts.MaxNameLength);
            b.Property(x => x.ShortBio).HasMaxLength(AuthorConsts.MaxShortBioLength);
        });

        builder.Entity<Book>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "Books",
                SmartPantryConsts.DbSchema);
            b.ConfigureByConvention(); //auto configure for the base class props
            b.Property(x => x.Name).IsRequired().HasMaxLength(128);
            b.HasOne<Author>().WithMany().HasForeignKey(x => x.AuthorId).IsRequired();
        });

        builder.Entity<Producto>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "Productos", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Nombre).IsRequired().HasMaxLength(ProductoConsts.MaxNombreLength);
            b.Property(x => x.CodigoBarras).HasMaxLength(ProductoConsts.MaxCodigoBarrasLength);
            b.Property(x => x.Marca).HasMaxLength(ProductoConsts.MaxMarcaLength);
            b.Property(x => x.ImagenUrl).HasMaxLength(ProductoConsts.MaxImagenUrlLength);
            b.Property(x => x.Categorias).HasMaxLength(ProductoConsts.MaxCategoriasLength);
            b.Property(x => x.Ingredientes).HasMaxLength(ProductoConsts.MaxIngredientesLength);
            b.Property(x => x.Alergenos).HasMaxLength(ProductoConsts.MaxAlergenosLength);
            b.Property(x => x.NutriScore).HasMaxLength(ProductoConsts.MaxNutriScoreLength);
            b.Property(x => x.FuenteDatos).HasMaxLength(ProductoConsts.MaxFuenteDatosLength);

            // Un código de barras identifica un único producto del catálogo. El filtro
            // permite muchos productos sin código (carga manual).
            b.HasIndex(x => x.CodigoBarras)
                .IsUnique()
                .HasFilter("CodigoBarras IS NOT NULL");
        });

        builder.Entity<DespensaItem>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "DespensaItems", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();

            // Datos opcionales de TP10
            b.Property(x => x.Cantidad).HasPrecision(18, 3);
            b.Property(x => x.Unidad).HasMaxLength(DespensaConsts.MaxUnidadLength);

            // RF-14: nota privada del propietario
            b.Property(x => x.Nota).HasMaxLength(DespensaConsts.MaxNotaLength);

            // El listado de "Mi despensa" filtra siempre por dueño
            b.HasIndex(x => x.PropietarioId);
        });

        builder.Entity<AdvertenciaVencimiento>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "AdvertenciasVencimiento", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();

            // REGLA DE NEGOCIO: Índice único para garantizar la idempotencia a nivel de BD
            b.HasIndex(x => x.DespensaItemId).IsUnique();
        });

        builder.Entity<PreferenciaAlimentaria>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "PreferenciasAlimentarias", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Alergenos).HasMaxLength(PreferenciaAlimentariaConsts.MaxAlergenosLength);
            b.Property(x => x.Ingredientes).HasMaxLength(PreferenciaAlimentariaConsts.MaxIngredientesLength);

            // Cada usuario tiene a lo sumo una fila de preferencias.
            b.HasIndex(x => x.UsuarioId).IsUnique();
        });

        builder.Entity<RegistroLlamadaExterna>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "RegistrosLlamadasExternas", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Operacion).HasMaxLength(IntegracionExternaConsts.MaxOperacionLength);

            // Las métricas se consultan siempre por rango de fechas.
            b.HasIndex(x => x.Fecha);
            b.HasIndex(x => new { x.Tipo, x.Fecha });
        });
    }
}
