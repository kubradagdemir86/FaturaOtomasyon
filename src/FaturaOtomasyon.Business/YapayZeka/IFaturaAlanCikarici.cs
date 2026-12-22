using FaturaOtomasyon.Entities.DTOs;

namespace FaturaOtomasyon.Business.YapayZeka;

/// <summary>
/// Belge metninden fatura alanlarını (firma, tarih, tutar...) ayıran yöntemlerin ortak arayüzü.
/// İki uygulaması var: Gemini (asıl) ve kural tabanlı (internet / anahtar yoksa yedek).
/// </summary>
public interface IFaturaAlanCikarici
{
    string Ad { get; }
    string? ModelAdi { get; }

    /// <summary>Küçük olan önce denenir.</summary>
    int Oncelik { get; }

    /// <summary>Kullanılabilir mi? (Gemini için: API anahtarı tanımlı mı?)</summary>
    bool HazirMi { get; }

    Task<AlanCikarmaSonucu> CikarAsync(string metin, IReadOnlyList<string> kategoriler, CancellationToken iptal = default);
}

/// <param name="Oneri">Bulunan alanlar.</param>
/// <param name="HamYanit">Yapay zekânın döndürdüğü JSON (denetim için saklanır).</param>
public record AlanCikarmaSonucu(FaturaOnerisi Oneri, string? HamYanit = null);
