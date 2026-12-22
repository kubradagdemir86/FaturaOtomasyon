using FaturaOtomasyon.Entities.Entities;

namespace FaturaOtomasyon.Entities.DTOs;

/// <summary>
/// Belgeden çıkarılan fatura bilgileri. Henüz "fatura" değildir, yalnızca bir ÖNERİDİR:
/// kullanıcı kontrol edip onaylayana kadar veritabanına yazılmaz.
/// Bulunamayan alanlar null kalır; program tahmin yürütmez.
/// </summary>
public class FaturaOnerisi
{
    public string? FirmaUnvani { get; set; }
    public string? VergiNo { get; set; }
    public string? VergiDairesi { get; set; }
    public string? Adres { get; set; }

    public string? FaturaNo { get; set; }
    public Guid? Ettn { get; set; }
    public DateTime? FaturaTarihi { get; set; }
    public DateTime? SonOdemeTarihi { get; set; }

    public decimal? AraToplam { get; set; }
    public decimal? KdvTutari { get; set; }
    public decimal? GenelToplam { get; set; }
    public string ParaBirimi { get; set; } = "TRY";

    public string? KategoriAdi { get; set; }
    public List<FaturaKalemi> Kalemler { get; set; } = new();

    /// <summary>Alan adı → 0-1 arası güven. Anahtarlar Fatura sınıfındaki alan adlarıyla aynıdır.</summary>
    public Dictionary<string, decimal> Guvenler { get; } = new();

    /// <summary>İstenen temel alanlardan kaç tanesi bulundu?</summary>
    public int BulunanAlanSayisi => new object?[]
        { FirmaUnvani, FaturaNo, FaturaTarihi, SonOdemeTarihi, AraToplam, KdvTutari, GenelToplam }.Count(a => a is not null);

    public const int TemelAlanSayisi = 7;
}

/// <summary>Bir belgenin okunması ve analizinin tüm sonucu; kontrol ekranına bu nesne gider.</summary>
public class BelgeIslemeSonucu
{
    public required BelgeOkumaSonucu Okuma { get; init; }
    public FaturaOnerisi Oneri { get; init; } = new();

    /// <summary>Alanları dolduran yöntem: "Gemini", "Kural tabanlı" ya da hiçbiri çalışmadıysa null.</summary>
    public string? Saglayici { get; init; }

    /// <summary>Denenen tüm analizler (başarısız olanlar dahil). Fatura kaydedilince veritabanına yazılır.</summary>
    public List<YapayZekaAnalizi> Analizler { get; init; } = new();

    /// <summary>Öneri kayıtlı bir firmayla / kategoriyle eşleştiyse Id'si.</summary>
    public int? FirmaId { get; init; }
    public int? KategoriId { get; init; }

    /// <summary>Kullanıcıya gösterilecek uyarılar (düşük güven, okunamayan alan, yedek yönteme geçiş...).</summary>
    public List<DogrulamaSonucu> Notlar { get; init; } = new();

    /// <summary>Öneriden, kontrol ekranında düzenlenecek yeni bir fatura nesnesi üretir.</summary>
    public Fatura TaslakOlustur()
    {
        var o = Oneri;
        var fatura = new Fatura
        {
            FirmaId = FirmaId ?? 0,
            KategoriId = KategoriId,
            FaturaNo = o.FaturaNo ?? string.Empty,
            Ettn = o.Ettn,
            FaturaTarihi = o.FaturaTarihi ?? default,
            SonOdemeTarihi = o.SonOdemeTarihi,
            AraToplam = o.AraToplam ?? 0,
            KdvTutari = o.KdvTutari ?? 0,
            GenelToplam = o.GenelToplam ?? 0,
            ParaBirimi = o.ParaBirimi
        };

        // Firma kayıtlı değilse, fatura kaydedilirken yeni firma olarak eklenecek.
        if (FirmaId is null && o.FirmaUnvani is not null)
            fatura.Firma = new Firma
            {
                Unvan = o.FirmaUnvani, VergiNo = o.VergiNo, VergiDairesi = o.VergiDairesi, Adres = o.Adres
            };

        foreach (var k in o.Kalemler)
            fatura.Kalemler.Add(new FaturaKalemi
            {
                Aciklama = k.Aciklama, Miktar = k.Miktar, BirimFiyat = k.BirimFiyat, KdvOrani = k.KdvOrani
            });
        return fatura;
    }
}
