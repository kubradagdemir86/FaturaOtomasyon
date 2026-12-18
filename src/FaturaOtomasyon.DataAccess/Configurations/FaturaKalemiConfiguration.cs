using FaturaOtomasyon.Entities.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaOtomasyon.DataAccess.Configurations;

public class FaturaKalemiConfiguration : IEntityTypeConfiguration<FaturaKalemi>
{
    public void Configure(EntityTypeBuilder<FaturaKalemi> builder)
    {
        builder.ToTable("FaturaKalemleri");

        builder.Property(k => k.Aciklama).IsRequired().HasMaxLength(500);
        builder.Property(k => k.Miktar).HasPrecision(18, 3);
        builder.Property(k => k.BirimFiyat).HasPrecision(18, 4);
        builder.Property(k => k.KdvOrani).HasPrecision(5, 2);

        // AraTutar ve KdvTutari hesaplanan özellikler; tabloda sütunları olmaz.
        builder.Ignore(k => k.AraTutar);
        builder.Ignore(k => k.KdvTutari);
    }
}
