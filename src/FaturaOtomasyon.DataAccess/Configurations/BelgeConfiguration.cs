using FaturaOtomasyon.Entities.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaOtomasyon.DataAccess.Configurations;

public class BelgeConfiguration : IEntityTypeConfiguration<Belge>
{
    public void Configure(EntityTypeBuilder<Belge> builder)
    {
        builder.ToTable("Belgeler");

        builder.Property(b => b.OrijinalDosyaAdi).IsRequired().HasMaxLength(260);
        builder.Property(b => b.KayitYolu).IsRequired().HasMaxLength(500);
        builder.Property(b => b.DosyaHash).IsRequired().HasMaxLength(64).IsFixedLength();

        // Aynı dosya iki kez yüklenemez.
        builder.HasIndex(b => b.DosyaHash).IsUnique();

        // Belge 1 → N Yapay zekâ analizi.
        builder.HasMany(b => b.Analizler)
               .WithOne(a => a.Belge)
               .HasForeignKey(a => a.BelgeId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
