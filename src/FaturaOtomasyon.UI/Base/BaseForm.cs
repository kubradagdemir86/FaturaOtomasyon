using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraSplashScreen;
using FaturaOtomasyon.UI.Yardimcilar;
using Microsoft.Extensions.DependencyInjection;

namespace FaturaOtomasyon.UI.Base;

/// <summary>
/// Uygulamadaki tüm formların atası (KALITIM).
/// Her formun ihtiyaç duyduğu ortak işleri bir kez burada yazıyoruz:
///   • Kendi veritabanı kapsamını (DbContext) açar, form kapanınca kapatır.
///   • İşlemleri "bekleyin" katmanı ve hata yakalama ile güvenle çalıştırır.
///   • Onay ve bilgi mesajlarını standart hale getirir.
/// </summary>
public class BaseForm : XtraForm
{
    // Her formun kendine ait bir "kapsamı" (scope) var. Bu kapsamdaki servisler ve DbContext
    // sadece bu forma aittir. Böylece bir formdaki yarım kalmış değişiklik başka formu etkilemez.
    private readonly IServiceScope? _kapsam;

    public BaseForm()
    {
        // Visual Studio tasarımcısı formu açarken veritabanına bağlanmaya çalışmasın.
        if (LicenseManager.UsageMode != LicenseUsageMode.Designtime)
            _kapsam = Program.Servisler.CreateScope();

        StartPosition = FormStartPosition.CenterParent;
    }

    /// <summary>Bu formun kapsamından bir servis ister. Örn: Servis&lt;IFaturaService&gt;()</summary>
    protected T Servis<T>() where T : notnull =>
        (_kapsam ?? throw new InvalidOperationException("Servis kapsamı oluşturulmadı."))
            .ServiceProvider.GetRequiredService<T>();

    /// <summary>
    /// Verilen işlemi çalıştırır: süre boyunca formun üstünde "bekleyin" animasyonu gösterir,
    /// hata olursa yakalayıp kullanıcıya uygun mesajı gösterir. Başarılıysa true döner.
    /// </summary>
    protected async Task<bool> GuvenliCalistirAsync(Func<Task> islem)
    {
        IOverlaySplashScreenHandle? bekleme = null;
        Exception? hata = null;

        try
        {
            if (IsHandleCreated && Visible)
                bekleme = SplashScreenManager.ShowOverlayForm(this);

            await islem();
        }
        catch (Exception ex)
        {
            hata = ex;
        }
        finally
        {
            if (bekleme is not null)
                SplashScreenManager.CloseOverlayForm(bekleme);
        }

        // Mesajı "bekleyin" katmanı kapandıktan SONRA gösteriyoruz.
        if (hata is not null)
        {
            HataYoneticisi.Goster(hata, this);
            return false;
        }
        return true;
    }

    protected bool Onayla(string mesaj, string baslik = "Onay") =>
        XtraMessageBox.Show(this, mesaj, baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    protected void BilgiVer(string mesaj, string baslik = "Bilgi") =>
        XtraMessageBox.Show(this, mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _kapsam?.Dispose();   // Form kapanınca DbContext de kapanır.
        base.Dispose(disposing);
    }
}
