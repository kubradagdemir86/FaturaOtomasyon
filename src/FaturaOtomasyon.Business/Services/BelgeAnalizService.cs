using System.Diagnostics;
using System.Text.RegularExpressions;
using FaturaOtomasyon.Business.Exceptions;
using FaturaOtomasyon.Business.YapayZeka;
using FaturaOtomasyon.DataAccess.Repositories.Abstract;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Entities;
using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.Business.Services;

/// <summary>
/// Okunmuş belgeyi kontrol ekranına hazır hale getirir:
///  1. Aynı belge daha önce kaydedilmiş mi? (yapay zekâ kotası boşa harcanmadan önce bakılır)
///  2. Alan çıkarıcıları sırayla dener: Gemini → olmazsa kural tabanlı.
///  3. Yapay zekânın cevabını belge metniyle KARŞILAŞTIRIR; metinde geçmeyen değere güvenmez.
///  4. Firma ve kategoriyi kayıtlı olanlarla eşleştirir.
/// </summary>
public class BelgeAnalizService : IBelgeAnalizService
{
    public const decimal DusukGuvenSiniri = 0.7m;

    private readonly IReadOnlyList<IFaturaAlanCikarici> _cikaricilar;
    private readonly IBelgeRepository _belgeRepository;
    private readonly IFirmaRepository _firmaRepository;
    private readonly IKategoriRepository _kategoriRepository;

    public BelgeAnalizService(IEnumerable<IFaturaAlanCikarici> cikaricilar, IBelgeRepository belgeRepository,
        IFirmaRepository firmaRepository, IKategoriRepository kategoriRepository)
    {
        _cikaricilar = cikaricilar.OrderBy(c => c.Oncelik).ToList();
        _belgeRepository = belgeRepository;
        _firmaRepository = firmaRepository;
        _kategoriRepository = kategoriRepository;
    }

    public async Task<BelgeIslemeSonucu> AnalizEtAsync(BelgeOkumaSonucu okuma, CancellationToken iptal = default)
    {
        await _belgeRepository.MukerrerseHataVerAsync(okuma.DosyaHash);

        var notlar = new List<DogrulamaSonucu>();
        if (!okuma.MetinBulunduMu)
        {
            notlar.Add(Not("Belgeden metin okunamadı; bilgileri elle girmeniz gerekiyor."));
            return new BelgeIslemeSonucu { Okuma = okuma, Notlar = notlar };
        }

        var kategoriler = await _kategoriRepository.TumunuGetirAsync();
        var kategoriAdlari = kategoriler.Select(k => k.Ad).ToList();
        var analizler = new List<YapayZekaAnalizi>();

        foreach (var cikarici in _cikaricilar)
        {
            if (!cikarici.HazirMi)
            {
                notlar.Add(Not($"{cikarici.Ad} kullanılamadı: API anahtarı tanımlı değil."));
                continue;
            }

            var sure = Stopwatch.StartNew();
            var analiz = new YapayZekaAnalizi { Saglayici = cikarici.Ad, ModelAdi = cikarici.ModelAdi };
            analizler.Add(analiz);
            try
            {
                var (oneri, ham) = await cikarici.CikarAsync(okuma.Metin, kategoriAdlari, iptal);
                analiz.HamYanitJson = ham;
                Temizle(oneri);
                FaturaNoDuzelt(oneri, okuma.Metin, notlar);
                MetinleKarsilastir(oneri, okuma.Metin, notlar);
                DusukGuvenleriEkle(oneri, notlar);

                analiz.BasariliMi = true;
                analiz.GenelGuvenSkoru = oneri.Guvenler.Count == 0 ? null : Math.Round(oneri.Guvenler.Values.Average(), 4);

                return new BelgeIslemeSonucu
                {
                    Okuma = okuma,
                    Oneri = oneri,
                    Saglayici = cikarici.Ad,
                    Analizler = analizler,
                    Notlar = notlar,
                    FirmaId = (await FirmaBulAsync(oneri))?.Id,
                    KategoriId = kategoriler.FirstOrDefault(k => k.Ad == oneri.KategoriAdi)?.Id
                };
            }
            catch (YapayZekaException ex)
            {
                analiz.HataMesaji = ex.Message;
                notlar.Add(Not($"{cikarici.Ad} kullanılamadı: {ex.Message}"));
            }
            finally
            {
                analiz.SureMs = (int)sure.ElapsedMilliseconds;
            }
        }

        return new BelgeIslemeSonucu { Okuma = okuma, Analizler = analizler, Notlar = notlar };
    }

    /// <summary>Boş, aşırı uzun veya imkânsız değerleri ayıklar (veritabanı sınırlarına uydurur).</summary>
    private static void Temizle(FaturaOnerisi o)
    {
        o.FirmaUnvani = Kisalt(o.FirmaUnvani, 250);
        o.VergiDairesi = Kisalt(o.VergiDairesi, 100);
        o.Adres = Kisalt(o.Adres, 500);
        o.FaturaNo = Kisalt(o.FaturaNo, 50);

        var hane = new string((o.VergiNo ?? "").Where(char.IsAsciiDigit).ToArray());
        o.VergiNo = hane.Length is 10 or 11 ? hane : null;

        o.AraToplam = Tutar(o.AraToplam);
        o.KdvTutari = Tutar(o.KdvTutari);
        o.GenelToplam = Tutar(o.GenelToplam);

        o.Kalemler.RemoveAll(k => string.IsNullOrWhiteSpace(k.Aciklama));
        foreach (var k in o.Kalemler) k.Aciklama = Kisalt(k.Aciklama, 500)!;

        static decimal? Tutar(decimal? t) => t is >= 0 and < 1_000_000_000_000m ? Math.Round(t.Value, 2) : null;
        static string? Kisalt(string? s, int uzunluk) =>
            string.IsNullOrWhiteSpace(s) ? null : s.Trim() is var t && t.Length > uzunluk ? t[..uzunluk] : t;
    }

    /// <summary>
    /// e-Fatura / e-Arşiv numarası her zaman 16 karakterdir (3 harf-rakam + yıl + 9 rakam). OCR iki tür hata yapar:
    /// başa fazladan karakter ekler ("0ODK2026…") ya da son haneleri boşlukla ayırır ("LZT202600000064 1").
    /// İkisi de düzeltilip bildirilir; eksik numara tamamlanamıyorsa yalnızca uyarı verilir.
    /// </summary>
    private static void FaturaNoDuzelt(FaturaOnerisi o, string metin, List<DogrulamaSonucu> notlar)
    {
        if (o.FaturaNo is not { } okunan) return;

        var no = Regex.Replace(okunan, @"\s", "");
        var fazla = Regex.Match(no, @"^.{1,2}([A-Z0-9]{3}20\d{2}[0-9]{9})$");
        if (fazla.Success)
            no = fazla.Groups[1].Value;
        else if (Regex.IsMatch(no, @"^[A-Z][A-Z0-9]{2}20\d{2}[0-9]{4,8}$"))   // e-Fatura biçiminde ama kısa
            no = EksikHaneleriBul(no, metin) ?? no;

        bool kisaKaldi = Regex.IsMatch(no, @"^[A-Z][A-Z0-9]{2}20\d{2}[0-9]{4,8}$");
        if (no == okunan && !kisaKaldi) return;

        o.FaturaNo = no;
        o.Guvenler[nameof(o.FaturaNo)] = 0.5m;
        notlar.Add(Not(kisaKaldi
            ? $"Fatura numarası '{no}' {no.Length} karakter okundu; e-Fatura numarası 16 karakterdir. Eksik hane olabilir, belgeye bakıp tamamlayın."
            : $"Fatura numarası '{okunan}' okundu, 16 karakter kuralına göre '{no}' yapıldı; belgeyle karşılaştırın.",
            nameof(o.FaturaNo)));
    }

    /// <summary>
    /// Belge metninde numaranın hemen ardından, aynı satırda boşlukla ayrılmış haneleri arar.
    /// Yalnızca toplam tam 16 karaktere ulaşıyorsa birleştirir; başka bir sayıyı numaraya eklemez.
    /// </summary>
    private static string? EksikHaneleriBul(string no, string metin)
    {
        const string bosluk = @"[ \t]?";
        var desen = string.Join(bosluk, no.ToCharArray())
            + $@"((?:{bosluk}[0-9]){{{16 - no.Length}}})(?![ \t]?[0-9]|[.,/][0-9])";
        var m = Regex.Match(metin, desen);
        return m.Success ? no + Regex.Replace(m.Groups[1].Value, @"\s", "") : null;
    }

    /// <summary>
    /// Yapay zekâ bazen gerçekte olmayan bir değeri kendinden emin biçimde yazabilir ("halüsinasyon").
    /// Bu yüzden önemli değerlerin belge metninde gerçekten geçip geçmediğine biz bakarız.
    /// </summary>
    private static void MetinleKarsilastir(FaturaOnerisi o, string metin, List<DogrulamaSonucu> notlar)
    {
        var duz = MetinAraclari.HarfRakam(metin);
        var tutarlar = MetinAraclari.Tutarlar(metin).ToHashSet();

        void Kontrol(string alan, string baslik, bool gecerli)
        {
            if (gecerli) return;
            o.Guvenler[alan] = 0.2m;
            notlar.Add(Not($"{baslik} belge metninde aynen bulunamadı; belgeyle karşılaştırın.", alan));
        }

        Kontrol(nameof(o.FaturaNo), "Fatura numarası",
            o.FaturaNo is null || duz.Contains(MetinAraclari.HarfRakam(o.FaturaNo)));
        Kontrol(nameof(o.VergiNo), "Vergi numarası", o.VergiNo is null || duz.Contains(o.VergiNo));
        Kontrol(nameof(o.AraToplam), "Ara toplam", o.AraToplam is not > 0 || tutarlar.Contains(o.AraToplam.Value));
        Kontrol(nameof(o.KdvTutari), "KDV tutarı", o.KdvTutari is not > 0 || tutarlar.Contains(o.KdvTutari.Value));
        Kontrol(nameof(o.GenelToplam), "Genel toplam", o.GenelToplam is not > 0 || tutarlar.Contains(o.GenelToplam.Value));

        // ETTN'de tek karakter hatası bile numarayı geçersiz kılar: metinde aynen yoksa hiç önerme.
        if (o.Ettn is { } ettn && !duz.Contains(MetinAraclari.HarfRakam(ettn.ToString())))
        {
            o.Ettn = null;
            notlar.Add(Not("ETTN tam okunamadığı için boş bırakıldı; isterseniz belgeden bakıp yazın.", nameof(o.Ettn)));
        }
    }

    private static void DusukGuvenleriEkle(FaturaOnerisi o, List<DogrulamaSonucu> notlar)
    {
        var alanlar = new (string Alan, string Baslik, bool Dolu)[]
        {
            (nameof(Fatura.Firma), "Firma", o.FirmaUnvani is not null),
            (nameof(o.FaturaNo), "Fatura numarası", o.FaturaNo is not null),
            (nameof(o.FaturaTarihi), "Fatura tarihi", o.FaturaTarihi is not null),
            (nameof(o.SonOdemeTarihi), "Son ödeme tarihi", o.SonOdemeTarihi is not null),
            (nameof(o.AraToplam), "Ara toplam", o.AraToplam is not null),
            (nameof(o.KdvTutari), "KDV tutarı", o.KdvTutari is not null),
            (nameof(o.GenelToplam), "Genel toplam", o.GenelToplam is not null),
        };

        foreach (var (alan, baslik, dolu) in alanlar)
        {
            if (!dolu) o.Guvenler.Remove(alan);   // Bulunamayan alanın güveni olmaz.
            else if (o.Guvenler.TryGetValue(alan, out var g) && g < DusukGuvenSiniri && notlar.All(n => n.AlanAdi != alan))
                notlar.Add(Not($"{baslik} düşük güvenle okundu (%{g * 100:0}); kontrol edin.", alan));
        }
        if (o.VergiNo is null) o.Guvenler.Remove(nameof(o.VergiNo));
    }

    private async Task<Firma?> FirmaBulAsync(FaturaOnerisi o)
    {
        if (o.VergiNo is not null && await _firmaRepository.VergiNoIleGetirAsync(o.VergiNo) is { } firma)
            return firma;
        if (o.FirmaUnvani is null) return null;

        // Vergi numarası eşleşmediyse ünvana bak; ama iki tarafta da farklı numara varsa bunlar ayrı firmadır.
        var aranan = MetinAraclari.HarfRakam(o.FirmaUnvani);
        return (await _firmaRepository.TumunuGetirAsync()).FirstOrDefault(f =>
            MetinAraclari.HarfRakam(f.Unvan) == aranan && (o.VergiNo is null || f.VergiNo is null));
    }

    private static DogrulamaSonucu Not(string mesaj, string? alan = null) => new()
    {
        Tur = UyariTuru.EksikBilgi, Seviye = UyariSeviyesi.Uyari, Mesaj = mesaj, AlanAdi = alan, KuralAdi = "Belge Analizi"
    };
}

internal static class BelgeRepositoryUzantilari
{
    /// <summary>Aynı dosya daha önce kaydedildiyse hangi faturada olduğunu söyleyen bir hata fırlatır.</summary>
    public static async Task MukerrerseHataVerAsync(this IBelgeRepository depo, string dosyaHash)
    {
        if (await depo.HashIleGetirAsync(dosyaHash) is { } belge)
            throw new MukerrerKayitException(
                $"Bu belge daha önce kaydedilmiş (Fatura No: {belge.Fatura?.FaturaNo ?? "-"}, " +
                $"kayıt tarihi: {belge.OlusturmaTarihi:dd.MM.yyyy HH:mm}).");
    }
}
