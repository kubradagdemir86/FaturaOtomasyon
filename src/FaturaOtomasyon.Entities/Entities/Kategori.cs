using FaturaOtomasyon.Entities.Base;

namespace FaturaOtomasyon.Entities.Entities;

/// <summary>Gider kategorisi (Elektrik, Kırtasiye, Kira...).</summary>
public class Kategori : BaseEntity
{
    public string Ad { get; set; } = string.Empty;

    /// <summary>Yapay zekâya kategori önerirken ipucu olarak gönderilir.</summary>
    public string? Aciklama { get; set; }

    public ICollection<Fatura> Faturalar { get; set; } = new List<Fatura>();

    public override string ToString() => Ad;
}
