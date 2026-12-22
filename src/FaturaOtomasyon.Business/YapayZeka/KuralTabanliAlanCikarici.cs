using System.Globalization;
using System.Text.RegularExpressions;
using FaturaOtomasyon.Entities.DTOs;
using FaturaOtomasyon.Entities.Entities;

namespace FaturaOtomasyon.Business.YapayZeka;

/// <summary>
/// Yedek yöntem: Gemini'ye ulaşılamazsa (internet yok, kota dolu, anahtar yok) alanları
/// "Fatura No:", "ÖDENECEK TUTAR:" gibi etiketleri arayarak bulur.
/// Alışılmadık düzendeki faturaları anlayamaz; bu yüzden güven puanı düşüktür.
/// </summary>
public class KuralTabanliAlanCikarici : IFaturaAlanCikarici
{
    private const decimal TemelGuven = 0.6m;

    public string Ad => "Kural tabanlı";
    public string? ModelAdi => null;
    public int Oncelik => 2;
    public bool HazirMi => true;

    // Kategori → metinde aranacak kelimeler (sadeleştirilmiş, büyük harf).
    private static readonly (string Kategori, string[] Kelimeler)[] KategoriKelimeleri =
    {
        ("Elektrik", new[] { "ELEKTRIK", "AKTIF ENERJI", "KWH" }),
        ("Doğalgaz", new[] { "DOGALGAZ", "DOGAL GAZ" }),
        ("Su", new[] { "ATIK SU", "SU BEDELI", "SU TUKETIM" }),
        ("İletişim", new[] { "INTERNET", "TELEKOM", "GSM", "ILETISIM" }),
        ("Kira", new[] { "KIRA BEDELI", "KIRALAMA" }),
        ("Kırtasiye ve Ofis", new[] { "KIRTASIYE", "TONER", "FOTOKOPI" }),
        ("Yazılım ve Lisans", new[] { "LISANS", "ABONELIK YAZILIM" }),
        ("Donanım", new[] { "BILGISAYAR", "MONITOR", "LAPTOP" }),
        ("Ulaşım ve Yakıt", new[] { "AKARYAKIT", "BENZIN", "MOTORIN", "KARGO" }),
        ("Yiyecek ve İçecek", new[] { "RESTORAN", "YEMEK", "GIDA" }),
    };

    public Task<AlanCikarmaSonucu> CikarAsync(string metin, IReadOnlyList<string> kategoriler,
        CancellationToken iptal = default)
    {
        var sade = MetinAraclari.Sadelestir(metin);
        // "SAYIN" satırından sonrası alıcıya aittir; satıcı bilgileri yalnızca öncesinde aranır.
        var sayin = Regex.Match(sade, @"^\s*SAYIN\b", RegexOptions.Multiline);
        var ust = sayin.Success ? sayin.Index : sade.Length;

        var o = new FaturaOnerisi
        {
            FirmaUnvani = Unvan(metin[..ust]),
            VergiNo = Grup(sade[..ust], @"(?:VKN|TCKN|VERGI (?:KIMLIK )?NO\w*)\s*[:.]?\s*(\d{10,11})\b"),
            VergiDairesi = AsilMetin(metin, sade[..ust], @"VERGI DAIRESI\s*:?\s*([^\r\n]+?)(?=\s{2,}|\s*[—-]|\s*VKN|\r|\n|$)"),
            FaturaNo = Grup(sade, @"([A-Z0-9]{3}20\d{11})(?!\d)")
                       ?? Grup(sade, @"FATURA NO\w*\s*:?\s*([A-Z0-9/-]{3,30})"),
            Ettn = Guid.TryParse(Grup(sade, @"\b([0-9A-F]{8}(?:-[0-9A-F]{4}){3}-[0-9A-F]{12})\b"), out var g) ? g : null,
            FaturaTarihi = Tarih(sade, @"(?:FATURA|DUZENLEME) TARIHI") ?? Tarih(sade, ""),
            SonOdemeTarihi = Tarih(sade, @"(?:SON ODEME|VADE)(?: TARIHI)?"),
            GenelToplam = Tutar(sade, "ODENECEK TUTAR", "VERGILER DAHIL TOPLAM", "GENEL TOPLAM"),
            AraToplam = Tutar(sade, "MAL HIZMET TOPLAM", "ARA TOPLAM", "KDV MATRAHI", "KDV HARIC"),
            KdvTutari = Tutar(sade, "HESAPLANAN KDV", "HESAPLANAN KATMA", "TOPLAM KDV", "KDV TUTARI"),
            KategoriAdi = KategoriKelimeleri
                .FirstOrDefault(k => kategoriler.Contains(k.Kategori) && k.Kelimeler.Any(sade.Contains)).Kategori
        };

        // Toplam tutuyorsa üç tutar da büyük ihtimalle doğru okunmuştur.
        var tutuyor = o.AraToplam + o.KdvTutari == o.GenelToplam && o.GenelToplam is not null;
        foreach (var alan in new[] { nameof(Fatura.Firma), nameof(Firma.VergiNo), nameof(o.FaturaNo),
                                     nameof(o.FaturaTarihi), nameof(o.SonOdemeTarihi) })
            o.Guvenler[alan] = TemelGuven;
        foreach (var alan in new[] { nameof(o.AraToplam), nameof(o.KdvTutari), nameof(o.GenelToplam) })
            o.Guvenler[alan] = tutuyor ? 0.9m : TemelGuven;

        return Task.FromResult(new AlanCikarmaSonucu(o));
    }

    private static string? Grup(string metin, string desen)
    {
        var m = Regex.Match(metin, desen);
        return m.Success ? m.Groups[1].Value : null;
    }

    /// <summary>Sade metinde arar ama Türkçe harfleri korunmuş asıl metni döndürür (konumlar aynıdır).</summary>
    private static string? AsilMetin(string asil, string sade, string desen)
    {
        var m = Regex.Match(sade, desen);
        return m.Success ? asil.Substring(m.Groups[1].Index, m.Groups[1].Length).Trim() : null;
    }

    private static string? Unvan(string ustBolum)
    {
        var satirlar = ustBolum.Split('\n').Select(s => Regex.Split(s.Trim(), @"\s{3,}")[0]).Where(s => s.Length > 2).ToList();
        return satirlar.FirstOrDefault(s =>
            Regex.IsMatch(MetinAraclari.Sadelestir(s), @"\bA\.?\s?S\b|\bLTD\b|\bSTI\b|\bTIC\b|LIMITED|ANONIM")) ?? satirlar.FirstOrDefault();
    }

    private static DateTime? Tarih(string sade, string etiket)
    {
        var m = Regex.Match(sade, etiket + @"[^\d\r\n]{0,30}\b(\d{1,2})[./-](\d{1,2})[./-](20\d{2})\b");
        return m.Success && DateTime.TryParseExact($"{m.Groups[1]}.{m.Groups[2]}.{m.Groups[3]}", "d.M.yyyy",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;
    }

    /// <summary>Etiketi içeren satırdaki son tutarı döndürür. Etiketler önem sırasıyla denenir.</summary>
    private static decimal? Tutar(string sade, params string[] etiketler)
    {
        foreach (var etiket in etiketler)
            foreach (var satir in sade.Split('\n'))
            {
                var yer = satir.IndexOf(etiket, StringComparison.Ordinal);
                if (yer < 0) continue;
                var tutarlar = MetinAraclari.Tutarlar(satir[yer..]);
                if (tutarlar.Count > 0) return tutarlar[^1];
            }
        return null;
    }
}
