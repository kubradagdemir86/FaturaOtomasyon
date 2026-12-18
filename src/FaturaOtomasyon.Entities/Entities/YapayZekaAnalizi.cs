using FaturaOtomasyon.Entities.Base;

namespace FaturaOtomasyon.Entities.Entities;

/// <summary>
/// Her yapay zekâ çağrısının kaydı. Yapay zekânın gerçekten kullanıldığını ve
/// ne kadar başarılı olduğunu gösteren kanıt tablosudur.
/// </summary>
public class YapayZekaAnalizi : BaseEntity
{
    public int BelgeId { get; set; }
    public Belge Belge { get; set; } = null!;

    /// <summary>"Gemini" veya "KuralTabanli".</summary>
    public string Saglayici { get; set; } = string.Empty;

    public string? ModelAdi { get; set; }

    /// <summary>Modelin döndürdüğü JSON yanıtın tamamı.</summary>
    public string? HamYanitJson { get; set; }

    /// <summary>0 ile 1 arası ortalama güven skoru.</summary>
    public decimal? GenelGuvenSkoru { get; set; }

    public int SureMs { get; set; }
    public bool BasariliMi { get; set; }
    public string? HataMesaji { get; set; }
}
