using FaturaOtomasyon.Entities.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaOtomasyon.DataAccess.Configurations;

public class DogrulamaUyarisiConfiguration : IEntityTypeConfiguration<DogrulamaUyarisi>
{
    public void Configure(EntityTypeBuilder<DogrulamaUyarisi> builder)
    {
        builder.ToTable("DogrulamaUyarilari");

        builder.Property(u => u.Mesaj).IsRequired().HasMaxLength(500);
    }
}
