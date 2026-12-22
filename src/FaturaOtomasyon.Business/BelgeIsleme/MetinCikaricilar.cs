using System.Text;
using FaturaOtomasyon.Business.Exceptions;
using FaturaOtomasyon.Entities.Enums;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace FaturaOtomasyon.Business.BelgeIsleme;

// =====================================================================================================
// 1) PDF METİN KATMANI
// e-Fatura / e-Arşiv PDF'leri bilgisayarda üretilir; içlerinde metin zaten hazır bulunur.
// OCR'a gerek kalmadan, harfi harfine ve çok hızlı okunur.
// =====================================================================================================
public class PdfMetinKatmaniCikarici : IMetinCikarici
{
    public string Ad => "PDF metin katmanı";
    public int Oncelik => 1;   // PDF için önce bu denenir.

    public bool Destekler(BelgeTuru tur) => tur == BelgeTuru.Pdf;

    public Task<MetinCikarmaSonucu> CikarAsync(byte[] icerik, CancellationToken iptal = default) =>
        Task.Run(() =>
        {
            try
            {
                using var belge = PdfDocument.Open(icerik);
                var metin = new StringBuilder();
                foreach (var sayfa in belge.GetPages())
                {
                    iptal.ThrowIfCancellationRequested();
                    if (sayfa.Number > 1) metin.AppendLine().AppendLine($"--- Sayfa {sayfa.Number} ---");
                    // ContentOrderTextExtractor: kelimeleri okuma sırasına ve satırlara göre dizer.
                    metin.AppendLine(ContentOrderTextExtractor.GetText(sayfa));
                }
                return new MetinCikarmaSonucu(metin.ToString().Trim(), belge.NumberOfPages, OcrKullanildi: false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw new BelgeOkumaException("PDF dosyası okunamadı. Dosya bozuk veya şifreli olabilir.", ex);
            }
        }, iptal);
}

// =====================================================================================================
// OCR TABANLI ÇIKARICILAR İÇİN ORTAK TEMEL SINIF (ABSTRACT + TEMPLATE METHOD)
// Ortak iş: sayfa resimlerini tek tek OCR'dan geçir, metinleri birleştir, güven ortalamasını al.
// Değişen iş: sayfa resimlerinin nereden geldiği → alt sınıflar SayfaGoruntuleri() metodunu yazar.
// =====================================================================================================
public abstract class OcrCikariciBase : IMetinCikarici
{
    protected readonly TesseractOcrMotoru Motor;
    protected readonly OcrAyarlari Ayarlar;

    protected OcrCikariciBase(TesseractOcrMotoru motor, OcrAyarlari ayarlar)
    {
        Motor = motor;
        Ayarlar = ayarlar;
    }

    public abstract string Ad { get; }
    public abstract int Oncelik { get; }
    public abstract bool Destekler(BelgeTuru tur);

    /// <summary>Belgenin OCR yapılacak sayfa resimleri (PNG/JPG baytları) ve toplam sayfa sayısı.</summary>
    protected abstract (IEnumerable<byte[]> Goruntuler, int ToplamSayfa) SayfaGoruntuleri(byte[] icerik);

    public Task<MetinCikarmaSonucu> CikarAsync(byte[] icerik, CancellationToken iptal = default) =>
        Task.Run(() =>
        {
            var (goruntuler, toplamSayfa) = SayfaGoruntuleri(icerik);
            var metin = new StringBuilder();
            var guvenler = new List<float>();
            int sayfaNo = 0;

            foreach (var goruntu in goruntuler)
            {
                iptal.ThrowIfCancellationRequested();
                sayfaNo++;
                var (sayfaMetni, guven) = Motor.Oku(goruntu);
                if (sayfaNo > 1) metin.AppendLine().AppendLine($"--- Sayfa {sayfaNo} ---");
                metin.AppendLine(sayfaMetni.Trim());
                guvenler.Add(guven);
            }

            return new MetinCikarmaSonucu(metin.ToString().Trim(), toplamSayfa, OcrKullanildi: true,
                OcrGuveni: guvenler.Count > 0 ? guvenler.Average() : null);
        }, iptal);
}

// =====================================================================================================
// 2) TARANMIŞ PDF → OCR
// Tarayıcıdan çıkan PDF'lerin içinde metin yoktur, yalnızca sayfa fotoğrafı vardır.
// Sayfalar 300 DPI resme çevrilip OCR'dan geçirilir. PDF metin katmanı yetersiz kalırsa devreye girer.
// =====================================================================================================
public class TaranmisPdfOcrCikarici : OcrCikariciBase
{
    public TaranmisPdfOcrCikarici(TesseractOcrMotoru motor, OcrAyarlari ayarlar) : base(motor, ayarlar) { }

    public override string Ad => "OCR (taranmış PDF)";
    public override int Oncelik => 2;   // PDF için ikinci sırada.
    public override bool Destekler(BelgeTuru tur) => tur == BelgeTuru.Pdf;

    protected override (IEnumerable<byte[]> Goruntuler, int ToplamSayfa) SayfaGoruntuleri(byte[] icerik)
    {
        var toplam = PdfGoruntuleyici.SayfaSayisi(icerik);
        var islenecek = Math.Min(toplam, Ayarlar.EnFazlaSayfa);
        // "yield" benzeri tembel çalışma: her sayfa ancak sırası gelince resme çevrilir, bellek şişmez.
        var goruntuler = Enumerable.Range(0, islenecek)
            .Select(i => PdfGoruntuleyici.SayfayiPngYap(icerik, i, Ayarlar.Dpi));
        return (goruntuler, toplam);
    }
}

// =====================================================================================================
// 3) RESİM (JPG / PNG) → OCR
// =====================================================================================================
public class GoruntuOcrCikarici : OcrCikariciBase
{
    public GoruntuOcrCikarici(TesseractOcrMotoru motor, OcrAyarlari ayarlar) : base(motor, ayarlar) { }

    public override string Ad => "OCR (resim)";
    public override int Oncelik => 1;
    public override bool Destekler(BelgeTuru tur) => tur is BelgeTuru.Jpg or BelgeTuru.Png;

    protected override (IEnumerable<byte[]> Goruntuler, int ToplamSayfa) SayfaGoruntuleri(byte[] icerik) =>
        (new[] { icerik }, 1);
}
