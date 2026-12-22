namespace FaturaOtomasyon.Business.BelgeIsleme;

/// <summary>
/// OCR ayarları. Değerler appsettings.json'daki "Ocr" bölümünden gelir.
/// </summary>
/// <param name="TessdataKlasoru">Tesseract dil dosyalarının (tur.traineddata) bulunduğu klasör.</param>
/// <param name="Dil">Tesseract dil kodu. "tur" = Türkçe.</param>
/// <param name="Dpi">Taranmış PDF sayfaları resme çevrilirken kullanılacak çözünürlük. 300 OCR için idealdir.</param>
/// <param name="EnFazlaSayfa">OCR uygulanacak en fazla sayfa sayısı (faturalar genelde 1-2 sayfadır).</param>
public record OcrAyarlari(string TessdataKlasoru, string Dil = "tur", int Dpi = 300, int EnFazlaSayfa = 5);
