using FaturaOtomasyon.Entities.Base;
using FaturaOtomasyon.Entities.Entities;
using Microsoft.EntityFrameworkCore;

namespace FaturaOtomasyon.DataAccess.Context;

/// <summary>
/// Veritabanıyla konuşan ana sınıf. Her DbSet bir tabloyu temsil eder.
/// </summary>
public class AppDbContext : DbContext
{
    // Bağlantı ayarları dışarıdan (constructor ile) gelir.
    // Böylece bu sınıf bağlantı cümlesini bilmek zorunda kalmaz.
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Firma> Firmalar => Set<Firma>();
    public DbSet<Kategori> Kategoriler => Set<Kategori>();
    public DbSet<Fatura> Faturalar => Set<Fatura>();
    public DbSet<FaturaKalemi> FaturaKalemleri => Set<FaturaKalemi>();
    public DbSet<Belge> Belgeler => Set<Belge>();
    public DbSet<YapayZekaAnalizi> YapayZekaAnalizleri => Set<YapayZekaAnalizi>();
    public DbSet<DogrulamaUyarisi> DogrulamaUyarilari => Set<DogrulamaUyarisi>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configurations klasöründeki tüm IEntityTypeConfiguration sınıflarını otomatik bulup uygular.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    /// <summary>
    /// Kaydetmeden hemen önce tarih alanlarını otomatik doldurur.
    /// Bu sayede hiçbir ekranda "OlusturmaTarihi = DateTime.Now" yazmayı unutmak mümkün olmaz.
    /// Tüm varlıklar BaseEntity'den türediği için hepsini tek döngüde yakalayabiliyoruz.
    /// </summary>
    public override int SaveChanges()
    {
        TarihleriDoldur();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        TarihleriDoldur();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void TarihleriDoldur()
    {
        var simdi = DateTime.Now;

        foreach (var kayit in ChangeTracker.Entries<BaseEntity>())
        {
            if (kayit.State == EntityState.Added)
                kayit.Entity.OlusturmaTarihi = simdi;
            else if (kayit.State == EntityState.Modified)
                kayit.Entity.GuncellemeTarihi = simdi;
        }
    }
}
