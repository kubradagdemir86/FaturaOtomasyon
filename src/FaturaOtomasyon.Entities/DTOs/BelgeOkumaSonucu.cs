using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.Entities.DTOs;

/// <summary>
/// Bir belgeden (PDF / JPG / PNG) metin çıkarma işleminin sonucu.
/// Metin yapay zekâya gönderilir; fatura onaylanınca dosyanın kendisi (Icerik) belge deposuna yazılır.
/// </summary>
public class BelgeOkumaSonucu
{
    public string DosyaAdi { get; init; } = "";
    public BelgeTuru BelgeTuru { get; init; }
    public long DosyaBoyutu { get; init; }

    /// <summary>Dosyanın SHA-256 özeti. Aynı dosya ikinci kez yüklenirse bu değer aynı olur (mükerrer belge kontrolü).</summary>
    public string DosyaHash { get; init; } = "";

    /// <summary>Dosyanın baytları. Kaynak dosya sonradan silinse bile okunan belge kaydedilebilir.</summary>
    public byte[] Icerik { get; init; } = Array.Empty<byte>();

    /// <summary>Belgeden çıkarılan ham metin.</summary>
    public string Metin { get; init; } = "";

    /// <summary>Metin OCR ile mi okundu (true), yoksa PDF'in içindeki hazır metinden mi alındı (false)?</summary>
    public bool OcrKullanildiMi { get; init; }

    /// <summary>Kullanılan yöntemin okunabilir adı, ör. "PDF metin katmanı" veya "OCR (Tesseract)".</summary>
    public string Yontem { get; init; } = "";

    public int SayfaSayisi { get; init; }

    /// <summary>OCR'ın kendi okumasına ne kadar güvendiği (0–1). OCR kullanılmadıysa null.</summary>
    public float? OcrGuveni { get; init; }

    public long SureMs { get; init; }

    /// <summary>Ekranda göstermek için ilk sayfanın PNG görüntüsü.</summary>
    public byte[]? OnizlemePng { get; init; }

    /// <summary>İşlem sırasında kullanıcıya iletilecek bilgi notları.</summary>
    public List<string> Notlar { get; init; } = new();

    /// <summary>Belgede anlamlı miktarda metin bulundu mu?</summary>
    public bool MetinBulunduMu => Metin.Count(char.IsLetterOrDigit) >= MetinCikarmaSiniri.EnAzKarakter;
}

/// <summary>"Anlamlı metin" sayılmak için gereken en az harf/rakam sayısı (tek yerde tanımlı).</summary>
public static class MetinCikarmaSiniri
{
    public const int EnAzKarakter = 20;
}
