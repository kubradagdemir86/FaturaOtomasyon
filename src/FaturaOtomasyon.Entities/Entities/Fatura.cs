using FaturaOtomasyon.Entities.Base;
using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.Entities.Entities;

/// <summary>
/// Projenin ana varlığı. Diğer tabloların çoğu buna bağlıdır.
/// </summary>
public class Fatura : BaseEntity
{
    // ---------- İlişkiler ----------
    public int FirmaId { get; set; }
    public Firma Firma { get; set; } = null!;

    public int? KategoriId { get; set; }
    public Kategori? Kategori { get; set; }

    // ---------- Fatura bilgileri ----------
    public string FaturaNo { get; set; } = string.Empty;

    /// <summary>e-Fatura / e-Arşiv faturalarındaki evrensel tekil numara. Mükerrer tespitinde kullanılır.</summary>
    public Guid? Ettn { get; set; }

    public DateTime FaturaTarihi { get; set; }
    public DateTime? SonOdemeTarihi { get; set; }

    // Para için her zaman decimal: double/float 0.1 + 0.2 gibi işlemlerde kuruş hatası yapar.
    public decimal AraToplam { get; set; }
    public decimal KdvTutari { get; set; }
    public decimal GenelToplam { get; set; }

    public string ParaBirimi { get; set; } = "TRY";
    public string? Notlar { get; set; }

    // ---------- KAPSÜLLEME örneği ----------
    // Durum dışarıdan doğrudan değiştirilemez ("private set").
    // Değiştirmenin tek yolu aşağıdaki metotlardır; böylece kurallar sınıfın içinde korunur.
    public FaturaDurumu Durum { get; private set; } = FaturaDurumu.Taslak;

    public void Onayla()
    {
        if (Durum != FaturaDurumu.Taslak)
            throw new InvalidOperationException("Sadece taslak durumundaki faturalar onaylanabilir.");
        Durum = FaturaDurumu.Onaylandi;
    }

    public void OdendiOlarakIsaretle()
    {
        if (Durum != FaturaDurumu.Onaylandi)
            throw new InvalidOperationException("Sadece onaylanmış faturalar ödendi olarak işaretlenebilir.");
        Durum = FaturaDurumu.Odendi;
    }

    public void IptalEt()
    {
        if (Durum == FaturaDurumu.Odendi)
            throw new InvalidOperationException("Ödenmiş bir fatura iptal edilemez.");
        Durum = FaturaDurumu.Iptal;
    }

    /// <summary>
    /// Kalem girildiyse toplamları kalemlerden hesaplar.
    /// Hesaplama mantığı faturanın kendi içinde olduğu için her ekran aynı sonucu alır.
    /// </summary>
    public void ToplamlariKalemlerdenHesapla()
    {
        if (Kalemler.Count == 0) return;

        AraToplam = Kalemler.Sum(k => k.AraTutar);
        KdvTutari = Kalemler.Sum(k => k.KdvTutari);
        GenelToplam = AraToplam + KdvTutari;
    }

    // ---------- Alt kayıtlar ----------
    public ICollection<FaturaKalemi> Kalemler { get; set; } = new List<FaturaKalemi>();
    public ICollection<DogrulamaUyarisi> Uyarilar { get; set; } = new List<DogrulamaUyarisi>();

    /// <summary>Elle girilen faturaların belgesi olmayabilir (0..1 ilişki).</summary>
    public Belge? Belge { get; set; }

    public override string ToString() => $"{FaturaNo} - {GenelToplam:N2} {ParaBirimi}";
}
