using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Entities;

namespace FaturaOtomasyon.Business.Services;

// Arayüz katmanı (formlar) servislerin kendisini değil, bu arayüzleri kullanır.
// Böylece formlar "nasıl yapıldığını" değil, sadece "ne yapılabildiğini" bilir.

public interface IFirmaService
{
    Task<List<Firma>> TumunuGetirAsync();
    Task<Firma> GetirAsync(int id);
    Task KaydetAsync(Firma firma);
    Task SilAsync(int id);
}

public interface IKategoriService
{
    Task<List<Kategori>> TumunuGetirAsync();
    Task KaydetAsync(Kategori kategori);
    Task SilAsync(int id);
}

public interface IBelgeAnalizService
{
    /// <summary>Okunmuş belgeden fatura alanlarını çıkarır. Belge zaten kayıtlıysa MukerrerKayitException fırlatır.</summary>
    Task<BelgeIslemeSonucu> AnalizEtAsync(BelgeOkumaSonucu okuma, CancellationToken iptal = default);
}

public interface IFaturaService
{
    Task<List<Fatura>> ListeleAsync(FaturaFiltresi filtre);
    Task<Fatura> DetayGetirAsync(int id);

    /// <summary>Kaydetmeden önce faturayı tüm kurallardan geçirir (ekranda canlı uyarı göstermek için).</summary>
    Task<DogrulamaRaporu> DogrulaAsync(Fatura fatura);

    /// <summary>Doğrular, hata yoksa onaylayıp kaydeder. Hata varsa DogrulamaException fırlatır.</summary>
    Task<DogrulamaRaporu> KaydetAsync(Fatura fatura);

    /// <summary>
    /// Belgeden oluşturulan faturayı; dosya kopyası, okunan metin ve yapay zekâ analizleriyle birlikte kaydeder.
    /// </summary>
    Task<DogrulamaRaporu> BelgeyleKaydetAsync(Fatura fatura, BelgeIslemeSonucu belge);

    Task SilAsync(int id);
    Task OdendiIsaretleAsync(int id);
    Task IptalEtAsync(int id);
}
