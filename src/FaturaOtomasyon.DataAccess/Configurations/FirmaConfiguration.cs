using FaturaOtomasyon.Entities.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaOtomasyon.DataAccess.Configurations;

/// <summary>
/// Firmalar tablosunun ayarları (Fluent API).
/// Bu ayarları varlık sınıfına attribute olarak yazmak yerine burada tutuyoruz;
/// böylece Entities katmanı EF Core'dan habersiz ve sade kalıyor.
/// </summary>
public class FirmaConfiguration : IEntityTypeConfiguration<Firma>
{
    public void Configure(EntityTypeBuilder<Firma> builder)
    {
        builder.ToTable("Firmalar");

        builder.Property(f => f.Unvan).IsRequired().HasMaxLength(250);
        builder.Property(f => f.VergiNo).HasMaxLength(11);
        builder.Property(f => f.VergiDairesi).HasMaxLength(100);
        builder.Property(f => f.Adres).HasMaxLength(500);
        builder.Property(f => f.Telefon).HasMaxLength(20);
        builder.Property(f => f.Eposta).HasMaxLength(150);

        // Aynı vergi numarasıyla iki firma olamaz.
        // "Filtered index": VergiNo boş (NULL) olan firmalar bu kurala takılmaz.
        builder.HasIndex(f => f.VergiNo)
               .IsUnique()
               .HasFilter("[VergiNo] IS NOT NULL");
    }
}
