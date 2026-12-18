using FaturaOtomasyon.Entities.Base;

namespace FaturaOtomasyon.Entities.Entities;

/// <summary>Faturadaki tek bir satır (ürün veya hizmet).</summary>
public class FaturaKalemi : BaseEntity
{
    public int FaturaId { get; set; }
    public Fatura Fatura { get; set; } = null!;

    public string Aciklama { get; set; } = string.Empty;
    public decimal Miktar { get; set; } = 1;
    public decimal BirimFiyat { get; set; }

    /// <summary>Yüzde olarak KDV oranı: 0, 1, 10 veya 20.</summary>
    public decimal KdvOrani { get; set; } = 20;

    // Bu iki özelliğin "set"i yok: her seferinde hesaplanır, veritabanına yazılmaz.
    // Böylece "Miktar × BirimFiyat" ile "Tutar" hiçbir zaman birbirini tutmaz hale gelemez.
    public decimal AraTutar => Math.Round(Miktar * BirimFiyat, 2);
    public decimal KdvTutari => Math.Round(AraTutar * KdvOrani / 100m, 2);
}
