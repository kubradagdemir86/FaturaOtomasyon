using FaturaOtomasyon.Entities.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaOtomasyon.DataAccess.Configurations;

public class YapayZekaAnaliziConfiguration : IEntityTypeConfiguration<YapayZekaAnalizi>
{
    public void Configure(EntityTypeBuilder<YapayZekaAnalizi> builder)
    {
        builder.ToTable("YapayZekaAnalizleri");

        builder.Property(a => a.Saglayici).IsRequired().HasMaxLength(50);
        builder.Property(a => a.ModelAdi).HasMaxLength(100);
        builder.Property(a => a.GenelGuvenSkoru).HasPrecision(5, 4);
        builder.Property(a => a.HataMesaji).HasMaxLength(1000);
    }
}
