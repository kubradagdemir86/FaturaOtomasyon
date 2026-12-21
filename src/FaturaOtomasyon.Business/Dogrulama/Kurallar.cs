using FaturaOtomasyon.Business.Yardimcilar;
using FaturaOtomasyon.DataAccess.Repositories.Abstract;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Entities;
using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.Business.Dogrulama;

// Her kural ayrı bir sınıf. Yeni bir kural eklemek için:
//   1) DogrulamaKuraliBase'den türeyen yeni bir sınıf yaz,
//   2) IsKatmaniKayitlari.cs'te bir satırla kaydet.
// FaturaDogrulayici'ye dokunmaya gerek yok (ÇOK BİÇİMLİLİK sayesinde).

/// <summary>Olmazsa olmaz alanlar dolu mu?</summary>
public class ZorunluAlanKurali : DogrulamaKuraliBase
{
    public override string KuralAdi => "Zorunlu Alanlar";

    protected override IEnumerable<DogrulamaSonucu> Dogrula(Fatura f)
    {
        // "yield return": sonuçları bir listeye doldurmadan tek tek döndürür.
        if (f.FirmaId == 0 && string.IsNullOrWhiteSpace(f.Firma?.Unvan))
            yield return Hata(UyariTuru.EksikBilgi, "Firma seçilmedi.", nameof(f.Firma));

        if (string.IsNullOrWhiteSpace(f.FaturaNo))
            yield return Hata(UyariTuru.EksikBilgi, "Fatura numarası boş.", nameof(f.FaturaNo));

        if (f.FaturaTarihi == default)
            yield return Hata(UyariTuru.EksikBilgi, "Fatura tarihi girilmedi.", nameof(f.FaturaTarihi));

        if (f.GenelToplam <= 0)
            yield return Hata(UyariTuru.EksikBilgi, "Genel toplam sıfırdan büyük olmalı.", nameof(f.GenelToplam));

        if (f.SonOdemeTarihi is null)
            yield return Bilgi(UyariTuru.EksikBilgi, "Son ödeme tarihi girilmedi.", nameof(f.SonOdemeTarihi));

        if (f.KategoriId is null)
            yield return Bilgi(UyariTuru.EksikBilgi, "Kategori seçilmedi.", nameof(f.KategoriId));
    }
}

/// <summary>Ara toplam + KDV = Genel toplam mı?</summary>
public class TutarTutarliligiKurali : DogrulamaKuraliBase
{
    public override string KuralAdi => "Tutar Tutarlılığı";

    protected override IEnumerable<DogrulamaSonucu> Dogrula(Fatura f)
    {
        if (f.AraToplam < 0 || f.KdvTutari < 0)
            yield return Hata(UyariTuru.Tutarsizlik, "Tutarlar negatif olamaz.", nameof(f.AraToplam));

        if (f.GenelToplam <= 0) yield break; // Zaten ZorunluAlanKurali yakalıyor.

        var beklenen = f.AraToplam + f.KdvTutari;
        var fark = f.GenelToplam - beklenen;

        // Fark kaydı ENGELLEMEZ, yalnızca uyarır: bazı gerçek faturalarda toplam bilerek tutmaz.
        //  - Fark artıysa: KDV dışında ek vergi olabilir (ör. iletişim faturalarındaki ÖİV).
        //  - Fark eksiyse: KDV tevkifatı ya da indirim olabilir.
        if (Math.Abs(fark) > Tolerans)
        {
            var olasiSebep = fark > 0
                ? "Faturada ÖİV gibi ek bir vergi olabilir"
                : "Faturada KDV tevkifatı veya indirim olabilir";
            yield return Uyari(UyariTuru.Tutarsizlik,
                $"Ara toplam ({f.AraToplam:N2}) + KDV ({f.KdvTutari:N2}) = {beklenen:N2}, " +
                $"ancak genel toplam {f.GenelToplam:N2}. Fark: {Math.Abs(fark):N2}. " +
                $"{olasiSebep}; lütfen faturadan kontrol edin.",
                nameof(f.GenelToplam));
        }
    }
}

/// <summary>KDV oranı Türkiye'de geçerli oranlardan biri mi? (%0, %1, %10, %20)</summary>
public class KdvOraniKurali : DogrulamaKuraliBase
{
    public override string KuralAdi => "KDV Oranı";

    // HashSet: "içinde var mı?" sorusunu çok hızlı cevaplayan koleksiyon.
    private static readonly HashSet<decimal> GecerliOranlar = new() { 0m, 1m, 10m, 20m };

    protected override IEnumerable<DogrulamaSonucu> Dogrula(Fatura f)
    {
        if (f.AraToplam <= 0 || f.KdvTutari <= 0) yield break;

        var oran = Math.Round(f.KdvTutari / f.AraToplam * 100m, 1);
        bool gecerliyeYakin = GecerliOranlar.Any(g => Math.Abs(g - oran) <= 0.6m);

        if (!gecerliyeYakin)
            yield return Uyari(UyariTuru.Tutarsizlik,
                $"Hesaplanan KDV oranı %{oran}. Geçerli oranlar %1, %10, %20. " +
                "Fatura birden fazla oran içeriyor olabilir; kontrol edin.",
                nameof(f.KdvTutari));
    }
}

/// <summary>Tarihler mantıklı mı? Vadesi yaklaşıyor mu?</summary>
public class TarihKurali : DogrulamaKuraliBase
{
    public override string KuralAdi => "Tarih Kontrolü";

    protected override IEnumerable<DogrulamaSonucu> Dogrula(Fatura f)
    {
        if (f.FaturaTarihi == default) yield break;

        var bugun = DateTime.Today;

        if (f.FaturaTarihi.Date > bugun)
            yield return Hata(UyariTuru.Tutarsizlik, "Fatura tarihi gelecekte olamaz.", nameof(f.FaturaTarihi));

        if (f.FaturaTarihi.Date < bugun.AddYears(-5))
            yield return Uyari(UyariTuru.Tutarsizlik, "Fatura tarihi 5 yıldan eski. Doğru okunduğundan emin olun.",
                nameof(f.FaturaTarihi));

        if (f.SonOdemeTarihi is { } vade)
        {
            if (vade.Date < f.FaturaTarihi.Date)
                yield return Hata(UyariTuru.Tutarsizlik, "Son ödeme tarihi fatura tarihinden önce olamaz.",
                    nameof(f.SonOdemeTarihi));

            bool odenmemis = f.Durum is FaturaDurumu.Taslak or FaturaDurumu.Onaylandi;
            var kalanGun = (vade.Date - bugun).Days;

            if (odenmemis && kalanGun < 0)
                yield return Uyari(UyariTuru.VadeYaklasiyor, $"Vadesi {-kalanGun} gün önce geçti.",
                    nameof(f.SonOdemeTarihi));
            else if (odenmemis && kalanGun <= 7)
                yield return Bilgi(UyariTuru.VadeYaklasiyor, $"Vadesine {kalanGun} gün kaldı.",
                    nameof(f.SonOdemeTarihi));
        }
    }
}

/// <summary>Firmanın vergi numarası algoritmik olarak geçerli mi?</summary>
public class VergiNoKurali : DogrulamaKuraliBase
{
    public override string KuralAdi => "Vergi Numarası";

    protected override IEnumerable<DogrulamaSonucu> Dogrula(Fatura f)
    {
        var vergiNo = f.Firma?.VergiNo;
        if (string.IsNullOrWhiteSpace(vergiNo)) yield break;

        if (!VergiNoDogrulayici.GecerliMi(vergiNo))
            yield return Uyari(UyariTuru.Tutarsizlik,
                $"Vergi numarası ({vergiNo}) geçersiz görünüyor. Yanlış okunmuş olabilir.", "VergiNo");
    }
}

/// <summary>Kalem girildiyse kalemlerin toplamı faturanın ara toplamını tutuyor mu?</summary>
public class KalemToplamiKurali : DogrulamaKuraliBase
{
    public override string KuralAdi => "Kalem Toplamı";

    protected override IEnumerable<DogrulamaSonucu> Dogrula(Fatura f)
    {
        if (f.Kalemler.Count == 0) yield break;

        var kalemToplami = f.Kalemler.Sum(k => k.AraTutar);
        if (Math.Abs(kalemToplami - f.AraToplam) > Tolerans)
            yield return Uyari(UyariTuru.Tutarsizlik,
                $"Kalemlerin toplamı ({kalemToplami:N2}) ara toplamla ({f.AraToplam:N2}) uyuşmuyor.",
                nameof(f.AraToplam));
    }
}

/// <summary>
/// Bu fatura daha önce kaydedilmiş mi?
/// Veritabanına sorması gerektiği için async metodu doğrudan ezer (override).
/// </summary>
public class MukerrerFaturaKurali : DogrulamaKuraliBase
{
    private readonly IFaturaRepository _faturaRepository;

    // Kural, ihtiyaç duyduğu repository'yi constructor'dan alır (Dependency Injection).
    public MukerrerFaturaKurali(IFaturaRepository faturaRepository)
    {
        _faturaRepository = faturaRepository;
    }

    public override string KuralAdi => "Mükerrer Fatura";

    public override async Task<IEnumerable<DogrulamaSonucu>> DogrulaAsync(Fatura f)
    {
        var sonuclar = new List<DogrulamaSonucu>();

        if (f.Ettn is { } ettn && await _faturaRepository.EttnVarMiAsync(ettn, f.Id))
            sonuclar.Add(Hata(UyariTuru.Mukerrer, $"Bu ETTN ({ettn}) ile kayıtlı bir fatura zaten var.", nameof(f.Ettn)));

        // Yeni (henüz kaydedilmemiş) firmanın önceki faturası olamaz; firma kontrolleri atlanır.
        var firmaId = f.FirmaId != 0 ? f.FirmaId : f.Firma?.Id ?? 0;
        if (firmaId == 0) return sonuclar;

        if (!string.IsNullOrWhiteSpace(f.FaturaNo) &&
            await _faturaRepository.AyniNumaraVarMiAsync(firmaId, f.FaturaNo.Trim(), f.Id))
        {
            sonuclar.Add(Hata(UyariTuru.Mukerrer,
                $"Bu firmaya ait {f.FaturaNo} numaralı fatura zaten kayıtlı.", nameof(f.FaturaNo)));
        }
        else if (f.FaturaTarihi != default && f.GenelToplam > 0)
        {
            var benzerler = await _faturaRepository.BenzerleriGetirAsync(firmaId, f.FaturaTarihi, f.GenelToplam, f.Id);
            if (benzerler.Count > 0)
                sonuclar.Add(Uyari(UyariTuru.Mukerrer,
                    $"Aynı firma, tarih ve tutarda başka fatura var (No: {string.Join(", ", benzerler.Select(b => b.FaturaNo))}). " +
                    "Mükerrer olabilir.", nameof(f.FaturaNo)));
        }

        return sonuclar;
    }
}
