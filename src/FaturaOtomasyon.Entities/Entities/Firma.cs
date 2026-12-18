using FaturaOtomasyon.Entities.Base;

namespace FaturaOtomasyon.Entities.Entities;

/// <summary>Faturayı kesen tedarikçi firma.</summary>
public class Firma : BaseEntity
{
    public string Unvan { get; set; } = string.Empty;

    /// <summary>Şirketler için 10 haneli VKN, şahıslar için 11 haneli TCKN.</summary>
    public string? VergiNo { get; set; }

    public string? VergiDairesi { get; set; }
    public string? Adres { get; set; }
    public string? Telefon { get; set; }
    public string? Eposta { get; set; }

    /// <summary>Bu firmaya ait faturalar (1 firma → N fatura).</summary>
    public ICollection<Fatura> Faturalar { get; set; } = new List<Fatura>();

    public override string ToString() => Unvan;
}
