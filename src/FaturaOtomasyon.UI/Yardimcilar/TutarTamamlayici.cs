namespace FaturaOtomasyon.UI.Yardimcilar;

/// <summary>Faturadaki üç tutar alanı.</summary>
public enum TutarAlani
{
    AraToplam,
    Kdv,
    GenelToplam
}

/// <summary>
/// "Herhangi ikisini yaz, üçüncüsü hesaplansın" kuralını uygular.
///
/// Kullanıcının elle yazdığı alanları bir küme (HashSet) içinde tutar:
///  - İki alan elle girildiyse eksik olan üçüncüsü hesaplanır.
///  - Üçü de elle girildiyse hiçbiri değiştirilmez; tutarlılığı doğrulama kuralı kontrol eder.
///  - Kullanıcı bir alanı sıfırlarsa o alan yeniden "otomatik" olur.
///
/// Ekrandan bağımsız, saf bir sınıftır: yalnızca sayılarla çalışır, kolayca test edilebilir.
/// </summary>
public class TutarTamamlayici
{
    private static readonly TutarAlani[] TumAlanlar = Enum.GetValues<TutarAlani>();
    private readonly HashSet<TutarAlani> _elleGirilenler = new();

    public bool ElleGirildiMi(TutarAlani alan) => _elleGirilenler.Contains(alan);

    /// <summary>Kullanıcı bir kutuya yazdığında çağrılır.</summary>
    public void KullaniciDegistirdi(TutarAlani alan, decimal yeniDeger)
    {
        if (yeniDeger == 0) _elleGirilenler.Remove(alan);   // Boşaltılan alan tekrar otomatik olur.
        else _elleGirilenler.Add(alan);
    }

    /// <summary>Hangi alanların elle girilmiş sayılacağını baştan belirler (ör. kayıtlı fatura açılınca).</summary>
    public void Ayarla(params TutarAlani[] elleGirilenler)
    {
        _elleGirilenler.Clear();
        _elleGirilenler.UnionWith(elleGirilenler);
    }

    /// <summary>
    /// Tam olarak iki alan elle girildiyse eksik alanı ve hesaplanan değerini döndürür; aksi halde null.
    /// </summary>
    public (TutarAlani Alan, decimal Deger)? Hesapla(decimal araToplam, decimal kdv, decimal genelToplam)
    {
        if (_elleGirilenler.Count != 2) return null;

        var eksik = TumAlanlar.Single(a => !_elleGirilenler.Contains(a));
        var deger = eksik switch
        {
            TutarAlani.AraToplam => genelToplam - kdv,
            TutarAlani.Kdv => genelToplam - araToplam,
            _ => araToplam + kdv
        };

        // Yazma sırasında (ör. genel toplamın ilk rakamı girilirken) eksi sonuç çıkabilir; 0 gösterilir.
        return (eksik, Math.Max(0, deger));
    }
}
