using FaturaOtomasyon.Entities.Base;
using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.Entities.Entities;

/// <summary>
/// Yüklenen fatura dosyasının bilgileri.
/// Dosyanın kendisi diskte durur; burada sadece yolu ve özeti (hash) tutulur.
/// </summary>
public class Belge : BaseEntity
{
    public int? FaturaId { get; set; }
    public Fatura? Fatura { get; set; }

    public string OrijinalDosyaAdi { get; set; } = string.Empty;

    /// <summary>Dosyanın uygulamanın belge klasöründeki tam yolu.</summary>
    public string KayitYolu { get; set; } = string.Empty;

    public BelgeTuru BelgeTuru { get; set; }
    public long DosyaBoyutu { get; set; }

    /// <summary>
    /// Dosyanın SHA-256 özeti (64 karakter). Dosya içeriği 1 bayt bile değişse özet tamamen değişir;
    /// aynı dosya iki kez yüklenirse özetler aynı olur ve mükerrer yükleme yakalanır.
    /// </summary>
    public string DosyaHash { get; set; } = string.Empty;

    /// <summary>PDF'ten veya OCR ile okunan ham metin.</summary>
    public string? HamMetin { get; set; }

    public bool OcrKullanildiMi { get; set; }

    /// <summary>Bu belge üzerinde yapılan yapay zekâ analizleri (1 belge → N analiz).</summary>
    public ICollection<YapayZekaAnalizi> Analizler { get; set; } = new List<YapayZekaAnalizi>();
}
