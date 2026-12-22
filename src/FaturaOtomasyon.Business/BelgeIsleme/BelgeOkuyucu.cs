using System.Diagnostics;
using System.Security.Cryptography;
using FaturaOtomasyon.Business.Exceptions;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.Business.BelgeIsleme;

public interface IBelgeOkuyucu
{
    /// <summary>Dosyayı okur, türünü belirler ve içindeki metni en uygun yöntemle çıkarır.</summary>
    Task<BelgeOkumaSonucu> OkuAsync(string dosyaYolu, CancellationToken iptal = default);
}

/// <summary>
/// Belge okuma işleminin yöneticisi.
///  1. Dosyayı doğrular (var mı, boyutu uygun mu, gerçekten PDF/JPG/PNG mi?).
///  2. SHA-256 özetini hesaplar (aynı belgenin tekrar yüklenmesini yakalamak için).
///  3. Dosya türünü destekleyen çıkarıcıları öncelik sırasıyla dener; yeterli metin bulan ilkinde durur.
///     Örn. PDF: önce "metin katmanı", metin çıkmazsa (taranmış PDF) "OCR".
/// </summary>
public class BelgeOkuyucu : IBelgeOkuyucu
{
    public const long EnBuyukDosyaBoyutu = 20 * 1024 * 1024;   // 20 MB

    private readonly IReadOnlyList<IMetinCikarici> _cikaricilar;

    // DI, IMetinCikarici arayüzüyle kayıtlı tüm sınıfları bu listeye koyar.
    public BelgeOkuyucu(IEnumerable<IMetinCikarici> cikaricilar) =>
        _cikaricilar = cikaricilar.OrderBy(c => c.Oncelik).ToList();

    public async Task<BelgeOkumaSonucu> OkuAsync(string dosyaYolu, CancellationToken iptal = default)
    {
        var dosya = new FileInfo(dosyaYolu);
        if (!dosya.Exists)
            throw new BelgeOkumaException($"Dosya bulunamadı: {dosyaYolu}");
        if (dosya.Length == 0)
            throw new BelgeOkumaException("Dosya boş.");
        if (dosya.Length > EnBuyukDosyaBoyutu)
            throw new BelgeOkumaException($"Dosya çok büyük ({dosya.Length / 1024 / 1024} MB). En fazla 20 MB olabilir.");

        var icerik = await File.ReadAllBytesAsync(dosyaYolu, iptal);
        var notlar = new List<string>();

        var tur = DosyaTuruTanimlayici.Belirle(icerik)
                  ?? throw new BelgeOkumaException("Desteklenmeyen dosya. Yalnızca PDF, JPG ve PNG dosyaları okunabilir.");

        var uzantiTuru = DosyaTuruTanimlayici.UzantidanBelirle(dosya.Extension);
        if (uzantiTuru != tur)
            notlar.Add($"Dosya uzantısı ({dosya.Extension}) içeriğiyle uyuşmuyor; içerik {tur} olarak okundu.");

        var hash = Convert.ToHexString(SHA256.HashData(icerik));
        var sure = Stopwatch.StartNew();

        var adaylar = _cikaricilar.Where(c => c.Destekler(tur)).ToList();
        if (adaylar.Count == 0)
            throw new BelgeOkumaException($"{tur} türü için tanımlı bir okuma yöntemi yok.");

        MetinCikarmaSonucu? sonuc = null;
        IMetinCikarici? kullanilan = null;
        for (int i = 0; i < adaylar.Count; i++)
        {
            kullanilan = adaylar[i];
            sonuc = await kullanilan.CikarAsync(icerik, iptal);
            if (sonuc.YeterliMi) break;

            if (i < adaylar.Count - 1)
                notlar.Add($"{kullanilan.Ad} ile metin bulunamadı (belge taranmış olabilir); {adaylar[i + 1].Ad} kullanıldı.");
        }
        sure.Stop();

        if (!sonuc!.YeterliMi)
            notlar.Add("Belgeden okunabilir metin çıkarılamadı. Görüntü bulanık, çok küçük veya eğik olabilir.");
        if (sonuc.OcrKullanildi && sonuc.OcrGuveni < 0.6f)
            notlar.Add("OCR okuma güveni düşük; rakamları belgeden kontrol etmeniz önerilir.");
        if (tur == BelgeTuru.Pdf && sonuc.OcrKullanildi && sonuc.SayfaSayisi > 5)
            notlar.Add($"Belge {sonuc.SayfaSayisi} sayfa; yalnızca ilk 5 sayfa OCR ile okundu.");

        return new BelgeOkumaSonucu
        {
            DosyaAdi = dosya.Name,
            BelgeTuru = tur,
            DosyaBoyutu = dosya.Length,
            DosyaHash = hash,
            Icerik = icerik,
            // Tesseract satır sonu olarak "\n" kullanır; Windows kutuları "\r\n" bekler.
            Metin = sonuc.Metin.ReplaceLineEndings(),
            OcrKullanildiMi = sonuc.OcrKullanildi,
            Yontem = kullanilan!.Ad,
            SayfaSayisi = sonuc.SayfaSayisi,
            OcrGuveni = sonuc.OcrGuveni,
            SureMs = sure.ElapsedMilliseconds,
            OnizlemePng = OnizlemeOlustur(icerik, tur),
            Notlar = notlar
        };
    }

    private static byte[]? OnizlemeOlustur(byte[] icerik, BelgeTuru tur)
    {
        try
        {
            return tur == BelgeTuru.Pdf ? PdfGoruntuleyici.SayfayiPngYap(icerik, 0, 110) : icerik;
        }
        catch (BelgeOkumaException)
        {
            return null;   // Önizleme olmasa da metin gösterilebilir.
        }
    }
}

/// <summary>
/// Dosya türünü uzantıya değil, dosyanın ilk baytlarına ("sihirli sayı") bakarak belirler.
/// Böylece adı ".pdf" yapılmış bir .exe dosyası PDF sanılmaz.
/// </summary>
public static class DosyaTuruTanimlayici
{
    public static BelgeTuru? Belirle(byte[] icerik)
    {
        if (BasliyorMu(icerik, 0x25, 0x50, 0x44, 0x46)) return BelgeTuru.Pdf;                       // %PDF
        if (BasliyorMu(icerik, 0xFF, 0xD8, 0xFF)) return BelgeTuru.Jpg;                             // JPEG
        if (BasliyorMu(icerik, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A)) return BelgeTuru.Png; // PNG
        return null;
    }

    public static BelgeTuru? UzantidanBelirle(string uzanti) => uzanti.ToLowerInvariant() switch
    {
        ".pdf" => BelgeTuru.Pdf,
        ".jpg" or ".jpeg" => BelgeTuru.Jpg,
        ".png" => BelgeTuru.Png,
        _ => null
    };

    private static bool BasliyorMu(byte[] icerik, params byte[] imza) =>
        icerik.Length >= imza.Length && icerik.AsSpan(0, imza.Length).SequenceEqual(imza);
}
