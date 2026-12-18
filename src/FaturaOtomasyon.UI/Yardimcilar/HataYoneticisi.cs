using System.IO;
using DevExpress.XtraEditors;
using FaturaOtomasyon.Business.Exceptions;

namespace FaturaOtomasyon.UI.Yardimcilar;

/// <summary>
/// Hataları kullanıcıya gösterir ve beklenmeyen hataları log dosyasına yazar.
/// Tüm formlar hataları bu tek sınıf üzerinden ele alır.
/// </summary>
public static class HataYoneticisi
{
    private static readonly string LogKlasoru = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FaturaOtomasyon", "Logs");

    public static void Goster(Exception ex, IWin32Window? sahip = null)
    {
        // Bizim fırlattığımız hatalar "beklenen" hatalardır: mesajları kullanıcı için yazıldı.
        if (ex is FaturaOtomasyonException)
        {
            XtraMessageBox.Show(sahip, ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // Diğer her şey beklenmeyen hatadır: ayrıntıyı log'a yaz, kullanıcıya sade bir mesaj göster.
        var logDosyasi = Kaydet(ex);
        XtraMessageBox.Show(sahip,
            "Beklenmeyen bir hata oluştu:\n" + ex.Message +
            (logDosyasi is null ? "" : "\n\nAyrıntılar şu dosyaya yazıldı:\n" + logDosyasi),
            "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    /// <summary>Hatayı günlük log dosyasına ekler. Log yazılamazsa uygulamayı durdurmaz.</summary>
    public static string? Kaydet(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(LogKlasoru);
            var dosya = Path.Combine(LogKlasoru, $"hata-{DateTime.Now:yyyyMMdd}.log");
            File.AppendAllText(dosya, $"[{DateTime.Now:HH:mm:ss}] {ex}{Environment.NewLine}{Environment.NewLine}");
            return dosya;
        }
        catch
        {
            return null;
        }
    }
}
