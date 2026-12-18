using FaturaOtomasyon.Entities.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaOtomasyon.DataAccess.Configurations;

public class FaturaConfiguration : IEntityTypeConfiguration<Fatura>
{
    public void Configure(EntityTypeBuilder<Fatura> builder)
    {
        builder.ToTable("Faturalar");

        builder.Property(f => f.FaturaNo).IsRequired().HasMaxLength(50);
        builder.Property(f => f.ParaBirimi).IsRequired().HasMaxLength(3).IsFixedLength();
        builder.Property(f => f.Notlar).HasMaxLength(1000);

        // Tarihlerin saat kısmı anlamsız; SQL'de sadece "date" olarak saklanır.
        builder.Property(f => f.FaturaTarihi).HasColumnType("date");
        builder.Property(f => f.SonOdemeTarihi).HasColumnType("date");

        // Para alanları: toplam 18 hane, virgülden sonra 2 hane.
        builder.Property(f => f.AraToplam).HasPrecision(18, 2);
        builder.Property(f => f.KdvTutari).HasPrecision(18, 2);
        builder.Property(f => f.GenelToplam).HasPrecision(18, 2);

        // ---------- Mükerrer kaydı veritabanı seviyesinde engelleyen indeksler ----------
        // Aynı firmanın aynı numaralı ikinci faturası kaydedilemez.
        builder.HasIndex(f => new { f.FirmaId, f.FaturaNo }).IsUnique();
        // Aynı ETTN iki kez kaydedilemez (ETTN'si olmayan faturalar hariç).
        builder.HasIndex(f => f.Ettn).IsUnique().HasFilter("[Ettn] IS NOT NULL");
        // Tarihe göre listeleme ve raporlar hızlı çalışsın diye.
        builder.HasIndex(f => f.FaturaTarihi);

        // ---------- İlişkiler ----------
        // Firma 1 → N Fatura. Faturası olan firma silinemez (Restrict).
        builder.HasOne(f => f.Firma)
               .WithMany(fi => fi.Faturalar)
               .HasForeignKey(f => f.FirmaId)
               .OnDelete(DeleteBehavior.Restrict);

        // Kategori 1 → N Fatura. Kategori silinirse faturanın kategorisi boşalır (SetNull).
        builder.HasOne(f => f.Kategori)
               .WithMany(k => k.Faturalar)
               .HasForeignKey(f => f.KategoriId)
               .OnDelete(DeleteBehavior.SetNull);

        // Fatura 1 → N Kalem. Fatura silinince kalemleri de silinir (Cascade).
        builder.HasMany(f => f.Kalemler)
               .WithOne(k => k.Fatura)
               .HasForeignKey(k => k.FaturaId)
               .OnDelete(DeleteBehavior.Cascade);

        // Fatura 1 → N Uyarı.
        builder.HasMany(f => f.Uyarilar)
               .WithOne(u => u.Fatura)
               .HasForeignKey(u => u.FaturaId)
               .OnDelete(DeleteBehavior.Cascade);

        // Fatura 1 → 0..1 Belge.
        builder.HasOne(f => f.Belge)
               .WithOne(b => b.Fatura)
               .HasForeignKey<Belge>(b => b.FaturaId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
