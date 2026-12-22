using System.Globalization;
using System.Text.RegularExpressions;

namespace FaturaOtomasyon.Business.YapayZeka;

/// <summary>Belge metninde arama yapmak için yardımcı metotlar.</summary>
public static partial class MetinAraclari
{
    // 1.850,40 | 1850,40 | 1,850.40 | 1850.40 (kuruş hanesi zorunlu; böylece "%20" gibi sayılar tutar sanılmaz)
    [GeneratedRegex(@"(?<![\d.,])(\d{1,3}(?:[.,]\d{3})+|\d+)[.,](\d{2})(?![\d]|[.,]\d)")]
    private static partial Regex TutarDeseni();

    /// <summary>Metindeki tüm para tutarlarını sırayla döndürür.</summary>
    public static List<decimal> Tutarlar(string metin) =>
        TutarDeseni().Matches(metin)
            .Select(m => Regex.Replace(m.Groups[1].Value, "[.,]", "") + "." + m.Groups[2].Value)
            .Select(s => decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d) ? d : (decimal?)null)
            .OfType<decimal>().ToList();

    /// <summary>
    /// Türkçe harfleri sade büyük harfe çevirir (ş→S, ı/i→I) ki "Ödenecek" ile "ÖDENECEK" aynı sayılsın.
    /// Her harf tek harfe dönüştüğü için konumlar asıl metinle aynı kalır.
    /// </summary>
    public static string Sadelestir(string metin) => string.Create(metin.Length, metin, (hedef, kaynak) =>
    {
        for (int i = 0; i < kaynak.Length; i++)
            hedef[i] = kaynak[i] switch
            {
                'ı' or 'İ' or 'i' => 'I',
                'ş' or 'Ş' => 'S',
                'ğ' or 'Ğ' => 'G',
                'ü' or 'Ü' => 'U',
                'ö' or 'Ö' => 'O',
                'ç' or 'Ç' => 'C',
                var c => char.ToUpperInvariant(c)
            };
    });

    /// <summary>Yalnızca harf ve rakamları bırakır; boşluk/noktalama farkları karşılaştırmayı bozmasın.</summary>
    public static string HarfRakam(string metin) =>
        new(Sadelestir(metin).Where(char.IsLetterOrDigit).ToArray());
}
