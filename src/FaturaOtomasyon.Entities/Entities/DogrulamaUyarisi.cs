using FaturaOtomasyon.Entities.Base;
using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.Entities.Entities;

/// <summary>Bir faturada tespit edilen sorun (eksik bilgi, tutarsızlık, mükerrer...).</summary>
public class DogrulamaUyarisi : BaseEntity
{
    public int FaturaId { get; set; }
    public Fatura Fatura { get; set; } = null!;

    public UyariTuru Tur { get; set; }
    public UyariSeviyesi Seviye { get; set; }
    public string Mesaj { get; set; } = string.Empty;
    public bool CozulduMu { get; set; }
}
