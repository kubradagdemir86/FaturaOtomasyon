using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.Business.BelgeIsleme;

/// <summary>
/// Bir belgeden metin çıkaran her yöntemin uyması gereken sözleşme (INTERFACE).
///
/// Üç farklı uygulaması var (POLYMORPHISM):
///   1. PdfMetinKatmaniCikarici : Bilgisayarda üretilmiş PDF'lerin içindeki hazır metni okur (hızlı, hatasız).
///   2. TaranmisPdfOcrCikarici  : Taranmış PDF'in sayfalarını resme çevirip OCR ile okur.
///   3. GoruntuOcrCikarici      : JPG / PNG fotoğrafları OCR ile okur.
///
/// BelgeOkuyucu hangisinin kullanılacağını bilmez; "bu dosya türünü destekleyenleri öncelik sırasıyla dene"
/// der. Yeni bir yöntem eklemek için yalnızca bu arayüzü uygulayan yeni bir sınıf yazıp DI'a kaydetmek yeter.
/// </summary>
public interface IMetinCikarici
{
    /// <summary>Ekranda gösterilecek yöntem adı.</summary>
    string Ad { get; }

    /// <summary>Aynı dosya türünü birden fazla yöntem destekliyorsa küçük sayı önce denenir.</summary>
    int Oncelik { get; }

    bool Destekler(BelgeTuru tur);

    Task<MetinCikarmaSonucu> CikarAsync(byte[] icerik, CancellationToken iptal = default);
}

/// <summary>Tek bir yöntemin ürettiği sonuç.</summary>
public record MetinCikarmaSonucu(string Metin, int SayfaSayisi, bool OcrKullanildi, float? OcrGuveni = null)
{
    public bool YeterliMi => Metin.Count(char.IsLetterOrDigit) >= MetinCikarmaSiniri.EnAzKarakter;
}
