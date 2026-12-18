using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.Entities.DTOs;

/// <summary>Bir doğrulama kuralının bulduğu tek bir sorun.</summary>
public class DogrulamaSonucu
{
    public UyariTuru Tur { get; init; }
    public UyariSeviyesi Seviye { get; init; }
    public string Mesaj { get; init; } = string.Empty;

    /// <summary>Sorunun ilgili olduğu alan (ekranda o alanı işaretlemek için). Örn: "GenelToplam".</summary>
    public string? AlanAdi { get; init; }

    /// <summary>Sorunu bulan kuralın adı.</summary>
    public string KuralAdi { get; init; } = string.Empty;

    public override string ToString() => $"[{Seviye}] {Mesaj}";
}

/// <summary>
/// Tüm kuralların sonuçlarını bir arada tutar ve özet bilgi verir.
/// </summary>
public class DogrulamaRaporu
{
    public List<DogrulamaSonucu> Sonuclar { get; } = new();

    /// <summary>En az bir "Hata" varsa fatura kaydedilemez.</summary>
    public bool HataVarMi => Sonuclar.Any(s => s.Seviye == UyariSeviyesi.Hata);

    public bool UyariVarMi => Sonuclar.Any(s => s.Seviye == UyariSeviyesi.Uyari);

    public IEnumerable<DogrulamaSonucu> Hatalar => Sonuclar.Where(s => s.Seviye == UyariSeviyesi.Hata);

    public IEnumerable<DogrulamaSonucu> Uyarilar => Sonuclar.Where(s => s.Seviye != UyariSeviyesi.Hata);
}
