using FaturaOtomasyon.Entities.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaOtomasyon.DataAccess.Configurations;

public class KategoriConfiguration : IEntityTypeConfiguration<Kategori>
{
    public void Configure(EntityTypeBuilder<Kategori> builder)
    {
        builder.ToTable("Kategoriler");

        builder.Property(k => k.Ad).IsRequired().HasMaxLength(100);
        builder.Property(k => k.Aciklama).HasMaxLength(250);
        builder.HasIndex(k => k.Ad).IsUnique();

        // Başlangıç verisi (seed): veritabanı ilk oluşturulduğunda bu kategoriler hazır gelir.
        // Tarih sabit verilmeli; DateTime.Now yazılsaydı her migration'da "değişti" sanılırdı.
        var tarih = new DateTime(2026, 12, 19);
        builder.HasData(
            new Kategori { Id = 1, Ad = "Elektrik", Aciklama = "Elektrik faturaları", OlusturmaTarihi = tarih },
            new Kategori { Id = 2, Ad = "Su", Aciklama = "Su faturaları", OlusturmaTarihi = tarih },
            new Kategori { Id = 3, Ad = "Doğalgaz", Aciklama = "Doğalgaz ve ısınma faturaları", OlusturmaTarihi = tarih },
            new Kategori { Id = 4, Ad = "İletişim", Aciklama = "İnternet, telefon, GSM faturaları", OlusturmaTarihi = tarih },
            new Kategori { Id = 5, Ad = "Kira", Aciklama = "İşyeri kira bedelleri", OlusturmaTarihi = tarih },
            new Kategori { Id = 6, Ad = "Kırtasiye ve Ofis", Aciklama = "Kırtasiye, ofis malzemesi, sarf", OlusturmaTarihi = tarih },
            new Kategori { Id = 7, Ad = "Yazılım ve Lisans", Aciklama = "Yazılım, abonelik, bulut hizmetleri", OlusturmaTarihi = tarih },
            new Kategori { Id = 8, Ad = "Donanım", Aciklama = "Bilgisayar, elektronik ve demirbaş alımları", OlusturmaTarihi = tarih },
            new Kategori { Id = 9, Ad = "Ulaşım ve Yakıt", Aciklama = "Akaryakıt, kargo, taşımacılık", OlusturmaTarihi = tarih },
            new Kategori { Id = 10, Ad = "Yiyecek ve İçecek", Aciklama = "Market, restoran, yemek hizmetleri", OlusturmaTarihi = tarih },
            new Kategori { Id = 11, Ad = "Hizmet", Aciklama = "Danışmanlık, bakım, temizlik vb. hizmetler", OlusturmaTarihi = tarih },
            new Kategori { Id = 12, Ad = "Diğer", Aciklama = "Diğer giderler", OlusturmaTarihi = tarih }
        );
    }
}
