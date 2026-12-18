using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Entities;

namespace FaturaOtomasyon.Business.Dogrulama;

/// <summary>
/// Tüm doğrulama kurallarını sırayla çalıştırıp tek bir rapor üretir.
///
/// ÇOK BİÇİMLİLİK örneği: Bu sınıf elindeki listenin içinde hangi kuralların olduğunu bilmez.
/// Her birine sadece "DogrulaAsync" der; her kural kendi bildiği şekilde cevap verir.
/// </summary>
public class FaturaDogrulayici
{
    private readonly IEnumerable<IDogrulamaKurali> _kurallar;

    // DI kabı, kayıtlı tüm IDogrulamaKurali'ları bu parametreye liste olarak verir.
    public FaturaDogrulayici(IEnumerable<IDogrulamaKurali> kurallar)
    {
        _kurallar = kurallar;
    }

    public async Task<DogrulamaRaporu> DogrulaAsync(Fatura fatura)
    {
        var rapor = new DogrulamaRaporu();

        foreach (var kural in _kurallar)
        {
            var sonuclar = await kural.DogrulaAsync(fatura);
            rapor.Sonuclar.AddRange(sonuclar);
        }

        return rapor;
    }
}
