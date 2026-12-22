using FaturaOtomasyon.Business.Exceptions;
using Tesseract;

namespace FaturaOtomasyon.Business.BelgeIsleme;

/// <summary>
/// Tesseract OCR motorunu saran sınıf.
///
/// - Motorun açılması yaklaşık yarım saniye sürer; bu yüzden ilk ihtiyaç anında BİR KEZ oluşturulur
///   ve uygulama boyunca tekrar kullanılır (DI'da Singleton).
/// - TesseractEngine aynı anda iki iş yapamaz; "lock" ile sıraya alınır.
/// - IDisposable: Uygulama kapanırken yerel (C++) kaynakları serbest bırakılır.
/// </summary>
public sealed class TesseractOcrMotoru : IDisposable
{
    private readonly OcrAyarlari _ayarlar;
    private readonly object _kilit = new();
    private TesseractEngine? _motor;

    public TesseractOcrMotoru(OcrAyarlari ayarlar) => _ayarlar = ayarlar;

    /// <summary>Bir resmi (PNG/JPG baytları) okur; metni ve ortalama güven değerini (0–1) döndürür.</summary>
    public (string Metin, float Guven) Oku(byte[] goruntu)
    {
        lock (_kilit)
        {
            _motor ??= MotoruOlustur();

            // Leptonica "Pix" nesneleri yerel bellek kullanır; hepsini sonunda dispose ediyoruz.
            var olusturulanlar = new List<Pix>();
            try
            {
                var pix = Pix.LoadFromMemory(goruntu);
                olusturulanlar.Add(pix);

                // Ön işleme: renkli resmi griye çevir, küçük resmi büyüt. İkisi de OCR doğruluğunu artırır.
                if (pix.Depth == 32)
                {
                    pix = pix.ConvertRGBToGray();
                    olusturulanlar.Add(pix);
                }
                if (pix.Width < 1500)
                {
                    pix = pix.Scale(2f, 2f);
                    olusturulanlar.Add(pix);
                }

                using var sayfa = _motor.Process(pix, PageSegMode.Auto);
                return (sayfa.GetText() ?? "", sayfa.GetMeanConfidence());
            }
            catch (Exception ex) when (ex is not FaturaOtomasyonException)
            {
                throw new BelgeOkumaException("Resim OCR ile okunamadı. Dosya bozuk ya da desteklenmeyen bir biçimde olabilir.", ex);
            }
            finally
            {
                foreach (var p in olusturulanlar) p.Dispose();
            }
        }
    }

    private TesseractEngine MotoruOlustur()
    {
        var dilDosyasi = Path.Combine(_ayarlar.TessdataKlasoru, _ayarlar.Dil + ".traineddata");
        if (!File.Exists(dilDosyasi))
            throw new BelgeOkumaException($"OCR dil dosyası bulunamadı: {dilDosyasi}");

        try
        {
            var motor = new TesseractEngine(_ayarlar.TessdataKlasoru, _ayarlar.Dil, EngineMode.Default);
            motor.SetVariable("preserve_interword_spaces", "1");   // Tablo düzenindeki boşlukları koru
            motor.SetVariable("user_defined_dpi", _ayarlar.Dpi.ToString());
            return motor;
        }
        catch (DllNotFoundException ex)
        {
            throw new BelgeOkumaException(
                "OCR motoru başlatılamadı. Bilgisayarda 'Microsoft Visual C++ Redistributable (x64)' kurulu olmalıdır.", ex);
        }
        catch (Exception ex)
        {
            throw new BelgeOkumaException("OCR motoru başlatılamadı: " + ex.Message, ex);
        }
    }

    public void Dispose()
    {
        lock (_kilit)
        {
            _motor?.Dispose();
            _motor = null;
        }
    }
}
