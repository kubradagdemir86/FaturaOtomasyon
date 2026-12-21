using FaturaOtomasyon.Entities.Enums;

namespace FaturaOtomasyon.UI.Yardimcilar;

/// <summary>Enum değerlerini ekranda Türkçe göstermek için uzantı (extension) metotları.</summary>
public static class Gorunum
{
    public static string Ad(this FaturaDurumu durum) => durum switch
    {
        FaturaDurumu.Taslak => "Taslak",
        FaturaDurumu.Onaylandi => "Onaylandı",
        FaturaDurumu.Odendi => "Ödendi",
        FaturaDurumu.Iptal => "İptal",
        _ => durum.ToString()
    };

    public static string Ad(this UyariSeviyesi seviye) => seviye switch
    {
        UyariSeviyesi.Hata => "Hata",
        UyariSeviyesi.Uyari => "Uyarı",
        UyariSeviyesi.Bilgi => "Bilgi",
        _ => seviye.ToString()
    };
}
