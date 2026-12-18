using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Entities;
using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.Business.Dogrulama;

/// <summary>
/// Her doğrulama kuralının uyması gereken sözleşme (INTERFACE).
/// FaturaDogrulayici sadece bu arayüzü tanır; hangi kuralların var olduğunu bilmez.
/// </summary>
public interface IDogrulamaKurali
{
    string KuralAdi { get; }
    Task<IEnumerable<DogrulamaSonucu>> DogrulaAsync(Fatura fatura);
}

/// <summary>
/// Kuralların ortak atası (ABSTRACT CLASS).
/// Arayüzden farkı: ortak kodu (Hata/Uyari/Bilgi yardımcıları) burada bir kez yazabiliyoruz.
/// </summary>
public abstract class DogrulamaKuraliBase : IDogrulamaKurali
{
    /// <summary>"abstract": her kural kendi adını vermek ZORUNDA.</summary>
    public abstract string KuralAdi { get; }

    /// <summary>
    /// Varsayılan olarak senkron Dogrula() metodunu çağırır.
    /// Veritabanına sorması gereken kurallar (ör. mükerrer kontrolü) bu metodu "override" eder.
    /// </summary>
    public virtual Task<IEnumerable<DogrulamaSonucu>> DogrulaAsync(Fatura fatura) =>
        Task.FromResult(Dogrula(fatura));

    /// <summary>Senkron kurallar sadece bu metodu ezer (override).</summary>
    protected virtual IEnumerable<DogrulamaSonucu> Dogrula(Fatura fatura) =>
        Enumerable.Empty<DogrulamaSonucu>();

    // ---------- Sonuç üretmeyi kolaylaştıran yardımcılar ----------
    protected DogrulamaSonucu Hata(UyariTuru tur, string mesaj, string? alan = null) =>
        Olustur(UyariSeviyesi.Hata, tur, mesaj, alan);

    protected DogrulamaSonucu Uyari(UyariTuru tur, string mesaj, string? alan = null) =>
        Olustur(UyariSeviyesi.Uyari, tur, mesaj, alan);

    protected DogrulamaSonucu Bilgi(UyariTuru tur, string mesaj, string? alan = null) =>
        Olustur(UyariSeviyesi.Bilgi, tur, mesaj, alan);

    private DogrulamaSonucu Olustur(UyariSeviyesi seviye, UyariTuru tur, string mesaj, string? alan) =>
        new() { Seviye = seviye, Tur = tur, Mesaj = mesaj, AlanAdi = alan, KuralAdi = KuralAdi };

    /// <summary>Kuruş yuvarlamalarından doğan küçük farkları tolere etmek için.</summary>
    protected const decimal Tolerans = 0.05m;
}
