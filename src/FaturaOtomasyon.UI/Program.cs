using System.Globalization;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using FaturaOtomasyon.Business;
using FaturaOtomasyon.Business.BelgeIsleme;
using FaturaOtomasyon.Business.YapayZeka;
using FaturaOtomasyon.UI.Forms;
using FaturaOtomasyon.UI.Yardimcilar;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FaturaOtomasyon.UI;

static class Program
{
    /// <summary>
    /// Uygulamanın bağımlılık kabı. Formlar ihtiyaç duydukları servisleri buradan alır (BaseForm üzerinden).
    /// </summary>
    public static IServiceProvider Servisler { get; private set; } = null!;

    public static IConfiguration Ayarlar { get; private set; } = null!;

    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Sayı ve tarihler Türkçe biçimde görünsün: 1.234,56 ve 18.12.2026
        var turkce = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = turkce;
        Thread.CurrentThread.CurrentCulture = turkce;

        // Yakalanmamış hatalar uygulamayı çökertmesin: kullanıcıya mesaj göster, log dosyasına yaz.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => HataYoneticisi.Goster(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex) HataYoneticisi.Kaydet(ex);
        };

        // Görünüm: Windows 11 tarzı WXI teması ve biraz daha büyük, okunaklı yazı tipi.
        WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.75F);
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);

        // 1) Ayarları oku. Bağlantı cümlesi, GitHub'a gönderilmeyen appsettings.Local.json dosyasındadır.
        Ayarlar = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Local.json", optional: true)
            .Build();

        var baglantiCumlesi = Ayarlar.GetConnectionString("FaturaDb");
        if (string.IsNullOrWhiteSpace(baglantiCumlesi))
        {
            XtraMessageBox.Show(
                "Veritabanı bağlantı cümlesi bulunamadı.\n\nFaturaOtomasyon.UI klasöründeki appsettings.Local.ornek.json " +
                "dosyasını appsettings.Local.json adıyla kopyalayın ve kendi SQL Server bilgilerinizi yazın.",
                "Ayar Eksik", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // 2) Servisleri kaydet (DI)
        Servisler = new ServiceCollection()
            .AddIsKatmani(baglantiCumlesi, new OcrAyarlari(
                TessdataKlasoru: System.IO.Path.Combine(AppContext.BaseDirectory, "tessdata"),
                Dil: Ayarlar["Ocr:Dil"] ?? "tur"),
                // Yalnızca model adı ayar dosyasından gelir; API anahtarı ortam değişkeninden okunur.
                new GeminiAyarlari { Model = Ayarlar["Gemini:Model"] ?? GeminiAyarlari.VarsayilanModel })
            .BuildServiceProvider();

        // 3) Veritabanını hazırla
        try
        {
            Servisler.VeritabaniniHazirla();
        }
        catch (Exception ex)
        {
            HataYoneticisi.Kaydet(ex);
            XtraMessageBox.Show(
                "Veritabanına bağlanılamadı. SQL Server'ın çalıştığından ve appsettings.Local.json içindeki " +
                "bağlantı cümlesinin doğru olduğundan emin olun.\n\nAyrıntı: " + ex.Message,
                "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new AnaForm());
    }
}
