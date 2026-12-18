namespace FaturaOtomasyon.Entities.Enums;

// Enum'lar veritabanında sayı (int) olarak saklanır.
// Sayıları elle veriyoruz: ileride sıra değişse bile eski kayıtların anlamı bozulmasın.

/// <summary>Faturanın yaşam döngüsündeki durumu.</summary>
public enum FaturaDurumu
{
    Taslak = 0,
    Onaylandi = 1,
    Odendi = 2,
    Iptal = 3
}

/// <summary>Yüklenen belgenin dosya türü.</summary>
public enum BelgeTuru
{
    Pdf = 1,
    Jpg = 2,
    Png = 3
}

/// <summary>Doğrulama sırasında bulunan sorunun türü.</summary>
public enum UyariTuru
{
    EksikBilgi = 1,
    Tutarsizlik = 2,
    Mukerrer = 3,
    VadeYaklasiyor = 4
}

/// <summary>Sorunun ciddiyeti. "Hata" seviyesi kaydı engeller.</summary>
public enum UyariSeviyesi
{
    Bilgi = 1,
    Uyari = 2,
    Hata = 3
}
