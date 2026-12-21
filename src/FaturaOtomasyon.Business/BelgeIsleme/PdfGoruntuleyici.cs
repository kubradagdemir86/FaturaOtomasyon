using FaturaOtomasyon.Business.Exceptions;
using PDFtoImage;
using SkiaSharp;

namespace FaturaOtomasyon.Business.BelgeIsleme;

/// <summary>PDF sayfalarını resme çevirir (PDFtoImage kütüphanesi, arka planda Google'ın PDFium motoru).</summary>
public static class PdfGoruntuleyici
{
    // Not: PDFium yerel kütüphanesi belirli işletim sistemlerinde var; uygulamamız Windows'ta çalışıyor.
    // "OperatingSystem.IsWindows()" denetimi derleyicinin platform uyarısını da (CA1416) giderir.

    public static int SayfaSayisi(byte[] pdf)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        try { return Conversion.GetPageCount(pdf); }
        catch (Exception ex) { throw new BelgeOkumaException("PDF dosyası açılamadı. Dosya bozuk veya şifreli olabilir.", ex); }
    }

    /// <summary>Verilen sayfayı (0'dan başlar) PNG baytlarına çevirir.</summary>
    public static byte[] SayfayiPngYap(byte[] pdf, int sayfaNo, int dpi)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        try
        {
            var secenekler = new RenderOptions(Dpi: dpi, BackgroundColor: SKColors.White);
            using var resim = Conversion.ToImage(pdf, page: sayfaNo, options: secenekler);
            using var veri = resim.Encode(SKEncodedImageFormat.Png, 100);
            return veri.ToArray();
        }
        catch (Exception ex)
        {
            throw new BelgeOkumaException($"PDF'in {sayfaNo + 1}. sayfası resme çevrilemedi.", ex);
        }
    }
}
