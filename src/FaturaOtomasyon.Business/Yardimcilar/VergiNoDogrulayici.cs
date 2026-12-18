namespace FaturaOtomasyon.Business.Yardimcilar;

/// <summary>
/// Türkiye'deki vergi kimlik numaralarını doğrular.
/// - Şirketler: 10 haneli VKN (Vergi Kimlik No)
/// - Şahıs firmaları: 11 haneli TCKN (T.C. Kimlik No)
/// Her iki numaranın da son hane(ler)i, önceki hanelerden hesaplanan "kontrol hanesi"dir.
/// Böylece OCR'ın bir rakamı yanlış okuması büyük ihtimalle yakalanır.
/// "static": nesne oluşturmadan çağrılır, çünkü hiçbir durum (alan) tutmaz.
/// </summary>
public static class VergiNoDogrulayici
{
    /// <summary>10 haneliyse VKN, 11 haneliyse TCKN algoritmasıyla kontrol eder.</summary>
    public static bool GecerliMi(string? numara)
    {
        if (string.IsNullOrWhiteSpace(numara)) return false;

        numara = numara.Trim();
        if (!numara.All(char.IsDigit)) return false;

        return numara.Length switch
        {
            10 => VknGecerliMi(numara),
            11 => TcknGecerliMi(numara),
            _ => false
        };
    }

    /// <summary>Gelir İdaresi'nin 10 haneli VKN kontrol algoritması.</summary>
    public static bool VknGecerliMi(string vkn)
    {
        if (vkn.Length != 10 || !vkn.All(char.IsDigit)) return false;

        int toplam = 0;
        for (int i = 0; i < 9; i++)
        {
            int hane = vkn[i] - '0';
            int tmp = (hane + 9 - i) % 10;
            int deger = (tmp * (1 << (9 - i))) % 9;   // 1 << n  ==  2 üzeri n
            if (tmp != 0 && deger == 0) deger = 9;
            toplam += deger;
        }

        int kontrolHanesi = (10 - (toplam % 10)) % 10;
        return kontrolHanesi == vkn[9] - '0';
    }

    /// <summary>11 haneli T.C. Kimlik No kontrol algoritması.</summary>
    public static bool TcknGecerliMi(string tckn)
    {
        if (tckn.Length != 11 || !tckn.All(char.IsDigit) || tckn[0] == '0') return false;

        int[] d = tckn.Select(c => c - '0').ToArray();

        int tekler = d[0] + d[2] + d[4] + d[6] + d[8];
        int ciftler = d[1] + d[3] + d[5] + d[7];

        int onuncu = ((tekler * 7 - ciftler) % 10 + 10) % 10;   // negatif sonuca karşı +10
        int onbirinci = d.Take(10).Sum() % 10;

        return d[9] == onuncu && d[10] == onbirinci;
    }
}
