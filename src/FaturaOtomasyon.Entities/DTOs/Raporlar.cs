using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.Entities.DTOs;

/// <summary>Rapordaki tek bir fatura satırı.</summary>
public class RaporSatiri
{
    public string FaturaNo { get; init; } = "";
    public string Firma { get; init; } = "";
    public string Kategori { get; init; } = "";
    public DateTime FaturaTarihi { get; init; }
    public DateTime? SonOdemeTarihi { get; init; }
    public decimal AraToplam { get; init; }
    public decimal KdvTutari { get; init; }
    public decimal GenelToplam { get; init; }
    public string ParaBirimi { get; init; } = "TRY";
    public FaturaDurumu Durum { get; init; }
    public bool VadesiGecti { get; init; }

    public bool IptalMi => Durum == FaturaDurumu.Iptal;
}

/// <summary>Bir para biriminin toplamları. Farklı para birimleri birbirine EKLENMEZ; her biri ayrı satırdır.</summary>
public class ParaBirimiToplami
{
    public string ParaBirimi { get; init; } = "TRY";
    public int Adet { get; init; }
    public decimal AraToplam { get; init; }
    public decimal Kdv { get; init; }
    public decimal GenelToplam { get; init; }
    public decimal Odenen { get; init; }

    /// <summary>Ödenmemiş tutarın tamamı (vadesi geçenler dahil).</summary>
    public decimal Bekleyen { get; init; }
    public decimal VadesiGecen { get; init; }
}

/// <summary>Toplamın bir kategoriye / firmaya düşen payı (yalnızca TL faturalar).</summary>
public record DagilimSatiri(string Ad, int Adet, decimal Tutar, decimal Yuzde);

/// <summary>Kontrol edilmesi gereken fatura.</summary>
public record RaporUyarisi(string FaturaNo, string Firma, string Mesaj);

/// <summary>Bir dönemin (gün ya da ay) hesaplanmış rapor verisi. Tasarım bu veriyi yalnızca gösterir.</summary>
public class FaturaRaporu
{
    public DateTime Baslangic { get; init; }
    public DateTime Bitis { get; init; }
    public List<RaporSatiri> Faturalar { get; init; } = new();
    public List<ParaBirimiToplami> Toplamlar { get; init; } = new();
    public List<DagilimSatiri> Kategoriler { get; init; } = new();
    public List<DagilimSatiri> Firmalar { get; init; } = new();
    public List<RaporUyarisi> Uyarilar { get; init; } = new();
    public int IptalSayisi { get; init; }

    /// <summary>Önceki ayın TL toplamı (yalnızca aylık raporda dolu).</summary>
    public decimal? OncekiDonemToplami { get; init; }

    public ParaBirimiToplami Tl => Toplamlar.First(t => t.ParaBirimi == "TRY");

    /// <summary>Önceki aya göre yüzde değişim. Önceki ayda fatura yoksa hesaplanamaz (null).</summary>
    public decimal? DegisimYuzdesi => OncekiDonemToplami is > 0
        ? Math.Round((Tl.GenelToplam - OncekiDonemToplami.Value) / OncekiDonemToplami.Value * 100, 1)
        : null;
}

public record AylikToplam(DateTime Ay, int Adet, decimal Tutar);

/// <summary>Özet ekranının (pano) verisi. Tutarlar yalnızca TL faturaları kapsar.</summary>
public class OzetVerisi
{
    public ParaBirimiToplami BuAy { get; init; } = new();
    public ParaBirimiToplami TumZamanlar { get; init; } = new();
    public int VadesiGecenAdet { get; init; }
    public int KontrolGerekenAdet { get; init; }
    public List<AylikToplam> Aylar { get; init; } = new();
    public List<DagilimSatiri> Kategoriler { get; init; } = new();
    public List<DagilimSatiri> Firmalar { get; init; } = new();

    /// <summary>Ödenmemiş ve son ödeme tarihi belli faturalar; en acil olan en üstte.</summary>
    public List<RaporSatiri> OdemeBekleyenler { get; init; } = new();
}
