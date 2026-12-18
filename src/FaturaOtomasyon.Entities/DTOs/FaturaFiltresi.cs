using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.Entities.DTOs;

/// <summary>
/// Fatura listesindeki filtre seçeneklerini tek nesnede taşır.
/// Boş (null) bırakılan alanlar filtreye katılmaz.
/// </summary>
public class FaturaFiltresi
{
    public DateTime? BaslangicTarihi { get; set; }
    public DateTime? BitisTarihi { get; set; }
    public int? FirmaId { get; set; }
    public int? KategoriId { get; set; }
    public FaturaDurumu? Durum { get; set; }

    /// <summary>Fatura no veya firma ünvanında aranır.</summary>
    public string? AramaMetni { get; set; }
}
